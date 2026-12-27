"""Repeat signed Metal runs. Keep offscreen and fullscreen measurements separate."""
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
OFFSCREEN = ["--headless", "--rendering-method", "forward_plus", "--rendering-driver", "metal",
             "--windowed", "--resolution", "3456x2168"]
SAVES = (Path.home() / "Library/Containers/org.redoubt.game/Data/Library/Application Support"
         / "Godot/app_userdata/Redoubt/Verdun-Test")
KEYS = ["Stand", "Szene", "Seite", "Lauf"]
TRACE = ["Bild", "Tick", "Zoom", "Winkel", "Detail", "Breite", "Höhe", "Faktor", "Abstand",
         "Renderer", "GPU", "Explosionen"]
COUNTS = ["Trupps", "Figuren", "Gehend", "Bedienungen", "AnimationMs"]
DAMAGE = ["Effekte", "Materialreste", "Trichter", "Breschen", "Texel", "Abschnitte", "LiveFelder", "SpeicherMiB"]


def damage(log, trace, lead):
    rows = [line[8:].split(",") for line in log.read_text().splitlines() if line.startswith("SCHADEN ")]
    if len(rows) != len(trace):
        raise ValueError(f"Unvollständige Schadensfolge {log}")
    result = []
    for row, frame in zip(rows, trace):
        if len(row) != 1+len(DAMAGE) or row[0] != frame[0]:
            raise ValueError(f"Verschobene Schadensfolge {log}")
        counts = tuple(map(int, row[1:-1]))
        memory = float(row[-1])
        if min(counts) < 0 or counts[-1] == 0 or not math.isfinite(memory) or memory <= 0:
            raise ValueError(f"Ungültige Schadensmessung {log}")
        result.append((*counts, memory))
    samples = result[lead:]
    stats = {key: max(row[i] for row in samples) for i, key in enumerate(DAMAGE)}
    stats.update(MinLiveFelder=min(row[-2] for row in samples), EndeMiB=samples[-1][-1],
                 TexelGesamt=sum(row[4] for row in samples), AbschnitteGesamt=sum(row[5] for row in samples))
    return result, stats


def figures(log, trace, lead):
    rows = [line[6:].split(",") for line in log.read_text().splitlines() if line.startswith("TRUPP ")]
    if len(rows) != len(trace):
        raise ValueError(f"Unvollständige Figurenfolge {log}")
    result = []
    for row, frame in zip(rows, trace):
        if len(row) != 6 or row[0] != frame[0]:
            raise ValueError(f"Verschobene Figurenfolge {log}")
        squads, men, walking, crews = map(int, row[1:5])
        elapsed = float(row[5])
        if not (0 <= walking <= squads <= men <= 3*squads and crews >= 0
                and math.isfinite(elapsed) and elapsed >= 0):
            raise ValueError(f"Ungültige Figurenmessung {log}")
        result.append((squads, men, walking, crews, elapsed))
    sample = result[lead:]
    times = sorted(r[-1] for r in sample)
    stats = {key: max(r[i] for r in sample) for i, key in enumerate(COUNTS[:-1])}
    stats.update(AnimationMs=statistics.mean(times), AnimationP99=times[math.ceil(.99*len(times))-1],
                 AnimationMax=times[-1])
    return result, stats


def side_order(iteration, alternate):
    return SIDES[::-1] if alternate and iteration % 2 == 0 else SIDES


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
            for side in side_order(iteration, args.alternate):
                log = dest / f"{scene}-{side}-{iteration}.log"
                if log.exists():
                    if not args.resume:
                        raise FileExistsError(log)
                    read(log, scene, side, args.offscreen, args.native)
                    print(f"Bereits geprüft {log}", flush=True)
                    continue
                rate = 30 if scene == "spar" else 60
                display = OFFSCREEN if args.offscreen else ["--fullscreen"]
                cmd = [args.app / "Contents/MacOS/Redoubt", *display, "--max-fps", str(rate),
                       "--", "--benchmark", "--verdun", "--front", "--vergleich", "--spielrate",
                       "--bildfolge", *SCENES[scene]]
                if side == "Gold":
                    cmd.append("--deutsch")
                if args.native:
                    cmd.append("--nativ-3d")
                with log.open("x") as output:
                    print(log, flush=True)
                    subprocess.run(cmd, check=True, stdout=output, stderr=subprocess.STDOUT, timeout=520)
                d, _, _ = read(log, scene, side, args.offscreen, args.native)
                print(f"{d['fps']:.2f} FPS, GPU {d['gpu']:.2f} ms, ≥25 ms {d['atLeast25']}", flush=True)


def read(path, scene, side, offscreen=False, native=False, detail=False):
    lines = path.read_text().splitlines()
    if any(x.startswith("WECHSEL ") for x in lines) != detail:
        raise ValueError(f"Detailprobe und reguläre Messung getrennt auswerten: {path}")
    d, = [json.loads(x[11:]) for x in lines if x.startswith("FRONTDATEN ")]
    start, = [x.split()[1:] for x in lines if x.startswith("STARTBILD ")]
    trace = [line[5:].split(",") for line in lines if line.startswith("BILD ")]
    length = 7200 if scene == "lang" else 240 if scene == "spar" else 480
    expected_zoom = 2 if scene in ("spaet", "nah") else 10
    mode = "Windowed" if offscreen else "Fullscreen"
    headless = ["BILDPRÜFUNG headless · (3456, 2168)"] if offscreen else []
    outputs = [f"BILDAUSGABE {mode} (3456, 2168)"] * 2
    if not (any("Metal" in x and "Forward+" in x for x in lines)
            and [x for x in lines if x.startswith("BILDPRÜFUNG ")] == headless
            and [x for x in lines if x.startswith("BILDAUSGABE ")] == outputs
            and d["width"] == 3456 and d["height"] == 2168 and d["map"] == "Verdun"
            and d["side"] == side and d["fixedClock"] and d["omit"] == "nichts"
            and d["tour"] == (scene in ("fahrt", "lang")) and d["late"] == (scene == "spaet")
            and d["pan"] == (scene == "schwenk") and d["images"] == length
            and d["seed"] == (1916 if d["late"] else 23061916)
            and (d["zoom"] >= 90 if scene == "gesamt" else d["zoom"] == expected_zoom)
            and d["tick"] - d["start"] == (480 if scene == "lang" else 32)
            and d["lead"] == 55 and len(trace) == d["lead"] + length
            and all(len(row) == len(TRACE)-1 for row in trace)
            and (d["peakBlasts"] > 0 if d["late"] else d["force"] == 48)):
        raise ValueError(f"Unvollständige Messung {path}")
    if native and any(float(row[6]) != 1 for row in trace):
        raise ValueError(f"Native Kontrolle skaliert {path}")
    return d, start, trace


def detail_rows(path, frames, fixed):
    samples = [line[8:].split(",") for line in path.read_text().splitlines() if line.startswith("WECHSEL ")]
    if len(samples) != len(frames):
        raise ValueError(f"Unvollständige Detailprobe {path}")
    for i, (row, frame) in enumerate(zip(samples, frames), 1):
        number, flag, count, *parts = row
        times = list(map(float, parts))
        interval = float(frame[7])
        if (int(number) != i or int(flag) != int(fixed) or int(count) < 0 or len(times) != 4
                or not all(math.isfinite(t) and t >= 0 for t in times)
                or (fixed and int(count) != 0) or (int(count) > 0) != (times[0] > 0)
                or not math.isfinite(interval) or interval <= 0 or abs(sum(times) - interval) > .001):
            raise ValueError(f"Ungültige Detailprobe {path}, Bild {i}")
        yield [i, *frame[:4], *frame[6:8], *frame[9:], *row[2:]]


def detail_report(args):
    reference = None
    result = []
    for fixed, path in enumerate((args.variable, args.fixed)):
        data, _, trace = read(path, "lang", "Blue", detail=True)
        route = [row[:4] + [row[10]] for row in trace]
        if reference is not None and reference != route:
            raise ValueError("Abweichende Kamera oder Gefechtsfolge")
        reference = route
        rows = list(detail_rows(path, trace[data["lead"]:], fixed))
        # Compare the same camera crossing on every lap, including fast frames.
        for i in range(281, len(rows), 480):
            if rows[i-1][4] != "0" or rows[i][4] != "1" or (not fixed and not int(rows[i][9])):
                raise ValueError(f"Detailübergang fehlt bei Bild {i+1}")
            result.append([fixed, *rows[i]])
    with args.dest.open("x") as output:
        writer = csv.writer(output, lineterminator="\n")
        writer.writerow(["Fest", *TRACE[:5], "Faktor", "Abstand", "GPU", "Explosionen",
                         "Truppwechsel", "FigurenCPU", "GeländeCPU", "ÜbrigeCPU", "Restzeit"])
        writer.writerows(result)


def compare(reference, current, paths, out, mode):
    """Keep #285 and the immediate predecessor separately comparable."""
    series = ("adaptiv", "lang", "nativ")
    with reference.open() as file:
        rows = {(r["Stand"], r["Szene"], r["Seite"]): r for r in csv.DictReader(file)}
    frames = reference.with_name("Bilder.csv.gz")
    if frames.is_file():
        # Within a series all repetitions already share a path. Check the
        # full pre-roll, camera and simulation against the previous series.
        counts = {}
        with gzip.open(frames, "rt") as file:
            for frame in csv.DictReader(file):
                key = frame["Szene"], frame["Seite"]
                name = frame["Stand"]
                if key not in paths or name not in series:
                    continue
                trace = paths[key][1]
                run = name, *key, frame["Lauf"]
                position = counts.get(run, 0)
                counts[run] = position + 1
                expected = (int(frame["Bild"]), [frame[k] for k in TRACE[1:5]], frame["Explosionen"])
                if position >= len(trace) or trace[position] != expected:
                    raise ValueError(f"Abweichender Ablauf {key} in Bild {frame['Bild']} gegenüber {frames}")
        for (name, scene, side), row in rows.items():
            if name in series and (scene, side) in paths:
                lengths = [n for k, n in counts.items() if k[:3] == (name, scene, side)]
                if lengths != [len(paths[scene, side][1])] * int(row["Anzahl"]):
                    raise ValueError(f"Unvollständige Bildfolge {name} {scene} {side} in {frames}")
    for (name, scene, side), d in current.items():
        if name not in series:
            continue
        previous = rows[name, scene, side]
        if any(float(previous[k]) != d[k] for k in ("seed", "start", "tick", "force", "images")):
            raise ValueError(f"Geänderte Testszene {scene} {side} gegenüber {reference}")
        out.writerow([str(reference), previous.get("Ausgabe", "Vollbild"), name, scene, side, mode,
                      *(round(round(d[k], 4)-float(previous[k]), 4) for k in DIFF)])


DIFF = ["fps", "median", "p95", "p99", "longest", "atLeast25", "gpu", "cpu", "rssMiB",
        "mean3D", "StartMs", "StartMiB"]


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


def tours(writer, key, rows):
    if len(rows) != 15 * 480:
        raise ValueError("Für den Dauerlauf sind 15 vollständige Fahrten erforderlich")
    for i in range(15):
        segment(writer, key, i+1, rows[i*480:(i+1)*480])
    # Use the individual frame times for percentiles, not the five per-tour percentiles.
    for i in range(3):
        segment(writer, key, f"Fahrten {5*i+1}–{5*i+5}", rows[i*2400:(i+1)*2400])


def spikes(data, writer):
    # report() already checks the camera and simulation at each frame.
    # Compare all repetitions of a slow frame, including the fast ones.
    reader = csv.DictReader(data)
    fields = reader.fieldnames
    groups = {}
    for row in reader:
        if row["Szene"] == "lang" and int(row["Bild"]) > 0:
            key = row["Stand"], row["Seite"], int(row["Bild"])
            groups.setdefault(key, []).append(row)
    slow = []
    for key, rows in groups.items():
        hits = sum(float(r["Abstand"]) >= 25 for r in rows)
        if hits:
            slow.append((hits, key))
    writer.writerow(["Treffer", "Gleiche_Aufloesung", *fields])
    for hits, key in sorted(slow, reverse=True):
        rows = groups[key]
        scales = {(r["Breite"], r["Höhe"], r["Faktor"]) for r in rows}
        for r in sorted(rows, key=lambda row: int(row["Lauf"])):
            writer.writerow([hits, int(len(scales) == 1), *(r[k] for k in fields)])


def report(args):
    dest = args.dest
    dest.mkdir(parents=True, exist_ok=True)
    mode = "Fensterlos" if args.offscreen else "Vollbild"
    paths = {}
    groups = {}
    keys = "images fps median p95 p99 longest atLeast25 cpu renderCpu gpu rssMiB".split()
    fields = keys + ["min3D", "mean3D", "max3D", "StartMs", "StartMiB", "seed", "start", "tick",
                     "force", "peakBlasts"]
    if args.figures:
        fields.extend([*COUNTS, "AnimationP99", "AnimationMax"])
    if args.damage:
        fields.extend([*DAMAGE, "MinLiveFelder", "EndeMiB", "TexelGesamt", "AbschnitteGesamt"])
    def write(writer, key, row):
        writer.writerow([*key, *(round(row[k], 4) for k in fields), int(goal(key[1], row))])
    with (dest / "Laeufe.csv").open("w") as results, (dest / "Abschnitte.csv").open("w") as parts, \
            gzip.GzipFile(dest / "Bilder.csv.gz", "w", mtime=0) as raw, \
            io.TextIOWrapper(raw, encoding="utf-8") as data:
        runs, sections, frames = (csv.writer(f, lineterminator="\n") for f in (results, parts, data))
        runs.writerow([*KEYS, "Ausgabe", *fields, "Ziel"])
        sections.writerow([*KEYS, "Ausgabe", "Abschnitt", *keys[:7], "gpu"])
        frames.writerow([*KEYS, "Ausgabe", *TRACE, *(COUNTS if args.figures else []),
                         *(DAMAGE if args.damage else [])])
        for name in args.names:
            logs = sorted((args.logs / name).glob("*.log"))
            if not logs:
                raise ValueError(f"Keine Läufe für {name}")
            for log in logs:
                scene, side, iteration = log.stem.split("-")
                key = (name, scene, side, int(iteration), mode)
                d, start, trace = read(log, scene, side, args.offscreen, name == "nativ")
                lead = d["lead"]
                rows = trace[lead:]
                path = (d["seed"], [(i, r[:4], r[-1]) for i, r in enumerate(trace, 1-lead)])
                if paths.setdefault((scene, side), path) != path:
                    raise ValueError(f"Abweichender Ablauf {log}")
                scale = [float(r[6]) for r in rows]
                d.update(min3D=min(scale), mean3D=statistics.mean(scale), max3D=max(scale),
                         StartMs=float(start[0]), StartMiB=float(start[1]))
                if args.figures:
                    counts, stats = figures(log, trace, lead)
                    d.update(stats)
                if args.damage:
                    effects, stats = damage(log, trace, lead)
                    d.update(stats)
                groups.setdefault(key[:3], []).append(d)
                write(runs, key, d)
                for i, row in enumerate(trace, 1-lead):
                    frames.writerow([*key, i, *row, *(counts[i+lead-1] if args.figures else []),
                                     *(effects[i+lead-1] if args.damage else [])])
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
                    tours(sections, key, rows)
    if any(scene == "lang" for scene, side in paths):
        with gzip.open(dest / "Bilder.csv.gz", "rt") as data, (dest / "Spitzen.csv").open("w") as out:
            spikes(data, csv.writer(out, lineterminator="\n"))
    medians = {}
    with (dest / "Mediane.csv").open("w") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow([*KEYS[:3], "Anzahl", "Ausgabe", *fields, "Ziel"])
        for key, rows in groups.items():
            values = medians[key] = {k: statistics.median(d[k] for d in rows) for k in fields}
            write(writer, (*key, len(rows), mode), values)
            if not goal(key[1], values):
                print("Ziel verfehlt", *key)
    if args.reference:
        with (dest / "Differenzen.csv").open("w") as file:
            writer = csv.writer(file, lineterminator="\n")
            writer.writerow(["Referenz", "Referenzausgabe", *KEYS[:3], "Ausgabe", *DIFF])
            for path in args.reference:
                compare(path, medians, paths, writer, mode)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--logs", type=Path, default=Path("build/285"))
    modes = parser.add_subparsers(required=True)
    run = modes.add_parser("messen")
    run.add_argument("name")
    run.add_argument("--app", type=Path, default=Path("build/Redoubt.app"))
    run.add_argument("--scenes", nargs="+", choices=SCENES, default=list(SCENES)[:-1])
    run.add_argument("--rounds", nargs="+", type=int, default=[1, 2, 3])
    run.add_argument("--alternate", action="store_true", help="In geraden Runden mit Gold beginnen")
    run.add_argument("--prepare", action="store_true")
    run.add_argument("--native", action="store_true")
    run.add_argument("--resume", action="store_true", help="Vollständige Protokolle prüfen und überspringen")
    run.add_argument("--offscreen", action="store_true", help="Signierte fensterlose Metal-Testvorlage")
    run.set_defaults(action=measure)
    table = modes.add_parser("auswerten")
    table.add_argument("names", nargs="+")
    table.add_argument("--dest", type=Path, required=True)
    table.add_argument("--reference", type=Path, action="append")
    table.add_argument("--damage", action="store_true", help="Effekte, geänderte Flächen und Speicher je Bild")
    table.add_argument("--figures", action="store_true", help="Sichtbare Figuren und Animationszeit je Bild")
    table.add_argument("--offscreen", action="store_true", help="Nur fensterlose Metal-Protokolle auswerten")
    table.set_defaults(action=report)
    detail = modes.add_parser("detailprobe")
    detail.add_argument("variable", type=Path)
    detail.add_argument("fixed", type=Path)
    detail.add_argument("--dest", type=Path, required=True)
    detail.set_defaults(action=detail_report)
    options = parser.parse_args()
    options.action(options)
