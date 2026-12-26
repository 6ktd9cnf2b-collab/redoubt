using Redoubt;

internal static partial class PlatoonChecks
{
    private const Side Blue = Side.Blue, Gold = Side.Gold;
    private static void Require(bool ok,string detail)
    {
        if (!ok) throw new Exception("Zug · "+detail);
    }

    private static Battle Field(int height=17,int seed=1916,Action<char[][]>? terrain=null,Relief? hollow=null)
    {
        var rows = Enumerable.Repeat(new string('.',32),height).Select(s=>s.ToCharArray()).ToArray();
        rows[0][0]='H'; rows[0][31]='Q';
        rows[1][11]='*'; rows[1][18]='*';
        for (int i=1;i<=3;i++)
        {
            rows[i][0]='A';
            rows[i][31]='D';
        }
        terrain?.Invoke(rows);
        var game = new Battle(new Scenario("Test","1916","Test","B","G",
            rows.Select(r=>new string(r)).ToArray(),null,hollow:hollow),seed);
        foreach (var side in new[]{Blue,Gold}) game.SetAutonomy(side,Autonomy.Manual);
        return game;
    }

    private static int Add(Battle game,Kind kind,Cell site,Side side=Blue,int? hp=null)
    {
        game.Add(side,kind,site,0,hp);
        return game.Observe(side).Own.Max(p=>p.Id);
    }

    private static void Step(Battle game,int count)
    {
        for (int i=0;i<count;i++) game.Advance();
    }

    private static void MarchStatus(Side side)
    {
        var battle=Field();
        int guide=Add(battle,Kind.Infantry,new(10,8),side);
        int rear=Add(battle,Kind.Infantry,new(11,8),side);
        Require(battle.Enlist(side,[guide,rear])==null &&
            battle.DirectPlatoon(side,1,Mission.Capture,zone:1)==null,"Aufstellung für Marschmeldung");
        var snapshot=battle.Observe(side);
        var platoon=snapshot.Platoons.Single();
        PlatoonProgress Status(bool moving,bool separate)
        {
            var view=snapshot with { Own=snapshot.Own.Select(p=>p.Id==platoon.Leader ?
                p with { MoveAt=moving ? snapshot.Tick+1 : snapshot.Tick } :
                p.PlatoonNumber==1 ? p with { Waiting=true,Halted=separate } : p).ToArray() };
            return platoon.Progress(view);
        }
        Require(Status(false,false)==new PlatoonProgress("Weg blockiert",Blocked:true) &&
            Status(true,false)==new PlatoonProgress("Rückt vor · 1 wartet",ReportedWaiting:1) &&
            Status(true,true)==new PlatoonProgress("Zone B einnehmen",Approaching:true),
            "Blockade, Teilstau und Einzelhalt");
        var captures=snapshot.Captures.ToArray();
        captures[1]=new(null,0,true);
        Require(platoon.Progress(snapshot with { Captures=captures })==new PlatoonProgress("B umkämpft"),
            "Umkämpfter Graben hat Vorrang vor Ankunftszeit");

        var lesson=LessonBook.Entries.Single(e=>e.Id==LessonBook.Mass);
        for (int seed=LessonBook.FirstVariant;seed<LessonBook.FirstVariant+40;seed++)
        {
            var s=new Session(LessonBook.Open(new(lesson.Id,lesson.Version,side,seed,LessonMode.Challenge,
                Level:Autonomy.Independent,Source:RunSource.Check)));
            foreach (var group in s.View.Platoons)
                Require(s.Match.DirectPlatoon(side,group.Number,Mission.Capture,zone:1)==null,"Marsch nach B");
            bool mixed=false;
            for (int i=0;i<8*Battle.TicksPerSecond;i++)
            {
                s.Step();
                var view=s.View;
                foreach (var group in view.Platoons)
                {
                    var column=view.Members(group.Number).Where(p=>p.CanFollowPlatoon).ToArray();
                    int waiting=column.Count(p=>p.Waiting);
                    if (waiting==0 || !column.Any(p=>!p.Waiting && p.MoveAt>view.Tick)) continue;
                    var status=group.Progress(view);
                    string text=waiting==1 ? "Rückt vor · 1 wartet" : $"Rückt vor · {waiting} warten";
                    Require(status==new PlatoonProgress(text,ReportedWaiting:waiting),
                        $"Teilstau · {side} {seed} Schritt {view.Tick}, Zug {group.Number} · {status}");
                    mixed=true;
                }
            }
            Require(mixed,$"Teilstau nicht erreicht · {side} {seed}");
        }
    }

    internal static void Run()
    {
        OrderPlans();
        Templates();
        Consolidation();
        Defence();
        CoveredHits();
        Membership();
        Numbers();
        Scenarios();
        Reunion();
        Maneuvers();
        SerreCover();
        foreach (var side in new[]{Blue,Gold})
        {
            MarchStatus(side);
            PersonalPosts(side);
            SupportPosts(side);
            MixedOrders(side);
            LocalRepair(side);
            RetreatPriority(side);
            Withdrawal(side);
            AllFoot(side);
            AidOnRetreat(side);
            AidAfterRecall(side,false);
            AidAfterRecall(side,true);
            ReturnToLine(side);
            TemporaryCover(side);
            CoverPriority(side);
            OccupiedCover(side);
            HoldAndResume(side);
            ReplaceRetreat(side);
            AttackAndSecure(side);
            SupportSeparatedSquads(side);
            AidOnContact(side);
            AidContactEnds(side);
            AidOnAttack(side);
            AidPosts(side);
            ReinforceFront(side);
            MixedAttack(side);
        }
        Planning();
        Medicine();
        Contacts();
        Blast();
        Console.WriteLine("Züge, Wiederanschluss, Ersatz und Versorgung bestanden.");
    }

    private static void Membership()
    {
        var g = Field();
        var guide = Add(g,Kind.Infantry,new(6,8));
        var ids = Enumerable.Range(0,11).Select(i=>Add(g,i==10 ? Kind.Pioneer : Kind.Infantry,
            new(3+2*(i%6),6+4*(i/6)))).ToArray();
        var extra = Add(g,Kind.Infantry,new(2,7));
        BattleView View()=>g.Observe(Blue);
        var before = View();
        Require(g.Enlist(Blue,[guide,..ids])==null && View().Members(1).Count()==12 &&
            before.Platoons.Length==0 && before.Own.All(p=>p.PlatoonNumber==null),"12 oder alte Ansicht");
        Require(g.Enlist(Blue,[guide,1])!=null && g.Enlist(Blue,[extra,ids[0]])!=null &&
            View().Platoons.Length==1 && View().Members(1).Count()==12,"Überbelegung oder Doppelmitglied");
        g.SetAutonomy(Blue,Autonomy.Independent);
        Require(g.DirectPlatoon(Blue,1,Mission.Position,new(21,8))==null,"Position");
        g.Order(Blue,[ids[0]],OrderKind.Hold);
        g.Command(Blue,[ids[1]],null);
        var job = View().Platoons[0].Order;
        Require(g.DirectPlatoon(Blue,1,Mission.Patrol,new(12,9),new(12,9))!=null &&
            View().Platoons[0].Order==job,"Ungültige Patrouille ersetzt Befehl");
        for (int step=0;step<110;step++)
        {
            g.Advance();
            var members = View().Members(1).ToArray();
            Require(members.Length==12 && TrafficChecks.SeparateStops(members,g.Tick) && members.All(p=>p.Duty==null),
                "Stapel oder Eingriff von Stufe 4");
            Require(members.Where(p=>p.Id==ids[0] || p.Id==ids[1]).All(p=>p.CanRelease &&
                p.Cell==before.Own.Single(o=>o.Id==p.Id).Cell),"V oder S überschrieben");
        }
        Require(View().Platoons.Single().Rally==new Cell(21,8),"Zug kommt nicht an");
        g.Release(Blue,ids);
        Step(g,150);
        var end = View().Members(1).ToArray();
        Require(end.All(p=>p.Cell.Within(new(21,8),6)),"Verbindung nach J");
        Require(end.All(p=>end.Count(o=>o.Cell.Within(p.Cell,1))==1),"Abstand auf freier Fläche");
        Require(g.Detach(Blue,1,[ids[0]])==null && View().Platoons[0].Strength.Length==11 &&
            g.Enlist(Blue,[extra,ids[0]])==null && g.Disband(Blue,1)==null &&
            View().Members(2).Count()==2,"Herauslösen oder Auflösen");
    }

    private static void Numbers()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            var game=Field();
            int[] ids=Enumerable.Range(0,11).Select(i=>Add(game,Kind.Infantry,new(4+2*i,7),side)).ToArray();
            foreach (int id in ids.Take(10)) Require(game.Enlist(side,[id])==null,"Zug bilden");
            var old=game.Observe(side);
            Require(!old.CanFormPlatoon && game.Enlist(side,[ids[10]])!=null,"Zuggrenze");
            Require(game.Disband(side,3)==null && game.Enlist(side,[ids[10]])==null,"Nummer freigeben");
            var now=game.Observe(side);
            Require(now.Platoons[2].Number==3 && now.Platoons[2].Identity!=old.Platoons[2].Identity &&
                now.Platoons[9]==old.Platoons[9],"Wiedervergabe ohne Umnummerierung");
        }
    }

    private static void Scenarios()
    {
        var cases = from map in Somme.Maps.Concat(Somme.TrenchMaps)
                    from side in Enum.GetValues<Side>()
                    from level in Enum.GetValues<Autonomy>()
                    select (map,side,level);
        Parallel.ForEach(cases, test =>
        {
            var (map,side,level) = test;
            var game = map.Drill(side);
            game.SetAutonomy(side,level);
            BattleView View()=>game.Observe(side);
            var start = View();
            var places = start.Board.Cells().Where(c=>start.Board.Open(c) && !start.Board.Trenches.Contains(c) &&
                !start.Own.Any(p=>p.Occupies(c))).OrderBy(c=>c.Distance(map.Base(side))).Take(9).ToArray();
            int id = Add(game,Kind.Infantry,places[0],side);
            for (int i=1;i<places.Length;i++)
                Add(game,i switch {1=>Kind.Pioneer,2=>Kind.Medic,_=>Kind.Infantry},places[i],side);
            var ids = View().Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToArray();
            string context = $"{map.Name} {map.TrenchVictory} {side} {level}";
            Require(ids.Length==12 && game.Enlist(side,ids)==null,context);
            game.Order(side,ids,OrderKind.Capture,0);
            for (int i=0;i<350;i++)
            {
                game.Advance();
                var troops = View().Members(1).ToArray();
                if (troops.Length!=12 || !TrafficChecks.SeparateStops(troops,game.Tick))
                    throw new Exception($"Zug · Stapel {context} · Schritt {game.Tick}");
            }
            var end = View();
            string info = string.Join(" ",end.Members(1).Select(p=>$"{p.Kind}{p.Cell}>{p.Station}{(p.Waiting?"!":"")}"));
            Require(end.Control[0]==side,$"Einnahme {context} {map.Zones[0].Cell} {info}");
            Require(end.Members(1).All(p=>p.Cell.Within(end.Own.Single(o=>o.Id==end.Platoons.Single().Leader).Cell,Platoon.Radius)),
                $"Abstand {context} {info}");
        });
    }

    private static void Reunion()
    {
        // Identical orders until the first contact enters the player's view.
        Battle Hidden(bool danger)
        {
            var game = Field();
            int leader = Add(game,Kind.Infantry,new(25,8));
            int member = Add(game,Kind.Infantry,new(3,8));
            if (danger) Add(game,Kind.Nest,new(14,8),Gold);
            game.Enlist(Blue,[leader,member]);
            Step(game,3);
            return game;
        }
        var plain = Hidden(false).Observe(Blue);
        var hidden = Hidden(true).Observe(Blue);
        Require(plain.Contacts.SequenceEqual(hidden.Contacts) && plain.Members(1).SequenceEqual(hidden.Members(1)),
            "Verdeckter Kontakt beeinflusst den Anschluss");
        foreach (var kind in new[]{Kind.Nest,Kind.Infantry})
        foreach (int height in new[]{7,19})
        {
            var g = Field(height);
            int y = height/2;
            int guide = Add(g,Kind.Infantry,new(24,y));
            int id = Add(g,Kind.Infantry,new(4,y));
            int post = Add(g,kind,new(13,y),Gold);
            Add(g,Kind.Balloon,new(8,y+1));
            g.Enlist(Blue,[guide,id]);
            Piece Member()=>g.Observe(Blue).Own.Single(p=>p.Id==id);
            for (int i=0;i<100;i++)
            {
                g.Advance();
                Require(!kind.Info().Reaches(new(13,y),Member().Cell),"Unsicherer Rückweg");
            }
            if (height==7)
            {
                Require(Member().Waiting && Member().Cell==new Cell(4,y),"Wartet nicht");
                if (kind==Kind.Nest) g.Dismantle(Gold,post);
                else g.Order(Gold,[post],OrderKind.Retreat);
                g.DirectPlatoon(Blue,1,Mission.Position,new(22,y+1));
                Step(g,115);
            }
            Require(!Member().Joining && Member().Cell.Within(g.Observe(Blue).Own.Single(p=>p.Id==guide).Cell,6),
                $"Kein Anschluss {kind} {height} {Member().Cell}");
            Require(g.Observe(Gold).Contacts.All(p=>p.PlatoonNumber==null && p.Station==null &&
                !p.Joining && !p.Waiting),"Private Aufträge sichtbar");
        }
    }

    private static void Maneuvers()
    {
        var game = Field();
        int guide = Add(game,Kind.Infantry,new(8,7));
        int soldier = Add(game,Kind.Infantry,new(8,10));
        int medic = Add(game,Kind.Medic,new(6,7));
        int[] team = [guide,soldier,medic];
        game.Enlist(Blue,team);
        BattleView View()=>game.Observe(Blue);
        Cell start = new(8,7), end = new(18,7);
        game.Order(Blue,team,OrderKind.Patrol,point:start,end:end);
        var reached = new List<Cell>();
        for (int i=0;i<150;i++)
        {
            game.Advance();
            var pos = View().Own.Single(p=>p.Id==guide).Cell;
            if ((pos==end || pos==start) && reached.LastOrDefault()!=pos) reached.Add(pos);
        }
        Require(reached.Contains(start) && reached.Contains(end) && reached.Count>=3,"Patrouille kehrt nicht um");
        game.Order(Blue,team,OrderKind.Retreat);
        Step(game,175);
        Require(View().Members(1).All(p=>p.Automatic?.AfterRetreat==true),"Rückzugsposten");
        Require(game.Release(Blue,team)==3,"Rückzug freigeben");
        game.Advance();
        Require(View().Platoons.Single().Order==null,"Alter Auftrag nach Rückzug");
        game.DirectPlatoon(Blue,1,Mission.Position,new(12,9));
        game.Command(Blue,[soldier],new(3,14));
        Step(game,150);
        Require(View().Members(1).Single(p=>p.Id==soldier) is { Cell:{ X:3,Y:14 }, Assignment.Kind:OrderKind.Hold },
            "Persönliches Marschziel halten");
        Require(game.DirectPlatoon(Blue,1,Mission.Position,new(22,9))==null,"Neuer Zugauftrag");
        Step(game,150);
        Require(View().Members(1).All(p=>p.Cell.Within(new(22,9),Platoon.Radius)),"Anschluss beim nächsten Zugauftrag");
    }

    private static void PersonalPosts(Side side)
    {
        foreach (var level in Enum.GetValues<Autonomy>())
        {
            var game=Field(terrain:rows=>rows[12][5]='O');
            int guide=Add(game,Kind.Infantry,new(10,9),side);
            int first=Add(game,Kind.Infantry,new(8,7),side);
            int second=Add(game,Kind.Infantry,new(8,11),side);
            int[] team=[guide,first,second];
            var session=new Session(()=>game,side,Difficulty.Normal);
            Piece Unit(int id)=>session.View.Own.Single(p=>p.Id==id);
            bool Holding(int id)=>Unit(id) is { Assignment.Kind:OrderKind.Hold, Station:null, Target:null };
            Require(game.Enlist(side,team)==null && game.DirectPlatoon(side,1,Mission.Position,new(24,9))==null,
                "Zug für Einzelaufträge");
            game.SetAutonomy(side,level);
            session.Select([first],false);
            session.Command(new(4,7));
            session.Order([second],OrderKind.Advance,point:new(4,11));
            Step(game,100);
            Require(Holding(first) && Holding(second) && Unit(first).Cell==new Cell(4,7) &&
                Unit(second).Cell==new Cell(4,11) && Unit(guide).Cell==new Cell(24,9),
                $"Rechtsklick und M halten das Ziel · {side} {level}");
            session.Order([first,second],OrderKind.Advance,point:new(9,8));
            Step(game,70);
            Require(Holding(first) && Holding(second) && Unit(first).Cell!=Unit(second).Cell &&
                new[]{first,second}.All(id=>Unit(id).Cell.Within(new(9,8),2)),"Teilauswahl hält beide Plätze");
            session.Order([second],OrderKind.Cover);
            session.Order([first],OrderKind.Capture,zone:0);
            Step(game,100);
            Require(Holding(second) && Unit(second).Cell==new Cell(5,12) && Holding(first) &&
                game.Map.Zones[0].Contains(Unit(first).Cell),"Deckung und Einnahme halten");
            session.Order([guide],OrderKind.Advance,point:Unit(guide).Cell);
            var prior=session.View;
            Require(Holding(guide) && game.DirectPlatoon(side,1,Mission.Position,new(-1,2))!=null &&
                prior.Own.SequenceEqual(session.View.Own),"Abgelehntes Zugziel löst persönliche Stellungen");
            session.Select(team,false);
            session.Command(new(16,8));
            Step(game,120);
            Require(session.View.Members(1).All(p=>p.CanFollowPlatoon && p.Cell.Within(new(16,8),Platoon.Radius)),
                "Neuer Zugauftrag erreicht alle persönlich gebundenen Trupps");
        }
    }

    private static void SupportPosts(Side side)
    {
        var game=Field();
        int guide=Add(game,Kind.Infantry,new(10,9),side);
        int medic=Add(game,Kind.Medic,new(9,7),side);
        int crew=Add(game,Kind.Pioneer,new(9,11),side);
        int patient=Add(game,Kind.Infantry,new(4,7),side,70);
        int nest=Add(game,Kind.Nest,new(4,11),side,80);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Require(game.Enlist(side,[guide,medic,crew])==null &&
            game.DirectPlatoon(side,1,Mission.Position,new(24,9))==null &&
            game.Command(side,[medic],Unit(patient).Cell)==null &&
            game.Command(side,[crew],Unit(nest).Cell)==null,"Persönliche Hilfe beauftragen");
        Step(game,140);
        Require(Unit(medic) is { Assignment.Kind:OrderKind.Hold, PatientOrder:null } &&
            Unit(medic).Cell.Within(Unit(patient).Cell,1) && Unit(patient).Health==Unit(patient).Stats.Health &&
            Unit(crew) is { Assignment.Kind:OrderKind.Hold, RepairOrder:null } &&
            Unit(crew).Cell.Within(Unit(nest).Cell,Battle.PioneerRadius) && Unit(nest).Health==Unit(nest).Stats.Health,
            "Nach gezielter Behandlung und Reparatur am Ort bleiben");
        Require(game.Release(side,[medic,crew])==2,"Gezielte Hilfe freigeben");
        Step(game,120);
        Require(game.Observe(side).Members(1).All(p=>p.Cell.Within(new(24,9),Platoon.Radius)),
            "Freigegebene Helfer schließen sich wieder an");
    }

    private static void Planning()
    {
        foreach (var map in Somme.Maps.Concat(Somme.TrenchMaps))
        foreach (var side in new[]{Blue,Gold})
        foreach (var level in Enum.GetValues<Difficulty>())
        foreach (int seed in new[]{1916,1917})
        {
            var game = new Battle(map,seed);
            var v = game.Observe(side);
            var recruit = v.Own.First(p=>p.Kind==Kind.Infantry);
            var open = v.Board.Cells().Where(c=>v.Board.Open(c) && !v.Own.Any(p=>p.Occupies(c)))
                .OrderBy(c=>c.Distance(recruit.Cell)).Take(2).ToArray();
            game.Enlist(side,[Add(game,Kind.Infantry,open[0],side)]);
            Add(game,Kind.Medic,open[1],side);
            for (int i=0;i<64 && !game.Observe(side).Members(1).Any(p=>p.Kind==Kind.Medic);i++)
            {
                BattlePlanner.Play(game,side,level);
                game.Advance();
            }
            var view = game.Observe(side);
            Require(view.Platoons.Single().Order?.Task==Mission.Capture &&
                view.Members(1).Any(p=>p.Kind==Kind.Medic) &&
                !BattlePlanner.Orders(view,level).Any(a=>view.Members(1).Any(p=>p.Id==a.Id)),
                $"Gegnerplanung {map.Name} {map.TrenchVictory} {side} {level} {seed} {view.Platoons.Single().Order} " +
                string.Join(",",view.Members(1).Select(p=>$"{p.Kind}{p.Id}"))+" / "+
                string.Join(",",BattlePlanner.Orders(view,level).Select(a=>a.Id)));
            var secret = game.Observe(side.Other()).Own.First(p=>p.Kind==Kind.Infantry);
            game.Order(side.Other(),[secret.Id],OrderKind.Hold);
            var after = game.Observe(side);
            Require(BattlePlanner.Orders(view,level).SequenceEqual(BattlePlanner.Orders(after,level)) &&
                BattlePlanner.Purchase(view,level)==BattlePlanner.Purchase(after,level),"Verdeckter Befehl");
        }
    }

    private static void Contacts()
    {
        bool changed = false;
        foreach (var side in new[]{Blue,Gold})
        for (int seed=1916;seed<1932;seed++)
        {
            var map = Somme.TrenchMaps.First();
            var game = new Battle(map,seed);
            game.SetAutonomy(side,Autonomy.Manual);
            game.SetAutonomy(side.Other(),Autonomy.Manual);
            var site = map.Zones[1].Cell;
            int medic = Add(game,Kind.Medic,site,side);
            Piece Unit()=>game.Observe(side).Own.Single(p=>p.Id==medic);
            int balloon = Add(game,Kind.Balloon,site with { X=site.X+3 },side.Other());
            game.Advance();
            bool first = game.Ignored(Unit());
            game.Dismantle(side.Other(),balloon);
            game.Advance();
            Require(!game.Ignored(Unit()),"Sichtkontakt endet nicht");
            var adjacent = map.Zones[1].Sites().First(c=>c.Within(site,1) && c!=site);
            int rival = Add(game,Kind.Pioneer,adjacent,side.Other());
            game.Advance();
            bool ignored = game.Ignored(Unit());
            changed |= ignored!=first;
            Require((Unit().Health==Unit().Stats.Health)==ignored,"Direkte Zielwahl");
            Require(game.Observe(side).Captures[1].Claimant==side.Other(),"Sanitäter blockiert die Einnahme");
            Require(game.Observe(side.Other()).Own.Single(p=>p.Id==rival).Health==Kind.Pioneer.Info().Health,
                "Sanitäter greift an");
        }
        Require(changed,"Neuer Kontakt ohne neue Entscheidung");
    }

    private static void Blast()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            var game = Field();
            int medic = Add(game,Kind.Medic,new(14,7),side);
            int soldier = Add(game,Kind.Infantry,new(14,9),side);
            int post = Add(game,Kind.Field,new(8,8));
            game.Command(Blue,[post],new(14,8));
            Step(game,Battle.WarningTicks+1);
            int Loss(int id)
            {
                var unit = game.Observe(side).Own.Single(p=>p.Id==id);
                return unit.Stats.Health-unit.Health;
            }
            Require(Loss(medic)==27 && Loss(soldier)==47,"Ein Drittel der jeweiligen Sollstärke");
        }
    }

    private static void Medicine()
    {
        var g = Field();
        int a = Add(g,Kind.Infantry,new(10,6),hp:60);
        int b = Add(g,Kind.Infantry,new(10,8),hp:110);
        int first = Add(g,Kind.Medic,new(10,7));
        Add(g,Kind.Medic,new(9,6));
        Add(g,Kind.Medic,new(9,8));
        Piece Get(int id)=>g.Observe(Blue).Own.Single(p=>p.Id==id);
        Step(g,4);
        Require(Get(a).Health==66 && Get(b).Health==116,"Heilrate oder Doppelbehandlung");
        g.Command(Blue,[first],null);
        Step(g,12);
        Require(Get(first).Treating==null,"Halt ignoriert");
        int remote = Add(g,Kind.Infantry,new(21,7),hp:10);
        g.SetAutonomy(Blue,Autonomy.Support,g.Observe(Blue).Own.Where(p=>p.Kind==Kind.Medic).Select(p=>p.Id));
        Step(g,65);
        Require(Get(a).Health==140 && Get(b).Health==140 && Get(remote).Health==10,$"Grenzen der Versorgung {Get(a).Health} {Get(b).Health} {Get(remote).Health}");
        var session=new Session(()=>g,Blue,Difficulty.Normal);
        session.Select([first],false);
        Require(session.View.PlanCommand(session.Selection,Get(remote).Cell).Action==TargetAction.Treat,
            "Sanitäter erkennt den Verwundeten");
        session.Select([first,a],false);
        var before=session.View.Own;
        Require(session.Assist(Kind.Medic,Get(a).Cell)!=null && session.View.Own.SequenceEqual(before),
            "Gesunder Trupp löst keinen Marsch aus");
        Require(session.Assist(Kind.Medic,Get(remote).Cell)==null && Get(first).PatientOrder==remote &&
            session.Selection.SetEquals([first,a]) && before.Contains(Get(a)),"Versorgung mit gemischter Auswahl");
        Require(g.Command(Blue,[first],Get(remote).Cell)==null,"Direkte Versorgung");
        Step(g,180);
        Require(Get(remote).Health==140 && Get(first).PatientOrder==null,"Direktes Ziel nicht geheilt");
        var local = Field();
        var home = new Cell(8,9);
        int helper = Add(local,Kind.Medic,home);
        int moving = Add(local,Kind.Infantry,new(12,9),hp:40);
        local.SetAutonomy(Blue,Autonomy.Support,[helper]);
        local.Advance();
        Require(local.Observe(Blue).Own.Single(p=>p.Id==helper).Treating==moving,"Lokale Suche");
        local.Command(Blue,[moving],new(25,9));
        for (int i=0;i<60;i++)
        {
            local.Advance();
            Require(local.Observe(Blue).Own.Single(p=>p.Id==helper).Cell.Within(home,Battle.AidRadius),
                "Sanitäter folgt dem Patienten über die Karte");
        }
        Require(local.Observe(Blue).Own.Single(p=>p.Id==helper).Cell==home,"Keine Rückkehr");
        int casualty = Add(local,Kind.Pioneer,new(10,9),hp:1);
        local.Command(Blue,[helper],new(10,9));
        Add(local,Kind.Nest,new(13,9),Gold);
        local.Advance();
        Require(local.Observe(Blue).Own.All(p=>p.Id!=casualty && p.PatientOrder==null && p.Treating==null),
            "Patient nach Tod noch belegt");
        foreach (var map in Somme.Maps.Concat(Somme.TrenchMaps))
        foreach (var side in new[]{Blue,Gold})
        {
            var site = map.Zones[0].Cell;
            var seen = new HashSet<bool>();
            for (int seed=0;seed<12;seed++)
            {
                var game = new Battle(map,seed);
                game.SetAutonomy(side,Autonomy.Manual);
                int medic = Add(game,Kind.Medic,site,side);
                Add(game,Kind.Balloon,site with { X=site.X+3 },side.Other());
                var enemy = map.Lines[(int)side.Other()].Front.First();
                bool? ignored = null;
                for (int i=0;i<6;i++)
                {
                    game.Advance();
                    var unit = game.Observe(side).Own.Single(p=>p.Id==medic);
                    bool roll = game.Ignored(unit);
                    Require(ignored==null || ignored==roll,"Kontakt wird neu gewürfelt");
                    Require(!game.Ignored(unit with { Cell=enemy }) &&
                        !game.Ignored(unit with { Cell=map.Base(side.Other()) }),"Feindliche Linie");
                    Require(game.Observe(side).Captures[0].Claimant==null && game.Observe(side).Control[0]==null,
                        "Zonenwertung durch Sanitäter");
                    ignored = roll;
                    seen.Add(roll);
                }
            }
            Require(seen.Count==2,"Fehlende Kontaktvariante");
        }
    }
}
