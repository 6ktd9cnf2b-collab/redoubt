using Redoubt;

internal static partial class PlatoonChecks
{
    private static void Templates()
    {
        TrainingPriorities();
        WaitingForSupply();
        PendingPlatoons();
        ReplacementSlots();
        OnlyExit();
        var g=Field();
        int school=Add(g,Kind.Barracks,new(9,8));
        int free=Add(g,Kind.Infantry,new(8,10));
        int held=Add(g,Kind.Infantry,new(7,9));
        int distant=Add(g,Kind.Infantry,new(19,12));
        var plan=new PlatoonPlan([Kind.Infantry,Kind.Infantry,Kind.Sniper,Kind.Pioneer],true);
        Require(g.PlanOfficer(Blue,school,new([Kind.Officer]))!=null &&
            g.PlanOfficer(Gold,school,plan)!=null && !g.Observe(Blue).Training.Any(),"Ungültiger Zugplan");
        Require(g.Train(Blue,school,Kind.Officer,2)==null,"Offiziersserie");
        Step(g,10);
        Require(g.PlanOfficer(Blue,school,new([]),0)==null &&
            g.Observe(Blue).Training[school].Batches is [{Count:2}],
            "Unveränderte Offiziersserie beim Bestätigen nicht aufteilen");
        var before=g.Observe(Blue);
        Require(g.PlanOfficer(Blue,school,plan,0)==null &&
            g.PlanOfficer(Blue,school,plan with { TakeFree=false })==null,"Zugplan während der Ausbildung");
        var line=g.Observe(Blue).Training[school];
        Require(line.Batches.Length==3 && line.Batches[0].Plan==plan && line.Batches[1].Plan==null &&
            line.ReadyAt==before.Training[school].ReadyAt && before.Supply==g.Observe(Blue).Supply &&
            before.Training[school].Batches.Length==1,"Plan nicht getrennt oder Zeit/Kosten geändert");
        Require(g.CancelTraining(Blue,school,2,true) && g.CancelTraining(Blue,school,1,true),"Weitere Pläne stornieren");
        g.Order(Blue,[held],OrderKind.Hold);
        Step(g,Kind.Officer.Info().BuildTicks-10);
        var view=g.Observe(Blue);
        var group=view.Platoons.Single();
        int officer=group.Leader!.Value;
        Require(view.Members(1).Select(p=>p.Id).ToHashSet().SetEquals([free,officer]) &&
            view.Own.Single(p=>p.Id==held).CanRelease && view.Own.Single(p=>p.Id==distant).PlatoonNumber==null &&
            view.Pending(1,Kind.Infantry)==1 && view.Pending(1,Kind.Sniper)==1 && view.Pending(1,Kind.Pioneer)==1,
            "Verfügbarkeit erst beim Austritt prüfen, fehlende Trupps einmal bestellen");
        Require(g.FormPlatoon(Blue,officer,plan)!=null && g.Observe(Blue).Training[school].Count==3,"Doppelbestellung");
        int late=Add(g,Kind.Infantry,new(9,11));
        g.Advance();
        Require(g.Observe(Blue).Own.Single(p=>p.Id==late).PlatoonNumber==null,"Keine dauerhafte Übernahme");
        var more=plan with { Roster=plan.Roster.Add(Kind.Infantry).Add(Kind.Medic) };
        Require(g.FormPlatoon(Blue,officer,more)!=null && g.TrainForOfficer(Blue,officer,Kind.Medic)==null &&
            g.Observe(Blue).Pending(1,Kind.Medic)==1 && g.Enlist(Blue,[officer,late])==null,
            "Bestehende Züge durch Einzelbestellungen und Unterstellen erweitern");
        Require(g.CancelTraining(Blue,school,3,true) &&
            g.Observe(Blue).Platoons.Single().Strength.Length==5,"Storno gibt den neuen Platz frei");
        var plain=Field();
        int post=Add(plain,Kind.Barracks,new(8,8));
        var gather=new PlatoonPlan([],true);
        Require(plain.PlanOfficer(Blue,post,gather)==null,"Freie Infanterie ohne Vorlage");
        int infantry=Add(plain,Kind.Infantry,new(9,10));
        Step(plain,Kind.Officer.Info().BuildTicks);
        var after=plain.Observe(Blue);
        Require(after.Members(1).Any(p=>p.Id==infantry) && after.Training.Count==0 &&
            after.Supply==Battle.StartingSupply-Kind.Officer.Info().Cost+Battle.BaseIncome*8,"Nur den Offizier berechnen");
        for (int i=1;i<Platoon.PerSide;i++) Require(plain.PlanOfficer(Blue,post,plan)==null,"Reservierung");
        int spare=Add(plain,Kind.Officer,new(7,7));
        int unit=Add(plain,Kind.Infantry,new(7,6));
        Require(!plain.Observe(Blue).CanFormPlatoon && plain.PlanOfficer(Blue,post,plan)!=null &&
            plain.Enlist(Blue,[spare,unit])!=null && plain.Observe(Gold).CanFormPlatoon &&
            plain.CancelTraining(Blue,post,0,true) && plain.Enlist(Blue,[spare,unit])==null,
            "Zehn Züge einschließlich Plänen, Storno und Seitentrennung");
    }

    private static void TrainingPriorities()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            var g=Field();
            int school=Add(g,Kind.Barracks,new(6,8),side);
            int other=Add(g,Kind.Barracks,new(23,8),side);
            var first=new PlatoonPlan([Kind.Infantry,Kind.Infantry,Kind.Medic]);
            var second=new PlatoonPlan([Kind.Sniper]);
            Require(g.PlanOfficer(side,school,first)==null && g.PlanOfficer(side,school,second)==null &&
                g.PlanOfficer(side,other,new([Kind.Pioneer]))==null,"Drei Zugpläne an zwei Kasernen");
            Step(g,Kind.Officer.Info().BuildTicks);
            var view=g.Observe(side);
            Require(view.Training[school].Batches is [{Kind:Kind.Infantry,Count:2,PlatoonNumber:1},
                {Kind:Kind.Medic,PlatoonNumber:1},{Plan:var queued}] && queued==second &&
                view.Training[other].Batches is [{Kind:Kind.Pioneer,PlatoonNumber:2}] &&
                view.Supply==Battle.StartingSupply+Battle.BaseIncome*8-2*Kind.Officer.Info().Cost-
                    Kind.Infantry.Info().Cost-Kind.Pioneer.Info().Cost,"Jeder Zug bleibt an seiner Kaserne");
            Step(g,2);
            var before=g.Observe(side);
            Require(g.Train(side,school,Kind.Pioneer)==null && g.Train(side,school,Kind.Medic)==null,
                "Freie Spezialisten während der Infanterieserie");
            var line=g.Observe(side).Training[school];
            Require(line.ReadyAt==before.Training[school].ReadyAt && before.Supply==g.Observe(side).Supply &&
                before.Training[school].Batches[0].Count==2 && line.Batches.SequenceEqual([
                new(Kind.Infantry,1,1,1),new(Kind.Pioneer,1),new(Kind.Medic,1),
                new(Kind.Infantry,1,1,1),new(Kind.Medic,1,1,1),new Batch(Kind.Officer,1) { Plan=second }]),
                "Nur die laufende Einheit bleibt vor den freien Spezialisten");
            Require(g.CancelTraining(side,school,3,true) && g.Observe(side).Platoons[0].Strength.Length==2,
                "Storno des abgetrennten Restauftrags");
            Step(g,Kind.Infantry.Info().BuildTicks-2);
            Require(g.Observe(side).Training[school].Current==Kind.Pioneer &&
                g.Observe(side).Members(1).Count()==2,"Pionier direkt nach der laufenden Einheit");
        }

        var game=Field();
        int post=Add(game,Kind.Barracks,new(9,8));
        Add(game,Kind.Barracks,new(22,8));
        Require(game.PlanOfficer(Blue,post,new([Kind.Infantry,Kind.Medic]))==null &&
            game.PlanOfficer(Blue,post,new([Kind.Pioneer]))==null,"Zwei Zugpläne");
        Step(game,Kind.Officer.Info().BuildTicks+Kind.Infantry.Info().BuildTicks+Kind.Medic.Info().BuildTicks);
        var after=game.Observe(Blue);
        Require(after.Members(1).Count()==3 && after.Platoons.Length==1 && after.Training.Count==1 &&
            after.Training[post].Batches is [{Kind:Kind.Officer,Plan:not null}] &&
            after.Training[post].ReadyAt==game.Tick+Kind.Officer.Info().BuildTicks,
            "Erst den Zug fertigstellen, auch wenn eine andere Kaserne leer ist");
        Step(game,Kind.Officer.Info().BuildTicks+Kind.Pioneer.Info().BuildTicks);
        Require(game.Observe(Blue).Members(2).Count()==2 && game.Observe(Blue).Training.Count==0,
            "Zweiter Zug vollständig ausgebildet");
    }

    private static void WaitingForSupply()
    {
        var g=Field();
        int post=Add(g,Kind.Barracks,new(6,8));
        Require(g.PlanOfficer(Blue,post,new([Kind.Flame]))==null &&
            g.PlanOfficer(Blue,post,new([Kind.Infantry]))==null &&
            g.Train(Blue,Add(g,Kind.Barracks,new(15,8)),Kind.Officer)==null &&
            g.Train(Blue,Add(g,Kind.Barracks,new(24,8)),Kind.Officer)==null,"Nachschub auf drei Kasernen verteilen");
        Step(g,Kind.Officer.Info().BuildTicks);
        TrainingLine Line()=>g.Observe(Blue).Training[post];
        Require(Line() is {Current:Kind.Flame,ReadyAt:null} &&
            g.Train(Blue,post,Kind.Medic)==null && Line().Current==Kind.Medic &&
            Line().ReadyAt==g.Tick+Kind.Medic.Info().BuildTicks,"Freier Sanitäter vor einem noch unbezahlten Trupp");
        Step(g,Kind.Medic.Info().BuildTicks);
        Require(Line() is {ReadyAt:null,Batches:[{Kind:Kind.Flame,PlatoonNumber:1},{Plan:not null}]},
            "Angefangener Zug wartet nach dem Sanitäter weiter auf Nachschub");
        Step(g,12*Battle.TicksPerSecond);
        Require(Line() is {Current:Kind.Flame,ReadyAt:not null},"Mit genügend Nachschub denselben Zug fortsetzen");
    }

    private static void PendingPlatoons()
    {
        var g=Field();
        int post=Add(g,Kind.Barracks,new(6,8));
        int first=Add(g,Kind.Officer,new(10,8));
        int second=Add(g,Kind.Officer,new(11,8));
        Require(g.Train(Blue,post,Kind.Medic)==null &&
            g.TrainForOfficer(Blue,first,Kind.Infantry)==null &&
            g.TrainForOfficer(Blue,second,Kind.Medic)==null &&
            g.TrainForOfficer(Blue,first,Kind.Pioneer)==null,"Abwechselnd bei zwei Offizieren bestellen");
        Step(g,Kind.Medic.Info().BuildTicks);
        Require(g.Observe(Blue).Training[post].Batches is [
            {Kind:Kind.Infantry,PlatoonNumber:1},{Kind:Kind.Pioneer,PlatoonNumber:1},{Kind:Kind.Medic,PlatoonNumber:2}],
            "Alle offenen Einzelbestellungen des begonnenen Zugs vor dem nächsten Zug");
    }

    private static void ReplacementSlots()
    {
        foreach (bool demolish in new[]{false,true})
        {
            var g=Field();
            int post=Add(g,Kind.Barracks,new(3,8));
            int officer=Add(g,Kind.Officer,new(7,8));
            int first=Add(g,Kind.Infantry,new(10,8),hp:1);
            int second=Add(g,Kind.Infantry,new(10,9),hp:1);
            int nest=Add(g,Kind.Nest,new(11,8),Gold);
            g.Enlist(Blue,[officer,first,second]);
            g.Order(Blue,[first,second],OrderKind.Hold);
            Step(g,5);
            g.Dismantle(Gold,nest);
            Require(g.Observe(Blue).Members(1).Count()==1,"Zwei Ausfälle bei intakter Führung");
            Require(g.TrainForOfficer(Blue,officer,Kind.Infantry)==null &&
                g.TrainForOfficer(Blue,officer,Kind.Medic)==null,"Eine Ersatzinfanterie und einen neuen Sanitäter bestellen");
            var line=g.Observe(Blue).Training[post];
            Require(demolish ? g.Dismantle(Blue,post)==null :
                g.CancelTraining(Blue,post,0,false) && g.CancelTraining(Blue,post,0,true),
                "Ersatz und Neuzugang zurücknehmen");
            var view=g.Observe(Blue);
            Require(line.Batches[0].NewSlots==0 && line.Batches[1].NewSlots==1 &&
                view.Missing(view.Platoons.Single()).Single()==new Batch(Kind.Infantry,2,1),
                "Nur neue Plätze freigeben, Ersatzsoll erhalten");
            if (!demolish)
                Require(g.Reinforce(Blue,1)==null && g.Reinforce(Blue,1)!=null &&
                    g.Observe(Blue).Training[post].Batches is [{Kind:Kind.Infantry,Count:2,PlatoonNumber:1,NewSlots:0}],
                    "Bei intakter Führung nur die beiden fehlenden Trupps nachbestellen");
        }
    }

    private static void OnlyExit()
    {
        var g=Field();
        int post=Add(g,Kind.Barracks,new(9,8));
        foreach (var door in Board.Cardinal(new(9,8)).Where(c=>c.Y!=9))
            Add(g,Kind.Sandbags,door);
        Require(g.PlanOfficer(Blue,post,new([Kind.Infantry,Kind.Infantry,Kind.Infantry]))==null,
            "Zug an einer Kaserne mit nur einem Ausgang");
        Step(g,Kind.Officer.Info().BuildTicks);
        int officer=g.Observe(Blue).Platoons.Single().Leader!.Value;
        g.Order(Blue,[officer],OrderKind.Stop);
        Step(g,Kind.Infantry.Info().BuildTicks+1);
        Require(g.Observe(Blue).Members(1).Single() is {Halted:true, Cell:{X:9,Y:9}},
            "Persönlicher Halt am Kasernenausgang");
        g.Release(Blue,[officer]);
        Step(g,2*Kind.Infantry.Info().BuildTicks+8);
        var view=g.Observe(Blue);
        Require(view.Members(1).Count()==4 && view.Training.Count==0,
            "Offizier blockiert den einzigen Ausgang für seinen eigenen Zug");
    }

    private static void SuccessionChecks()
    {
        TransferFromHouse();
        static Battle Orphan(bool blocked=false,bool underFire=false,bool casualty=false)
        {
            var g=Field(terrain:rows=>
            {
                if (blocked)
                    foreach (var cell in Board.Cardinal(new(13,8))) rows[cell.Y][cell.X]='T';
            });
            int fallen=Add(g,Kind.Officer,new(9,8),hp:1);
            int soldier=Add(g,Kind.Infantry,new(10,8),hp:casualty ? 1 : null);
            g.Enlist(Blue,casualty ? [fallen,soldier,Add(g,Kind.Pioneer,new(10,10))] : [fallen,soldier]);
            g.DirectPlatoon(Blue,1,Mission.Defend,new(9,8));
            int nest=Add(g,Kind.Nest,new(8,8),Gold);
            Step(g,casualty ? 5 : 1);
            if (!underFire) g.Dismantle(Gold,nest);
            Require(g.Observe(Blue).Platoons.Single().Leader==null,"Führungsloser Zug für Übergabe");
            return g;
        }
        static int Target(Battle game)
        {
            int id=Add(game,Kind.Officer,new(12,9));
            Require(game.Enlist(Blue,[id,Add(game,Kind.Pioneer,new(12,10))])==null,"Aufnehmender Zug");
            return id;
        }
        var g=Orphan();
        var order=g.Observe(Blue).Platoons.Single().Order;
        Target(g);
        int free=Add(g,Kind.Officer,new(13,9));
        Step(g,4);
        var view=g.Observe(Blue);
        var offer=new OfficerOffer(free,null);
        Require(view.Succession==Succession.Suggest && view.Platoons[0].Offer==offer &&
            view.Platoons[0].Leader==null && view.Members(1).Count()==1,"Nur vorschlagen, freier Offizier zuerst");
        Require(g.AcceptOffer(Blue,1,offer)==null,"Angebot bestätigen");
        Step(g,32);
        Require(g.Observe(Blue).Platoons[0].Leader==free && g.Observe(Blue).Platoons[0].Order==order,
            "Freier Offizier setzt ursprünglichen Auftrag fort");
        var a=Orphan();
        int target=Target(a);
        a.SetSuccession(Blue,Succession.Hold);
        Step(a,4);
        Require(a.Observe(Blue).Platoons[0].Offer==null,"Zusammenhalten ohne Vorschlag");
        a.SetSuccession(Blue,Succession.Suggest);
        var move=new OfficerOffer(target,2);
        Require(a.Observe(Blue).Platoons[0].Offer==move,"Anschluss an Zug in Sichtweite");
        int id=a.Observe(Blue).Members(1).Single().Id;
        a.Order(Blue,[id],OrderKind.Hold);
        Require(a.AcceptOffer(Blue,1,move)!=null && a.Observe(Blue).Platoons[0].Offer==null,
            "Veralteter Vorschlag nach Einzelbefehl verschwindet");
        a.SetSuccession(Blue,Succession.Automatic);
        Step(a,4);
        Require(a.Observe(Blue).Members(1).Single().CanRelease,"Automatik lässt Einzelbefehl bestehen");
        a.Release(Blue,[id]);
        Step(a,4);
        Require(a.Observe(Blue).Platoons.Single().Leader==target && a.Observe(Blue).Members(2).Count()==3,
            "Gemeinsamer automatischer Anschluss");
        var b=Orphan();
        int leader=Target(b);
        Add(b,Kind.Barracks,new(4,8));
        b.TrainForOfficer(Blue,leader,Kind.Infantry,11);
        b.SetSuccession(Blue,Succession.Automatic);
        Step(b,4);
        Require(b.Observe(Blue).Platoons.Length==2,"Reservierte Plätze im Zielzug");
        Require(b.Reinforce(Blue,1)==null,"Ersatz bestellen");
        Add(b,Kind.Officer,new(11,10));
        Step(b,4);
        Require(b.Observe(Blue).Platoons[0] is {Leader:null,Replacement:null,Offer:null} &&
            b.Observe(Blue).Pending(1,Kind.Officer)==1,"Bestellter Ersatz hat Vorrang");

        var closed=Orphan(blocked:true);
        Add(closed,Kind.Officer,new(13,8));
        Step(closed,4);
        Require(closed.Observe(Blue).Platoons[0].Offer==null,"Sichtweite allein reicht nicht für eine Übergabe");
        var danger=Orphan(underFire:true);
        int nearby=Add(danger,Kind.Officer,new(10,9));
        danger.SetSuccession(Blue,Succession.Suggest);
        Require(danger.AcceptOffer(Blue,1,new(nearby,null))==null,
            "Freier Offizier bereits vor Ort, keine Annäherung unter Beschuss notwendig");
        danger.Advance();
        Require(danger.Observe(Blue).Platoons.Single().Leader==nearby,"Führung vor Ort übernommen");

        var empty=Orphan(casualty:true);
        int last=empty.Observe(Blue).Members(1).Single().Id;
        int school=Add(empty,Kind.Barracks,new(3,8));
        Require(empty.Reinforce(Blue,1)==null,"Ersatz vor dem Herauslösen");
        int? ready=empty.Observe(Blue).Training[school].ReadyAt;
        Require(empty.Detach(Blue,1,[last])==null &&
            empty.Observe(Blue).Platoons.Length==0 && empty.Observe(Blue).Training[school].ReadyAt==ready &&
            empty.Observe(Blue).Pending(1,Kind.Officer)==0,"Letztes Mitglied herauslösen, Bestellung erhalten");

        foreach (var mode in new[]{Succession.Suggest,Succession.Automatic})
        {
            var two=Orphan();
            int next=Add(two,Kind.Officer,new(10,14),hp:1);
            two.Enlist(Blue,[next,Add(two,Kind.Infantry,new(10,13))]);
            int bunker=Add(two,Kind.Nest,new(10,15),Gold);
            two.Advance();
            two.Dismantle(Gold,bunker);
            int spare=Add(two,Kind.Officer,new(10,11));
            two.SetSuccession(Blue,mode);
            Step(two,2);
            if (mode==Succession.Suggest)
            {
                var suggestion=new OfficerOffer(spare,null);
                Require(two.Observe(Blue).Platoons.All(p=>p.Offer==suggestion) &&
                    two.AcceptOffer(Blue,1,suggestion)==null,"Zwei Vorschläge für denselben Offizier");
            }
            var candidates=two.Observe(Blue).Platoons;
            Require(candidates.Length==2 && candidates.Count(p=>p.Replacement==spare)==1 &&
                candidates.All(p=>p.Leader==null && p.Offer==null),
                "Freier Offizier darf nur einen Zug übernehmen, konkurrierende Vorschläge verfallen sofort");
        }
    }

    private static void TransferFromHouse()
    {
        var g=Field(terrain:rows=>{ rows[8][8]='O'; rows[8][11]='#'; });
        int leader=Add(g,Kind.Officer,new(8,8),hp:1);
        int guard=Add(g,Kind.Infantry,new(10,8));
        g.Enlist(Blue,[leader,guard]);
        g.DirectPlatoon(Blue,1,Mission.Defend,new(8,8));
        Piece Soldier()=>g.Observe(Blue).Own.Single(p=>p.Id==guard);
        Step(g,10);
        Require(Soldier().DefenceHouse,"Trupp fehlt am automatischen Hausposten");
        int nest=Add(g,Kind.Nest,new(7,8),Gold);
        g.Advance();
        g.Dismantle(Gold,nest);
        int next=Add(g,Kind.Officer,new(14,8));
        g.Enlist(Blue,[next,Add(g,Kind.Pioneer,new(14,10))]);
        g.SetSuccession(Blue,Succession.Suggest);
        Require(g.AcceptOffer(Blue,1,new(next,2))==null,"Anschluss aus der Hausverteidigung");
        Require(!Soldier().BoundToHouse,"Anschluss macht aus automatischer Deckung einen persönlichen Hausbefehl");
        g.DirectPlatoon(Blue,2,Mission.Position,new(23,8));
        Step(g,100);
        Require(Soldier().PlatoonNumber==2 && !Soldier().Garrisoned && Soldier().Cell.Within(new(23,8),6),
            "Verteidiger verlässt das Haus und folgt dem neuen Offizier");
    }
}
