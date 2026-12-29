using Redoubt;

internal static partial class PlatoonChecks
{
    private static void AnchorLoss()
    {
        foreach (var side in new[]{Blue,Gold})
        foreach (var level in Enum.GetValues<Autonomy>())
        foreach (var job in new[]{ Mission.Position,Mission.Capture,Mission.Retreat })
        {
            var game=Field();
            game.SetAutonomy(side,level);
            var session=new Session(()=>game,side,Difficulty.Normal);
            int a=Add(game,Kind.Infantry,new(11,4),side,1);
            int b=Add(game,Kind.Infantry,new(11,1),side,60);
            int c=Add(game,Kind.Infantry,new(12,1),side,60);
            Require(game.Enlist(side,[a,b,c])==null,"Zug bilden");
            Require(session.View.Platoons.Single().Leader==a,"Bezugstrupp vor dem Ausfall");
            Require(game.SetTactic(side,1,MarchTactic.Closed)==null,"Geschlossener Zug");
            var identity=session.View.Platoons.Single().Identity;
            Require(game.DirectPlatoon(side,1,job,new(16,3),zone:0)==null,"Auftrag vor Verlust");
            game.Order(side,[c],OrderKind.Stop);
            session.Select([a,b,c],false);
            session.Command(new(20,3),append:true);
            Add(game,Kind.Nest,new(11,5),side.Other());
            game.Advance();
            var group=session.View.Platoons.Single();
            Require(game.Tick==1 && group.Identity==identity && group.Leader==b && group.Order?.Task==job &&
                group.Tactic==MarchTactic.Closed && group.Strength.Length==3 && !session.View.Members(1).Any(p=>p.Id==a) &&
                session.View.Own.Single(p=>p.Id==c) is { Halted:true,Cell:{ X:12,Y:1 } } &&
                session.Waypoints.SequenceEqual([new Cell(20,3)]) && group.Status(session.View)!="Sammeln",
                $"Auftrag nach Verlust · {side} · {level} · {job}");
            Require(game.DirectPlatoon(side,1,Mission.Hold)==null,"Sofort befehlsfähig");
            session.Step();
            Require(session.View.Platoons.Single() is { Tactic:MarchTactic.Closed,Order.Task:Mission.Position } nextOrder &&
                nextOrder.Order.Goal==new Cell(20,3) && nextOrder.Identity==identity && !session.Waypoints.Any() &&
                session.View.Members(1).All(p=>!p.Halted),"Folgeauftrag nach Verlust");
            session.Command(new(21,3),append:true);
            game.Disband(side,1);
            int d=Add(game,Kind.Infantry,new(14,1),side);
            game.Enlist(side,[d,b,c]);
            session.Step();
            Require(session.View.Platoons.Single() is { Number:1, Order:null } next && next.Identity!=identity,
                "Alte Folge nicht auf neue Zugnummer übertragen");
        }
    }

    private static void MixedRoutes()
    {
        var battle=Field();
        var session=new Session(()=>battle,Blue,Difficulty.Normal);
        int foot=Add(battle,Kind.Infantry,new(5,5));
        int gun=Add(battle,Kind.Field,new(5,9));
        Add(battle,Kind.Airfield,new(4,13));
        int plane=Add(battle,Kind.Biplane,new(4,13));
        Cell first=new(7,9),second=new(9,9),flight=new(20,12);
        session.Select([gun],false);
        session.Command(first);
        session.Select([foot,gun],false);
        session.Command(second,append:true);
        session.Select([foot,plane],false);
        session.Command(flight,append:true);
        session.BeginPlan();
        session.RetreatAll();
        session.Select([foot],false);
        Require(!session.Waypoints.Any(),"Rückzugsentwurf löst Fußwege ab");
        session.UndoDraft();
        Require(session.Waypoints.SequenceEqual([second,flight]),"Zurück erhält die gemischten Folgen");
        session.RetreatAll();
        session.FinishPlan(true);
        session.Select([gun,plane],false);
        Require(session.Waypoints.SequenceEqual([second,flight]),"Verlegung und Flugziel bleiben erhalten");
        var waiting=session.FollowupPreview.ToArray();
        Require(waiting[0].Reason.Contains("Verlegung") && waiting[1].Reason=="Bereit",
            "Unabhängiger Flug darf starten, während das Geschütz verlegt");
        session.Step();
        Require(session.View.Own.Single(p=>p.Id==plane).Target==flight,"Flugziel nach Gesamtrückzug");
        for (int tick=0;tick<80 && session.View.Own.Single(p=>p.Id==gun).Cell!=second;tick++) session.Step();
        Require(session.View.Own.Single(p=>p.Id==gun).Cell==second,"Zweite Verlegung nach Gesamtrückzug");

        int extra=Add(battle,Kind.Infantry,new(12,14));
        session.Select([foot,extra],false);
        session.BeginPlan();
        session.Order(session.Selection,OrderKind.Advance,point:first);
        session.Order([extra],OrderKind.Advance,point:second);
        Require(session.Waypoints.SequenceEqual([first,second]),"Teilweiser Ersatz erhält den ersten Empfänger");
        session.Select([extra],false);
        Require(session.Waypoints.SequenceEqual([second]),"Teilweiser Ersatz zeigt nur das neue Ziel");
        session.FinishPlan(false);
    }

    private static void SharedWaypoints(Side side)
    {
        var battle=Field();
        int a=Add(battle,Kind.Infantry,new(5,5),side);
        int b=Add(battle,Kind.Infantry,new(6,5),side);
        int other=Add(battle,Kind.Infantry,new(5,10),side);
        var s=new Session(()=>battle,side,Difficulty.Normal);
        Require(battle.Enlist(side,[a,b])==null,"Gemeinsamer Weg für Zug und freien Trupp");
        Cell goal=new(15,9);
        s.Select([a,b,other],false);
        s.Command(goal,append:true);
        s.Order([a,b],OrderKind.Hold);
        s.Select([other],false);
        Require(s.Waypoints.SequenceEqual([goal]),"Nur der Zug hat einen Gegenbefehl erhalten");
        s.Step();
        Require(s.View.Own.Single(p=>p.Id==other).Target==goal && s.View.Platoons.Single().Order?.Task==Mission.Hold,
            "Freier Trupp führt den gemeinsamen Wegpunkt allein aus");

        s.Order([other],OrderKind.Stop);
        s.Release();
        Require(battle.Enlist(side,[other])==null,"Zweiter Zug");
        s.Order([a,b],OrderKind.Advance,point:new(9,5));
        s.Select([a,b,other],false);
        s.Command(goal,append:true);
        Require(s.Submit(new(PlayerAction.Disband,2))==null && battle.Enlist(side,[other])==null,"Zugnummer neu vergeben");
        s.Select([a,b],false);
        s.Step();
        Require(s.Waypoints.SequenceEqual([goal]) && s.View.Platoons[0].Order?.Goal==new Cell(9,5),
            "Verbleibender Zug schließt seinen ersten Marsch ab");
        for (int i=0;i<60 && s.Waypoints.Any();i++) s.Step();
        Require(s.View.Platoons[0].Order?.Goal==goal && s.View.Platoons[1].Order==null,
            "Gemeinsamer Wegpunkt bleibt nur beim ursprünglichen Zug");
    }

    private static void PatrolAndWaypoints(Side side)
    {
        var battle=Field();
        int guide=Add(battle,Kind.Infantry,new(5,5),side);
        int scout=Add(battle,Kind.Infantry,new(5,6),side);
        var s=new Session(()=>battle,side,Difficulty.Normal);
        Require(battle.Enlist(side,[guide,scout])==null,"Zug mit Patrouille");
        Require(s.BeginPlan(),"Einzelpatrouille im Entwurf");
        s.Order([scout],OrderKind.Patrol,point:new(5,6),end:new(5,9));
        s.Order([scout],OrderKind.Hold,append:true);
        s.Select([guide,scout],false);
        Cell first=new(9,5),second=new(14,5);
        s.Command(first,append:true);
        s.Command(second,append:true);
        var draft=s.FollowupPreview.ToArray();
        Require(draft is [{ Point:null },{ Number:3 },{ Number:4 }] &&
            draft[0].Reason.Contains("Patrouille") && draft[1].Reason=="Bereit" &&
            draft[2].Reason.Contains("Ziel 3") && s.View.Members(1).All(p=>p.Assignment==null),
            "Geplante Einzelpatrouille bindet nur den eigenen Trupp");
        s.FinishPlan(true);
        var queue=s.FollowupPreview.ToArray();
        Require(queue is [{ Point:null },{ Number:1 },{ Number:2 }] &&
            queue[0].Reason.Contains("Patrouille") && queue[1].Reason=="Bereit" &&
            queue[2].Reason.Contains("Ziel 1"),"Einzelpatrouille und gemeinsame Wegpunkte trennen");
        s.Step();
        Require(s.View.Platoons.Single().Order?.Goal==first && s.Waypoints.SequenceEqual([second]),
            "Persönliche Folge blockiert den ersten Wegpunkt des Zugs");
        for (int i=0;i<60 && s.Waypoints.Any();i++) s.Step();
        Require(s.View.Platoons.Single().Order?.Goal==second &&
            s.View.Own.Single(p=>p.Id==scout).Assignment?.Kind==OrderKind.Patrol,
            "Der Zug marschiert weiter, die persönliche Patrouille läuft parallel");
    }

    private static void FollowupReasons(Side side)
    {
        var battle=Field();
        int foot=Add(battle,Kind.Infantry,new(5,5),side);
        int gun=Add(battle,Kind.Field,new(5,9),side);
        var s=new Session(()=>battle,side,Difficulty.Normal);
        s.Select([gun],false);
        s.Command(new(9,9));
        s.Select([foot,gun],false);
        s.Command(new(12,9),append:true);
        s.Select([foot],false);
        Require(s.FollowupPreview.Single().Reason.Contains("Verlegung"),"Gemischtes Ziel wartet trotz Auswahlwechsel");
        s.BeginPlan();
        s.Order([foot],OrderKind.Patrol,point:new(6,5),end:new(6,8));
        s.Command(new(15,9),append:true);
        Require(s.FollowupPreview.Single() is { Number:3 } p && p.Reason.Contains("Patrouille"),
            "Endlose Patrouille schon im Entwurf erkennen");
        s.UndoDraft();
        Require(!s.FollowupPreview.Any(),"Rücknahme entfernt die Meldung");
        s.Command(new(15,9),append:true);
        s.FinishPlan(true);
        Require(s.FollowupPreview.Single() is { Number:1 } active && active.Reason.Contains("Patrouille"),
            "Patrouille vor persönlichem Folgeauftrag");
        s.Select([gun],false);
        Require(s.FollowupPreview.Single().Reason.Contains("Verlegung"),"Verlegung der Batterie");
        s.Select([foot],false);
        s.Command(new(6,6));
        Require(!s.FollowupPreview.Any(),"Direktbefehl entfernt den Wartegrund");
    }

    private static void MixedMarch(Side side)
    {
        for (int groups=0;groups<=2;groups++)
        {
            var battle=Field();
            var run=new Session(()=>battle,side,Difficulty.Normal);
            int foot=Add(battle,Kind.Infantry,new(6,3),side);
            int gun=Add(battle,Kind.Field,new(12,8),side);
            var ids=new List<int>{foot,gun};
            if (groups>0) Require(battle.Enlist(side,[foot])==null,"Zug mit begleitendem Geschütz");
            if (groups==2)
            {
                int second=Add(battle,Kind.Infantry,new(12,4),side);
                Require(battle.Enlist(side,[second])==null,"Zweiter Zug vor dem Geschütz");
                ids.Add(second);
            }
            Cell first=new(12,9), last=new(20,9);
            run.Select(ids,false);
            run.Command(first);
            run.Command(last,append:true);
            Piece Unit(int id) => run.View.Own.Single(p=>p.Id==id);
            bool visited=false;
            for (int tick=0;tick<150;tick++)
            {
                run.Step();
                if (Unit(foot).Cell==first && Unit(gun).Cell.Within(first,2)) visited=true;
                Require(TrafficChecks.SeparateStops(run.View.Own,battle.Tick),"Mischgruppe auf demselben Platz");
            }
            Require(visited && !run.Waypoints.Any() && Unit(foot).Cell==last && ids.All(id=>Unit(id).Cell.Within(last,2)) &&
                Unit(gun).Assignment==null,"Geschütz blockiert den Marsch zum nächsten Wegpunkt · Züge "+groups);
        }
    }

    private static void GroundWaypoints(Side side)
    {
        var battle=Field();
        int foot=Add(battle,Kind.Infantry,new(5,5),side);
        int gun=Add(battle,Kind.Field,new(5,12),side);
        var run=new Session(()=>battle,side,Difficulty.Normal);
        run.Order([gun],OrderKind.Barrage,point:new(13,12));
        Require(run.View.Own.Single(p=>p.Id==gun).Assignment is FireOrder,"Laufendes Trommelfeuer");
        Cell goal=new(11,5);
        run.BeginPlan();
        Require(run.Order([gun],OrderKind.Advance,point:goal,append:true)=="Einen Bodentrupp wählen" &&
            run.DraftCount==0,"Marsch ohne Empfänger angenommen");
        run.Order([foot,gun],OrderKind.Advance,point:goal,append:true);
        run.Select([foot,gun],false);
        Require(run.FollowupPreview.Single().Reason=="Bereit","Dauerfeuer blockiert die Anzeige des Fußwegs");
        run.Select([gun],false);
        Require(!run.Waypoints.Any(),"Fußweg der Batterie zugeordnet");
        run.FinishPlan(true);
        for (int tick=0;tick<32;tick++) run.Step();
        Require(run.View.Own.Single(p=>p.Id==foot).Cell==goal &&
            run.View.Own.Single(p=>p.Id==gun).Assignment is FireOrder,
            "Angehängter Fußmarsch wartet auf Dauerfeuer");
    }

    private static void MarchFromPosts(Side side)
    {
        var battle=Field();
        int a=Add(battle,Kind.Infantry,new(6,3),side);
        int b=Add(battle,Kind.Infantry,new(7,4),side);
        Require(battle.Enlist(side,[a,b])==null,"Zug vor Einzelaufträgen");
        var run=new Session(()=>battle,side,Difficulty.Normal);
        run.Select([a,b],false);
        run.Order([a],OrderKind.Advance,point:new(9,3));
        run.Order([b],OrderKind.Advance,point:new(10,4));
        Cell goal=new(17,6);
        run.Command(goal,append:true);
        run.Step();
        Require(run.View.Members(1).All(p=>p.Assignment is MarchOrder) && run.Waypoints.Any(),
            "Laufende Einzelmärsche abgebrochen");
        for (int tick=0;tick<80;tick++) run.Step();
        Require(!run.Waypoints.Any() && run.View.Members(1).Any(p=>p.Cell==goal) &&
            run.View.Members(1).All(p=>!p.CanRelease),"Abgeschlossene Einzelmärsche blockieren den Zug");
    }

    private static void MixedRetreat(Side side)
    {
        var battle=Field();
        int foot=Add(battle,Kind.Infantry,new(10,6),side);
        int gun=Add(battle,Kind.Field,new(5,9),side);
        var s=new Session(()=>battle,side,Difficulty.Normal);
        string refusal=s.Order([gun],OrderKind.Retreat);
        s.BeginPlan();
        s.Select([gun],false);
        Require(s.Submit(new(PlayerAction.Order,(int)OrderKind.Retreat,Units:[gun]))==refusal && s.DraftCount==0,
            "Kein Rückzug für ein einzelnes Geschütz");
        Require(s.PlanFire(new(12,9),5)==null,"Feuerstoß vor dem Rückzug");
        s.Order([foot,gun],OrderKind.Retreat);
        Require(s.Agenda is [{ Fire:true }],"Rückzug lässt den Feuerstoß der Batterie im Plan");
        s.FinishPlan(false);
        s.Order([gun],OrderKind.Barrage,point:new(12,9));
        s.Select([foot,gun],false);
        s.Order(s.Selection,OrderKind.Retreat,append:true);
        s.Step();
        Require(s.View.Own.Single(p=>p.Id==gun).Assignment is FireOrder &&
            s.View.Own.Single(p=>p.Id==foot).Withdrawing,"Angehängter Rückzug wartet nicht auf mitgewählte Geschütze");
    }

    internal static void OrderPlans()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            CommandRecipients(side);
            PlanHistory(side);
            SharedWaypoints(side);
            PatrolAndWaypoints(side);
            FollowupReasons(side);
            MixedRetreat(side);
            MixedMarch(side);
            GroundWaypoints(side);
            MarchFromPosts(side);
            foreach (var level in new[]{Autonomy.Manual,Autonomy.Independent})
            {
                PlanChange(side,level);
                PauseMarch(side,level);
            }
        }
        AnchorLoss();
        MixedRoutes();
        var trench=Field(terrain:rows=>rows[5][6]='L');
        var post=new Session(()=>trench,Blue,Difficulty.Normal);
        int soldier=Add(trench,Kind.Infantry,new(5,5));
        post.Select([soldier],false);
        post.Command(new(6,5));
        Step(trench,16);
        Require(post.View.Own.Single(p=>p.Id==soldier) is { Cell:{ X:6,Y:5 }, Assignment.Kind:OrderKind.Hold },
            "Eigener Graben wird auch nach dem Anmarsch gehalten");
        int nearer=Add(trench,Kind.Infantry,new(7,5),Gold);
        int target=Add(trench,Kind.Infantry,new(8,5),Gold);
        Require(post.View.Contacts.Any(p=>p.Id==nearer),"Vergleichsziel sichtbar");
        post.Command(new(8,5));
        Require(post.View.Own.Single(p=>p.Id==soldier).Assignment?.ReferenceId==target,
            "Gewählter Gegner vor dem nächsten Gegner");

        var battle=Field(terrain:rows=>rows[7][9]='O');
        var session=new Session(()=>battle,Blue,Difficulty.Normal);
        int a=Add(battle,Kind.Infantry,new(4,4)),b=Add(battle,Kind.Infantry,new(4,10));
        int i=Add(battle,Kind.Infantry,new(5,4)),j=Add(battle,Kind.Infantry,new(5,10));
        int free=Add(battle,Kind.Infantry,new(5,7));
        Require(battle.Enlist(Blue,[a,i])==null && battle.Enlist(Blue,[b,j])==null,"Zugaufstellung");
        int[] all=[a,i,b,j];
        session.Select(all,false);
        session.Command(new(15,7));
        Require(session.View.Platoons.All(p=>p.Order is { Task:Mission.Position } job && job.Goal.Within(new(15,7),2)) &&
            session.View.Platoons.Select(p=>p.Order!.Goal).Distinct().Count()==2 &&
            session.View.Members(1).Concat(session.View.Members(2)).All(p=>!p.Directed),"Zwei Züge in Formation");
        session.Command(new(17,7),append:true);
        session.Order([i],OrderKind.Hold);
        Require(session.Waypoints.SequenceEqual([new Cell(17,7)]),"Einzelauftrag löscht den Zugweg");
        session.Order(all,OrderKind.Stop);
        Require(!session.Waypoints.Any(),"Halt beider Züge löscht Folgeziel");
        Require(session.View.Members(1).Concat(session.View.Members(2)).All(p=>p.Id==i ? p.CanRelease && !p.Halted : p.Halted) &&
            session.Release()==3 && session.View.Own.Single(p=>p.Id==i).CanRelease,"Zwei Züge halten und freigeben");
        session.Order([i],OrderKind.Patrol,point:new(6,5),end:new(7,6));
        session.Order(all,OrderKind.Cover);
        Require(session.View.Own.Single(p=>p.Id==i).Assignment is MarchOrder &&
            session.Submit(new(PlayerAction.Rejoin,Units:[i]))==null &&
            session.View.Own.Single(p=>p.Id==i).CanFollowPlatoon,"Persönlichen Auftrag ausdrücklich aufheben");
        Require(session.Submit(new(PlayerAction.Rejoin,Units:[a]))==null,"Bezugstrupp zurückrufen");

        session.Order(all,OrderKind.Hold);
        session.Select([free],false);
        var before=session.View;
        Require(session.BeginPlan(),"Plan beginnen");
        session.Command(new(9,7));
        session.Command(new(11,7),append:true);
        session.Order([free],OrderKind.Hold,append:true);
        session.UndoDraft();
        session.Select([a,i],false);
        session.Command(new(12,5));
        session.Step();
        Require(session.DraftCount==3 && session.View.Tick==before.Tick &&
            session.View.Own.SequenceEqual(before.Own) && session.View.Platoons.SequenceEqual(before.Platoons),
            "Plan verändert laufende Partie");
        session.FinishPlan(true);
        Piece Squad() => session.View.Own.Single(p=>p.Id==free);
        Require(session.Selection.SetEquals([a,i]) && session.View.Platoons[0].Order?.Goal==new Cell(12,5) &&
            Squad().Target==new Cell(9,7) && Squad().Assignment?.Kind==OrderKind.Cover,$"Empfänger und Deckung · {session.PlanFeedback} · {session.View.Platoons[0].Order} · {Squad().Target} · {Squad().Assignment}");
        bool reached=false;
        for (int tick=0;tick<100 && Squad().Cell!=new Cell(11,7);tick++)
        {
            session.Step();
            reached|=Squad().Cell==new Cell(9,7);
            Require(reached || Squad().Target!=new Cell(11,7),"Zweiten Wegpunkt vorgezogen");
        }
        Require(reached && Squad().Cell==new Cell(11,7) && session.Selection.SetEquals([a,i]),"Wegpunktfolge");
        session.Select([free],false);
        session.BeginPlan();
        session.Command(new(20,7));
        session.FinishPlan(false);
        Require(Squad().Target!=new Cell(20,7) && !battle.Paused,"Plan verwerfen");
        session.Command(new(16,7));
        session.Command(new(20,7),append:true);
        Require(session.Waypoints.SequenceEqual([new Cell(20,7)]),"Wegpunkt anzeigen");
        session.Command(new(-1,-1));
        session.Order([free],OrderKind.Patrol);
        Require(session.Waypoints.SequenceEqual([new Cell(20,7)]),"Abgelehnter Auftrag löscht die Route");
        session.Command(new(16,7));
        Require(!session.Waypoints.Any(),"Bestätigte Wiederholung muss die Route ersetzen");
        session.Command(new(20,7),append:true);
        session.Order([free],OrderKind.Stop);
        Require(!session.Waypoints.Any() && Squad().Halted,"Halt ersetzt Folge");
        session.BeginPlan();
        session.Command(new(13,7));
        session.Restart();
        Require(!session.Planning && session.DraftCount==0 && !session.Waypoints.Any(),"Plan nach Neustart");
    }

    private static void PlanHistory(Side side)
    {
        var battle=Field();
        var s=new Session(()=>battle,side,Difficulty.Normal);
        int a=Add(battle,Kind.Infantry,new(5,5),side), b=Add(battle,Kind.Infantry,new(6,5),side);
        int gun=Add(battle,Kind.Field,new(5,9),side), medic=Add(battle,Kind.Medic,new(5,11),side);
        Require(battle.Enlist(side,[a,b])==null && s.BeginPlan(),"Plan für den Rückblick");
        s.Select([a,b,gun],false);
        s.Order(s.Selection,OrderKind.Capture,1);
        s.Order([a],OrderKind.Patrol,point:new(9,8),end:new(12,9),append:true);
        s.Select([medic],false);
        Require(s.Assist(Kind.Medic,new(8,11))==null,"Erst bei Ausführung abgewiesene Versorgung");
        s.Select([gun],false);
        s.Order(s.Selection,OrderKind.Stop);
        s.UndoDraft();
        Require(s.History.Moments.Count==0,"Entwurf vor der Bestätigung unsichtbar");
        s.FinishPlan(true);
        var events=s.History.Moments.Select(m=>m.Event).ToArray();
        Require(events.Length==3 && events.All(e=>e.StartsWith("Planwechsel")) &&
            events[0].Contains("Zug 1") && events[0].Contains("Einnahme B") &&
            !events.Any(e=>e.Contains("Feldartillerie") || e.Contains("Halt")) &&
            events[1].Contains("Folge") && events[1].Contains("Infanterie") &&
            events[1].Contains("Patrouille") && events[1].Contains("(9,8)") && events[1].Contains("(12,9)") &&
            events[2].Contains("Sanitäter") && events[2].Contains("(8,11)") &&
            events[2].Contains("Einen verwundeten eigenen Trupp wählen") &&
            s.PlanFeedback?.Contains("Einen verwundeten eigenen Trupp wählen")==true,
            "Rückblick trotz Auswahlwechsel · "+string.Join(" / ",events));
        s.BeginPlan();
        s.Command(new(15,9));
        s.FinishPlan(false);
        Require(events.SequenceEqual(s.History.Moments.Select(m=>m.Event)),"Verworfener Entwurf im Rückblick");

        int other=Add(battle,Kind.Infantry,new(5,10),side);
        Require(s.BeginPlan(),"Folgeaufträge für den Rückblick");
        s.Select([a,b],false);
        s.Command(new(13,7),append:true);
        s.Select([a,b,other],false);
        s.Command(new(15,9),append:true);
        s.Order([a,b],OrderKind.Advance,point:new(9,5));
        s.FinishPlan(true);
        var changes=s.History.Moments.Skip(events.Length).Select(m=>m.Event).ToArray();
        Require(changes.Length==2 && changes[0].Contains("Infanterie") && !changes[0].Contains("Zug 1") &&
            changes[0].Contains("(15,9)") && changes[1].Contains("Zug 1") && changes[1].Contains("(9,5)"),
            "Nur verbleibende Wege und Empfänger · "+string.Join(" / ",changes));
    }

    private static void CommandRecipients(Side side)
    {
        var battle=Field();
        var session=new Session(()=>battle,side,Difficulty.Normal);
        int selected=Add(battle,Kind.Infantry,new(4,4),side);
        int recipient=Add(battle,Kind.Infantry,new(4,6),side,60);
        int medic=Add(battle,Kind.Medic,new(5,6),side);
        Piece Unit(int id) => session.View.Own.Single(p=>p.Id==id);
        session.Select([selected],false);
        Cell goal=new(8,6);
        var move=new PlayerCommand(PlayerAction.Target,Units:[recipient],Point:goal);
        session.Submit(move);
        Require(Unit(recipient).Target==goal && Unit(selected).Target==null,"Direktbefehl an falschen Empfänger");
        session.Order([selected,recipient],OrderKind.Stop);
        session.Submit(new(PlayerAction.Release,Units:[recipient]));
        Require(!Unit(recipient).Halted && Unit(selected).Halted,"Freigabe außerhalb der Auswahl");
        Require(session.Submit(new(PlayerAction.Assist,(int)Kind.Medic,Units:[medic],Point:Unit(recipient).Cell))==null &&
            Unit(medic).PatientOrder==recipient,"Sanitäter außerhalb der Auswahl");

        int first=Add(battle,Kind.Field,new(5,9),side);
        int second=Add(battle,Kind.Field,new(6,9),side);
        session.Order([first,second],OrderKind.Barrage,point:new(11,9));
        session.Submit(new(PlayerAction.CeaseFire,1,Units:[first]));
        Require(Unit(first).Assignment==null && Unit(second).Assignment is FireOrder,"Feuerstopp nach Empfänger");
        int building=Add(battle,Kind.Barracks,new(6,3),side);
        Require(session.Submit(new(PlayerAction.Dismantle,Units:[building]))==null &&
            !session.View.Own.Any(p=>p.Id==building),"Abriss außerhalb der Auswahl");

        Require(session.BeginPlan() && session.Submit(move)==null,"Befehl planen");
        session.FinishPlan(true);
        Require(Unit(recipient).Target==goal && Unit(selected).Halted && session.Selection.SetEquals([selected]),
            "Direktbefehl und Planung müssen dieselben Empfänger verwenden und die Auswahl erhalten");
        Require(session.BeginPlan(),"Freigabe planen");
        session.Release();
        Require(session.DraftCount==1 && Unit(selected).Halted,"Freigabe vor Planbestätigung");
        session.FinishPlan(true);
        Require(!Unit(selected).Halted && Unit(recipient).Target==goal,"Freigabe nach Planbestätigung");

        var before=session.View;
        int foreign=before.Contacts.Single(p=>p.Kind==Kind.HQ).Id;
        Require(session.Submit(move with { Units=[foreign] })!=null,"Fremde Empfänger abweisen");
        Require(session.Submit(new(PlayerAction.Dismantle))!=null,"Abriss ohne Gebäude abweisen");
        Require(session.Submit(new(PlayerAction.Build,(int)Kind.Nest))!=null,"Bau ohne Ziel abweisen");
        Require(session.Submit(new((PlayerAction)255))!=null,"Unbekannte Aktion abweisen");
        Require(session.View.Own.SequenceEqual(before.Own) && session.Selection.SetEquals([selected]),
            "Abgelehnte Befehle verändern weder Einheiten noch Auswahl");
    }
}
