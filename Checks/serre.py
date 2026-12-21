"""Build the same Serre runner against a pinned Core and analyse paired trials."""

import argparse
import csv
import itertools
from collections import Counter, defaultdict
from pathlib import Path
import random
import shutil
import statistics
import subprocess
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
        (path / "Checks/Program.cs").write_text("SerreBalance.Run(args.Single());\n")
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
            if key[3] == "BBB" and row["Befehle"] != " ".join(
                    f"{4*key[4]*i}:{i}B" for i in range(1, 4)):
                raise ValueError(f"{path} · {key} · abweichende B-Eröffnung")
            if (not row["KIPlan"] or not 0 <= row["Verluste"] <= 39 or
                    not 0 <= row["Sterne"] <= 3 or row["Sieg"] != int(row["Sterne"] > 0) or
                    not 0 < row["Takte"] <= 1200 or not row["Sieg"] and row["Takte"] != 1200):
                raise ValueError(f"{path} · {key} · unplausibles Ergebnis")
            data[key] = row
    if data.keys() != expected:
        raise ValueError(f"{path} · {len(expected - data.keys())} fehlende Partien")
    return data


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    play = commands.add_parser("run")
    play.add_argument("revision", help="Git-Commit oder fest")
    play.add_argument("series", choices=("probe", "referenz", "abschluss"))
    play.add_argument("output", type=Path)
    args = parser.parse_args()
    if args.command == "run":
        run(FIXED if args.revision == "fest" else args.revision, args.series, args.output)
