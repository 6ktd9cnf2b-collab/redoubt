"""Role isolation, data boundaries, restart and release criteria."""
import collections
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import targets
from exam import RUNS, fingerprint, report
from series import pair, save, seed_at
from study import LESSONS, PHASES, ROLES, TRIALS, Study, checked, fixtures, group, objective, read, train_args
from validation import Guarded, losses, seal, validation_args


class StudyTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def test_reserved_samples(self):
        for role in ROLES:
            for subset, count in (("Validation", 10), ("Test", 100)):
                args = fixtures(self.root, role, subset, count)
                jobs = [j for i in range(12*count) for j in pair(args, i, 0)]
                self.assertEqual(len(jobs), 24*count)
                by_seed = collections.Counter(j["Seed"] for j in jobs)
                first = 900018 if subset == "Test" else 800016
                self.assertEqual(by_seed, {first+i//2*20+i%2: 24 for i in range(count)})
                self.assertTrue(all(j["Delegated"] == (role == "delegated") and not j["Explore"] for j in jobs))
            for lesson in LESSONS:
                for subset, start in (("Validation", 11024), ("Test", 11028)):
                    args = fixtures(self.root, role, subset, 4, lesson=lesson)
                    values = [j["Seed"] for i in range(4) for j in pair(args, i, 0)]
                    self.assertEqual(values, [s for s in range(start, start+4) for _ in range(2)])
                    with self.assertRaises(ValueError):
                        list(pair(args, 4, 0))
        with self.assertRaises(ValueError):
            seed_at(24, "Training", 11000, 11031, True, 2)

    def test_curriculum(self):
        self.assertEqual(500*len(TRIALS) + sum(n*size for _, n, size in PHASES), 150000)
        for role in ROLES:
            plan = Study(role, phase="selfplay")
            plan.rivals = {"archive": {}, "best": {}}
            args = train_args(self.root, role, "history", "selfplay", 10000, 250000)
            opponents = collections.defaultdict(set)
            for i in range(5000):
                a, b = plan.pairing(args, i, i//16)
                self.assertEqual(dict(a, Side="Gold", PolicySeed=b["PolicySeed"]), b)
                self.assertTrue(a["Seed"] % 20 < 16 and a["Model"] == "current" and a["Explore"])
                opponents[a["Map"], a["Trenches"], a["Profile"]].add(a["Rival"])
            self.assertEqual(len(opponents), 12)
            self.assertTrue(all(v == {"mirror", "classic", "archive", "best"} for v in opponents.values()))

    def test_mixed_training(self):
        for role in ROLES:
            plan = Study(role, targets.SMALL, "mixed")
            args = train_args(self.root, role, plan.arm, plan.phase, 10000, 120000)
            cases = collections.defaultdict(collections.Counter)
            total = collections.Counter()
            for i in range(5000):
                a, b = plan.pairing(args, i, i//16)
                self.assertEqual(dict(a, Side="Gold", PolicySeed=b["PolicySeed"]), b)
                v = a.get("Variant", 0)
                total[v] += 2
                cases[group(a), v][a["Rival"], a["Seed"] % 2] += 1
            self.assertEqual(total[0], 5000)
            self.assertEqual(sorted(total.values()), [1666, 1666, 1668, 5000])
            self.assertEqual(len(cases), 48)
            for c in cases.values():
                self.assertEqual({r for r, _ in c}, {"mirror", "classic"})
                self.assertEqual({e for _, e in c}, {0, 1})

    def test_objectives(self):
        def score(role, reward=1, idle=0, reached=3, avoidable=0, stuck=0, timely=0):
            behaviour = dict(FreeTicks=1000, IdleTicks=idle, Reached=reached)
            feedback = dict(Choices=200, Avoidable=avoidable, Stuck=stuck, Timely=timely)
            return objective(dict(Result=dict(Reward=reward, Behaviour=behaviour), Feedback=feedback), role)

        for role in ROLES:
            self.assertLess(score(role, idle=1), score(role))
            self.assertLess(score(role), score(role, reached=4))
            self.assertEqual(score(role, timely=10), score(role))
            self.assertLessEqual(score(role, reached=100), 1)
            self.assertGreaterEqual(score(role, -1, 1000, 0, 200, 200), -1)
            self.assertGreater(score(role, 1, 1000, 0, 200, 200), score(role, 0, reached=100))
        self.assertLess(score("delegated", avoidable=85), score("delegated", avoidable=50))
        self.assertLess(score("delegated", stuck=5), score("delegated"))

    def test_guard_validation(self):
        def jobs(start, n, weight=None):
            args = validation_args(self.root, start, n, weight)
            return [j for i in range(12*n) for j in pair(args, i, 0)]

        weak = "1/HQ/Normal/Blue"
        ref = [dict(Job=j, Outcome="Sieg") for j in jobs(820016, 200)]
        pure = [dict(Job=j, Outcome="Niederlage" if group(j) == weak else "Sieg")
                for j in jobs(820016, 200, self.root/"weights.json")]
        scores = losses(ref, pure)
        self.assertEqual([k for k, (_, _, hi) in scores.items() if hi < 0], [weak])
        path = self.root/"groups.json"
        seal(path, scores)
        seal(path, scores)
        with self.assertRaises(ValueError):
            seal(path, {})
        pure[0]["Job"]["Seed"] += 1
        with self.assertRaises(ValueError):
            losses(ref, pure)
        plan = Guarded("opponent", weak=[weak])
        args = validation_args(self.root, 840016, 100, self.root/"weights.json")
        guarded = [j for i in range(1200) for j in plan.pairing(args, i, 0)]
        self.assertTrue(all(840016 <= j["Seed"] <= 840997 and ((j["Model"] == "classic") == (group(j) == weak))
                            for j in guarded))
        for a in (fixtures(self.root, "delegated", "Validation", 4),
                  train_args(self.root, "opponent", "history", "selfplay", 10000, 250000)):
            with self.assertRaises(ValueError):
                list(plan.pairing(a, 0, 0))

    def test_training_resume(self):
        plan = Study("delegated", "deep", "pilot")
        def train(path, stop=None):
            args = train_args(path, plan.role, plan.arm, plan.phase, 8, 100000)
            args.block = 4
            args.stop_after = stop
            plan.execute(args)

        straight, resumed = self.root/"full", self.root/"resumed"
        train(straight)
        train(resumed, 1)
        self.assertFalse((resumed/"candidate.json").exists())
        (resumed/".partial").mkdir()
        train(resumed)
        self.assertEqual(fingerprint(straight)["ONNX"], fingerprint(resumed)["ONNX"])
        for name in ("block-0000001", "block-0000002"):
            a, b = (read(p/name/"result.json") for p in (straight, resumed))
            self.assertEqual([x["Result"] for x in a["Games"]], [x["Result"] for x in b["Games"]])
            self.assertEqual(a["Training"]["After"], b["Training"]["After"])
            self.assertEqual(a["Training"]["Examples"], sum(g["Result"]["ModelDecisions"] for g in a["Games"]))
        model = resumed/"block-0000002/weights.json"
        self.assertEqual(len(read(model)["Middle"]), 32)
        model.write_text("{}")
        with self.assertRaises((ValueError, KeyError)):
            fingerprint(resumed)

    def test_tactical_inputs(self):
        for arm in ("tactical", "tactical-deep"):
            path = self.root/arm
            args = train_args(path, "opponent", arm, "pilot", 4, 120000)
            Study("opponent", arm, "pilot").execute(args)
            meta = fingerprint(path)
            self.assertEqual(meta["Schema"], 3)
            weights = read(path/meta["Checkpoint"]/"weights.json")
            self.assertEqual(len(weights["Features"]), 48)
            self.assertEqual(len(weights["Hidden"]), 16 if arm == "tactical" else 64)
            self.assertEqual(len(weights.get("Middle", [])), 0 if arm == "tactical" else 32)
            self.assertEqual(weights["Features"][26:28], ["stalled", "infantry"])
            self.assertEqual(weights["Features"][-1], "threatened_route")

    def test_tactical_comparison(self):
        with patch.object(targets, "GAMES", 4), patch.object(targets, "STARTS", 2):
            targets.main(self.root)
            report = read(self.root/"comparison.json")["Results"]
            for role in ROLES:
                results = report[role]
                self.assertEqual("direct" in results, role == "opponent")
                small, large = results[targets.SMALL], results[targets.LARGE]
                if role == "opponent":
                    direct = results["direct"]
                    outcomes = direct["Outcomes"]
                    margin = outcomes.get("Sieg", 0) - outcomes.get("Niederlage", 0)
                    self.assertAlmostEqual(direct["WinMargin"][0], 100*margin/direct["Games"])
                self.assertGreater(large["InferenceUsPerChoice"], 0)
                self.assertEqual(large["Games"], 48)
                self.assertEqual(len(small["Cells"]), 24)
                for field, column in (("Sieg", "Wins"), ("Vermeidbar", "Avoidable"), ("Leerlauf", "Idle")):
                    self.assertAlmostEqual(large["MinusSmall"][field][0],
                                           large["Total"][column] - small["Total"][column])
            # An edited pairing must not silently become a new comparison.
            file = self.root/"opponent"/targets.SMALL/"block-0000001/result.json"
            block = read(file)
            block["Games"][0]["Result"]["Job"]["PolicySeed"] += 1
            save(file, block)
            with self.assertRaises(ValueError):
                targets.main(self.root)

    def test_mixed_comparison(self):
        baseline, mixed = self.root/"original", self.root/"mixed"
        with patch.object(targets, "GAMES", 12), patch.object(targets, "STARTS", 2):
            targets.main(baseline)
            targets.main(mixed, mixed=True, previous=baseline)
            models = read(mixed/"models.json")
            report = read(mixed/"comparison.json")
            for role in ROLES:
                for arm in (targets.SMALL, targets.LARGE):
                    training = models[role][arm]["Training"]
                    self.assertEqual([training[f"Variant{i}"] for i in range(4)], [6, 2, 2, 2])
                    self.assertNotIn("ByVariant", report["Results"][role][arm])
                    variants = report["Variants"][role][arm]["ByVariant"]
                    self.assertEqual(set(variants), {"1", "2", "3"})
                    for v, entry in variants.items():
                        self.assertEqual(entry["Games"], 16)
                        old = report["Variants"][role]["previous-"+arm]["ByVariant"][v]
                        self.assertAlmostEqual(entry["MinusPrevious"]["Sieg"][0],
                                               entry["Total"]["Wins"] - old["Total"]["Wins"])
            file = mixed/"delegated"/targets.LARGE/"block-0000001/result.json"
            block = read(file)
            block["Games"][0]["Adjustment"] += .25
            save(file, block)
            with self.assertRaises(ValueError):
                targets.main(mixed, mixed=True, previous=baseline)

    def test_validation_isolation(self):
        args = fixtures(self.root, "delegated", "Validation", 4, lesson="wettlauf")
        Study("delegated").execute(args)
        self.assertEqual(len(checked(args)), 8)
        path = self.root/"block-0000001/result.json"
        block = read(path)
        block["Games"][0]["Result"]["Job"]["Seed"] = 11028
        save(path, block)
        with self.assertRaises(ValueError):
            checked(args)

    def test_gates(self):
        def games(wins, avoidable, idle):
            return [dict(Job=dict(Seed=s, Side="Blue", Delegated=True, Trenches=True, Profile="Normal"),
                         Name="Pozières", Outcome="Sieg" if s < wins else "Niederlage", Tick=80, Own=200,
                         Rival=300, ModelDecisions=7, Waits=0,
                         Feedback=dict(Avoidable=avoidable, Timely=0, Stuck=0, LongIdle=0, Choices=7),
                         Behaviour=dict(Changes=2, FreeTicks=200, IdleTicks=idle, Reached=2))
                    for s in range(100)]
        runs = {k: games(50, 2, 1) for k in RUNS}
        runs["kandidat"] = games(60, 1, 1)
        result = report(runs, "delegated", self.root)
        self.assertEqual(result["Violations"], [])
        self.assertEqual(result["Totals"]["Rückgang"], (50, 50, 50))
        self.assertFalse(report(runs, "opponent", self.root)["Violations"])
        runs["kandidat"] = games(44, 1, 2)
        for role in ROLES:
            self.assertTrue(report(runs, role, self.root)["Violations"])
