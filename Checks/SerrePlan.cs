using Redoubt;

internal static class SerrePlanChecks
{
    private static readonly CampaignMission Stage=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Serre · "+message);
    }

    internal static void Run(Side side)
    {
        var view=Stage.Create(side.Other(),1916).Observe(side);
        Allocation(view);
        Substitutes(view);
        LastTick(side);
        Console.WriteLine($"SERRE {side} · Reserve, Flanke, Ablösung, Verluste und letzte Takte bestanden");
    }

    private static IReadOnlyList<SerreOrder> Plan(BattleView view,SerrePlanner? planner=null,int held=0,int remaining=1200)
    {
        planner??=new();
        return planner.Orders(view,Difficulty.Schwer,held,remaining);
    }

    private static BattleView Apply(BattleView view,IReadOnlyList<SerreOrder> orders)
    {
        Platoon Update(Platoon group)
        {
            foreach (var order in orders)
                if (order.Number==group.Number)
                    return group with { Order=new(order.Task,order.Goal,Zone:order.Zone) };
            return group;
        }
        return view with { Platoons=view.Platoons.Select(Update).ToArray(), Tick=view.Tick+4 };
    }

    private static Piece[] Attack(BattleView view,int zone,int count)
    {
        var at=view.Map.Zones[zone].Cell;
        return Enumerable.Range(0,count).Select(i=>new Piece(1000+i,view.Side.Other(),Kind.Infantry,
            new(at.X+i/5,at.Y+i%5-2),140)).ToArray();
    }

    private static void Allocation(BattleView start)
    {
        var planner=new SerrePlanner();
        var initial=Plan(start,planner);
        Check(initial.Count==3 && initial.Count(o=>o.Zone==1)==1 && initial.Count(o=>o.Zone<0)==1 &&
            initial.Count(o=>o.Zone is 0 or 2)==1 && initial.All(o=>o.Travel>0),"Grundaufstellung");
        Check(Plan(start with { Platoons=start.Platoons.Reverse().ToArray() }).SequenceEqual(initial),
            "Reihenfolge der Züge entscheidet Gleichstand");
        var calm=Apply(start,initial);
        Check(Plan(calm,planner).Count==0,"erneuter Marschbefehl trotz ruhiger Lage");
        foreach (var level in Enum.GetValues<Difficulty>())
        {
            var steady=new SerrePlanner();
            var opening=Apply(start,steady.Orders(start,level,0,1200));
            for (int tick=16;tick<=160;tick+=16)
                Check(steady.Orders(opening with { Tick=tick },level,0,1200-tick).Count==0,
                    $"1916 {start.Side} {level} · Schritt {tick} · neue Befehle trotz unveränderter Lage");
        }
        var post=initial.Single(o=>o.Zone<0);
        var joining=calm with { Own=calm.Own.Select(p=>p.PlatoonNumber==post.Number ? p with { Health=1 } : p).ToArray() };
        Check(Plan(joining).Count==0,"Reserve und Flanke in Ruhe vertauscht");
        var blocked=start with { Own=[..start.Own,new(999,start.Side,Kind.Wire,post.Goal,95)] };
        Check(Plan(blocked).Single(o=>o.Zone<0).Goal!=post.Goal,"Ausweichstellung für die Reserve");
        foreach (int flank in new[]{0,2})
        {
            var attack=Plan(start with { Contacts=Attack(start,flank,4) });
            Check(attack.Count(o=>o.Zone==flank)==1 && attack.Count(o=>o.Zone==1)==1 &&
                attack.Count(o=>o.Zone<0)==1,"Flanke decken, Reserve erhalten");
        }
        var single=calm with { Tick=8, Contacts=Attack(calm,1,1) };
        Check(Plan(single,planner).Count==0,"einzelne Sichtung löst Reserve auf");
        var main=single with { Tick=12, Contacts=Attack(calm,1,4) };
        var help=Plan(main,planner);
        Check(help is [{ Zone:1 }] && help[0].Number==initial.Single(o=>o.Zone<0).Number,
            "Reserve beim Hauptangriff");
        var marching=Apply(main,help);
        Check(Plan(marching,planner).Count==0,"eintreffende Verstärkung doppelt");
        var quiet=marching with { Tick=20, Contacts=[] };
        Check(Plan(quiet,planner).Count==0,"Abbruch bei kurzem Sichtverlust");
        var regroup=quiet with { Tick=52 };
        var recalled=Plan(regroup,planner);
        Check(recalled is [{ Zone:-1 }] && Plan(Apply(regroup,recalled),planner).Count==0,
            "Reserve erneut bereitstellen");
        var mass=Plan(calm with { Contacts=Attack(calm,1,24) });
        Check(mass.Count==2 && mass.All(o=>o.Zone==1),"akute Übermacht");
        int guard=initial.Single(o=>o.Zone==1).Number;
        var weak=calm with { Own=calm.Own.Select(p=>p.PlatoonNumber==guard ? p with { Health=1 } : p).ToArray() };
        var relief=Plan(weak);
        Check(relief.Any(o=>o.Number!=guard && o.Zone==1) && relief.Any(o=>o.Number==guard && o.Zone!=1),
            "angeschlagenen Zug ablösen");
        Check(Plan(main,remaining:CampaignRun.SerreHoldTicks-1).Count==0,"unnötiger Marsch nach Zeitentscheidung");
    }

    private static void Substitutes(BattleView view)
    {
        var side=view.Side;
        var centre=view.Map.Zones[1].Cell;
        var orders=Plan(view);
        int guard=orders.Single(o=>o.Zone==1).Number;
        var current=Apply(view,orders);
        var leader=current.Platoons.Single(g=>g.Number==guard).Leader;
        var without=current with
        {
            Platoons=current.Platoons.Select(g=>g.Number==guard ? g with { Leader=null } : g).ToArray()
        };
        var relief=Plan(without);
        Check(relief.Any(o=>o.Zone==1) && relief.All(o=>o.Number!=guard),"Ersatz auf dem Weg führt noch nicht");
        var cutOff=current with
        {
            Own=current.Own.Select(p=>p.Id==leader ? p with { MoveAt=200 } : p).ToArray(),
            Captures=[default,new(side.Other(),20,false),default]
        };
        Check(Plan(cutOff).Any(o=>o.Zone==1 && o.Number!=guard && o.Travel<=100),
            "verspäteter Zug blockiert rechtzeitige Hilfe");
        // Even a nearby medic or a halted squad cannot be borrowed. An
        // isolated guard may still stop the last tick of an enemy capture.
        var last=without with
        {
            Captures=[default,new(side.Other(),Battle.CaptureTicks-1,false),default],
            Own=[..without.Own,new(901,side,Kind.Medic,new(centre.X+1,centre.Y),70),
                new Piece(902,side,Kind.Infantry,new(centre.X-1,centre.Y),140) { Halted=true },
                new(903,side,Kind.Infantry,new(centre.X+1,centre.Y+1),140)]
        };
        Check(Plan(last).Single(o=>o.Squad!=null) is { Squad:903, Travel:1 },"rechtzeitige freie Sicherung");
        var slow=last with { Control=[null,side.Other(),null], Captures=[default,default,default] };
        Check(Plan(slow,held:81).Count==0,"zu spät für eine vollständige Rückeroberung");
        Check(Plan(slow,held:80) is [{ Squad:903 }],"letzte mögliche Ankunft");

        var game=Stage.Create(side.Other(),1916);
        game.Add(side,Kind.Barracks,new(view.Map.Base(side).X,15),0);
        int member=view.Members(guard).First(p=>p.Kind==Kind.Infantry).Id;
        game.Order(side,[member],OrderKind.Hold);
        Check(game.Detach(side,guard,[view.Members(guard).Last(p=>p.Kind==Kind.Infantry).Id])==null,
            "freien Trupp abstellen");
        Check(game.TrainForPlatoon(side,guard,Kind.Infantry)==null,"Nachbestellung");
        BattlePlanner.Play(game,side,Difficulty.Schwer);
        var after=game.Observe(side);
        Check(after.Pending(guard,Kind.Infantry)==1 && after.Own.Single(p=>p.Id==member).CanFollowPlatoon &&
            after.Platoons.All(g=>g.Order!=null),"Posten beim Zugauftrag mitnehmen und Nachbestellung bewahren");
        BattlePlanner.Play(game,side.Other(),Difficulty.Schwer);
        Check(game.Observe(side.Other()).Platoons.All(g=>g.Order==null),"Spielerbefehle geschützt");

        var rescue=Stage.Create(side.Other(),1916);
        rescue.Add(side.Other(),Kind.Infantry,centre,0);
        for (int i=0;i<36;i++) rescue.Advance();
        var entry=rescue.Map.Zones[1].Section[0];
        rescue.Add(side,Kind.Infantry,entry with { X=entry.X-1 },0);
        BattlePlanner.Play(rescue,side,Difficulty.Schwer);
        Check(rescue.Observe(side).Own.Any(p=>p.PlatoonNumber==null && p.Duty?.Zone==1),
            "Zielwahl überschreibt freien Trupp");
        rescue.Advance();
        Check(rescue.Observe(side).Captures[1].Contested,"freie Sicherung kommt an");
    }

    private static void LastTick(Side side)
    {
        var player=side.Other();
        var b=Stage.Map.Zones[1];
        // Real movement, public capture clock and campaign scoring in one
        // simulation. Other units stay in their starting areas.
        Battle Start()
        {
            var game=Stage.Create(player,1916);
            game.Add(player,Kind.Infantry,b.Cell,0);
            for (int i=1;i<Battle.CaptureTicks;i++) game.Advance();
            Check(game.Observe(side).Captures[1].Ticks==39,"vor der Einnahme");
            return game;
        }
        void Enter(Battle game)
        {
            var entry=b.Section[0];
            var near=entry with { X=entry.X-1 };
            game.Add(side,Kind.Infantry,near,0);
            int troop=game.Observe(side).Own.Single(p=>p.Cell==near).Id;
            Check(game.Command(side,[troop],entry)==null,"Marsch auf den Graben");
        }
        var stop=Start();
        Enter(stop);
        stop.Advance();
        Check(stop.Observe(side).Captures[1].Contested && stop.Observe(side).Control[1]==null &&
            stop.Campaign!.Held==0,"Störung im 40. Takt");

        foreach (int delay in new[]{0,1})
        {
            var game=Start();
            game.Advance();
            int id=game.Observe(player).Own.Single(p=>p.Cell==b.Cell).Id;
            Check(game.Campaign!.Held==1 && game.Command(player,[id],b.Cell with { X=b.Cell.X+1 })==null,
                "Übernahme zählt mit");
            while (!game.Finished && game.Tick<119+delay) game.Advance();
            Check(!game.Observe(player).Own.Any(p=>b.Contains(p.Cell)),"B geräumt");
            var state=SerreDeadline.For(side,new() { Owner=player },game.Campaign.Held);
            Check(state.InTime(1)==(delay==0) && !state.InTime(2),"Marschfrist");
            Enter(game);
            while (!game.Finished && game.Tick<158) game.Advance();
            var view=game.Observe(side);
            var claim=view.Captures[1];
            Check(game.Campaign.Held==119 && claim.Ticks==39-delay &&
                SerreDeadline.For(side,new() { Owner=player,Capture=claim },119).InTime(1)==(delay==0),
                "Restzeit der laufenden Rückeroberung");
            game.Advance();
            Check(delay==0 ? game.Campaign.Held==0 && game.Observe(side).Control[1]==side && !game.Finished :
                game.Campaign.Held==120 && game.Campaign.Winner==player && game.Finished,"letzter Wertungstakt");
        }
    }
}
