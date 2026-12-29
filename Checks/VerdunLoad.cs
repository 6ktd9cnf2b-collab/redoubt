using Redoubt;
using System.Diagnostics;

internal static class VerdunLoad
{
    // Reproduce the two-minute tour from Main.MeasureFront without rendering.
    // The first 18 steps set up the barrage. The 55 lead-in frames add three.
    internal static void MeasureSteps()
    {
        const int setup=18, last=setup+3+120*Battle.TicksPerSecond;
        Console.WriteLine("Seite,Schritt,Explosionen,Pruefsumme,Wege,Schritt_ms,Wege_ms");
        foreach (var side in Enum.GetValues<Side>())
        {
            var reference=new (int Blasts,ulong Checksum,int Searches)[last+1];
            var steps=new double[last+1,5];
            var paths=new double[last+1,5];
            for (int run=0;run<=5;run++)
            {
                var session=new Session(()=>new Battle(Verdun.Map,23061916).Configure(default),side,Difficulty.Schwer);
                var battle=session.Match;
                battle.SetAutonomy(side,Autonomy.Support);
                Side[] sides=[side,side.Other()];
                foreach (var army in sides)
                    if (battle.DirectPlatoon(army,3,Mission.Capture,zone:2) is string failure)
                        throw new InvalidOperationException(failure);
                for (int tick=1;tick<=last;tick++)
                {
                    var profile=new SimulationProfile();
                    double elapsed;
                    using (profile)
                    {
                        long start=Stopwatch.GetTimestamp();
                        session.Step();
                        elapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    }
                    if (battle.Tick!=tick) throw new InvalidOperationException($"Verdun · {side} · Schritt {tick}");
                    if (tick==setup)
                        foreach (var army in sides)
                        {
                            var guns=battle.Observe(army).Batteries.Single().Guns;
                            battle.Order(army,guns.Select(g=>g.Id),OrderKind.Barrage,point:Verdun.Map.Zones[2].Cell);
                            if (!battle.Observe(army).Batteries.Single().Guns.All(g=>g.Assignment is FireOrder))
                                throw new InvalidOperationException($"Trommelfeuer fehlt · {army}");
                        }
                    var state=(session.View.Explosions.Count,battle.Checksum(),profile.Paths.Calls);
                    if (run==0) { reference[tick]=state; continue; }
                    if (reference[tick]!=state)
                        throw new InvalidOperationException($"Abweichung · {side} · Lauf {run} · Schritt {tick} · "+
                            $"Explosionen, Prüfsumme, Wege · {reference[tick]} erwartet, {state} erhalten");
                    steps[tick,run-1]=elapsed;
                    paths[tick,run-1]=profile.Paths.Milliseconds;
                }
            }
            for (int tick=1;tick<=last;tick++)
            {
                double Median(double[,] samples) => Enumerable.Range(0,5).Select(i=>samples[tick,i]).Order().ElementAt(2);
                var (blasts,checksum,searches)=reference[tick];
                Console.WriteLine(FormattableString.Invariant(
                    $"{side},{tick},{blasts},{checksum:X16},{searches},{Median(steps):F5},{Median(paths):F5}"));
            }
        }
    }

    // Generate the costly late position once. The timed export loads exactly
    // the same save for each renderer, without touching any player's slots.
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
