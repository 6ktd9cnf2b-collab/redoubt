"""Train both sizes on matching side pairs, then compare their final states on held-out seeds."""
import argparse
from collections import Counter
import fcntl
from pathlib import Path

import numpy as np

from evaluate import interval, measures
from exam import check_segment, fingerprint
from series import digest
from study import ROLES, Study, commit, fixtures, objective, read, train_args
from validation import LIMIT, comparison_games, require, seal, statistics

SMALL, LARGE = "tactical", "tactical-deep"
GAMES = 10000
TRAIN_START = 120000
VALIDATION_START = 880016
MIXED_VALIDATION_START = 890016
STARTS = 40


def count_inputs(counts, g):
    variant = g["Result"]["Job"].get("Variant", 0)
    counts[f"Variant{variant}"] += 1
    if variant:
        for field in ("Suppressed", "Pioneer", "PioneerActive"):
            n = g["Feedback"][field]
            require(0 <= n <= g["Feedback"]["Choices"], field)
            counts[field] += n
            counts[field+"Games"] += int(n > 0)


def train(folder, role, arm, mixed=False):
    plan = Study(role, arm, "mixed" if mixed else "pilot")
    args = train_args(folder, role, arm, plan.phase, GAMES, TRAIN_START)
    args.max_ticks = LIMIT
    if not (folder/"candidate.json").is_file():
        plan.execute(args)
    model = fingerprint(folder)
    config = read(folder/"config.json")
    design = config["design"]
    require(read(folder/"candidate.json")["Configuration"] == config
            and model["Schema"] == 3 and config["deep"] == (arm == LARGE)
            and config["seed"] == TRAIN_START and config["random_seed"] == args.random_seed
            and config.get("variants") == getattr(args, "variants", None)
            and config["lr"] == args.lr and config["batch"] == args.batch and not config["switch_cost"]
            and not config["exercises"] and not design["Parent"] and not design["Weak"] and not design["Rivals"], folder)
    totals = Counter()
    check_segment(folder, dict(model, Role=role, Arm=arm, Phase=plan.phase, Full=GAMES), totals, set(),
                  max_ticks=LIMIT)
    # Reconstruct the full schedule for each size. A replacement after a
    # timeout would break the one-to-one pairing of these training runs.
    for i, file in enumerate(sorted(folder.glob("block-*/result.json"))):
        block = read(file)
        start = i * args.block // 2
        expected = [job for j in range(start, min(start + args.block//2, GAMES//2))
                    for job in plan.pairing(args, j, i)]
        require(block["Schema"] == 3 and not block["Skipped"] and
                [g["Result"]["Job"] for g in block["Games"]] == expected, file)
        for g in block["Games"]:
            adjustment = objective(g, role) - g["Result"]["Reward"] if mixed else 0
            require(g["Adjustment"] == adjustment, file)
            if mixed:
                count_inputs(totals, g)
    return dict(model, Training=totals)


def schedule(folder, role, model=None, rival=None, *, mixed=False, variants=False):
    args = fixtures(folder, role, "Validation", STARTS, model, rival)
    args.seed = MIXED_VALIDATION_START if mixed else VALIDATION_START
    args.last_seed = args.seed + (STARTS//2 - 1)*20 + 1
    if variants:
        args.variants = [1, 2, 3]
    args.max_ticks = LIMIT
    return args


def previous_models(root, previous):
    """Freeze the four original 48-input models before the first comparison."""
    manifest = read(previous/"models.json")
    for role in ROLES:
        for arm in (SMALL, LARGE):
            folder = previous/role/arm
            model, config = fingerprint(folder), read(folder/"config.json")
            require(all(manifest[role][arm][k] == v for k, v in model.items())
                    and model["Schema"] == 3 and config["design"]["Phase"] == "pilot"
                    and config["design"]["Role"] == role and config["design"]["Arm"] == arm
                    and config["deep"] == (arm == LARGE) and config["seed"] == TRAIN_START
                    and manifest[role][arm]["Training"]["Full"] == GAMES, folder)
    seal(root/"previous.json", manifest)
    return manifest


def resampling(rows, per_seed=24):
    # Resample entire seeds, keeping sides, profiles and maps together.
    seeds = Counter(row["Job"]["Seed"] for row in rows)
    require(len(seeds) == STARTS and set(seeds.values()) == {per_seed}, "Startwerte")
    draws = np.random.default_rng(426).multinomial(STARTS, np.full(STARTS, 1/STARTS), size=10000)
    return np.vstack([np.ones(STARTS), draws])


def paired(a, b, per_seed=24):
    def key(row):
        return {k: v for k, v in row["Job"].items() if k != "Model"}

    require([key(row) for row in a] == [key(row) for row in b], "Paarungen")
    weights = resampling(a, per_seed)
    left, right = measures(a, weights), measures(b, weights)
    delta = {name: interval(left[name]-right[name]) for name in ("Sieg", "Leerlauf", "Ankünfte", "Wechsel")}

    def avoidable(rows):
        totals = {seed: [0, 0] for seed in sorted({r["Job"]["Seed"] for r in rows})}
        for row in rows:
            values = totals[row["Job"]["Seed"]]
            values[0] += row["Feedback"]["Avoidable"]
            values[1] += row["Behaviour"]["FreeTicks"]
        changes, ticks = (weights @ np.array(list(totals.values()))).T
        return 1000*changes / np.maximum(ticks, 1)

    delta["Vermeidbar"] = interval(avoidable(a)-avoidable(b))
    return delta


def differences(results, rows, per_seed):
    for arm in (SMALL, LARGE):
        results[arm]["MinusClassic"] = paired(rows[arm], rows["classic"], per_seed)
        if "previous-"+arm in rows:
            results[arm]["MinusPrevious"] = paired(rows[arm], rows["previous-"+arm], per_seed)
    results[LARGE]["MinusSmall"] = paired(rows[LARGE], rows[SMALL], per_seed)


def compare(root, role, models, mixed=False, extra=False, previous=None):
    out = root/role/("variants" if extra else "validation")

    def weights(arm):
        return root/role/arm/models[arm]["Checkpoint"]/"weights.json"

    variants = {"classic": (None, None), SMALL: (weights(SMALL), None), LARGE: (weights(LARGE), None)}
    if previous:
        original = read(root/"previous.json")[role]
        for arm in (SMALL, LARGE):
            variants["previous-"+arm] = (previous/role/arm/original[arm]["Checkpoint"]/"weights.json", None)
    if role == "opponent":
        # The delegated opening can only be used by the player's side.
        variants["direct"] = (weights(LARGE), weights(SMALL))
    rows, results = {}, {}
    for name, (model, rival) in variants.items():
        args = schedule(out/name, role, model, rival, mixed=mixed, variants=extra)
        batch = rows[name] = comparison_games(args)
        result = results[name] = statistics(batch)
        result.update(Games=len(batch), Outcomes=Counter(r["Outcome"] for r in batch),
                      Decisions=sum(r["ModelDecisions"] for r in batch),
                      Deviations=sum(r["Deviations"] for r in batch))
        if rival:
            require(all(r["RivalDecisions"] for r in batch), args.output)
            result["WinMargin"] = interval(measures(batch, resampling(batch))["Bilanz"])
        elif model:
            elapsed = sum(g["InferenceMs"] for path in args.output.glob("block-*/result.json")
                          for g in read(path)["Games"])
            result["InferenceUsPerChoice"] = 1000*elapsed/result["Decisions"]
        print(role, out.name, name, result["Total"], flush=True)
    differences(results, rows, 24)
    if extra:
        for variant in (1, 2, 3):
            subset = {name: [r for r in batch if r["Job"]["Variant"] == variant] for name, batch in rows.items()}
            details = {name: dict(Total=statistics(batch)["Total"], Games=len(batch))
                       for name, batch in subset.items()}
            differences(details, subset, 8)
            for name, detail in details.items():
                results[name].setdefault("ByVariant", {})[variant] = detail
    return results


def main(root, mixed=False, previous=None):
    root.mkdir(exist_ok=True, parents=True)
    with (root/".lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        if previous:
            require(mixed, "--mixed")
            previous_models(root, previous)
        else:
            require(not (root/"previous.json").exists(), "--previous")
        models = {role: {arm: train(root/role/arm, role, arm, mixed) for arm in (SMALL, LARGE)} for role in ROLES}
        seal(root/"models.json", models)
        report = dict(Models=digest(root/"models.json"))
        if previous:
            report["Previous"] = digest(root/"previous.json")
        for extra in ([False, True] if mixed else [False]):
            report["Variants" if extra else "Results"] = {
                role: compare(root, role, models[role], mixed, extra, previous) for role in ROLES}
        commit(root/"comparison.json", report)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Vier Trainingsläufe mit je 10.000 Partien und gepaarte Validierung")
    parser.add_argument("output", type=Path)
    parser.add_argument("--mixed", action="store_true", help="Rollenziele und zusätzliche Somme-Varianten")
    parser.add_argument("--previous", type=Path, help="Referenzlauf mit ursprünglichen 48 Eingaben für --mixed")
    args = parser.parse_args()
    main(args.output, args.mixed, args.previous)
