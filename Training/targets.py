"""Train both sizes on matching side pairs, then compare their final states on held-out seeds."""
import argparse
from collections import Counter
import fcntl
from pathlib import Path

import numpy as np

from evaluate import interval, measures
from exam import check_segment, fingerprint
from series import digest
from study import ROLES, Study, commit, fixtures, read, train_args
from validation import LIMIT, comparison_games, require, seal, statistics

SMALL, LARGE = "tactical", "tactical-deep"
GAMES = 10000
TRAIN_START = 120000
VALIDATION_START = 880016
STARTS = 40


def train(folder, role, arm):
    plan = Study(role, arm, "pilot")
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
                all(g["Adjustment"] == 0 for g in block["Games"]) and
                [g["Result"]["Job"] for g in block["Games"]] == expected, file)
    return dict(model, Training=totals)


def schedule(folder, role, model=None, rival=None):
    args = fixtures(folder, role, "Validation", STARTS, model, rival)
    args.seed = VALIDATION_START
    args.last_seed = VALIDATION_START + (STARTS//2 - 1)*20 + 1
    args.max_ticks = LIMIT
    return args


def resampling(rows):
    # Resample entire seeds, keeping sides, profiles and maps together.
    seeds = Counter(row["Job"]["Seed"] for row in rows)
    require(len(seeds) == STARTS and set(seeds.values()) == {24}, "Startwerte")
    draws = np.random.default_rng(426).multinomial(STARTS, np.full(STARTS, 1/STARTS), size=10000)
    return np.vstack([np.ones(STARTS), draws])


def paired(a, b):
    def key(row):
        return {k: v for k, v in row["Job"].items() if k != "Model"}

    require([key(row) for row in a] == [key(row) for row in b], "Paarungen")
    weights = resampling(a)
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


def compare(root, role, models):
    out = root/role/"validation"

    def weights(arm):
        return root/role/arm/models[arm]["Checkpoint"]/"weights.json"

    variants = {"classic": (None, None), SMALL: (weights(SMALL), None), LARGE: (weights(LARGE), None)}
    if role == "opponent":
        # The delegated opening can only be used by the player's side.
        variants["direct"] = (weights(LARGE), weights(SMALL))
    rows, results = {}, {}
    for name, (model, rival) in variants.items():
        args = schedule(out/name, role, model, rival)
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
        print(role, name, result["Total"], flush=True)
    for arm in (SMALL, LARGE):
        results[arm]["MinusClassic"] = paired(rows[arm], rows["classic"])
    results[LARGE]["MinusSmall"] = paired(rows[LARGE], rows[SMALL])
    return results


def main(root):
    root.mkdir(exist_ok=True, parents=True)
    with (root/".lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        models = {role: {arm: train(root/role/arm, role, arm) for arm in (SMALL, LARGE)} for role in ROLES}
        seal(root/"models.json", models)
        results = {role: compare(root, role, models[role]) for role in ROLES}
        commit(root/"comparison.json", dict(Models=digest(root/"models.json"), Results=results))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Vier Trainingsläufe mit je 10.000 Partien und gepaarte Validierung")
    parser.add_argument("output", type=Path)
    main(parser.parse_args().output)
