using System.Diagnostics;
using Redoubt;

internal static class FrontChecks
{
    private static void Require(bool ok,string reason)
    {
        if (!ok) throw new Exception(reason);
    }
    private static readonly Scenario Map=Verdun.Map;
    private static Battle Quiet() => new(Map,243,BattleRules.Regular,Map.Starts.Concat([
        new Deployment(Side.Blue,new(3,81),Kind.Infantry),new(Side.Gold,new(166,5),Kind.Infantry)]));
    private static void Advance(Battle game,int steps)
    {
        for (int i=0;i<steps;i++) game.Advance();
    }

    internal static void Stress()
    {
        var game=Quiet();
        var road=Map.Board.Cells().First(c=>Map.Terrain(c)=='p');
        Cell[] targets=[road,Map.Zones[0].Cell,Verdun.Forts[0].Center];
        Console.WriteLine("minutes,shots,craters,breaches,hits,liveBytes,rss,p95ms,maxMs");
        using var process=Process.GetCurrentProcess();
        for (int block=1;block<=6;block++)
        {
            var times=new double[7200];
            for (int i=0;i<times.Length;i++)
            {
                long start=Stopwatch.GetTimestamp();
                game.ScheduleImpact(Side.Gold,targets[i%3],game.Tick+1);
                game.Advance();
                times[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Array.Sort(times);
            var v=game.Observe(Side.Blue);
            var work=v.FrontReport!.Sectors[0];
            Require(v.ShellCraters.Count==1 && v.Breaches.Count==1 && work.Damage==Condition.Ruin &&
                work.Hits==12 && game.Tick==7200*block,"Dauerbeschuss");
            long live=GC.GetTotalMemory(true);
            process.Refresh();
            Console.WriteLine(FormattableString.Invariant($"{block*30},{v.Tick},{v.ShellCraters.Count},{v.Breaches.Count},{work.Hits},{live},{process.WorkingSet64},{times[6840]:F3},{times[^1]:F3}"));
        }
    }

    private static void Supply(Side side)
    {
        var regular=new Battle(Map,244);
        Advance(regular,Battle.DeliveryTicks);
        Require(regular.Observe(side).Ammunition==Battle.MaxAmmunition,"Lieferung");
        int root=side==Side.Blue ? 6 : 4;
        var extra=new[]{root,3,side==Side.Blue ? 6 : 5,2}.Distinct()
            .Select(i=>new Deployment(side,Map.Zones[i].Cell,Kind.Infantry));
        var game=new Battle(Map,244,BattleRules.Regular,Map.Starts.Concat(extra)
            .Append(new(side.Other(),new(10,10),Kind.Infantry)),reserves:0);
        Advance(game,Map.CaptureDuration(root));
        FrontReport Report()=>game.Observe(side).FrontReport!;
        var session=new Session(()=>game,side,Difficulty.Normal);
        var legacy=new Session(()=>regular,side,Difficulty.Normal) { LegacySupplyDrafts=true };
        var gate=legacy.View.FrontReport!.Sectors.First(s=>s.Open && !s.Alternative);
        Require(legacy.BeginPlan() && legacy.Submit(new(PlayerAction.Divert,gate.Zone))==null &&
            !legacy.RouteSwitched(gate) && legacy.PlannedDepot(legacy.View.FrontReport!)==null,
            "Abgelehnte Umleitung eines alten Entwurfs überspringen");
        legacy.FinishPlan(false);
        var saved=new Session(()=>new Battle(Map,244),side,Difficulty.Normal);
        var order=saved.View.FrontReport!.Line.Alternative ? new PlayerCommand(PlayerAction.Divert,2) :
            new PlayerCommand(PlayerAction.SupportSector,3);
        Require(saved.BeginPlan() && saved.Submit(order)==null,"Nachschub vor dem Speichern planen");
        var expected=saved.PlannedDepot(saved.View.FrontReport!);
        var loaded=Session.LoadVerdun(VerdunSaveChecks.Bytes(saved),out _);
        Require(expected!=null && loaded.PlannedDepot(loaded.View.FrontReport!)==expected &&
            loaded.View.FrontReport!.Line==saved.View.FrontReport!.Line,"Aktueller und geplanter Nachschub nach dem Laden");
        loaded.FinishPlan(true);
        Require(loaded.View.FrontReport!.Line.Route==expected?.Path &&
            loaded.View.FrontReport!.Line.Delay==expected?.Delay,"Geladener Lieferweg wie geplant");
        var divert=new PlayerCommand(PlayerAction.Divert,2);
        var primary=Report().Line;
        Require(primary.Open && primary.Alternative && game.SupportSector(side,2,true)==null,"Beide Verbindungen");
        var bypass=Report().Line;
        Require(game.SupportSector(side,2,true)==null,"Hauptweg");
        var plan=new SupplyRoute(bypass.Route,bypass.Delay);
        Require(session.BeginPlan() && session.Submit(divert)==null &&
            session.PlannedRoute(primary)==plan && session.PlannedDepot(Report())==plan &&
            Report().Line.Route==primary.Route && Report().Line.Delay==primary.Delay,"Umweg nur im Entwurf");
        Require(session.Submit(divert)==null && session.PlannedRoute(primary)==null &&
            session.PlannedDepot(Report())==null,"Zweiter Wechsel stellt Hauptweg wieder her");
        session.UndoDraft();
        var depot=Report().Sectors[3];
        Require(session.PlannedRoute(primary)==plan && session.Submit(new(PlayerAction.SupportSector,3))==null &&
            session.PlannedDepot(Report())==new SupplyRoute(depot.Route,depot.Delay) &&
            session.PlannedRoute(primary)==plan,"Anderes Depot ändert nicht den vorgemerkten Weg nach C");
        session.UndoDraft();
        Require(session.PlannedDepot(Report())==plan,"Depotwahl widerrufen");
        session.UndoDraft();
        Require(session.PlannedRoute(primary)==null && session.PlannedDepot(Report())==null,"Umweg widerrufen");
        session.FinishPlan(false);
        Cell Road(Sector a,Sector b)=>a.Route.Trail.First(c=>Map.Terrain(c)=='p' && !b.Route.Trail.Contains(c));
        var first=Road(primary,bypass);
        var second=Road(bypass,primary);
        Advance(game,Battle.DeliveryTicks-3);
        game.ScheduleImpact(side.Other(),first,game.Tick+1);
        game.Advance();
        Require(Report().Arrival==null && Report().Line.Alternative &&
            session.Opportunity(session.View)?.Contains("umleiten")==true,"Umleitung möglich");
        Require(session.BeginPlan() && session.Submit(new(PlayerAction.Relieve,1,2))=="Weg gesperrt" &&
            session.Submit(divert)==null && session.SupplyError(Report().Line,PlayerAction.Relieve)==null &&
            session.Opportunity(session.View)?.Contains("Umleitung geplant")==true &&
            session.Submit(new(PlayerAction.SupportSector,2))==null &&
            session.Submit(divert)=="Kein freier Alternativweg" && session.DraftCount==2 &&
            session.PlannedRoute(Report().Line)==plan && session.PlannedDepot(Report())==plan,"Nur ein Weg frei");
        session.FinishPlan(true);
        Require(Report().Line.Detour && session.PlanFeedback==null && Report().Line.Route==plan.Path &&
            Report().Line.Delay==plan.Delay && session.PlannedRoute(Report().Line)==null &&
            session.PlannedDepot(Report())==null,"Umleitung wie geplant ausgeführt");
        int arrival=Report().Arrival!.Value;
        Require(arrival==game.Tick+42,"Zehn Sekunden Umweg");
        game.ScheduleImpact(side.Other(),second,game.Tick+1);
        game.Advance();
        Require(!Report().Line.Alternative && Report().Arrival==null && game.SupportSector(side,2,true)!=null,"Einschließung");
        string? hint=session.Opportunity(session.View);
        Require(hint!=null && hint.Contains("Beschuss") && hint.Contains("30 s") && !hint.Contains("umleiten") &&
            session.BeginPlan() && session.Submit(divert)=="Kein freier Alternativweg" &&
            session.Submit(new(PlayerAction.SupportSector,2))=="Weg gesperrt" && session.DraftCount==0 &&
            session.PlannedRoute(Report().Line)==null && session.PlannedDepot(Report())==null,
            "Beide Wege gesperrt · "+hint);
        session.FinishPlan(false);
        Advance(game,Battle.DeliveryTicks-1);
        Require(session.Opportunity(session.View)?.Contains("umleiten")==true,"Hauptweg anbieten");
        Require(Report().Arrival==null && Report().Line.Alternative,"Nur Hauptweg wieder frei");
        Require(session.BeginPlan() && session.Submit(divert)==null &&
            session.PlannedRoute(Report().Line)==new SupplyRoute(primary.Route,primary.Delay),"Rückweg zum Hauptweg");
        session.FinishPlan(false);
        Require(session.PlannedRoute(Report().Line)==null && Report().Line.Detour,"Rückweg verworfen");
        game.Advance();
        Require(Report().Arrival==game.Tick+Battle.DeliveryTicks+40,"Genau eine Nachlieferung");
        int sent=game.Tick;
        Require(game.SupportSector(side,2,true)==null && Report().Arrival==sent+Battle.DeliveryTicks,"Umladung");
        var work=Verdun.Forts.Single(w=>w.Zone==root);
        for (int i=0;i<12;i++) game.ScheduleImpact(side.Other(),work.Center,game.Tick+1);
        game.Advance();
        Require(Report().Sectors[root] is {Damage:Condition.Ruin,Protection:0} &&
            Report().Line.Open && Report().Arrival==sent+Battle.DeliveryTicks+40,"Ruinenweg");
        Require(session.BeginPlan() && session.Submit(divert)==null &&
            session.PlannedRoute(Report().Line)?.Delay==(side==Side.Blue ? 80 : 40),
            "Nur der blaue Umweg führt ebenfalls durch die Ruine");
        var ruined=session.PlannedRoute(Report().Line);
        session.FinishPlan(true);
        Require(ruined==new SupplyRoute(Report().Line.Route,Report().Line.Delay),"Ruinenzuschlag wie geplant");
    }

    private static void Battery(Side side)
    {
        var game=new Battle(Map,244);
        BattleView View()=>game.Observe(side);
        var guns=View().Batteries.Single().Guns;
        var aim=side==Side.Blue ? new Cell(68,78) : new Cell(61,23);
        game.Order(side,guns.Select(g=>g.Id),OrderKind.Barrage,point:aim);
        var road=View().FrontReport!.Line.Route.Trail.First(c=>Map.Terrain(c)=='p' &&
            guns.All(g=>!g.Cell.Within(c,4)));
        game.ScheduleImpact(side.Other(),road,Battle.DeliveryTicks-1);
        Advance(game,Battle.DeliveryTicks);
        Require(View().DeliveryBlocked && View().Ammunition==0 && View().Batteries.Single().Fire!=null,
            "Auftrag wartet auf Munition");
        Advance(game,Battle.DeliveryTicks-1);
        Require(View().Ammunition==View().AmmunitionDelivery,"Einmalige Munitionslieferung");
        game.Advance();
        Require(View().Ammunition==View().AmmunitionDelivery-Kind.Field.Info().AmmunitionCost,
            "Genau ein Geschütz setzt ein");
    }

    private static void RecaptureSupply(Side side)
    {
        int root=side==Side.Blue ? Verdun.Souville : Verdun.Douaumont;
        var gate=Map.Zones[root];
        var game=new Battle(Map,244,BattleRules.Regular,Map.Starts.Concat([
            new Deployment(Side.Blue,new(12,75),Kind.Infantry),
            new Deployment(Side.Gold,new(14,8),Kind.Infantry)]),reserves:0);
        foreach (var owner in new[]{side,side.Other(),side})
        {
            game.Add(owner,Kind.Infantry,gate.Cell,game.Tick);
            Advance(game,Map.CaptureDuration(root));
            var v=game.Observe(side);
            Require(v.Control[root]==owner && v.FrontReport!.Line.Open==(side==owner) &&
                v.VerdunStatus!.Access==(side==owner),"Rückwärtiger Zugang");
            if (owner!=side) Require(v.FrontReport!.Line.Closure(v.Tick)==$"Zugang {(char)('A'+root)} sichern",
                "Verlorenen Zugang statt Wartezeit nennen");
            var soldier=game.Observe(owner).Own.Single(p=>gate.Contains(p.Cell));
            var destination=new Cell(owner==side ? 80 : 110,side==Side.Blue ? 73 : 17);
            Require(game.Command(owner,[soldier.Id],destination)==null,"Fort räumen");
            Advance(game,130);
        }
    }

    private static void Replacements(Side side)
    {
        var game=new Battle(Map,244);
        int root=side==Side.Blue ? 6 : 4;
        var gate=Map.Zones[root];
        var safe=gate.Section[0];
        var exposed=gate.Section[^1];
        game.Add(side,Kind.Infantry,safe,0);
        game.Add(side,Kind.Infantry,exposed,0,health:1);
        Require(game.Enlist(side,game.Observe(side).Own.Where(p=>gate.Contains(p.Cell)).Select(p=>p.Id))==null,
            "Wachzug");
        game.ScheduleImpact(side.Other(),exposed,1);
        game.Advance();
        var v=game.Observe(side);
        Require(v.VerdunStatus!.Losses==1 && v.Members(5).Count()==1,"Verlust");
        Require(game.Relieve(side,2,5)==null && game.Relieve(side,2,4)!=null,"Nur eine Ablösung");
        Advance(game,Battle.WaveInterval-1);
        v=game.Observe(side);
        Require(v.Members(5).Count()==2 && v.Platoons.Any(g=>g.Order?.Zone==2 && v.Members(g.Number).Count()==5)
            && v.FrontReport is {Dispatch:null,Relief:null} && v.VerdunStatus!.Reserves==Battle.InitialReserves-6,
            "Fehlstelle und Entsatz");
        Require(game.DirectPlatoon(side,5,Mission.Capture,zone:1)==null,"Erneuter Einsatz");
        Require(game.Relieve(side,2,5)==null && game.CancelRelief(side)==null &&
            game.Observe(side).VerdunStatus!.Reserves==Battle.InitialReserves-6,"Ablösung abgebrochen");
    }

    private static void Counterattack(Side first)
    {
        var gate=Map.Zones[0];
        var game=new Battle(Map,243,BattleRules.Regular,Map.Starts.Concat([
            new Deployment(Side.Blue,new(12,75),Kind.Infantry),
            new Deployment(Side.Gold,new(14,8),Kind.Infantry)]),reserves:0);
        foreach (var owner in new[]{first,first.Other(),first})
        {
            game.Add(owner,Kind.Infantry,gate.Cell,game.Tick);
            Advance(game,Battle.CaptureTicks);
            var view=game.Observe(owner);
            Require(view.Control[0]==owner && view.FrontReport!.Sectors[0].Guard==1,"Besetzt");
            var soldier=view.Own.Single(p=>gate.Contains(p.Cell));
            var away=owner==Side.Blue ? new Cell(21,77) : new Cell(39,45);
            Require(game.Command(owner,[soldier.Id],away)==null,"Räumen");
            Advance(game,120);
            Require(game.Observe(owner).FrontReport!.Sectors[0].Guard==0,"Zugang geräumt");
        }
    }

    private static void Tactics(Side side)
    {
        var game=new Battle(Map,247);
        var v=game.Observe(side);
        var rival=game.Observe(side.Other());
        var staff=new VerdunPlan();
        var own=Enumerable.Repeat<Side?>(side,7).ToArray();
        Piece[] At(int z)=>rival.Members(1).Select(p=>p with {Cell=Map.Zones[z].Cell}).ToArray();
        var attack=v with {Control=own,Tick=120,Contacts=At(0)};
        var left=staff.Evaluate(attack,Difficulty.Normal);
        Require(left.Orders[0] is {Zone:0,Reason:"Angriff abfangen"},"Angriff");
        var feint=staff.Evaluate(attack with {Tick=126,Contacts=At(3)},Difficulty.Normal);
        Require(left==feint,"Keine hektische Reaktion");
        var flank=staff.Evaluate(attack with {Tick=240,Contacts=At(3)},Difficulty.Normal);
        Require(flank.Orders[0].Zone==3 && flank.Sightings.All(s=>s.Seen==240),"Flankenwechsel");
        var front=v.FrontReport!;
        var cut=front.Line with {Open=false};
        var isolated=staff.Evaluate(attack with {Tick=450,Contacts=[],
            FrontReport=front with {Sectors=front.Sectors.SetItem(2,cut)}},Difficulty.Normal);
        Require(isolated.Sightings.Length==0 && isolated.Orders[0].Reason=="Nachschub sichern","Entsatz");
        own[2]=side.Other();
        var late=staff.Evaluate(attack with {Tick=15000,Contacts=[],
            FrontReport=front with {Sectors=front.Sectors.SetItem(2,front.Line with {Changed=14990,Message="Verloren"})}},
            Difficulty.Normal);
        Require(late.Orders[0] is {Zone:2,Reason:"Gegenangriff"},"Später Durchbruch");
        var hidden=new Battle(Map,247);
        hidden.DirectPlatoon(side.Other(),2,Mission.Capture,zone:6);
        hidden.Add(side.Other(),Kind.Infantry,new(10,10),0);
        static string Decision(BattleView seen)=>System.Text.Json.JsonSerializer.Serialize(
            new VerdunPlan().Evaluate(seen with {Tick=120},Difficulty.Normal));
        Require(Decision(v)==Decision(hidden.Observe(side)),"Verdeckte Befehle und Kräfte");
    }

    internal static void Trial()
    {
        var game=new Battle(Map,247);
        Console.WriteLine("seconds,side,idle,rebuffs,contacts,orders");
        while (!game.Finished && game.Tick<=1200)
        {
            foreach (var side in Enum.GetValues<Side>())
            {
                BattlePlanner.Play(game,side,Difficulty.Normal);
                if (game.Tick%40!=0) continue;
                var turn=game.Observe(side);
                var a=turn.Assessment!;
                Require(turn.Platoons.Where(g=>g.Leader!=null).All(g=>g.Identity==turn.FrontReport!.Relief ||
                    a.Orders.Any(o=>o.Identity==g.Identity)),"Zug ohne Weg");
                string orders=string.Join(" | ",a.Orders.Select(o=>$"{o.Identity}→{(char)('A'+o.Zone)} {o.Reason} ({o.Travel})"));
                Console.WriteLine($"{game.Tick/4},{side},{a.Idle},{a.Rebuffs},{a.Sightings.Length},{orders}");
            }
            game.Advance();
        }
    }

    internal static void Run()
    {
        var game=Quiet();
        foreach (var c in Map.Board.Trenches)
            Require(Map.Board.Route(c,Map.Zones[2].Cell)!=null,"Abgetrennter Graben "+c);
        var old=game.Observe(Side.Blue);
        var road=old.FrontReport!.Line.Route.Trail.First(c=>Map.Terrain(c)=='p');
        var gate=Map.Zones[0].Cell;
        var center=Verdun.Forts[0].Center;
        var exit=Board.Cardinal(road).First(c=>Map.Board.Open(c) && !Map.Board.Trenches.Contains(c));
        game.ScheduleImpact(Side.Gold,road,1);
        game.ScheduleImpact(Side.Gold,gate,1);
        Advance(game,1);
        var changed=game.Observe(Side.Blue);
        Require(!old.Cover(road) && changed.Cover(road) && old.Cover(gate) && !changed.Cover(gate) &&
            changed.TravelTicks(road,exit)>old.TravelTicks(road,exit) && old.Board!=changed.Board &&
            changed.Board.Exit(gate,changed.Breaches),"Deckung und Wegkosten");
        for (int i=0;i<16;i++) game.ScheduleImpact(Side.Blue,center,game.Tick+1);
        Advance(game,1);
        var ruin=game.Observe(Side.Blue);
        Require(!old.Board.RuinedWorks.Contains(center) && ruin.Board.RuinedWorks.Contains(center) &&
            ruin.FrontReport!.Sectors[0] is {Damage:Condition.Ruin,Protection:0,Hits:12},"Ruine");
        var west=center with {X=center.X-3};
        var east=center with {X=center.X+3};
        Require(!new HollowSight(Map,old.Board).Clear(west,east) &&
            new HollowSight(Map,ruin.Board).Clear(west,east),"Sicht über Schutt");
        foreach (var side in Enum.GetValues<Side>())
        {
            Supply(side);
            Battery(side);
            Replacements(side);
            RecaptureSupply(side);
            Counterattack(side);
            Tactics(side);
        }
        Console.WriteLine("VERDUN FRONT OK");
    }
}
