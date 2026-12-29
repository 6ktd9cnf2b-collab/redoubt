using Redoubt;

internal static class NimyChecks
{
    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidOperationException("Nimy · "+detail);
    }

    private static Session Fixture(Side side,params Deployment[] units)
    {
        var map=Nimy.Map;
        var battle=new Battle(map,1914,BattleRules.FreePractice,map.Starts.Concat(units));
        battle.SetAutonomy(side,Autonomy.Manual);
        battle.SetAutonomy(side.Other(),Autonomy.Manual);
        return new(()=>battle,side,Difficulty.Normal);
    }

    private static void Advance(Session game,int ticks)
    {
        for (int i=0;i<ticks;i++) game.Step();
    }

    private static PlayerCommand Job(BridgeAction action,int index,params int[] ids) =>
        new(PlayerAction.Bridge,(int)action,index,ids);

    public static void Run()
    {
        Check(Nimy.Map.IsNimy && Nimy.Map.FixedRoster && Nimy.Map.Zones.Count==4,"Kartenprofil");
        Check(Nimy.Map.Board.Cells().Count(c=>Nimy.Map.Terrain(c)=='W')==5*(Nimy.Width-5),"Kanalbreite");
        foreach (var side in Enum.GetValues<Side>())
        {
            Orders(side);
            Passage(side);
            Fog(side);
            Recheck(side);
            Rivals(side);
            ConcurrentWork(side);
        }
        var escape=new Session(()=>CampaignMission.NimyChapters[2].Create(Side.Blue,1914),Side.Blue,Difficulty.Leicht);
        var before=escape.View;
        var log=new FieldLog();
        log.Record(before);
        int survivor=before.Column!.First().Key;
        log.Record(before with { Tick=1, Own=[..before.Own.Where(p=>p.Id!=survivor)], MonsArrivals=1 });
        Check(log.Moments.Last().Event.Contains("In Mons") && !log.Moments.Last().Event.Contains("Ausfall"),
            "Gerettete Trupps sind kein Verlust");
        Console.WriteLine("NIMY OK · Sicht, Brücken, Plan und Wegfindung für beide Seiten");
    }

    private static void Orders(Side side)
    {
        var at=Nimy.Bank(2,side);
        var game=Fixture(side,new(side,at,Kind.Pioneer),new(side,at with { X=58 },Kind.Infantry),
            new(side,Nimy.Bank(0,side),Kind.Pioneer),new(side.Other(),new(10,8),Kind.Pioneer));
        var before=game.View;
        int crew=before.Own.First(p=>p.Kind==Kind.Pioneer).Id;
        int foot=before.Own.Single(p=>p.Kind==Kind.Infantry).Id;
        int enemy=game.Match.Observe(side.Other()).Own.Single(p=>p.Kind==Kind.Pioneer).Id;
        int spare=before.Own.Last(p=>p.Kind==Kind.Pioneer).Id;
        Check(!before.Board.Open(new(60,21)) && !before.Bridges[2].Open &&
            before.Board.Route(at,Nimy.Bank(2,side.Other())) is { Length:>35 },"Umweg um die Drehbrücke");
        Check(!before.Board.Open(new(0,21)) && !before.Board.Open(new(75,21)) &&
            before.Houses.Values.All(h=>h==Buildings.HouseHealth),"Kein Umgehen über Rand oder Ruinen");
        foreach (var bad in new[]{Job(BridgeAction.Open,2,foot),Job(BridgeAction.Open,2,enemy,crew),
            Job(BridgeAction.Close,1,crew),Job(BridgeAction.Open,0,crew),Job(BridgeAction.Open,3,crew),
            Job((BridgeAction)77,2,crew),Job(BridgeAction.Detonate,2,crew),Job(BridgeAction.Repair,2,crew)})
            Check(game.Submit(bad)!=null && game.View.Own.All(p=>p.Assignment==null),"Ablehnung "+bad);
        Check(game.BeginPlan(),"Plan beginnen");
        var open=Job(BridgeAction.Open,2,foot,crew,spare);
        Check(game.Submit(open)==null && game.DraftCount==1,"Mischgruppe");
        game.Select([crew],false);
        Check(game.PlannedBridge(2)==BridgeAction.Open && game.Waypoints.Single()==at &&
            game.Submit(Job(BridgeAction.Open,2,spare))!=null,"Arbeitsplatz und genau ein Auftrag pro Brücke");
        game.UndoDraft();
        Check(game.PlannedBridge(2)==null && !game.Waypoints.Any() && game.Submit(open)==null,"Plan korrigieren");
        game.Select([spare],false);
        game.FinishPlan(true);
        var work=game.View;
        Check(work.Own.Single(p=>p.Assignment is BridgeWork).Id==crew &&
            !work.Bridges[2].Open,"Erreichbarer Pionier bleibt Empfänger");
        int duration=BridgeWork.Duration(BridgeAction.Open);
        Advance(game,duration/2);
        Check(game.View.Bridges[2].OpenFraction==.5f && game.View.Board==before.Board,"Animation vor Öffnung");
        Check(game.Match.Command(side,[crew],null)==null,"Halt");
        Advance(game,duration);
        Check(!game.View.Bridges[2].Open && game.View.Bridges[2].Work==null,"Abbruch");
        Check(game.Submit(open)==null,"Drehbrücke öffnen");
        Advance(game,duration);
        var after=game.View;
        Check(after.Bridges[2].Open && after.Board.Route(at,Nimy.Bank(2,side.Other()))?.Length==6 &&
            !before.Board.Open(new(60,21)) && !before.Bridges[2].Open,"Öffnung und unveränderte alte Sicht");
        Check(game.Submit(Job(BridgeAction.Close,2,crew))==null,"Drehbrücke sperren");
        Advance(game,BridgeWork.Duration(BridgeAction.Close));
        Check(!game.View.Bridges[2].Open && after.Board.Open(new(60,21)),"Sperrung");
        Advance(game,8);
        Check(game.View.Bridges[2].OpenFraction==0,"Drehbewegung endet");
        var remote=game.View.Own.Single(p=>p.Id==spare);
        Check(game.Submit(Job(BridgeAction.Prepare,1,remote.Id))==null &&
            game.View.Own.Single(p=>p.Id==spare).Target!=null,"Anmarsch");
        Advance(game,160);
        Check(game.View.Bridges[1].Prepared,"Ladung nach Anmarsch");
        Check(game.Submit(Job(BridgeAction.Disarm,1,spare))==null,"Ladung entfernen");
        Advance(game,BridgeWork.Duration(BridgeAction.Disarm));
        Check(!game.View.Bridges[1].Prepared,"Entschärfen");
    }

    private static void Passage(Side side)
    {
        var game=Fixture(side,new(side,Nimy.Bank(1,side),Kind.Pioneer),new(side,new(37,21),Kind.Infantry));
        var p=game.View.Own.Single(p=>p.Kind==Kind.Pioneer);
        var traveler=game.View.Own.Single(p=>p.Kind==Kind.Infantry);
        void Do(BridgeAction action)
        {
            Check(game.Submit(Job(action,1,p.Id))==null,action.ToString());
            Advance(game,BridgeWork.Duration(action));
        }
        Do(BridgeAction.Prepare);
        Check(game.View.Bridges[1].Charge==side,"Ladungsseite");
        Do(BridgeAction.Detonate);
        Check(game.View.Bridges[1] is { Open:true, Waiting:true } && game.View.Board.Open(traveler.Cell),"Kein Einsturz unter Trupps");
        Check(game.Match.Command(side,[traveler.Id],Nimy.Bank(1,side.Other()))==null,"Deck verlassen");
        Advance(game,16);
        Check(game.View.Bridges[1].Destroyed && !game.View.Bridges[1].Open &&
            !game.View.Board.Open(new(38,19)) && !game.View.Board.Open(new(37,23)) &&
            game.View.Explosions.Any() && game.View.Own.All(q=>game.View.Board.Open(q.Cell)),"Sprengung");
        Check(game.History.Moments.Any(m=>m.Bridges[1].Destroyed && m.Event.Contains("Zerstört")) &&
            game.History.Moments[0].Bridges[1].Open,"Rückblick behält den damaligen Übergang");
        Check(game.Submit(Job(BridgeAction.Close,0,p.Id))!=null,"Letzter Übergang geschützt");
        Do(BridgeAction.Repair);
        Check(game.View.Bridges[1] is { Open:true, Destroyed:false, Prepared:false } &&
            game.View.Board.Open(new(38,23)),"Behelfsübergang");
    }

    private static void Recheck(Side side)
    {
        var game=Fixture(side,new(side,Nimy.Bank(1,side),Kind.Pioneer),new(side,Nimy.Bank(0,side),Kind.Pioneer));
        int rail=game.View.Own.First(p=>p.Kind==Kind.Pioneer).Id,gate=rail+1;
        Check(game.Submit(Job(BridgeAction.Prepare,1,rail))==null,"B vorbereiten");
        Advance(game,24);
        Check(game.Submit(Job(BridgeAction.Close,0,gate))==null,"A sperren");
        Advance(game,8);
        Check(game.Submit(Job(BridgeAction.Detonate,1,rail))==null,"B zünden");
        Advance(game,8);
        Check(game.View.Bridges.Count(b=>b.Open)==1 && game.View.Own.All(p=>p.Assignment is not BridgeWork),
            "Gleichzeitige Eingriffe sperren nicht alle Wege");
        Check(game.View.Board.Route(new(12,18),new(60,25))!=null,"Passierbare Nord-Süd-Route");
    }

    private static void ConcurrentWork(Side side)
    {
        foreach (int delay in new[]{4,12})
        {
            var other=side.Other();
            var game=Fixture(side,new(side,Nimy.Bank(2,side),Kind.Pioneer),
                new(other,Nimy.Bank(2,other),Kind.Pioneer));
            var here=game.View.Own.Single(p=>p.Kind==Kind.Pioneer);
            var there=game.Match.Observe(other).Own.Single(p=>p.Kind==Kind.Pioneer);
            Check(game.Submit(Job(BridgeAction.Prepare,2,here.Id))==null,"C vorbereiten");
            Advance(game,delay);
            Check(game.Match.WorkBridge(other,there.Id,2,BridgeAction.Open),"C gleichzeitig vom Gegenufer öffnen");
            Advance(game,8);
            var local=game.View.Bridges[2];
            var remote=game.Match.Observe(other).Bridges[2];
            Check(local.OpenFraction==.5f && remote.OpenFraction==.5f && local.Work==BridgeAction.Prepare &&
                local.Remaining==16-delay && remote.Work==BridgeAction.Open && remote.Remaining==8,
                "Gleiche Drehbewegung und eigener Fortschritt an beiden Ufern");
            Advance(game,12);
            Check(game.View.Bridges[2] is { Open:true, Prepared:true, Work:null },"Beide Arbeiten abgeschlossen");
        }
    }

    private static void Rivals(Side side)
    {
        var opponent=side.Other();
        var game=Fixture(side,new(side,Nimy.Bank(0,side),Kind.Pioneer),
            new(opponent,Nimy.Bank(0,opponent),Kind.Pioneer));
        int crew=game.View.Own.Single(p=>p.Kind==Kind.Pioneer).Id;
        BattleView Rival() => game.Match.Observe(opponent);
        int enemy=Rival().Own.Single(p=>p.Kind==Kind.Pioneer).Id;
        Check(!game.Match.WorkBridge(side,enemy,0,BridgeAction.Prepare),"Fremden Pionier ablehnen");
        Check(game.Submit(Job(BridgeAction.Prepare,0,crew))==null &&
            game.Submit(Job(BridgeAction.Prepare,0,crew))!=null,"Doppelauftrag ablehnen");
        Advance(game,12);
        Check(game.View.Bridges[0].Progress==.5f && Rival().Bridges[0].Work==null &&
            Rival().Contacts.All(p=>p.Id!=crew),"Verdeckte Vorbereitung");
        Advance(game,12);
        Check(Rival().Bridges[0].Charge==side &&
            !game.Match.WorkBridge(opponent,enemy,0,BridgeAction.Detonate),"Ladung sichtbar, Zünder beim Besitzer");
        Check(game.Match.WorkBridge(opponent,enemy,0,BridgeAction.Disarm),"Gegner entschärft");
        Advance(game,6);
        Check(game.Submit(Job(BridgeAction.Detonate,0,crew))==null,"Zünder nach Entschärfungsbeginn");
        Advance(game,8);
        Check(game.View.Bridges[0] is { Open:true, Prepared:false, Work:null } &&
            game.View.Own.All(p=>p.Assignment==null),"Entschärfen vor der Zündung");
        Check(game.Submit(Job(BridgeAction.Close,0,crew))==null,"Schleuse schließen");
        Advance(game,16);
        Check(!Rival().Bridges[0].Open && !Rival().Board.Open(new(12,21)),"Gemeinsamer Brückenzustand");
        Check(game.Match.WorkBridge(opponent,enemy,0,BridgeAction.Open),"Öffnen vom Gegenufer");
        Advance(game,8);
        Check(game.View.Bridges[0].OpenFraction==.5f && !game.View.Bridges[0].Open,
            "Bewegung vom anderen Ufer sichtbar");
        Advance(game,8);
        Check(game.View.Board.Open(new(12,21)),"Gegenseite hat geöffnet");
    }

    private static void Fog(Side side)
    {
        var game=Fixture(side,new(side,new(36,8),Kind.Infantry),new(side.Other(),new(40,8),Kind.Infantry));
        var start=game.View;
        Check(!Battle.GrenadeReady(start.Map,start.Own.Single(p=>p.Kind==Kind.Infantry),0),"Keine automatischen Handgranaten");
        Check(start.Mist==1 && start.Contacts.All(p=>p.Kind!=Kind.Infantry),"Dunst");
        Advance(game,81);
        Check(game.View.Mist<1 && game.View.Contacts.Any(p=>p.Kind==Kind.Infantry),"Aufklaren");
        Advance(game,160);
        Check(game.View.Mist==0 && start.Mist==1 && start.Own.Last().Sight==3 && game.View.Own.Last().Sight==5,
            "Klare Sicht ohne rückwirkende Änderung");
    }
}
