using System.Text.Json;
using Redoubt;

internal static partial class PlatoonChecks
{
    // Keep the Serre terrain but remove combat, traffic and relief at B.
    // This isolates the guide's actual steps from reactions of the formation.
    private static void ClearApproach(Side side,bool sheltered)
    {
        var map=Battle.AttackGround;
        var battle=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
        int leader=Add(battle,Kind.Infantry,new(28,10),side);
        Require(battle.Enlist(side,[leader])==null,"Freier Anmarsch in Serre");
        var run=new Session(()=>battle,side,Difficulty.Normal);
        run.BeginPlan();
        run.Select([leader],false);
        var goal=map.Zones[1].Cell;
        var pair=Battle.Compare(run.View,1,goal)!;
        Require(pair.Sheltered is {} hollow && hollow.Ticks>pair.Direct.Ticks &&
            hollow.Danger<pair.Direct.Danger && hollow.Unknown>0,"Zeit und Risiko der Mulde");
        var path=sheltered ? pair.Sheltered! : pair.Direct;
        Require(run.PlanMarch(goal,sheltered,0)==null,"Weg annehmen");
        run.FinishPlan(true);
        var visited=new List<Cell>();
        var cell=path.Start;
        for (int i=0;i<path.Ticks && cell!=goal;i++)
        {
            run.Step();
            var next=run.View.Own.Single(p=>p.Id==leader).Cell;
            if (next!=cell) visited.Add(next);
            cell=next;
        }
        Require(visited.SequenceEqual(path.Legs.Select(l=>l.At)) && run.Match.Tick==path.Ticks,
            $"Serre {side} · {(sheltered ? "Mulde" : "Hang")} · tatsächlicher Weg und Ankunft der Spitze");
    }

    private static void LossBeforeDeparture(Side side,Autonomy level,bool replace)
    {
        var battle=Field();
        battle.SetAutonomy(side,level);
        int guide=Add(battle,Kind.Infantry,new(10,9),side,1);
        int other=Add(battle,Kind.Infantry,new(10,10),side,1);
        var s=new Session(()=>battle,side,Difficulty.Normal);
        string label=$"1916 · {side} · {level} · Neubildung {replace}";
        Require(battle.Enlist(side,[guide,other])==null && battle.SetTactic(side,1,MarchTactic.Closed)==null,label);
        var original=s.View.Platoons.Single();
        s.BeginPlan();
        s.Select([guide,other],false);
        Require(s.PlanMarch(new(21,9),false,5)==null && s.Agenda is [{ Due:20,Leader:var id }] && id==guide,label);
        if (replace) s.Command(new(23,9),append:true);
        s.FinishPlan(true);
        for (int i=0;i<18;i++) s.Step();
        void Eliminate(int y)
        {
            int mg=Add(battle,Kind.Nest,new(10,y),side.Other());
            s.Step();
            Require(battle.Dismantle(side.Other(),mg)==null,label);
        }
        Eliminate(8);
        var next=s.View.Platoons.Single();
        Require(battle.Tick==19 && next.Leader==other && next.Identity==original.Identity &&
            next.Tactic==original.Tactic && next.Order==null && s.View.Members(1).Single().Id==other &&
            s.Agenda.Single().Leader==guide,label+" · eine Viertelsekunde vor Fälligkeit");
        if (!replace)
        {
            s.Step();
            s.Step();
            Require(s.Agenda.Length==0 && s.PlanFeedback?.Contains("Spitze ausgefallen")==true &&
                s.View.Platoons.Single().Order==null && !s.Waypoints.Any(),label+" · alter Zeitauftrag");
        }
        Require(battle.DirectPlatoon(side,1,Mission.Hold)==null,label+" · letzter Überlebender");
        Eliminate(11);
        Require(s.View.Platoons.Length==0,label+" · Ausfall");
        int fresh=Add(battle,Kind.Infantry,new(16,12),side);
        Require(battle.Enlist(side,[fresh])==null,label+" · neuer Zug");
        s.Select([fresh],false);
        for (int i=0;i<5;i++)
        {
            s.Step();
            Require(s.View.Platoons.Single() is { Number:1,Order:null } group && group.Identity!=original.Identity &&
                group.Leader==fresh && !s.Waypoints.Any() && s.Agenda.Length==0,label+" · geerbter Auftrag");
        }
    }

    internal static void TimedMarch()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            ClearApproach(side,false);
            ClearApproach(side,true);
            foreach (var level in Enum.GetValues<Autonomy>())
                foreach (bool replace in new[]{false,true}) LossBeforeDeparture(side,level,replace);
            Session March(out int leader,int health=140)
            {
                var field=Field();
                leader=Add(field,Kind.Infantry,new(5,9),side,health);
                int tail=Add(field,Kind.Infantry,new(5,10),side);
                int gun=Add(field,Kind.Field,new(5,14),side);
                field.Enlist(side,[leader,tail]);
                var s=new Session(()=>field,side,Difficulty.Normal);
                s.BeginPlan();
                s.Select([leader,tail,gun],false);
                Require(s.PlanMarch(new(17,9),false,1)?.Contains("andere")==true && s.Agenda.Length==1,
                    "Gemischte Auswahl mit Rückmeldung");
                var job=s.Agenda.Single();
                Require(s.Edit(job,3)==null && s.Agenda.Single().Due==12,"Verschieben");
                Require(s.Edit(s.Agenda.Single(),0,true)==null && s.Agenda.Length==0,"Streichen");
                s.UndoDraft();
                s.UndoDraft();
                Require(s.Agenda.Single()==job,"Ursprüngliche Zeit");
                s.Select([gun],false);
                s.FinishPlan(true);
                return s;
            }
            var run=March(out var guide);
            var expected=run.Agenda.Single();
            var moved=March(out _);
            moved.Select(moved.View.Members(1).Select(p=>p.Id),false);
            Cell nextGoal=new(22,9);
            moved.Command(nextGoal,append:true);
            moved.BeginPlan();
            Require(moved.Edit(moved.Agenda.Single(),2)==null &&
                moved.Waypoints.SequenceEqual([expected.Goal,nextGoal]),"Verschieben erhält das angehängte Ziel");
            moved.FinishPlan(true);
            Require(moved.Waypoints.SequenceEqual([expected.Goal,nextGoal]),"Bestätigte Marschfolge");
            for (int i=0;i<120 && moved.View.Platoons.Single().Order?.Goal!=nextGoal;i++) moved.Step();
            Require(moved.View.Platoons.Single().Order?.Goal==nextGoal,"Folge nach verschobenem Abmarsch");
            run.BeginPlan();
            run.Edit(run.Agenda.Single(),0,true);
            run.FinishPlan(false);
            Require(run.Agenda.Single()==expected,"Verwerfen bewahrt bestätigte Aufträge");
            int step=0;
            while (step+1<expected.Course.Length && run.Match.Tick<140)
            {
                run.Step();
                var cell=run.View.Own.Single(p=>p.Id==guide).Cell;
                if (cell!=expected.Course[step]) step++;
                Require(expected.Course[step]==cell && (run.Match.Tick>4 || step==0),"Spitze hält den geplanten Weg");
            }
            Require(step==expected.Course.Length-1 && run.Selection.Single()!=guide,"Zug trotz Auswahlwechsel am Ziel");
            var blocked=March(out _);
            Add(blocked.Match,Kind.Sandbags,new(10,9),side);
            for (int i=0;i<5;i++) blocked.Step();
            Require(blocked.PlanFeedback?.Contains("blockiert")==true,"Nach Planung blockierter Weg");
            var retreat=March(out _);
            retreat.RetreatAll();
            Require(retreat.Agenda.Length==0,"Rückzug widerruft den Marsch");
            var halt=March(out _);
            halt.Order(halt.View.Members(1).Select(p=>p.Id),OrderKind.Hold);
            Require(halt.Agenda.Length==0,"Gegenbefehl");
            var lost=March(out _,1);
            Add(lost.Match,Kind.Nest,new(5,8),side.Other());
            for (int i=0;i<5;i++) lost.Step();
            Require(lost.PlanFeedback?.Contains("ausgefallen")==true,"Befehl nicht an Ersatzspitze");
            var hidden=March(out _);
            var v1=hidden.View;
            Add(hidden.Match,Kind.Infantry,new(29,15),side.Other());
            var v2=hidden.View;
            Require(v1.Contacts.Length==v2.Contacts.Length,"Gegner verborgen");
            string Read(BattleView v)
            {
                var log=new FieldLog();
                log.Record(v);
                return JsonSerializer.Serialize(new { Routes=Battle.Compare(v,1,new(17,9)),Log=log.Moments,
                    Guard=new ReserveWatch().Decide(v) });
            }
            Require(Read(v1)==Read(v2),"Kein Informationsleck in Vorschau, Reaktion oder Bericht");
        }
    }

    internal static void TimedFire()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            SeparateSalvos(side);
            AttackChecks.FireWarnings(side);
            var field=Field();
            int gun=Add(field,Kind.Field,new(10,9),side);
            Add(field,Kind.Infantry,new(14,9),side);
            int enemy=Add(field,Kind.Infantry,new(15,9),side.Other(),1);
            var s=new Session(()=>field,side,Difficulty.Normal);
            s.Select([gun],false);
            s.BeginPlan();
            var preview=s.FirePreview(s.View,new(15,9),3,false);
            Require(s.Danger(s.View,[],preview)==FireDanger.Preview,"Unbestätigte Vorschau");
            Require(s.View.Contacts.Any(p=>p.Id==enemy) && s.PlanFire(new(15,9),3)==null,"Erkanntes Feuerziel");
            Require(s.Danger(s.View,s.Agenda,preview)==FireDanger.Planned,"Eigengefährdung im Zielraum");
            s.FinishPlan(true);
            for (int i=0;i<13;i++) s.Step();
            Require(s.PlanFeedback?.Contains("Zielkontakt verloren")==true,"Verlorener Zielkontakt beendet den Auftrag");
            var line=new Session(()=>Battle.RailwayHollow(side),side,Difficulty.Normal);
            var goal=line.View.Map.Zones[1].Cell;
            line.BeginPlan();
            Require(line.PlanFire(goal,2,true)==null,"Feuer planen");
            line.FinishPlan(true);
            line.StopBarrage();
            Require(line.Agenda.Length==0,"Feuer vor Beginn abgebrochen");
            line.BeginPlan();
            line.PlanFire(goal,0,true);
            line.FinishPlan(true);
            line.Step();
            var incoming=line.View.Incoming.Single(x=>x.Side==side);
            line.StopBarrage();
            Require(line.View.Incoming.Contains(incoming),"Geschoss nach Abbruch im Flug");
            for (int i=0;i<Battle.WarningTicks;i++) line.Step();
            Require(line.Match.Rolling==null && !line.View.Incoming.Contains(incoming) &&
                line.View.Ammunition==Battle.StartingAmmunition-Kind.Field.Info().AmmunitionCost,"Nur ein Schuss");
            var dry=new Session(()=>Battle.RailwayHollow(side),side,Difficulty.Normal);
            dry.BeginPlan();
            Require(dry.PlanFire(goal,16,true)==null,"Munition bei Planung vorhanden");
            dry.FinishPlan(true);
            Require(dry.Match.StartRolling(new(side,1,false,false) { Target=goal })==null,"Zwischenzeitlicher Verbrauch");
            for (int i=0;i<65;i++) dry.Step();
            Require(dry.PlanFeedback?.Contains("Munition")==true,"Erneute Munitionsprüfung bei Ausführung");
            dry.BeginPlan();
            Require(dry.PlanFire(goal,0,true)?.Contains("Munition")==true,"Keine zweite Walze ohne Munition");
            var duel=new Duel(new DuelSettings(6,DuelMode.Verdun,side),side,1916);
            Require(!duel.Session.BeginPlan() && duel.Session.PlanFire(goal,0)!=null,"Keine lokale Duellpause");
        }
    }

    private static void SeparateSalvos(Side side)
    {
        var battle=Field();
        int first=Add(battle,Kind.Field,new(5,8),side);
        int second=Add(battle,Kind.Field,new(5,10),side);
        var s=new Session(()=>battle,side,Difficulty.Normal);
        Cell goal=new(12,9);
        s.BeginPlan();
        foreach (int id in new[]{first,second})
        {
            s.Select([id],false);
            Require(s.PlanFire(goal,0)==null,"Gleichzeitige Feuerstöße");
        }
        var chosen=s.Agenda[1];
        s.Select([first],false);
        Require(s.DispatchLabel(s.View,s.Agenda[0])=="Stoß B1" && s.DispatchLabel(s.View,chosen)=="Stoß B2",
            "Gleichzeitige Feuerstöße zeigen die jeweilige Batterie");
        Require(s.Edit(chosen,2)==null && s.Edit(chosen,0,true)!=null,"Veralteter Eintrag darf keinen anderen Stoß streichen");
        s.UndoDraft();
        Require(s.Edit(chosen,0,true)==null && s.Waypoints.SequenceEqual([goal]),"Nur den zweiten Feuerstoß streichen");
        s.UndoDraft();
        Require(s.Edit(chosen,2)==null,"Zweiten Stoß verschieben");
        s.FinishPlan(true);
        s.Step();
        Require(s.View.Own.Single(p=>p.Id==first).LastAttack==1 &&
            s.View.Own.Single(p=>p.Id==second).LastAttack!=1,"Gleiche Feuerstöße behalten ihre Empfänger");
    }
}
