"""Match the two Metal runs by camera, selection, frame and simulation tick."""

import csv
import math
from pathlib import Path
import statistics
import sys


def read(directory, size):
    log = (directory / f"{size}.log").read_text().splitlines()
    mode = "(1024, 640) · Windowed" if size == "klein" else "(3456, 2168) · Fullscreen"
    if f"HANGTEST OK · {mode}" not in log or not any("Metal " in line and "Forward+" in line for line in log):
        raise ValueError(f"{directory} · Grafikgerät oder Auflösung fehlt")
    if any(line.startswith(("ERROR:", "WARNING:", "SCRIPT ERROR:")) for line in log):
        raise ValueError(f"{directory} · Godot-Protokoll prüfen")
    rows = [line.split()[1].split(",") for line in log if line.startswith("HANGZEIT ")]
    expected = [(f"{army}-{zoom}-{selection}", i)
                for army in ("Blue", "Gold") for zoom in ("10", "2", "0")
                for selection in ("frei", "Zug") for i in range(96)]
    if len(rows) != len(expected):
        raise ValueError(f"{directory} · unvollständige Messung")
    for row, (label, i) in zip(rows, expected):
        if row[:3] != [label, str(i), str(94 + (i + 1) // 8)] or len(row) != 7:
            raise ValueError(f"{directory} · Kamera oder Zeitschritt weicht ab {row}")
        if any(not math.isfinite(float(v)) or float(v) < 0 for v in row[3:]):
            raise ValueError(f"{directory} · ungültige Zeit {row}")
    return rows, [line for line in log if line.startswith(("HANG ", "TREFFER "))]


def summarize(rows):
    for zoom in ("2", "10", "0"):
        sample = [r for r in rows if r[0].split("-")[1] == zoom]
        times = [[float(r[i]) for r in sample] for i in range(3, 7)]
        medians = [statistics.median(c) for c in times]
        if min(medians) <= 0:
            raise ValueError("Keine gültige Zeitmessung")
        frames = sorted(times[-1])
        slow = sum(t > 1000 / 30 for t in frames)
        print(zoom, *(round(x, 2) for x in medians), round(frames[math.ceil(.95 * len(frames)) - 1], 2),
              round(frames[-1], 2), slow, file=sys.stderr)


def compare(before, after):
    out = csv.writer(sys.stdout, lineterminator="\n")
    out.writerow(["Stand", "Format", "Seite", "Zoom", "Auswahl", "Bild", "Takt",
                  "SpielCPUms", "RenderCPUms", "GPUms", "BildMs"])
    for size in ("klein", "gross"):
        old, reference = read(before, size)
        new, scene = read(after, size)
        if reference != scene or len(scene) != 24:
            raise ValueError("Kameras oder Einschläge weichen ab")
        for stage, rows in (("Vorher", old), ("Nachher", new)):
            print(stage, size, "· Zoom Spiel Render GPU Bild p95 Max >33,33", file=sys.stderr)
            summarize(rows)
            for label, *values in rows:
                army, zoom, selected = label.split("-")
                out.writerow([stage, size, army, "Übersicht" if zoom == "0" else zoom, selected, *values])


if __name__ == "__main__":
    compare(Path(sys.argv[1]), Path(sys.argv[2]))
