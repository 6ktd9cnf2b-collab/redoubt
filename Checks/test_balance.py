import csv
import io
import tempfile
import unittest
from contextlib import redirect_stdout
from itertools import product
from pathlib import Path

from Checks.balance import HEADER, report


class BalanceTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.source = Path(folder.name) / "partien.csv"
        self.target = Path(folder.name) / "quoten.csv"
        levels = ("Leicht", "Normal", "Schwer")
        # At the limits. Blue wins 4/10 mirrors. The stronger level wins
        # all 10 games on Blue, and 4/10 on Gold.
        self.rows = []
        for site, mode, a, b in product((0, 1), (False, True), range(3), range(3)):
            if abs(a - b) > 1:
                continue
            for i, seed in enumerate((20018, 20019, 20038, 20039, 20058, 20059, 20078, 20079, 20098, 20099)):
                wins = 4 if a == b else 10 if a > b else 6
                self.rows.append([site, mode, levels[a], levels[b], seed, 0,
                                  "Sieg" if i < wins else "Niederlage", 400])

    def evaluate(self, rows, variants=False):
        with self.source.open("w", encoding="utf-8", newline="") as stream:
            csv.writer(stream).writerows([HEADER, *rows])
        with redirect_stdout(io.StringIO()):
            return report(self.source, 20018, 10, self.target, variants)

    def test_exact_limits_and_gold_results(self):
        self.assertTrue(self.evaluate(self.rows))
        with self.target.open(encoding="utf-8") as stream:
            scores = list(csv.reader(stream))
        self.assertEqual(len(scores), 21)
        self.assertEqual(scores[1][3:], ["Leicht", "Leicht", "10", "4", "6", "0", "ja"])
        self.assertEqual(scores[4][3:], ["Normal", "Leicht", "20", "10", "4", "0", "ja"])
        self.rows[19][6] = "Unentschieden"  # Gold now wins only 3 as Normal vs Leicht.
        self.assertFalse(self.evaluate(self.rows))

    def test_both_sides_must_reach_forty_percent(self):
        for row in self.rows[7:10]:
            row[6] = "Unentschieden"
        self.assertFalse(self.evaluate(self.rows))  # Blue 4, Gold 3.

    def test_incomplete_duplicate_and_open_games(self):
        for rows in (self.rows[:-1], self.rows + self.rows[:1], self.rows[10:20] + self.rows[10:]):
            with self.assertRaises(ValueError):
                self.evaluate(rows)
        self.rows[0][6] = "offen"
        with self.assertRaises(ValueError):
            self.evaluate(self.rows)

    def test_rule_sets_are_checked_separately(self):
        with self.assertRaises(ValueError):
            self.evaluate(self.rows, variants=True)
        rows = [[*r[:5], v, *r[6:]] for v, r in product(range(4), self.rows)]
        self.assertTrue(self.evaluate(rows, variants=True))
        with self.assertRaises(ValueError):
            self.evaluate(rows)
        rows[-1][6] = "Sieg"
        rows[-2][6] = "Sieg"
        rows[-3][6] = "Sieg"
        self.assertFalse(self.evaluate(rows, variants=True))
