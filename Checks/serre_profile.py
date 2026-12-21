"""Instrument only a disposable copy of Redoubt for both Serre profiles."""
from pathlib import Path
import shutil
import sys


root = Path(sys.argv[1]).resolve()
if root == Path(__file__).resolve().parents[1] or (root / ".git").exists():
    raise ValueError("Für die Profilierung eine separate Kopie verwenden")


def change(name, before, after):
    path = root / name
    text = path.read_text()
    if text.count(before) != 1:
        raise ValueError(f"{name}: {before}")
    path.write_text(text.replace(before, after))


shutil.copyfile(Path(__file__).with_name("SerreProfile.cs.in"), root / "Game/SerreProfile.cs")
change("Game/Lobby.cs", "_ = CheckPackage();", "_ = ProfileSerre();")
change("Core/Session.cs", "public void Step()", """public double StepMs, PlanMs;
    public void Step()""")
change("Core/Session.cs", "if (Network==null) AdvanceTurn();", """long begin=System.Diagnostics.Stopwatch.GetTimestamp();
        if (Network==null) AdvanceTurn();
        StepMs=System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds;""")
change("Core/Session.cs", "BattlePlanner.Play(active, Computer, Difficulty);", """long begin=System.Diagnostics.Stopwatch.GetTimestamp();
        BattlePlanner.Play(active, Computer, Difficulty);
        PlanMs=System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds;""")
