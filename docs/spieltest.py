"""Export local playtests as CSV, keeping automated games separate."""

import argparse
import csv
import json
import sys
from pathlib import Path


def summarize(report, serre=False):
    rate = report["TicksPerSecond"]
    player = report["Player"]
    captures = report["Captures"]
    points = {}
    if rate <= 0 or player not in {"Blue", "Gold"} or serre != (report.get("Serre") is not None):
        raise ValueError("Ungültige Spielparameter")
    if any(c["Trench"] not in {"A", "B", "C"} or c["Owner"] not in {"Blue", "Gold"}
           or c["Owner"] == c["Previous"] for c in captures):
        raise ValueError("Ungültiger Besitzwechsel")
    first_own = next((c["Tick"] for c in captures if c["Owner"] == player), None)
    if report["FirstCapture"] != (captures[0]["Tick"] if captures else None) or (
        report["FirstOwnCapture"] != first_own
        or report["Takeovers"] != sum(c["Previous"] is not None for c in captures)
    ):
        raise ValueError("Zeit oder Zahl der Eroberungen stimmt nicht")

    def seconds(tick):
        return "" if tick is None else tick / rate

    common = [
        report["Map"], player, report["Difficulty"], report["Seed"],
        report["InitialLevel"], report["FinalLevel"], report["Result"], seconds(report["Tick"]),
    ]
    # Each interval includes its capture and excludes the next change.
    for name in "ABC":
        owner = None
        previous = 0
        scores = [0, 0]
        held = longest = 0
        for change in captures:
            if change["Trench"] != name:
                continue
            tick = change["Tick"]
            if owner != change["Previous"] or not previous < tick <= report["Tick"]:
                raise ValueError(f"Widersprüchliche Besitzfolge in {name}")
            if owner is not None:
                scores[owner != player] += (tick - 1) // rate - (previous - 1) // rate
            if owner == player:
                if serre and name == "B" and tick - previous >= 30 * rate:
                    raise ValueError("Übernahme von B nach Spielende")
                longest = max(longest, tick - previous)
            previous, owner = tick, change["Owner"]
        if owner == player:
            held = report["Tick"] - previous + 1
            longest = max(longest, held)
        if serre:
            points[name] = owner
            if name == "B":
                b = (held, longest, owner)
            continue
        if owner is not None:
            scores[owner != player] += report["Tick"] // rate - (previous - 1) // rate
        zone, = [z for z in report["Points"] if z["Trench"] == name]
        if scores != [zone["Own"], zone["Rival"]]:
            raise ValueError(f"Punktestand in {name} weicht von der Besitzfolge ab")
        points[name] = f"{scores[0]} zu {scores[1]}"
    if serre:
        run = report["Serre"]
        if (report["Map"] != "Serre" or run["Variant"] not in {"A", "B"} or rate != 4
                or report["Seed"] != 1916 or report["Difficulty"] != "Schwer" or report["InitialLevel"] != 3
                or report["Result"] not in {"Sieg", "Niederlage", "Abbruch", "Neustart"}
                or report["Points"] is not None or not 0 <= report["Tick"] <= 300 * rate
                or (run["Held"], run["Longest"], run["Owner"]) != b
                or not 0 <= run["Lost"] <= run["InitialCount"] == 39
                or not 0 <= run["LostRecruits"] <= run["Recruited"]):
            raise ValueError("Widersprüchliche Serre-Daten")
        won = run["Held"] == 30 * rate
        stars = 1 + (report["Tick"] <= 105 * rate) + (list(points.values()).count(player) >= 2)
        if ((run["Longest"] >= 30 * rate and not won) or won != (report["Result"] == "Sieg")
                or run["Stars"] != (stars if won else 0)
                or (report["Result"] == "Niederlage") != (not won and report["Tick"] == 300 * rate)):
            raise ValueError("Serre-Ergebnis passt nicht zur Besitzfolge")
        first = next((c["Tick"] for c in captures if c["Trench"] == "B" and c["Owner"] == player), None)
        return common + [run["Variant"], seconds(first), run["Owner"], seconds(run["Held"]),
                         seconds(run["Longest"]), run["Lost"], run["Recruited"], run["LostRecruits"], run["Stars"]]

    if len(report["Points"]) != 3:
        raise ValueError("Unvollständige Grabenwertung")
    actions = [item["Action"] for item in report["Inputs"]]
    return common + [
        seconds(report["FirstCapture"]), seconds(first_own),
        report["Takeovers"], points["A"], points["B"], points["C"],
        len(actions) - actions.count("F2"), actions.count("F2"), actions.count("0"),
        actions.count("J"),
    ]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ordner", type=Path)
    parser.add_argument("--abnahme", action="store_true", help="Nur automatisierte Partien")
    parser.add_argument("--serre", action="store_true", help="Nur Serre-Vergleiche")
    args = parser.parse_args()
    writer = csv.writer(sys.stdout)
    columns = [
        "Variante", "Erstmals B s", "Besitzer B", "B am Ende s", "B längstens s", "Startverluste",
        "Ersatz", "Ersatzverluste", "Sterne",
    ] if args.serre else [
        "Erste Einnahme s", "Erste eigene s", "Besitzwechsel", "A", "B", "C", "Eingriffe", "F2", "0", "J",
    ]
    writer.writerow([
        "Datei", "Quelle", "Ort", "Seite", "Gegner", "Startwert", "Vorgabe Start",
        "Vorgabe Ende", "Ergebnis", "Dauer s", *columns,
    ])
    count = 0
    for path in sorted(args.ordner.glob("Serre-*.json" if args.serre else "Graben-*.json")):
        try:
            report = json.loads(path.read_text(encoding="utf-8"))
            if report["Scripted"] is not args.abnahme:
                continue
            source = "Abnahme" if args.abnahme else "Interaktiv"
            writer.writerow([path.name, source, *summarize(report, args.serre)])
            count += 1
        except (ValueError, KeyError, TypeError, OSError) as exc:
            parser.error(f"{path.name} – {exc}")
    if not count:
        parser.error("Keine passenden Protokolle im Ordner")


if __name__ == "__main__":
    main()
