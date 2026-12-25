"""Build the same Serre runner against a pinned Core and analyse paired trials."""

import argparse
import csv
import itertools
from collections import Counter, defaultdict
from pathlib import Path
import random
import re
import shutil
import statistics
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
FIXED = "b6f7ab79b3c2a11676971db4a4e553033cce55eaa012c5c81d72383ebed77cbf"
PLANS = ("BBB", "ABC", "Sofort", "Reserve", "Flanke", "Konter")
SIDES = ("Blue", "Gold")
LEVELS = ("Leicht", "Normal", "Schwer")


def run(revision, series, output):
    # No checkout or production switch for the old opponent. Build only
    # tracked sources in an isolated directory and remove both builds on exit.
    sha = subprocess.check_output(
        ["git", "rev-parse", "--verify", revision + "^{commit}"], cwd=ROOT, text=True
    ).strip()
    with tempfile.TemporaryDirectory(prefix="redoubt-serre-") as directory:
        path = Path(directory)
        subprocess.run(["git", "archive", "-o", str(path / "core.tar"), sha,
                        "Core", "Directory.Build.props", "Checks/Checks.csproj"], cwd=ROOT, check=True)
        subprocess.run(["tar", "-xf", "core.tar"], cwd=path, check=True)
        shutil.copyfile(ROOT / "Checks/SerreBalance.cs", path / "Checks/SerreBalance.cs")
        # The historical reference predates persistent platoon identities.
        # Compare these builds by number on both sides of the paired study.
        (path / "Checks/Program.cs").write_text("SerreBalance.Run(args.Single(), g=>g.Number);\n")
        subprocess.run(["dotnet", "build", "-c", "Release", "Checks",
                        "-p:SourceRevisionId=" + sha], cwd=path, check=True)
        raw = path / "result.csv"
        with raw.open("wb") as stream:
            subprocess.run(["dotnet", "Checks/bin/Release/net10.0/Checks.dll", series],
                           cwd=path, stdout=stream, check=True)
        read(raw, series, sha)
        output.parent.mkdir(exist_ok=True, parents=True)
        shutil.copyfile(raw, output)


def read(path, series, revision=None):
    seeds = {
        "probe": [1916, 1917, 1924, 1931],
        "referenz": list(range(1916, 1936)),
        "abschluss": [base + 20*k for k in range(10) for base in (1840018, 1840019)],
    }[series]
    levels = LEVELS if series != "referenz" else ("Schwer",)
    plans = PLANS if series != "referenz" else ("BBB",)
    expected = {(seed, side, level, plan, d)
                for seed, side, level, plan in itertools.product(seeds, SIDES, levels, plans)
                for d in ((1, 2, 3, 5, 8) if plan == "BBB" else (0,))}
    data = {}
    with path.open(newline="") as stream:
        for row in csv.DictReader(stream):
            for col in ("Startwert", "Abstand", "Sieg", "Sterne", "Takte", "Verluste",
                        "KIWechsel", "KurzZurueck", "OhneSchutz"):
                row[col] = int(row[col])
            key = tuple(row[c] for c in ("Startwert", "Spieler", "Stufe", "Plan", "Abstand"))
            if revision is None:
                revision = row["Stand"]
            if row["Stand"] != revision or key not in expected or key in data:
                raise ValueError(f"{path} · {key} · unerwarteter Stand oder doppelte Zeile")
            try:
                validate(row)
            except ValueError as exc:
                raise ValueError(f"{path} · {key} · {exc}") from exc
            data[key] = row
    if data.keys() != expected:
        raise ValueError(f"{path} · {len(expected - data.keys())} fehlende Partien")
    return data


def validate(row):
    """Check inputs, clock, victory and order changes from the traces."""
    plan, step, orders = row["Plan"], 4*row["Abstand"], row["Befehle"]
    scripts = {
        "BBB": " ".join(f"{step*i}:{i}B" for i in range(1, 4)),
        "ABC": "4:1A 8:2B 12:3C",
        "Sofort": "0:1B 0:2B 0:3B",
        "Flanke": "0:1A 0:2B 0:3B 64:1B",
        "Reserve": "0:1B 0:2B 64:3B",
        "Konter": "0:1B 0:2B",
    }
    end = row["Takte"]
    for column in ("SpielerInB", "KIInB"):
        if row[column] and not 0 < int(row[column]) <= end:
            raise ValueError("Einmarsch außerhalb der Partie")
    if plan == "Konter" and len(orders.split()) == 3:
        tick = int(orders.split()[2].split(":")[0])
        if not row["SpielerInB"] or not int(row["SpielerInB"]) <= tick < end:
            raise ValueError("Gegenstoß vor dem Einmarsch")
        scripts[plan] += f" {tick}:3B"
    if orders != scripts[plan]:
        raise ValueError("Abweichende Befehlsfolge")

    previous, owner = 0, None
    for event in row["BesitzB"].split():
        time, side = event.split(":")
        tick = int(time)
        if side not in SIDES or owner == side or not previous < tick <= end:
            raise ValueError("Ungültiger Besitzwechsel")
        if owner == row["Spieler"] and tick - previous >= 120:
            raise ValueError("Partie nach dem Sieg fortgesetzt")
        previous, owner = tick, side
    won = owner == row["Spieler"] and end - previous + 1 >= 120
    if (won != row["Sieg"] or (won and end != previous + 119) or
            (not won and end != 1200) or not 0 < end <= 1200 or
            not 0 <= row["Verluste"] <= 39 or not 0 <= row["Sterne"] <= 3 or
            won != (row["Sterne"] > 0) or (row["Sterne"] == 3 and end > 420) or
            (row["Sterne"] == 1 and end <= 420)):
        raise ValueError("Unplausibles Ergebnis")

    roles = {}
    changes = reversals = previous_tick = 0
    cadence = {"Leicht": 16, "Normal": 8, "Schwer": 4}[row["Stufe"]]
    for entry in row["KIPlan"].split():
        time, order, signals = entry.split(":")
        tick = int(time)
        role = re.fullmatch(r"(\d+)([ABC]|R\d+/\d+)", order)
        if (not previous_tick <= tick < end or tick % cadence or not role or
                not re.fullmatch(r"\d+/\d+/\d+", signals)):
            raise ValueError("Ungültiger Planungstakt")
        previous_tick = tick
        group, goal = role.groups()
        last, prior, since = roles.get(group, (None, None, None))
        if last == goal:
            raise ValueError("Unveränderter Auftrag")
        changes += last is not None
        reversals += prior == goal and tick - since <= 32
        roles[group] = goal, last, tick
    if (not roles or changes != row["KIWechsel"] or reversals != row["KurzZurueck"]
            or row["OhneSchutz"] < 0):
        raise ValueError("Abweichendes Auftragsprotokoll")


def reference(data, filename):
    # Reproduce all 200 BBB results with the older independent test runner.
    with (ROOT / "docs" / filename).open(newline="") as stream:
        original = {(int(r["Startwert"]), r["Spielerseite"], "Schwer", "BBB",
                     int(r["AbstandSekunden"])): (int(r["Sterne"]), int(r["Verluste"]), int(r["Endtakt"]))
                    for r in csv.DictReader(stream) if r["Plan"] == "BBB"}
    if original != {k: (r["Sterne"], r["Verluste"], r["Takte"]) for k, r in data.items()}:
        raise ValueError(f"{filename} · abweichende Referenz")


def interval(before, after, keys, draws):
    # Equal-sized paired blocks. Every interval at a given seed is selected
    # together, with the same indices for both sides, levels and revisions.
    differences = defaultdict(int)
    for k in keys:
        differences[k[0]] += before[k]["Sieg"] - after[k]["Sieg"]
    blocks = [differences[seed] for seed in sorted(differences)]
    samples = sorted(sum(blocks[i] for i in draw) for draw in draws)
    return [f"{100*x/len(keys):.1f}" for x in (sum(blocks), samples[249], samples[9749])]


def compare(folder):
    revisions = {
        "fest": FIXED,
        "187": "3ee013151075d23263449f810c0d139a1148c4985ffa5594ba18600a40ac0548",
        "neu": "564a0d1f0dd790853abaf2b2c86ac582748ce6521aa59deaba41e3163e8af404",
    }
    result = csv.writer(sys.stdout, lineterminator="\n")
    result.writerow(("Serie", "Spieler", "Stufe", "Plan", "Stand", "Partien", "Spielersiege",
                     "EinStern", "ZweiSterne", "DreiSterne", "SekundenMittel", "VerlusteMittel",
                     "KIWechsel", "KurzZurueck", "OhneSchutz", "KIZuwachsNeuPP", "P025", "P975"))
    for series in ("referenz", "abschluss"):
        games = {name: read(folder / f"Serre-189-{series}-{name}.csv", series, revision)
                 for name, revision in revisions.items()}
        if series == "referenz":
            reference(games["fest"], "Serre-184.csv")
            reference(games["187"], "Serre-187-Serie.csv")
        size = len({key[0] for key in games["neu"]})
        rng = random.Random(426)
        draws = [rng.choices(range(size), k=size) for _ in range(10000)]
        for side, level, plan in itertools.product(SIDES, LEVELS, PLANS):
            keys = [k for k in games["neu"] if k[1:4] == (side, level, plan)]
            if not keys:
                continue
            for name, data in games.items():
                rows = [data[k] for k in keys]
                stars = Counter(r["Sterne"] for r in rows)
                delta = ([""]*3 if name == "neu" else interval(data, games["neu"], keys, draws))
                result.writerow((series, side, level, plan, name, len(rows), len(rows)-stars[0],
                                 stars[1], stars[2], stars[3],
                                 f"{statistics.mean(r['Takte'] for r in rows)/4:.2f}",
                                 f"{statistics.mean(r['Verluste'] for r in rows):.2f}",
                                 *(sum(r[c] for r in rows) for c in ("KIWechsel", "KurzZurueck", "OhneSchutz")),
                                 *delta))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    play = commands.add_parser("run")
    play.add_argument("revision", help="Git-Commit oder fest")
    play.add_argument("series", choices=("probe", "referenz", "abschluss"))
    play.add_argument("output", type=Path)
    stats = commands.add_parser("compare")
    stats.add_argument("folder", type=Path)
    args = parser.parse_args()
    if args.command == "run":
        run(FIXED if args.revision == "fest" else args.revision, args.series, args.output)
    else:
        compare(args.folder)
