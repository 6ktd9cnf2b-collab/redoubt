"""Check the per-scene CPU and GPU medians of the six macOS exports."""

from collections import defaultdict
import csv
from math import isfinite
from pathlib import Path
from statistics import median
import sys


def compare(filename, through=6):
    if through not in range(1, 7):
        raise ValueError("Schritt muss zwischen 1 und 6 liegen")
    scenes = {"zoom": 10, "feuer": 10, "nah": 2, "fern": 135.79767, "serre": 10}
    samples = defaultdict(dict)
    with filename.open(encoding="utf-8", newline="") as stream:
        for row in csv.DictReader(stream):
            stage, scene, run = int(row["stage"]), row["scene"], int(row["run"])
            cpu, gpu, fps = float(row["cpu"]), float(row["gpu"]), float(row["fps"])
            readings = cpu, gpu, cpu * fps, gpu * fps
            setup = tuple(int(row[k]) for k in ("width", "height", "force", "images", "start", "tick"))
            expected = (3456, 2168, 36, 240, 3, 35) if scene == "serre" else (3456, 2168, 48, 240, 21, 53)
            if (stage not in range(7) or run < 1 or scene not in scenes or float(row["zoom"]) != scenes[scene]
                    or scene == "serre" and stage not in (0, 6)
                    or setup != expected or run in samples[stage, scene]
                    or not all(isfinite(x) and x > 0 for x in readings)):
                raise ValueError(f"Unvergleichbarer Lauf {stage}/{scene}/{run}")
            samples[stage, scene][run] = readings

    ok = True
    baseline = {}
    for stage in range(through + 1):
        for scene in scenes:
            # Serre is an additional cross-check of the final build.
            if scene == "serre" and (through < 6 or stage not in (0, 6)):
                continue
            runs = samples[stage, scene]
            if len(runs) < 3 or len(runs) % 2 == 0 or set(runs) != set(range(1, len(runs)+1)):
                raise ValueError(f"Unvollständige Messreihe {stage}/{scene}")
            times = tuple(map(median, zip(*runs.values())))
            if stage == 0:
                baseline[scene] = times
            # The overview can miss the 30 fps cap. Check per second, too,
            # so more frames cannot hide a higher overall processing load.
            cpu, gpu, cpu_rate, gpu_rate = (x / b for x, b in zip(times, baseline[scene]))
            passed = max(cpu, gpu, cpu_rate, gpu_rate) <= 1.10
            print(f"{stage} {scene:5} n={len(runs)}  ms/Bild CPU {cpu-1:+.2%}  GPU {gpu-1:+.2%}"
                  f"  ms/s CPU {cpu_rate-1:+.2%}  GPU {gpu_rate-1:+.2%}",
                  "OK" if passed else "Über 10 %")
            ok &= passed
    return ok


if __name__ == "__main__":
    path = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).with_name("Atmosphaere-Metal.csv")
    sys.exit(0 if compare(path, int(sys.argv[2]) if len(sys.argv) > 2 else 6) else 1)
