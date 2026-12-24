"""Repeat signed fullscreen runs. Keep reporting and compression outside the game."""
import argparse
import csv
import gzip
import io
import json
import math
import statistics
import subprocess
from pathlib import Path


SCENES = {
    "fleury": [],
    "feuer": ["--verdun-feuer"],
    "gesamt": ["--uebersicht"],
    "schwenk": ["--kamerafahrt"],
    "fahrt": ["--rundfahrt", "--verdun-feuer"],
    "nah": ["--nahsicht"],
    "spaet": ["--spaetlast"],
    "spar": [],
    "lang": ["--rundfahrt", "--verdun-feuer", "--dauerlauf"],
}
SIDES = ("Blue", "Gold")
SAVES = (Path.home() / "Library/Containers/org.redoubt.game/Data/Library/Application Support"
         / "Godot/app_userdata/Redoubt/Verdun-Test")
KEYS = ["Stand", "Szene", "Seite", "Lauf"]
TRACE = ["Bild", "Tick", "Zoom", "Winkel", "Detail", "Breite", "Höhe", "Faktor", "Abstand",
         "Renderer", "GPU", "Explosionen"]


def measure(args):
    dest = args.logs / args.name
    dest.mkdir(parents=True, exist_ok=True)
    subprocess.run(["codesign", "--verify", "--deep", "--strict", args.app], check=True)
    if "spaet" in args.scenes:
        SAVES.mkdir(parents=True, exist_ok=True)
        for side in SIDES:
            path = SAVES / f"Front-{side}.save"
            if not path.exists() or args.prepare:
                subprocess.run(["dotnet", "Checks/bin/Release/net10.0/Checks.dll",
                                "--verdun-last", side, path], check=True)
    for iteration in args.rounds:
        for scene in args.scenes:
            for side in SIDES:
                log = dest / f"{scene}-{side}-{iteration}.log"
                if log.exists():
                    raise FileExistsError(log)
                rate = 30 if scene == "spar" else 60
                cmd = [args.app / "Contents/MacOS/Redoubt", "--fullscreen", "--max-fps", str(rate),
                       "--", "--benchmark", "--verdun", "--front", "--vergleich", "--spielrate",
                       "--bildfolge", *SCENES[scene]]
                if side == "Gold":
                    cmd.append("--deutsch")
                if args.native:
                    cmd.append("--nativ-3d")
                with log.open("x") as output:
                    print(log, flush=True)
                    subprocess.run(cmd, check=True, stdout=output, stderr=subprocess.STDOUT, timeout=520)
                d, _, trace = read(log, scene, side)
                if args.native and any(float(row[6]) != 1 for row in trace):
                    raise ValueError(f"Native Kontrolle skaliert {log}")
                print(f"{d['fps']:.2f} FPS, GPU {d['gpu']:.2f} ms, ≥25 ms {d['atLeast25']}", flush=True)


def read(path, scene, side):
    lines = path.read_text().splitlines()
    d, = [json.loads(x[11:]) for x in lines if x.startswith("FRONTDATEN ")]
    start, = [x.split()[1:] for x in lines if x.startswith("STARTBILD ")]
    trace = [line[5:].split(",") for line in lines if line.startswith("BILD ")]
    length = 7200 if scene == "lang" else 240 if scene == "spar" else 480
    expected_zoom = 2 if scene in ("spaet", "nah") else 10
    if not (any("Metal" in x and "Forward+" in x for x in lines)
            and lines.count("BILDAUSGABE Fullscreen (3456, 2168)") == 2
            and d["width"] == 3456 and d["height"] == 2168 and d["map"] == "Verdun"
            and d["side"] == side and d["fixedClock"] and d["omit"] == "nichts"
            and d["tour"] == (scene in ("fahrt", "lang")) and d["late"] == (scene == "spaet")
            and d["pan"] == (scene == "schwenk") and d["images"] == length
            and d["seed"] == (1916 if d["late"] else 23061916)
            and (d["zoom"] >= 90 if scene == "gesamt" else d["zoom"] == expected_zoom)
            and d["tick"] - d["start"] == (480 if scene == "lang" else 32)
            and len(trace) == d["lead"] + length and all(len(row) == len(TRACE)-1 for row in trace)
            and (d["peakBlasts"] > 0 if d["late"] else d["force"] == 48)):
        raise ValueError(f"Unvollständige Messung {path}")
    return d, start, trace


def compare(reference, current, out):
    """Keep #285 and the immediate predecessor separately comparable."""
    with reference.open() as file:
        rows = {(r["Szene"], r["Seite"]): r for r in csv.DictReader(file) if r["Stand"] == "adaptiv"}
    for (name, scene, side), d in current.items():
        if name != "adaptiv" or scene == "lang":
            continue
        previous = rows[scene, side]
        if any(float(previous[k]) != d[k] for k in ("seed", "start", "tick", "force", "images")):
            raise ValueError(f"Geänderte Testszene {scene} {side} gegenüber {reference}")
        out.writerow([str(reference), scene, side,
                      *(round(round(d[k], 4)-float(previous[k]), 4) for k in DIFF)])


DIFF = ["fps", "p95", "p99", "atLeast25", "gpu", "cpu", "rssMiB", "mean3D"]


def goal(scene, row):
    if scene == "spaet":
        return row["fps"] >= 40
    if scene == "spar":
        return abs(row["fps"] - 30) <= .6
    return (abs(row["fps"] - 60) <= 1.2 and row["atLeast25"] * 100 <= row["images"]
            and (scene != "fleury" or row["gpu"] < 13))


def segment(writer, key, label, rows):
    times = sorted(float(r[7]) for r in rows)
    n = len(times)
    def percentile(p):
        return times[math.ceil(p*n)-1]
    writer.writerow([*key, label, n, round(1000/statistics.mean(times), 3),
                     statistics.median(times), percentile(.95), percentile(.99), max(times),
                     sum(t >= 25 for t in times), round(statistics.mean(float(r[9]) for r in rows), 3)])


def report(args):
    dest = args.dest
    dest.mkdir(parents=True, exist_ok=True)
    paths = {}
    groups = {}
    keys = "images fps median p95 p99 longest atLeast25 cpu renderCpu gpu rssMiB".split()
    fields = keys + ["min3D", "mean3D", "max3D", "StartMs", "StartMiB", "seed", "start", "tick",
                     "force", "peakBlasts"]
    def write(writer, key, row):
        writer.writerow([*key, *(round(row[k], 4) for k in fields), int(goal(key[1], row))])
    with (dest / "Laeufe.csv").open("w") as results, (dest / "Abschnitte.csv").open("w") as parts, \
            gzip.GzipFile(dest / "Bilder.csv.gz", "w", mtime=0) as raw, \
            io.TextIOWrapper(raw, encoding="utf-8") as data:
        runs, sections, frames = (csv.writer(f, lineterminator="\n") for f in (results, parts, data))
        runs.writerow([*KEYS, *fields, "Ziel"])
        sections.writerow([*KEYS, "Abschnitt", *keys[:7], "gpu"])
        frames.writerow([*KEYS, *TRACE])
        for name in args.names:
            logs = sorted((args.logs / name).glob("*.log"))
            if not logs:
                raise ValueError(f"Keine Läufe für {name}")
            for log in logs:
                scene, side, iteration = log.stem.split("-")
                key = (name, scene, side, int(iteration))
                d, start, trace = read(log, scene, side)
                lead = d["lead"]
                rows = trace[lead:]
                path = (d["seed"], [(r[:4], r[-1]) for r in trace])
                if paths.setdefault((scene, side), path) != path:
                    raise ValueError(f"Abweichender Ablauf {log}")
                scale = [float(r[6]) for r in rows]
                d.update(min3D=min(scale), mean3D=statistics.mean(scale), max3D=max(scale),
                         StartMs=float(start[0]), StartMiB=float(start[1]))
                groups.setdefault(key[:3], []).append(d)
                write(runs, key, d)
                for i, row in enumerate(trace, 1-lead):
                    frames.writerow([*key, i, *row])
                segment(sections, key, "Erstes Frontbild", trace[:1])
                segment(sections, key, "Vorlauf", trace[:lead])
                if scene == "fahrt":
                    begin = 0
                    for end, label in [(105, "Aufstieg"), (165, "Drehung"), (195, "Halt Übersicht"),
                                       (255, "Rückdrehung"), (345, "Abstieg"), (375, "Halt Nahsicht"),
                                       (480, "Rückkehr")]:
                        segment(sections, key, label, rows[begin:end])
                        begin = end
                if scene == "lang":
                    for i in range(15):
                        segment(sections, key, i+1, rows[i*480:(i+1)*480])
    medians = {}
    with (dest / "Mediane.csv").open("w") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow([*KEYS[:3], "Anzahl", *fields, "Ziel"])
        for key, rows in groups.items():
            values = medians[key] = {k: statistics.median(d[k] for d in rows) for k in fields}
            write(writer, (*key, len(rows)), values)
            if not goal(key[1], values):
                print("Ziel verfehlt", *key)
    if args.reference:
        with (dest / "Differenzen.csv").open("w") as file:
            writer = csv.writer(file, lineterminator="\n")
            writer.writerow(["Referenz", "Szene", "Seite", *DIFF])
            for path in args.reference:
                compare(path, medians, writer)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--logs", type=Path, default=Path("build/285"))
    modes = parser.add_subparsers(required=True)
    run = modes.add_parser("messen")
    run.add_argument("name")
    run.add_argument("--app", type=Path, default=Path("build/Redoubt.app"))
    run.add_argument("--scenes", nargs="+", choices=SCENES, default=list(SCENES)[:-1])
    run.add_argument("--rounds", nargs="+", type=int, default=[1, 2, 3])
    run.add_argument("--prepare", action="store_true")
    run.add_argument("--native", action="store_true")
    run.set_defaults(action=measure)
    table = modes.add_parser("auswerten")
    table.add_argument("names", nargs="+")
    table.add_argument("--dest", type=Path, required=True)
    table.add_argument("--reference", type=Path, action="append")
    table.set_defaults(action=report)
    options = parser.parse_args()
    options.action(options)
