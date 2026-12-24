using Redoubt;

internal static class SquadChecks
{
    internal static void Run()
    {
        foreach (var side in Enum.GetValues<Side>())
        foreach (var scene in Enum.GetValues<SquadScene>())
        {
            var reference=SquadDrill.Start(scene,side);
            var watched=SquadDrill.Start(scene,side);
            var battle=watched.Match;
            int first=0;
            for (int tick=1;tick<=SquadDrill.Length(scene);tick++)
            {
                SquadDrill.Orders(reference,scene);
                SquadDrill.Orders(watched,scene);
                reference.Step();
                watched.Step();
                var view=watched.View;
                var other=battle.Observe(side.Other());
                if (view.Tick!=tick || view.Map!=Somme.SerreSections ||
                    view.Own.Any(p=>battle.Pressure(p)!=view.Pressure(p) || other.Pressure(p)!=default))
                    throw new Exception($"Sicht auf Niederhaltung bei {scene} {side} {tick}");
                if (scene==SquadScene.Aid)
                {
                    var patient=view.Own.First(p=>p.Kind==Kind.Infantry);
                    var medic=view.Own.Single(p=>p.Kind==Kind.Medic);
                    if (tick==18) first=patient.Health;
                    if (tick is 18 or 59 && !patient.ReceivingAid(medic,tick) ||
                        tick is >=19 and <=30 && (patient.Health!=first || patient.ReceivingAid(medic,tick)) ||
                        tick==86 && (patient.Health!=patient.Stats.Health || medic.Treating!=null))
                        throw new Exception($"Behandlungsfolge {side} {tick}");
                }
                SquadDrill.Compare(reference.Match,battle);
                if (reference.Match.Checksum()!=battle.Checksum())
                    throw new Exception($"Abweichende Prüfsumme bei {scene} {side} {tick}");
            }
            Console.WriteLine($"SERRE {side} {scene} · {battle.Tick} gleiche Schritte · {battle.Checksum():X16}");
        }
    }
}
