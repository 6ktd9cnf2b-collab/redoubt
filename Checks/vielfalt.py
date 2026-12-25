"""Compare matched trials from #303. With --checks, run each series twice first."""

import argparse
from collections import defaultdict
from concurrent.futures import ThreadPoolExecutor
import csv
from itertools import product
from pathlib import Path
import subprocess
import sys

from serre import LEVELS, ROOT, SIDES, read

SEEDS = [*range(1916, 1925), 5072891, 5072892, 5072893]
# Fire, reserve (seconds), redirect (tick). Empty cells mean no order.
PLANS = {
    "Allein": ("", "", ""), "Feuer": ("3", "", ""), "Reserve": ("", "12", ""),
    "Direkt": ("3", "12", ""), "Mulde": ("3", "12", ""), "Finte": ("3", "12", "81"),
    "Reserve36": ("3", "36", ""), "Feuer14": ("14", "12", ""),
}


def collect(folder, checks):
    revision = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    saves = ROOT / "build" / "verdun-reserve" / revision
    saves.mkdir(parents=True, exist_ok=True)
    folder.mkdir(parents=True, exist_ok=True)

    def repeat(*args):
        def run():
            lines = subprocess.check_output(["dotnet", checks.resolve(), *args], cwd=ROOT, text=True).splitlines()
            if args[0] == "--verdun-reserve":
                lines = [line[7:] for line in lines if line.startswith("window,")]
            if len(lines) < 2 or not all(line.startswith(revision + ",") for line in lines[1:]):
                raise ValueError(f"{args} · Ergebnis fehlt oder Checks für diesen Stand neu bauen")
            return lines

        first = run()
        if first != run():
            raise ValueError(f"{args} · abweichende Wiederholung")
        return first

    def verdun(index):
        lines = repeat("--verdun-reserve", str(index), saves)
        return lines if index == 1 else lines[1:]

    for name, args in (("Uebung", ["--serre-vergleich"]), ("Aufholen", ["--serre-aufholen"]),
                       ("Kampagne", ["--serre-stufen", "probe"])):
        (folder / f"{name}.csv").write_text("\n".join(repeat(*args)) + "\n")
    with ThreadPoolExecutor(max_workers=8) as pool:
        rows = [line for trial in pool.map(verdun, range(1, 9)) for line in trial]
    (folder / "Verdun.csv").write_text("\n".join(rows) + "\n")


def records(path):
    with path.open(newline="") as stream:
        return list(csv.DictReader(stream))


def score(row, metric):
    if metric == "Einnahme" and not row[metric]:
        return -float("inf")
    lower = metric in {"Einnahme", "Risiko", "Verluste", "Ersatzwert", "Sperre", "Ausfälle"}
    return int(row[metric]) * (-1 if lower else 1)


def compare(folder):
    counts = defaultdict(lambda: [0, 0, 0])
    practice = records(folder / "Uebung.csv")
    if len(practice) != len(SEEDS) * len(SIDES) * len(LEVELS) * len(PLANS):
        raise ValueError("Übung · unvollständige Serie")
    revision = practice[0]["Stand"]

    def pair(mode, base, plan, before, after, metrics):
        for key in ("Stand", "Spieler", "Stufe", "Startwert"):
            if before[key] != after[key] or before["Stand"] != revision:
                raise ValueError(f"{mode} · ungleiche Ausgangslage · {key}")
        for metric in metrics.split():
            a, b = score(before, metric), score(after, metric)
            key = mode, before["Spieler"], before["Stufe"], base, plan, metric
            counts[key][0 if b > a else 1 if b == a else 2] += 1

    trials = {}
    for row in practice:
        key = int(row["Startwert"]), row["Spieler"], row["Stufe"], row["Plan"]
        orders = row["FeuerSek"], row["ReserveSek"], row["WechselTakt"]
        if key in trials or PLANS[key[3]] != orders or int(row["Befehle"]) != 1 + sum(map(bool, orders)):
            raise ValueError(f"Übung · Befehle oder doppelte Zeile · {key}")
        ready, lost, now = (int(row[k]) for k in ("Bereit", "Verluste", "Sofort"))
        held, end = int(row["Besitz"]), int(row["Takte"])
        if (not 0 <= now <= ready <= 8 - lost <= 8 or not 0 <= held <= 120 or
                bool(row["Einnahme"]) != (held > 0) or int(row["Sieg"]) != int(held == 120) or
                (held < 120 and end != 1200) or not 0 <= int(row["Risiko"]) <= end or
                (held and not 0 < int(row["Einnahme"]) <= end - held + 1)):
            raise ValueError(f"Übung · unplausible Bilanz · {key}")
        trials[key] = row
    if trials.keys() != set(product(SEEDS, SIDES, LEVELS, PLANS)):
        raise ValueError("Übung · unvollständige Serie")
    for seed, side, level in product(SEEDS, SIDES, LEVELS):
        for base, plans in [("Allein", ["Feuer", "Reserve"]), ("Feuer", ["Direkt"]), ("Reserve", ["Direkt"]),
                            ("Direkt", ["Mulde", "Finte", "Reserve36", "Feuer14"])]:
            for plan in plans:
                pair("Übung", base, plan, trials[seed, side, level, base], trials[seed, side, level, plan],
                     "Sieg Einnahme Besitz Risiko Verluste Bereit Sofort")

    campaign = {}
    for (seed, side, level, plan, delay), row in read(folder / "Kampagne.csv", "probe", revision).items():
        row["Einnahme"] = next((e.split(":")[0] for e in row["BesitzB"].split() if e.endswith(":" + side)), "")
        campaign[seed, side, level, plan + (str(delay) if delay else "")] = row
    for seed, side, level in product(sorted({k[0] for k in campaign}), SIDES, LEVELS):
        for base, plans in [("Sofort", ["BBB1", "Reserve", "Flanke"]), ("Reserve", ["Konter"]),
                            ("BBB1", ["BBB2", "BBB3", "BBB5", "BBB8", "ABC"])]:
            for plan in plans:
                pair("Kampagne", base, plan, campaign[seed, side, level, base], campaign[seed, side, level, plan],
                     "Sieg Sterne Einnahme Verluste")

    branches = records(folder / "Aufholen.csv")
    if len(branches) != 8:
        raise ValueError("Acht Aufholversuche erwartet")
    for side in SIDES:
        party = [r for r in branches if r["Spieler"] == side]
        if len({(r["Verzweigung"], r["Lage"]) for r in party}) != 1:
            raise ValueError(f"{side} · Basis vor dem Aufholversuch weicht ab")
        if any(int(r["Rest"]) + int(r["Verzweigung"]) != 1200 or
               not 0 < 2 * int(r["Stärke"]) <= int(r["Soll"]) for r in party):
            raise ValueError(f"{side} · Zeit oder Stärke vor dem Aufholversuch weicht ab")
        for support in ("0", "1"):
            a, b = sorted((r for r in party if r["Hilfe"] == support), key=lambda r: r["Ablösen"])
            if (a["Ablösen"], b["Ablösen"]) != ("0", "1"):
                raise ValueError("Aufholversuch · unvollständiges Paar")
            for row in (a, b):
                row["Sieg"] = int(row["Ergebnis"] == "Sieg")
            pair("Aufholen" if support == "0" else "Aufholen mit Zug 3", "Angriff", "Ablösung", a, b,
                 "Sieg Einnahme Besitz Überlebt Zug1 Ersatzwert")

    windows = records(folder / "Verdun.csv")
    if len(windows) != 16:
        raise ValueError("16 Verdun-Fortsetzungen erwartet")
    for number, setting in enumerate(records(ROOT / "docs/Verdun-251.csv"), 1):
        a, b = [r for r in windows if int(r["Reihe"]) == number]
        if (a["Lage"] != b["Lage"] or a["Zug"] != b["Zug"] or a["Ziel"] == b["Ziel"] or
                (a["Startwert"], a["Spieler"], a["Stufe"]) != (setting["seed"], setting["side"], setting["orders"])):
            raise ValueError(f"Verdun · ungleiches Paar · {number}")
        pair("Verdun", "Ziel 1", "Ziel 2", a, b, "Eigene Ausfälle Sperre")
        for row in (a, b):
            pause = int(row["Pause"])
            if (row["Start"] != "28800" or row["Ende"] != "29280" or row["Gegner"] != "Normal" or
                    not 0 <= pause <= int(row["OhneSignal"]) <= 480 or
                    (pause and int(row["Bis"]) - int(row["Von"]) + 1 != pause)):
                raise ValueError(f"Verdun · Zeitfenster · {number}")
            if row["Option"]:
                if row["Option"] not in {r.split(":")[0] for r in row["Wege"].split()}:
                    raise ValueError(f"Verdun · Weg fehlt · {number}")
                other = dict(row, Eigene=row["EigeneOption"], Ausfälle=row["AusfälleOption"])
                pair("Verdun", "Abwarten", "Marsch", row, other, "Eigene Ausfälle")

    output = csv.writer(sys.stdout, lineterminator="\n")
    output.writerow(["Reihe", "Spieler", "Stufe", "Vergleich", "Variante", "Messwert", "Besser", "Gleich", "Schlechter"])
    for key, result in counts.items():
        output.writerow([*key, *result])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--checks", type=Path)
    args = parser.parse_args()
    if args.checks:
        collect(args.folder, args.checks)
    compare(args.folder)
