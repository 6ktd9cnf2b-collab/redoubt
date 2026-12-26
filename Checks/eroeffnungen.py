"""Prüfe für jede Eröffnung aus --eroeffnungen --alle-varianten mindestens 90 % Siege."""
import argparse
import csv
from collections import Counter
from itertools import product
from pathlib import Path

MAPS = {"0": "Beaumont-Hamel", "1": "Pozières"}
MODES = {"False": "HQ", "True": "Graben"}
SIDES = {"Blue": "Blau", "Gold": "Gold"}
LEVELS = ("Leicht", "Normal", "Schwer")
RULES = ("Standard", "MG", "MG_Wetter", "MG_Durchgänge")
HEADER = "map,trenches,side,profile,seed,variant,outcome,tick,zone_delta60,combatants60".split(",")


def report(source, first, n, target):
    if first < 20000 or first % 20 not in (16, 18) or n < 1:
        raise ValueError("Ungültiger Startwert oder Umfang")
    if target.resolve() == source.resolve():
        raise ValueError("Identische Ein- und Ausgabe")
    groups = list(product(MAPS, MODES, SIDES, LEVELS))
    seeds = [first + 20 * (i // 2) + i % 2 for i in range(n)]
    expected = set(product(groups, seeds, range(4)))
    wins = Counter()
    draws = 0
    with source.open(encoding="utf-8-sig", newline="") as stream:
        table = csv.reader(stream)
        if next(table, None) != HEADER:
            raise ValueError("Unerwartete Spalten")
        for row in table:
            group = tuple(row[:4])
            seed, variant, outcome, tick, delta, units = row[4:]
            key = group, int(seed), int(variant)
            if key not in expected:
                raise ValueError(f"Zeile {table.line_num} doppelt oder unerwartet {key}")
            expected.remove(key)
            if (outcome not in ("Sieg", "Niederlage", "Unentschieden") or
                    not 0 < int(tick) <= 14400 or abs(int(delta)) > 3 or int(units) < 0):
                raise ValueError(f"Zeile {table.line_num} ungültig {row}")
            wins[group, int(variant)] += outcome == "Sieg"
            draws += outcome == "Unentschieden"
    if expected:
        raise ValueError(f"{len(expected)} fehlende Partien, darunter {min(expected)}")

    games = len(groups) * n
    total = sum(wins.values())
    print(f"Gesamt {total}/{games*4} Siege ({100*total/(games*4):.2f} %), {draws} Remis")
    for v, label in enumerate(RULES):
        count = sum(wins[g, v] for g in groups)
        print(f"{label} {count}/{games} Siege ({100*count/games:.2f} %)")
    with target.open("w", encoding="utf-8", newline="") as stream:
        table = csv.writer(stream, lineterminator="\n")
        table.writerow(["Ort", "Modus", "Seite", "Stufe", "Partien_je_Regel", *("Siege_" + r for r in RULES)])
        for group in groups:
            site, mode, side, level = group
            labels = [MAPS[site], MODES[mode], SIDES[side], level]
            table.writerow([*labels, n, *(wins[group, v] for v in range(4))])
            for v, rule in enumerate(RULES):
                if 10 * wins[group, v] < 9 * n:
                    print(*labels, rule, f"{wins[group,v]}/{n} Siege")
    passed = sum(10 * count >= 9 * n for count in wins.values())
    print(f"{passed}/96 Fälle mit mindestens 90 %, Minimum {min(wins.values())}/{n}, Datei {target}")
    return passed == len(wins)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("datei", type=Path)
    parser.add_argument("startwert", type=int)
    parser.add_argument("anzahl", type=int)
    parser.add_argument("ausgabe", type=Path, nargs="?")
    args = parser.parse_args()
    try:
        output = args.ausgabe or args.datei.with_suffix(".quoten.csv")
        if not report(args.datei, args.startwert, args.anzahl, output):
            raise SystemExit(1)
    except (ValueError, OSError, csv.Error) as error:
        parser.error(str(error))
