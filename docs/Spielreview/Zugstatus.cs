#:project ../../Core/Core.csproj

using Redoubt;
using static Redoubt.LessonBook;

// Diagnose zu b1482c8. Die Bedingungen entsprechen den Texten in
// MissionProgress und DrawMarchLabels vor der Platzierung auf dem Bildschirm.
var lesson=Entries.Single(e=>e.Id==Mass);
Console.WriteLine("Seite,Startwert,Schritt,Zug,Wartend,InBewegung");
foreach (var side in Enum.GetValues<Side>())
for (int seed=FirstVariant;seed<FirstVariant+40;seed++)
{
    var session=new Session(Open(new(Mass,lesson.Version,side,seed,LessonMode.Challenge,
        Level:Autonomy.Independent,Source:RunSource.Check)));
    if (session.View.Platoons.Length!=3) throw new InvalidOperationException("Aufstellung");
    foreach (var group in session.View.Platoons)
        if (session.Match.DirectPlatoon(side,group.Number,Mission.Capture,zone:1) is string failure)
            throw new InvalidOperationException(failure);

    for (int tick=1;tick<=8*Battle.TicksPerSecond;tick++)
    {
        session.Step();
        var view=session.View;
        if (view.Tick!=tick) throw new InvalidOperationException("Spielzeit");
        foreach (var group in view.Platoons)
        {
            if (group.Order is not { Task:Mission.Capture,Zone:1 } || group.Leader is not int id) continue;
            var guide=view.Own.Single(p=>p.Id==id);
            var units=view.Members(group.Number).ToArray();
            if (group.Status(view)!="Weg blockiert" || guide.PausedByPlatoon ||
                units.Any(p=>p.Joining && p.Waiting || p.FightingOnMarch)) continue;
            if (guide.Garrisoned || guide.Underground(tick) || view.Captures[1].Contested ||
                view.Control[1]==side || group.Contact is { } contact && view.Contacts.Any(p=>p.Id==contact.Enemy))
                continue;
            var march=units.Where(p=>p.CanFollowPlatoon || p.Withdrawing).ToArray();
            int moving=march.Count(p=>!p.Waiting && p.MoveAt>tick);
            if (moving>0)
                Console.WriteLine($"{side},{seed},{tick},{group.Number},{march.Count(p=>p.Waiting)},{moving}");
        }
    }
}
