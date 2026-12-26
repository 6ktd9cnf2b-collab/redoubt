"""Prüfe Seitenbalance und benachbarte Schwierigkeitsstufen aus --balance."""
import argparse
import csv
from collections import Counter, defaultdict
from itertools import product
from pathlib import Path

if __package__:
    from .eroeffnungen import LEVELS, MAPS, MODES, RULES
else:
    from eroeffnungen import LEVELS, MAPS, MODES, RULES

HEADER = "map,trenches,blue,gold,seed,variant,outcome_blue,tick".split(",")
MIRRORS = [(level, level) for level in LEVELS]
COMPARISONS = list(zip(LEVELS[1:], LEVELS))


def report(source, first, n, target, all_variants=False):
    if (first < 20000 or first % 20 not in (16, 18) or n < 1 or
            first + 20 * ((n - 1) // 2) + (n - 1) % 2 > 2**31 - 1):
        raise ValueError("Ungültiger Startwert oder Umfang")
    if target.resolve() == source.resolve():
        raise ValueError("Identische Ein- und Ausgabe")
    groups = list(product(MAPS, MODES, range(len(RULES) if all_variants else 1)))
    pairs = MIRRORS + COMPARISONS + [(low, high) for high, low in COMPARISONS]
    seeds = [first + 20 * (i // 2) + i % 2 for i in range(n)]
    expected = set(product(groups, pairs, seeds))
    scores = defaultdict(Counter)
    with source.open(encoding="utf-8-sig", newline="") as stream:
        table = csv.reader(stream)
        if next(table, None) != HEADER:
            raise ValueError("Unerwartete Spalten")
        for site, mode, blue, gold, seed, variant, outcome, tick in table:
            group = site, mode, int(variant)
            key = group, (blue, gold), int(seed)
            if key not in expected:
                raise ValueError(f"Zeile {table.line_num} doppelt oder unerwartet {key}")
            expected.remove(key)
            if outcome not in ("Sieg", "Niederlage", "Unentschieden") or not 0 < int(tick) <= 14400:
                raise ValueError(f"Zeile {table.line_num} ungültig {key}")
            scores[group, blue, gold][outcome] += 1
    if expected:
        raise ValueError(f"{len(expected)} fehlende Partien, darunter {min(expected)}")

    mirrors_passed = comparisons_passed = 0
    with target.open("w", encoding="utf-8", newline="") as stream:
        table = csv.writer(stream, lineterminator="\n")
        table.writerow(["Ort", "Modus", "Regeln", "Stufe", "Gegner", "Partien",
                        "Siege_Stufe_als_Blau", "Siege_Stufe_als_Gold", "Remis", "Erfüllt"])
        for group in groups:
            site, mode, variant = group
            for level, other in MIRRORS + COMPARISONS:
                # The input always reports Blue's result, even if Gold is stronger.
                forward = scores[group, level, other]
                reverse = scores[group, other, level]
                blue = forward["Sieg"]
                gold = reverse["Niederlage"]
                draws = forward["Unentschieden"]
                mirror = level == other
                if mirror:
                    ok = all(2 * n <= 5 * wins <= 3 * n for wins in (blue, gold))
                    mirrors_passed += ok
                else:
                    draws += reverse["Unentschieden"]
                    ok = 10 * (blue + gold) >= 7 * (2 * n)
                    comparisons_passed += ok
                labels = [MAPS[site], MODES[mode], RULES[variant], level, other]
                table.writerow([*labels, n if mirror else 2 * n, blue, gold, draws, "ja" if ok else "nein"])
                if not ok:
                    print(*labels, f"Blau {blue}/{n}, Gold {gold}/{n}, Remis {draws}")
    mirrors, comparisons = len(MIRRORS) * len(groups), len(COMPARISONS) * len(groups)
    print(f"Seitenbalance {mirrors_passed}/{mirrors}, Stufenvergleich {comparisons_passed}/{comparisons}, Datei {target}")
    return mirrors_passed == mirrors and comparisons_passed == comparisons


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("datei", type=Path)
    parser.add_argument("startwert", type=int)
    parser.add_argument("anzahl", type=int)
    parser.add_argument("ausgabe", type=Path, nargs="?")
    parser.add_argument("--alle-varianten", action="store_true")
    args = parser.parse_args()
    try:
        output = args.ausgabe or args.datei.with_suffix(".quoten.csv")
        if not report(args.datei, args.startwert, args.anzahl, output, args.alle_varianten):
            raise SystemExit(1)
    except (ValueError, OSError, csv.Error) as error:
        parser.error(str(error))
