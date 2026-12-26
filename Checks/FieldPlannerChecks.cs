using Redoubt;

internal static class FieldPlannerChecks
{
    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new Exception("Feld-KI · "+detail);
    }

    private static IEnumerable<Battle> Battles()
    {
        foreach (var e in FieldExercises.All)
        {
            if (!e.Site.IsWinter) yield return new(e.Site,1916);
            yield return new(e.Sections,1916);
            yield return Battle.FrontMatch(e.Sections,1916);
        }
    }

    // Longer smoke test with both assignments of the two difficulties.
    internal static void Games()
    {
        foreach (var side in Enum.GetValues<Side>())
        foreach (var battle in Battles())
        {
            var session=new Session(()=>battle,side,Difficulty.Normal);
            while (!session.Ended && battle.Tick<600*Battle.TicksPerSecond)
            {
                BattlePlanner.Play(battle,side,Difficulty.Leicht);
                session.Step();
            }
            var view=session.View;
            string mode=view.Front!=null ? "Front" : view.Map.TrenchVictory ? "Graben" : "HQ";
            string name=$"{view.Map.Name} {mode} · Leicht {side}";
            Check(session.Ended,name+" · nach 600 Sekunden offen");
            Console.WriteLine($"{name} · {view.Outcome} · {battle.Tick*Session.StepSeconds} s");
        }
    }

    internal static void Run()
    {
        int count=0;
        foreach (var side in Enum.GetValues<Side>())
        {
            foreach (var level in Enum.GetValues<Difficulty>())
            {
                FirstAnnouncement(side,level);
                void Start(Battle battle)
                {
                    var session=new Session(()=>battle,side,level);
                    battle.SetAutonomy(side,Autonomy.Manual);
                    var own=session.View.Own;
                    var start=battle.Observe(side.Other()).Own.ToDictionary(p=>p.Id,p=>p.Cell);
                    for (int i=0;i<17;i++) session.Step();
                    var opponent=battle.Observe(side.Other());
                    string name=$"{battle.Map.Name} {battle.Campaign?.Mission.Id} {side} {level}";
                    Check(battle.Rules.Computer && !session.SwitchSide() &&
                        session.View.Own.All(p=>p.Duty==null && p.Target==null) &&
                        session.View.Platoons.All(g=>g.Order==null),name+" Spieler");
                    Check(opponent.Platoons.Any(g=>g.Order!=null) ||
                        opponent.Own.Any(p=>p.Kind.GroundTroop() && (p.Duty!=null || p.Target!=null ||
                            start.TryGetValue(p.Id,out var cell) && p.Cell!=cell)),
                        name+" Eröffnung");
                    if (battle.Campaign?.Mission.OptionalOpponent==true)
                    {
                        var guard=opponent.Own.Single(p=>p.Kind.GroundTroop());
                        Check(guard.Duty is {Kind:DutyKind.Zone,Zone:0} && own.Count(p=>p.Kind.Captures())==3,
                            name+" Sperre an A");
                    }
                    count++;
                }
                foreach (var battle in Battles()) Start(battle);
                foreach (var mission in CampaignMission.All.Concat(CampaignMission.Winter))
                    Start(mission.Create(side,1916));
            }
            foreach (var site in Practice.Maps.Where(m=>!m.IsVerdun)) Pressure(site,side);
            Objectives(side);
            foreach (var map in Somme.TrenchMaps)
                Counterattack(map,side);
            WinterReserve(side);
            foreach (var m in CampaignMission.All.Where(m=>m.OptionalOpponent)) Route(m,side);
        }
        Console.WriteLine($"Feld-KI · {count} Starts · Ziele, Reserve, Sichtverlust und Wegsperren OK");
    }

    private static Piece[] Attack(BattleView view,int zone,int distance,int count)
    {
        var at=view.Map.Zones[zone].Cell;
        return Enumerable.Range(0,count).Select(i=>new Piece(100+i,view.Side.Other(),Kind.Infantry,
            new(at.X+distance,at.Y+i-1),100)).ToArray();
    }

    private static void Pressure(Scenario site,Side side)
    {
        var game=new Battle(site);
        var view=game.Observe(side);
        var other=game.Observe(side.Other());
        string name=site.Name+" "+side;
        FieldPlan See(int tick,int distance,int n,int zone=0) => game.AssessField(view with
            { Tick=tick, Contacts=Attack(view,zone,distance,n) },Difficulty.Schwer);
        Check(!See(0,4,1).Urgent(0),name+" Späher");
        See(4,4,3);
        Check(See(8,3,3).Urgent(0),name+" Vorstoß");
        Check(See(12,0,0).Weight[0]>0 && See(40,0,0).Weight[0]==0,name+" Sichtverlust");
        See(44,4,3);
        See(48,3,3);
        Check(See(80,0,0).Weight[0]>0 && game.AssessField(other with { Tick=80, Contacts=[] },
            Difficulty.Schwer).Weight[0]==0,name+" getrennte Erinnerung");
        Check(See(84,4,2).Urgent(0) && !new Battle(site).AssessField(view with
            { Tick=84, Contacts=Attack(view,0,4,2) },Difficulty.Schwer).Urgent(0),name+" Wiederholung und Neustart");
        Check(See(88,3,3,1).Weight[1]>0 && See(124,0,0).Weight[0]==0,name+" Richtungswechsel");
    }

    private static void FirstAnnouncement(Side side,Difficulty level)
    {
        var view=Battle.FrontMatch(Somme.TrenchMaps[0],1916).Observe(side);
        foreach (var winner in Enum.GetValues<Side>())
        {
            var planner=new FieldPlanner();
            var round=view.Front!;
            for (int tick=0;tick<=MovingFront.Duration;tick++)
            {
                if (tick is 0 or 239 or 240 or 299 or 300)
                {
                    var sight=view with { Tick=tick,Front=round };
                    var field=planner.Assess(sight,level,null);
                    var plan=new Strategy(sight,level,false) { Field=field }.Plan().ToArray();
                    int target=tick<240 ? 1 : 0;
                    Check(round.Active==(tick<300 ? 1 : 0) && round.Next==(tick is >=240 and <300 ? 0 : (int?)null) &&
                        field.Urgent(target) && !field.Urgent(1-target) && plan.Length>0 &&
                        plan.All(d=>d.Duty.Zone==target),
                        $"Beaumont 1916 {side} {level} · Schritt {tick} · nächste Runde trotz Stand für {winner}");
                }
                round=round.Step(tick<100 ? winner : null);
            }
        }
    }

    private static void Objectives(Side side)
    {
        var view=new Battle(Somme.TrenchMaps[0]).Observe(side);
        var foe=side.Other();
        FieldPlan Plan(BattleView snapshot,Chapter? mission=null) =>
            new FieldPlanner().Assess(snapshot,Difficulty.Normal,mission);
        var wave=view with { Contacts=Attack(view,2,2,4) };
        int Sent(BattleView state) => new Strategy(state,Difficulty.Normal,false)
            { Field=Plan(state) }.Plan().Count(d=>d.Duty.Zone==2);
        Check(Sent(wave)>Sent(view),"Verstärkung bei sichtbarem Angriff");
        var crisis=Plan(view with { Control=[foe,side,foe] },Chapter.Beaumont);
        Check(crisis.Redirect(1,0) && crisis.Redirect(1,2),"zwei Gräben in Beaumont");
        var race=Plan(view with { Control=[foe,side,foe], RivalPoints=[140,0,142],
            Captures=[new(side,20,false),default,default] },Chapter.Pozieres);
        Check(race.Weight[0]>race.Weight[2] && race.Urgent(0),"laufende Rückeroberung im Punkterennen");
        var road=CampaignMission.All.Single(m=>m.Id==Chapter.Longueval).Create(foe,1916);
        var checkpoint=road.Observe(side);
        var crossed=checkpoint with { Control=[foe,null] };
        Check(road.AssessField(crossed,Difficulty.Normal).Redirect(0,1) &&
            road.AssessField(checkpoint with { Tick=8 },Difficulty.Normal).Redirect(0,1),"Wegsperre nach B verlegen");
        var front=new MovingFront(Elapsed:MovingFront.Duration-MovingFront.Warning,Blue:100);
        Check(Plan(wave with { Front=front }).Redirect(1,0) &&
            !Plan(wave with { Front=front with { Elapsed=front.Elapsed-1 } }).Redirect(1,0),
            "Ankündigung der nächsten Runde");
        var home=new Battle(Somme.Beaumont).Observe(side);
        var memory=new FieldPlanner();
        var contacts=Attack(home,0,2,2).Select(p=>p with { Cell=home.Map.Base(side) }).ToArray();
        memory.Assess(home with { Contacts=contacts },Difficulty.Normal,null);
        var quiet=home with { Tick=8, Contacts=[] };
        int Guards(int tick)
        {
            var state=quiet with { Tick=tick };
            return new Strategy(state,Difficulty.Normal,false)
                { Field=memory.Assess(state,Difficulty.Normal,null) }.Plan().Count(d=>d.Duty.Kind==DutyKind.Defence);
        }
        Check(Guards(8)==1 && Guards(SerreObserver.Lifetime)==0,"HQ-Wache nach Sichtverlust");
    }

    private static void Counterattack(Scenario map,Side side)
    {
        var enemy=side.Other();
        var start=new Battle(map).Observe(side);
        Piece[] Defenders(int zone,int id) => map.Zones[zone].Section.Skip(2).Take(3)
            .Select((cell,i)=>new Piece(id+i,enemy,Kind.Infantry,cell,100)).ToArray();
        var flank=start with
        {
            Control=[enemy,enemy,side],
            Captures=[new(null,0,true),default,default],
            Contacts=Defenders(0,100),
            Own=[new Piece(50,side,Kind.Infantry,map.Zones[0].Section[1],100)]
        };
        foreach (var level in Enum.GetValues<Difficulty>())
        {
            int limit=(level==Difficulty.Schwer ? 6 : 12)*Battle.TicksPerSecond;
            var planner=new FieldPlanner();
            FieldPlan Plan(int tick,BattleView view) =>
                planner.Assess(view with { Tick=tick },level,null,counterattack:true);
            Check(!Plan(0,flank).Urgent(1) && !Plan(limit-1,flank).Urgent(1),"Kein voreiliger Wechsel");
            Check(Plan(limit,flank).Urgent(1)==(level!=Difficulty.Leicht),"Gegenstoß nach festgelaufenem Angriff");
            if (level==Difficulty.Leicht) continue;
            int end=limit+20*Battle.TicksPerSecond;
            var quiet=flank with { Contacts=[], Captures=[new(side,1,false),default,default] };
            Check(Plan(end-1,quiet).Urgent(1) && !Plan(end,quiet).Urgent(1),"Begrenzte Bindung der Reserve");

            planner=new();
            var gaining=flank with { Captures=[new(side,1,false),default,default] };
            Plan(0,flank);
            Check(!Plan(limit,gaining).Urgent(1) && !Plan(limit+1,flank).Urgent(1),
                "Eigene Einnahme unterbricht die Wartezeit");

            planner=new();
            var distant=flank with { Own=[], Captures=[default,default,default] };
            Plan(0,distant);
            Check(!Plan(limit,distant).Urgent(1),"Kein Gegenstoß ohne eigenen Angriff");
            var order=new PlatoonOrder(Mission.Capture,map.Zones[0].Cell,Zone:0);
            var advance=distant with { Platoons=[new(1,null,map.Base(side),[Kind.Infantry],order)] };
            Check(!Plan(limit+1,advance).Urgent(1) && Plan(2*limit+1,advance).Urgent(1),
                "Anmarsch eines beauftragten Zugs");

            planner=new();
            Plan(0,flank);
            var relief=flank with { Captures=[flank.Captures[0],default,new(enemy,8,false)] };
            Check(!Plan(limit,relief).Urgent(1) && !Plan(limit+1,flank).Urgent(1),"Eigener Graben in Gefahr");
            Check(Plan(2*limit+1,flank).Urgent(1) &&
                !Plan(2*limit+2,flank with { Control=[enemy,side,side] }).Urgent(1),"Gegenstoß endet mit Einnahme");

            planner=new();
            var guarded=flank with { Contacts=[..flank.Contacts,..Defenders(1,110)] };
            // A recent wave can itself trigger relief, even without the flanking order.
            var reference=new FieldPlanner();
            reference.Assess(guarded,level,null);
            reference.Assess(guarded with { Tick=limit-1 },level,null);
            Plan(0,guarded);
            Plan(limit-1,guarded);
            Check(Plan(limit,flank).Weight[1]==reference.Assess(flank with { Tick=limit },level,null).Weight[1],
                "Zuletzt beobachtete Verteidiger");
            int clear=limit+SerreObserver.Lifetime;
            Check(Plan(clear,flank).Urgent(1),"Veraltete Sichtmeldung");
            Check(Plan(clear+1,guarded).Weight[1]==new FieldPlanner().Assess(guarded,level,null).Weight[1],
                "Verstärkung am Ziel des Gegenstoßes");

            planner=new();
            Plan(0,flank);
            Check(Plan(limit,flank).Urgent(1) &&
                !Plan(limit+1,flank with { Captures=[flank.Captures[0],default,new(null,0,true)] }).Urgent(1),
                "Umkämpften eigenen Graben schützen");
        }
    }

    private static void WinterReserve(Side side)
    {
        var mission=CampaignMission.Winter.Single(m=>m.Id==Chapter.Withdrawal);
        var game=mission.Create(side.Other(),1915);
        var view=game.Observe(side);
        var guard=view.Own.Last(p=>p.Kind.GroundTroop() && !game.Campaign!.ConvoyIds.Contains(p.Id));
        Cell? Target(int zone)
        {
            var sight=game.Observe(side) with { Contacts=Attack(view,zone,1,7) };
            game.WinterPlan(sight,Difficulty.Normal,false,new FieldPlanner().Assess(sight,Difficulty.Normal,mission.Id));
            return game.Observe(side).Own.Single(p=>p.Id==guard.Id).Target;
        }
        Check(Target(1) is Cell road && view.Map.Zones[1].Contains(road) &&
            Target(0) is Cell bend && bend.Within(view.Map.Zones[0].Cell,2),"Winterreserve · Straße und Kehre "+side);
    }

    private static void Route(CampaignMission m,Side side)
    {
        var session=new Session(()=>m.Create(side,1916),side,Difficulty.Leicht);
        var ids=session.View.Own.Where(p=>p.Kind.Captures()).Select(p=>p.Id).ToArray();
        var battle=session.Match;
        battle.Order(side,ids,OrderKind.Capture,0);
        bool sent=false;
        while (!session.Ended && battle.Tick<=m.Limit*Battle.TicksPerSecond)
        {
            session.Step();
            if (m.Id==Chapter.Longueval && !sent && battle.Campaign!.Bonus)
            {
                battle.Order(side,ids,OrderKind.Capture,1);
                sent=true;
            }
        }
        Check(battle.Campaign!.Stars>0,m.Name+" · Starttrupps gegen Wache "+side);
    }
}
