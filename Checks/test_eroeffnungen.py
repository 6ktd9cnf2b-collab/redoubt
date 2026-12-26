import csv
import io
import tempfile
import unittest
from contextlib import redirect_stdout
from itertools import product
from pathlib import Path

from Checks.eroeffnungen import HEADER, report


class OpeningReportTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.source = Path(folder.name) / "partien.csv"
        self.target = Path(folder.name) / "quoten.csv"
        self.rows = [
            [site, mode, side, level, seed, variant, "Sieg", 400, 0, 3]
            for site, mode, side, level, variant, seed in product(
                (0, 1), (False, True), ("Blue", "Gold"), ("Leicht", "Normal", "Schwer"),
                range(4), (20018, 20019, 20038, 20039, 20058, 20059, 20078, 20079, 20098, 20099)
            )
        ]

    def evaluate(self, rows):
        with self.source.open("w", encoding="utf-8", newline="") as stream:
            csv.writer(stream).writerows([HEADER, *rows])
        with redirect_stdout(io.StringIO()):
            return report(self.source, 20018, 10, self.target)

    def test_threshold_applies_to_every_combination(self):
        self.rows[0][6] = "Unentschieden"
        self.assertTrue(self.evaluate(self.rows))
        with self.target.open(encoding="utf-8") as stream:
            scores = list(csv.reader(stream))
        self.assertEqual(len(scores), 25)
        self.assertEqual(scores[1][4:], ["10", "9", "10", "10", "10"])
        self.rows[1][6] = "Niederlage"
        self.assertFalse(self.evaluate(self.rows))

    def test_missing_duplicate_and_open_games(self):
        with self.assertRaises(ValueError):
            self.evaluate(self.rows[:-1])
        with self.assertRaises(ValueError):
            self.evaluate(self.rows + self.rows[:1])
        self.rows[0][6] = "offen"
        with self.assertRaises(ValueError):
            self.evaluate(self.rows)
