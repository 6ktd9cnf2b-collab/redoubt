"""Independent reconstruction of the Serre clock from public ownership changes."""

import unittest

from docs.spieltest import summarize


class Playtest(unittest.TestCase):
    def setUp(self):
        self.report = {
            "Map": "Serre", "Player": "Blue", "Seed": 1916, "Difficulty": "Schwer",
            "TicksPerSecond": 4, "Tick": 1200, "InitialLevel": 3, "FinalLevel": 2,
            "Result": "Sieg", "FirstCapture": 400, "FirstOwnCapture": 400,
            "Points": None, "Takeovers": 2,
            "Captures": [
                {"Tick": 400, "Trench": "B", "Owner": "Blue", "Previous": None},
                {"Tick": 519, "Trench": "B", "Owner": "Gold", "Previous": "Blue"},
                {"Tick": 1081, "Trench": "B", "Owner": "Blue", "Previous": "Gold"},
            ],
            "Serre": {"Variant": "A", "Held": 120, "Longest": 120, "Owner": "Blue",
                      "InitialCount": 39, "Lost": 18, "Recruited": 2, "LostRecruits": 1, "Stars": 1},
        }

    def test_decision_on_last_tick(self):
        self.assertEqual(summarize(self.report, True)[8:], ["A", 100, "Blue", 30, 30, 18, 2, 1, 1])
        self.report["Captures"][-1]["Tick"] += 1
        self.report["Serre"].update(Held=119, Longest=119, Stars=0)
        self.report["Result"] = "Niederlage"
        self.assertEqual(summarize(self.report, True)[11:13], [29.75, 29.75])

    def test_abort_after_loss(self):
        self.report["Captures"].pop()
        self.report.update(Tick=600, Result="Abbruch", Takeovers=1)
        self.report["Serre"].update(Owner="Gold", Held=0, Longest=119, Stars=0)
        self.assertEqual(summarize(self.report, True)[10:13], ["Gold", 0, 29.75])

    def test_inconsistent_reports(self):
        with self.assertRaises(ValueError):
            summarize(self.report)
        for key, value in (("Held", 119), ("Longest", 121), ("Stars", 2), ("LostRecruits", 3)):
            with self.subTest(key=key), self.assertRaises(ValueError):
                summarize({**self.report, "Serre": {**self.report["Serre"], key: value}}, True)
        self.report["Captures"][1]["Tick"] += 1
        with self.assertRaises(ValueError):
            summarize(self.report, True)
