"""Cross-check Verdun measurement modes and traces without starting Godot."""

import csv
import gzip
import io
import json
from pathlib import Path
import tempfile
import unittest

from Checks.verdun_frames import KEYS, TRACE, compare, damage, detail_rows, figures, read, side_order, spikes, tours


class VerdunFramesTest(unittest.TestCase):
    def test_detail_probe_uses_unsorted_intervals_and_separate_modes(self):
        frames = [[""] * 7 + [ms, 1, 10, 4] for ms in (26, 16)]
        path = self.log(False, "WECHSEL 1,0,20,1,2,9,14\nWECHSEL 2,0,0,0,0,7,9")
        rows = list(detail_rows(path, frames, False))
        self.assertEqual([r[9] for r in rows], ["20", "0"])
        with self.assertRaises(ValueError):
            list(detail_rows(path, frames[::-1], False))
        with self.assertRaises(ValueError):
            list(detail_rows(path, frames, True))
        with self.assertRaises(ValueError):
            list(detail_rows(path, frames[:1], False))
        with self.assertRaises(ValueError):
            read(path, "fleury", "Blue")
        frames[1][7] = "nan"
        with self.assertRaises(ValueError):
            list(detail_rows(path, frames, False))

    def test_long_frames_include_normal_repetitions_but_skip_preroll(self):
        data = io.StringIO(
            "Stand,Szene,Seite,Lauf,Bild,Breite,Höhe,Faktor,Abstand\n"
            "lang,lang,Blue,1,0,120,60,1,40\n"
            "lang,lang,Blue,1,1,120,60,1,25\n"
            "lang,lang,Blue,1,2,120,60,1,27\n"
            "lang,lang,Gold,1,1,120,60,1,16\n"
            "lang,lang,Blue,2,1,90,45,0.75,16\n"
            "lang,lang,Blue,2,2,120,60,1,30\n"
            "lang,fahrt,Blue,2,1,90,45,0.75,40\n"
        )
        out = io.StringIO()
        spikes(data, csv.writer(out))
        rows = list(csv.DictReader(io.StringIO(out.getvalue())))
        self.assertEqual([(r["Bild"], r["Abstand"], r["Treffer"], r["Gleiche_Aufloesung"]) for r in rows],
                         [("2", "27", "2", "1"), ("2", "30", "2", "1"),
                          ("1", "25", "1", "0"), ("1", "16", "1", "0")])

    def test_long_runs_alternate_and_keep_each_tour(self):
        self.assertEqual([side_order(i, True) for i in (1, 2, 3)],
                         [("Blue", "Gold"), ("Gold", "Blue"), ("Blue", "Gold")])
        self.assertEqual(side_order(2, False), ("Blue", "Gold"))
        frames = [[""] * 7 + [16, 0, 10] for _ in range(7200)]
        for i in [2399, 2400, 4799, 4800, 4801, 7199]:
            frames[i][7] = 25
        out = io.StringIO()
        tours(csv.writer(out), (), frames)
        rows = list(csv.reader(io.StringIO(out.getvalue())))
        self.assertEqual([row[0] for row in rows[:15]], [str(i) for i in range(1, 16)])
        self.assertEqual([(row[0], row[1], row[-2]) for row in rows[15:]],
                         [("Fahrten 1–5", "2400", "1"), ("Fahrten 6–10", "2400", "2"),
                          ("Fahrten 11–15", "2400", "3")])
        with self.assertRaises(ValueError):
            tours(csv.writer(out), (), frames[1:])

    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)

    def log(self, offscreen, extra="", scale=1):
        output = "Windowed" if offscreen else "Fullscreen"
        marker = "BILDPRÜFUNG headless · (3456, 2168)" if offscreen else ""
        display = f"BILDAUSGABE {output} (3456, 2168)"
        data = dict(map="Verdun", width=3456, height=2168, side="Blue", fixedClock=True, omit="nichts",
                    tour=False, late=False, pan=False, images=480, seed=23061916, zoom=10, tick=50,
                    start=18, lead=55, force=48)
        frame = f"BILD 18,10,-0.155,0,3456,1958,{scale},16,1,7,0"
        path = self.root / "fleury-Blue-1.log"
        path.write_text("\n".join(["Metal 4.0 - Forward+", marker, "STARTBILD 3100 1210", display,
                                   extra, *([frame] * 535), display, "FRONTDATEN " + json.dumps(data)]))
        return path

    def test_requires_consistent_output(self):
        for offscreen in (True, False):
            with self.subTest(offscreen=offscreen):
                log = self.log(offscreen)
                read(log, "fleury", "Blue", offscreen)
                with self.assertRaises(ValueError):
                    read(log, "fleury", "Blue", not offscreen)
                for extra in ("BILDAUSGABE Fullscreen (1280, 800)", "BILDPRÜFUNG headless · (1280, 800)"):
                    with self.assertRaises(ValueError):
                        read(self.log(offscreen, extra), "fleury", "Blue", offscreen)

    def test_native_forbids_reduced_resolution(self):
        log = self.log(True, scale=.75)
        read(log, "fleury", "Blue", True)
        with self.assertRaisesRegex(ValueError, "Native Kontrolle"):
            read(log, "fleury", "Blue", True, native=True)

    def test_figures_match_each_frame_and_exclude_lead(self):
        log = self.root / "probe.log"
        trace = [["17"], ["18"], ["18"]]
        start = "TRUPP 17,50,150,30,7,9\nTRUPP 18,2,6,2,1,1.5\n"
        log.write_text(start+"TRUPP 18,3,7,1,0,2.5")
        rows, stats = figures(log, trace, 1)
        self.assertEqual(len(rows), 3)
        self.assertEqual(stats, dict(Trupps=3, Figuren=7, Gehend=2, Bedienungen=1,
                                     AnimationMs=2, AnimationP99=2.5, AnimationMax=2.5))
        for invalid in ("", "19,2,6,2,1,1", "18,2,7,2,1,1", "18,2,4,3,1,1", "18,2,4,2,1,nan"):
            log.write_text(start+("TRUPP "+invalid if invalid else ""))
            with self.subTest(row=invalid), self.assertRaises(ValueError):
                figures(log, trace, 1)

    def test_damage_keeps_per_frame_counts_and_memory(self):
        log = self.root / "probe.log"
        trace = [["17"], ["18"], ["18"]]
        start = "SCHADEN 17,70,2,1,1,900,8,90,1200\nSCHADEN 18,9,0,4,2,14,2,12,930.5\n"
        log.write_text(start+"SCHADEN 18,10,1,4,2,0,0,45,800")
        rows, stats = damage(log, trace, 1)
        self.assertEqual(len(rows), 3)
        self.assertEqual(stats, dict(Effekte=10, Materialreste=1, Trichter=4, Breschen=2,
                                     Texel=14, Abschnitte=2, LiveFelder=45, SpeicherMiB=930.5,
                                     MinLiveFelder=12, EndeMiB=800, TexelGesamt=14, AbschnitteGesamt=2))
        for invalid in ("", "19,5,0,0,0,0,0,22,10", "18,5,0,0,0,-1,0,22,10",
                        "18,5,0,0,0,0,0,0,10", "18,5,0,0,0,0,0,10,nan"):
            log.write_text(start+("SCHADEN "+invalid if invalid else ""))
            with self.subTest(row=invalid), self.assertRaises(ValueError):
                damage(log, trace, 1)

    def test_reference_checks_every_repetition_and_preroll(self):
        reference = self.root / "Mediane.csv"
        reference.write_text("Stand,Szene,Seite,Anzahl\nadaptiv,fleury,Blue,2\n")
        frames = [(0, ["18", "10", "0", "0"], "0"), (1, ["19", "10", "0", "0"], "1")]
        paths = {("fleury", "Blue"): (23061916, frames)}
        changed = (0, ["18", "10", "0.1", "0"], "0")

        def check(second):
            with gzip.open(self.root / "Bilder.csv.gz", "wt") as file:
                writer = csv.writer(file)
                writer.writerow([*KEYS, *TRACE])
                for run, rows in enumerate([frames, second], 1):
                    for i, camera, explosions in rows:
                        writer.writerow(["adaptiv", "fleury", "Blue", run, i, *camera,
                                         3456, 1958, 1, 16, 1, 7, explosions])
            compare(reference, {}, paths, csv.writer(io.StringIO()), "Fensterlos")

        check(frames)
        for incomplete in ([], frames[:1], frames[1:], [changed, frames[1]], frames[::-1], frames*2):
            with self.subTest(frames=incomplete), self.assertRaises(ValueError):
                check(incomplete)
