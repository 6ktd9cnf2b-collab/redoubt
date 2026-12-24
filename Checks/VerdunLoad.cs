using Redoubt;

// Generate the costly late position once. The timed export loads exactly
// the same save for each renderer, without touching any player's slots.
internal static class VerdunLoad
{
    internal static void Save(Side side,string destination)
    {
        var session=new Session(()=>new Battle(Verdun.Map,1916).Configure(new(Intensity.High)),
            side,Difficulty.Normal);
        var trial=new VerdunTrial();
        while (session.Match.Tick<120*VerdunTrial.Minute && !session.Ended)
            trial.Step(session,Difficulty.Normal);
        var state=session.View;
        if (session.Ended || state.ShellCraters.Count==0)
            throw new InvalidOperationException("Späte Stellung ohne Gefechtsschäden");
        var units=state.Own.Concat(state.Contacts).Where(p=>p.Kind.GroundTroop()).ToArray();
        var at=state.Own.Where(p=>p.Kind.GroundTroop()).OrderByDescending(p=>
            units.Count(u=>p.Cell.Within(u.Cell,2))).ThenBy(p=>p.Id).First().Cell;
        // A controlled concentration of off-map artillery on the busiest
        // visible group. Use regular impacts, warnings, smoke and damage.
        for (int i=0;i<16;i++)
            session.Match.ScheduleImpact(i%2==0 ? side : side.Other(),
                new(at.X+i%3-1,at.Y+i/3%3-1),state.Tick+6+2*i);
        var bytes=session.SaveVerdun(new(at.X,at.Y,2,0,false,false,2),DateTimeOffset.UnixEpoch);
        var loaded=Session.LoadVerdun(bytes,out var slot);
        if (slot.Side!=side || slot.Tick!=state.Tick || loaded.View.ShellCraters.Count!=state.ShellCraters.Count)
            throw new InvalidDataException("Stellung nach dem Laden verändert");
        File.WriteAllBytes(destination,bytes);
        Console.WriteLine($"{side} · {state.Tick} · {at} · {state.ShellCraters.Count} Trichter");
    }
}
