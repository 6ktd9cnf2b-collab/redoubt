using Redoubt;

internal static class FieldChecks
{
    internal static void Compare(bool allLevels)
    {
        foreach (var level in allLevels ? Enum.GetValues<Difficulty>() : new[]{Difficulty.Normal})
        foreach (var e in FieldExercises.All)
        foreach (var side in Enum.GetValues<Side>())
        {
            var session=new Session(()=>e.Contest.Create(side,1916),side,level);
            Console.WriteLine($"KARTEN-LAUF {e.Key} {SerreTrial.Play(session,true,session.Step)}");
        }
    }

    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new Exception("Feldübung · "+detail);
    }

    internal static void Run()
    {
        Check(FieldExercises.All.Select(e=>e.Site).SequenceEqual(Somme.PracticeMaps.Append(Uschok.Map)) &&
            FieldExercises.All.Select(e=>e.Key).Distinct().Count()==FieldExercises.All.Count,"Schauplätze");
        foreach (var e in FieldExercises.All)
        {
            foreach (var map in new[]{e.Sections,e.Hollow,e.Connection,e.Attack,e.Defence})
                Check(map.Name==e.Site.Name && map.IsWinter==e.Site.IsWinter && map.AlliedFlag==e.Site.AlliedFlag &&
                    map.OpposingFlag==e.Site.OpposingFlag && map.Zones.All(z=>z.Section.Length==7 &&
                    z.Section.All(c=>map.Board.Open(c) && map.Board.Trenches.Contains(c))),e.Key);
            foreach (var side in Enum.GetValues<Side>())
            {
                string name=$"{e.Key} {side}";
                foreach (bool fixedPlan in new[]{false,true})
                {
                    var game=e.Contest.Create(side,1916,fixedPlan);
                    var session=new Session(()=>game,side,Difficulty.Normal);
                    Check(e.Contest.Training && e.Contest.Last && game.Campaign?.Serre?.InitialCount==36 &&
                        session.View.Platoons.Length==3,name+" Aufstellung");
                    for (int i=0;i<12;i++) session.Step();
                    Check(game.Observe(side.Other()).Platoons.Any(p=>p.Order!=null),name+" Gegner");
                }
                var fire=Battle.RailwayHollow(side,terrain:e.Sections);
                Check(fire.Observe(side).Own.Where(p=>p.Kind.Artillery()).All(p=>!e.Sections.RoughGround.Contains(p.Cell)),
                    name+" Geschützstellung");
                var plan=new RollingFire(side,20,false,false) { Target=e.Sections.Zones[1].Cell };
                Check(fire.CheckRolling(plan with { Reverse=true })==null && fire.StartRolling(plan)==null,name+" Feuerplan");
                while (fire.Tick<=plan.LastShot+Battle.WarningTicks) fire.Advance();
                Check(fire.Rolling==null,name+" Feuerende");
                var supply=Battle.ConnectionDrill(terrain:e.Connection);
                Check(SupplyLine.Bypass(supply.Observe(side))!=null,name+" Umleitung");
                foreach (bool repair in new[]{false,true})
                {
                    if (repair) Check(supply.InterruptLine(side)==null,name+" Unterbrechung");
                    var work=SupplyLine.Preview(supply.Observe(side))!;
                    Check(work.Repair==repair && work.Sites.Length==(repair ? 1 : 3) && supply.Dig(side,work)==null,name+" Ausbau");
                    for (int i=0;i<work.Seconds*Battle.TicksPerSecond;i++) supply.Advance();
                    Check(supply.Observe(side).Connection!.Open,name+" Lieferung");
                }
                foreach (bool via in new[]{false,true})
                {
                    var march=Battle.HollowDrill(side,terrain:e.Hollow);
                    var view=march.Observe(side);
                    var route=HollowRoute.Preview(view,via)!;
                    Check(HollowRoute.Preview(view,true)!.Exposed<HollowRoute.Preview(view,false)!.Exposed &&
                        march.SendRunner(side,via)==null,name+" Sicht");
                    bool Arrived() => march.Observe(side).Own.Any(p=>p.Kind==Kind.Medic && p.Cell==e.Hollow.RunnerGoal);
                    while (!Arrived() && march.Tick<200) march.Advance();
                    Check(Arrived() && march.Tick==route.Walk.Ticks,$"{name} Marsch {via} {march.Tick}/{route.Walk.Ticks}");
                }
            }
            Journal(e);
        }
    }

    private static void Journal(FieldExercises e)
    {
        JournalRun Play(JournalReport? first,OrderKind order)
        {
            var session=new Session(()=>Battle.JournalBattle(first,first==null ? e.Attack : e.Defence),Side.Blue,Difficulty.Normal);
            var run=session.Match.Journal!;
            while (!session.Ended && session.Match.Tick<=run.Limit*Battle.TicksPerSecond)
            {
                if (session.Match.Tick==(run.Delayed ? JournalRun.JoinAt : 0))
                    session.Order(session.View.Own.Where(p=>run.Member(p.Id) is { Relief:false }).Select(p=>p.Id),order,1);
                session.Step();
            }
            Check(run.Report!=null,e.Key+" Bericht");
            return run;
        }
        foreach (var order in new[]{OrderKind.Capture,OrderKind.Retreat})
        {
            var saved=new SerreJournal().Record(Play(null,order));
            saved=SerreJournal.Decode(saved.Encode())!;
            var first=saved.Attack!;
            var second=Play(first,OrderKind.Capture);
            Check(first.Withdrawn==(order==OrderKind.Retreat) && first.Won==(order==OrderKind.Capture) &&
                second.Delayed==first.NeedsRelief && second.Report!.Won &&
                SerreJournal.Decode(saved.Record(second).Encode())?.Defence!=null,e.Key+" Zugbuch");
            Console.WriteLine($"ZUGBUCH {e.Key} {order} · {first.Result} · {second.Report!.Result}");
        }
    }
}
