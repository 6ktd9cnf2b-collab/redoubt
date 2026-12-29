using Redoubt;

internal static partial class AttackChecks
{
    private static Session Start(Side side,int seed=1916,Difficulty level=Difficulty.Normal) =>
        new(()=>Battle.Coordinated(side,seed),side,level);

    private static void Require(bool ok,string? reason)
    {
        if (!ok) throw new Exception(reason);
    }

    private static void Choose(Session s,int number) => s.Select(s.View.Members(number).Select(p=>p.Id),false);
    private static Cell B(Session s) => s.View.Map.Zones[1].Cell;

    private static Session Trial(Side side,int seed,Difficulty level,string plan,int reserve,bool print=true,int? gunAt=null)
    {
        var s=Start(side,seed,level);
        bool feint=plan=="Finte";
        bool hollow=plan=="Mulde";
        Require(s.BeginPlan(),"Planung");
        Choose(s,1);
        Require(s.PlanMarch(s.View.Map.Zones[feint ? 0 : 1].Cell,hollow,0)==null,plan);
        Require(s.PlanFire(B(s),gunAt ?? (hollow ? 8 : 3),true)==null,"Batterie");
        s.FinishPlan(true);
        var b=s.View.Map.Zones[1];
        int? contact=null,arrival=null,capture=null;
        int risk=0,held=0;
        bool reacted=false;
        while (!s.Ended)
        {
            if (s.Match.Tick==32)
            {
                Require(s.BeginPlan(),"Gemeinsamer Zeitpunkt");
                Choose(s,2);
                Require(s.PlanMarch(B(s),false,reserve-8)==null,"Reserve");
                s.FinishPlan(true);
            }
            s.Step();
            var view=s.View;
            if (view.Tick==81 && feint && view.Members(1).Any())
            {
                Choose(s,1);
                s.Order(s.Selection,OrderKind.Capture,1);
            }
            if (s.PlanFeedback is {} msg && msg.Contains("entfällt")) throw new Exception(msg);
            var team=view.Own.Where(p=>p.Kind.GroundTroop()).ToArray();
            if (contact==null && team.Any(p=>view.Contacts.Any(t=>t.Kind.Captures() && p.Sees(t.Cell,view.Tick))))
                contact=view.Tick;
            if (team.Any(p=>b.Contains(p.Cell))) arrival??=view.Tick;
            if (team.Any(view.OwnBlastRisk)) risk++;
            if (view.Control[1]==side)
            {
                capture??=view.Tick;
                held++;
            }
            if (feint && !reacted)
                reacted=s.Match.Observe(side.Other()).Platoons.Any(g=>g.Number==2 && g.Order?.Zone==0);
        }
        var run=s.Match.Journal!;
        var report=run.Report!;
        Require(report.FirstCaptureB(side)==(true,capture),"Erste Einnahme von B im Rückblick");
        int left=report.Units.Skip(5).Count(p=>!p.Lost);
        string Time(int? ticks) => ticks.HasValue ? (ticks.Value/4d).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-";
        if (print) Console.WriteLine(FormattableString.Invariant($"{seed},{level},{side},{plan},{reserve},{gunAt ?? (hollow ? 8 : 3)},{Time(contact)},{Time(arrival)},{Time(capture)},{risk/4d},{report.Lost},{held/4d},{s.Match.Campaign!.Serre!.Longest/4d},{left},{report.NeedsRelief},{report.Won},{reacted}"));
        return s;
    }

    internal static void Reference()
    {
        Console.WriteLine("seed,level,side,plan,reserveSeconds,fireSeconds,contactSeconds,entrySeconds,captureSeconds,riskSeconds,losses,heldSeconds,longestSeconds,reserveAlive,relief,win,reactedToFeint");
        foreach (var side in Enum.GetValues<Side>())
        {
            foreach (var plan in new[]{"Hang","Mulde","Finte"})
                Trial(side,1916,Difficulty.Normal,plan,12);
            Trial(side,1916,Difficulty.Normal,"Hang",36);
            Trial(side,1916,Difficulty.Normal,"Hang",12,gunAt:14);
            foreach (var level in Enum.GetValues<Difficulty>())
                foreach (var plan in new[]{"Hang","Mulde","Finte"})
                    Trial(side,5072891+(int)level,level,plan,12);
        }
    }

    internal static void FireWarnings(Side side)
    {
        foreach (int delay in new[]{3,8,14})
        {
            var plan=Start(side);
            Require(plan.BeginPlan(),"Angriffspause");
            Choose(plan,1);
            Require(plan.PlanMarch(B(plan),false,0)==null,"Erster Marsch");
            var v=plan.View;
            var preview=plan.FirePreview(v,B(plan),delay,true);
            int first=delay==3 ? 4 : side==Side.Blue ? 1 : delay==8 ? 3 : 2;
            var hint=plan.FireWarning(v,plan.Agenda,preview);
            Require(hint.Stage==FireDanger.Preview && hint.Conflict==new FireConflict(1,first,true) &&
                hint.Troops.SequenceEqual([plan.Agenda.Single().Leader]),
                $"Vorschau {side} +{delay} · {hint.Conflict}");
            Require(plan.FireWarning(v,plan.Agenda,plan.FirePreview(v,B(plan),60,true)).Troops.IsEmpty,
                "Keine Vorschau außerhalb des Zeitfensters");
            var line=new RollingFire(side,1,false,false) { Target=B(plan) };
            var unit=v.Members(2).First() with { Cell=line.Line(0)[0] };
            var second=v.Members(1).First() with { Cell=line.Line(3)[^1] };
            var present=v with { Own=[unit,second] };
            var position=plan.FireWarning(present,[],preview);
            Require(position.Stage==FireDanger.Preview && position.Conflict==new FireConflict(2,1,false) &&
                position.Troops.SequenceEqual([unit.Id,second.Id]),"Erste Linie und beide gefährdeten Standorte");
            Require(plan.Danger(present,[],null,out var empty)==FireDanger.None && empty==null,
                "Keine Gefahr ohne Vorschau oder Feuerauftrag");
            Require(plan.PlanFire(B(plan),delay,true)==null,"Walze vormerken");
            Choose(plan,2);
            var queued=plan.FireWarning(v,plan.Agenda,null);
            Require(queued.Stage==FireDanger.Planned && queued.Conflict==hint.Conflict &&
                queued.Troops.SequenceEqual(hint.Troops),
                "Auswahlwechsel darf die Warnung nicht ändern");
            Require(plan.Edit(plan.Agenda.Single(o=>!o.Fire),60)==null &&
                plan.Danger(v,plan.Agenda,null,out var moved)==FireDanger.None && moved==null,
                "Marsch nach der Walze");
            plan.UndoDraft();
            Require(plan.Danger(v,plan.Agenda,null,out var restored)==FireDanger.Planned && restored==hint.Conflict,
                "Widerruf stellt den Konflikt wieder her");
            Require(plan.Edit(plan.Agenda.Single(o=>o.Fire),0,true)==null &&
                plan.Danger(v,plan.Agenda,null,out var removed)==FireDanger.None && removed==null,
                "Kein geplanter Beschuss nach dem Streichen");
        }
        foreach (int start in new[]{-1,3,14})
        foreach (bool stop in start==14 ? new[]{false,true} : new[]{false})
        {
            var s=Start(side);
            s.BeginPlan();
            Choose(s,1);
            Require(s.PlanMarch(B(s),false,0)==null,"Hang");
            Choose(s,2);
            Require(s.PlanMarch(B(s),false,12)==null,"Reserve");
            if (start>=0) Require(s.PlanFire(B(s),start,true)==null,"Feuerwalze");
            s.FinishPlan(true);
            int? first=null,ammunition=null;
            int exposed=0;
            while (!s.Ended)
            {
                s.Step();
                var v=s.View;
                bool threatened=v.Own.Any(v.OwnBlastRisk);
                if (threatened) exposed++;
                var risk=s.Danger(v,s.Agenda,null,out var detail);
                Require((risk==FireDanger.Incoming)==threatened && (!threatened || detail==null),
                    $"Serre 1916 {side} · Feuer +{start} · Schritt {v.Tick} · Einschlag {threatened}, Anzeige {risk}");
                if (threatened && first==null)
                {
                    first=v.Tick;
                    if (stop)
                    {
                        Require(s.FireWarning(v,s.Agenda,null).Troops.SequenceEqual(v.Own.Where(v.OwnBlastRisk).Select(p=>p.Id)),
                            "Bei anfliegenden Geschossen nur akut gefährdete Trupps markieren");
                        ammunition=v.Ammunition;
                        s.BeginPlan();
                        s.StopBarrage();
                        s.FinishPlan(true);
                        Require(s.Match.ActiveBarrage(side)==null && s.Danger(s.View,s.Agenda,null)==FireDanger.Incoming,
                            "Warnung nach Feuerstopp");
                    }
                }
                if (stop && first!=null && v.Tick==first+Battle.WarningTicks)
                {
                    Require(s.Match.Rolling==null && risk==FireDanger.None && v.Ammunition==ammunition &&
                        !v.Incoming.Any(p=>p.Side==side),
                        "Nach letztem Einschlag · keine neue Salve oder alte Warnung");
                    break;
                }
                if (start<0) Require(risk==FireDanger.None,"Warnung ohne Schuss oder Entwurf");
            }
            Require(start==14 ? first==(side==Side.Blue ? 57 : 87) : first==null,"Erste Eigengefährdung");
            if (start==14 && !stop) Require(exposed==(side==Side.Blue ? 18 : 11),"Dauer der Eigengefährdung");
        }
    }

    internal static void Opportunities()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            var s=new Session(()=>Battle.ConnectionDrill(),side,Difficulty.Normal);
            var view=s.View;
            var work=SupplyLine.Preview(view)!;
            Require(s.Opportunity(s.View)?.Contains("Verbindung")==true && s.Match.Dig(side,work)==null,"Lücke");
            Require(s.Opportunity(s.View)?.Contains("schützen")==true,"Schutz während der Arbeit");
            for (int i=0;i<work.Seconds*4;i++) s.Step();
            Require(s.View.Connection!.Open && s.Opportunity(s.View)==null,"Zwischenziel erlischt");
            foreach (bool change in new[]{false,true})
            {
                var game=Start(side).Match;
                var zone=game.Map.Zones[0].Cell;
                var troop=new Piece(101,side,Kind.Infantry,zone,140);
                Piece[] Pair(int i)=>[troop with { Cell=game.Map.Zones[i].Cell },
                    troop with { Id=102,Cell=game.Map.Zones[i].Cell with { Y=game.Map.Zones[i].Cell.Y+1 } }];
                foreach (int tick in new[]{0,8,16,24,32,39,40,48,56,64,80})
                {
                    var defense=game.Observe(side.Other());
                    Piece[] contacts=tick==0 ? [troop] : tick==8 ? Pair(0) : change && tick>=24 ? Pair(2) : [];
                    game.GuardApproaches(defense with { Tick=tick,Contacts=contacts },game.Watch!);
                    var guards=game.Observe(side.Other()).Platoons;
                    int expected=change && tick>=24 ? 2 : tick is >=8 and <40 ? 0 : 1;
                    Require(guards[0].Order?.Zone==1 && guards[1].Order?.Zone==expected,
                        $"Serre 1916 {side} · Schritt {tick} · Reserve {guards[1].Order?.Zone} statt {expected}");
                }
            }
        }
    }

    internal static void History()
    {
        var early=Trial(Side.Blue,1916,Difficulty.Normal,"Hang",12,false);
        var late=Trial(Side.Blue,1916,Difficulty.Normal,"Hang",36,false);
        var replay=Trial(Side.Blue,1916,Difficulty.Normal,"Hang",12,false);
        var earlyBook=new SerreJournal().Record(early.Match.Journal!);
        string record=earlyBook.Encode();
        var loaded=SerreJournal.Decode(record)!;
        Require(loaded.Encode()==record && new SerreJournal().Record(replay.Match.Journal!).Encode()==record,
            "Wiedergabe mit identischem Startwert");
        int Capture(Session s) => s.History.Moments.First(m=>m.Event.Contains("B erobert")).Tick;
        string Prefix(Session s) => System.Text.Json.JsonSerializer.Serialize(s.History.Moments.Where(m=>m.Tick<32));
        Require(Prefix(early)==Prefix(late) && Capture(early)<Capture(late),"Zeitpunkt der Reserve muss im Rückblick wirken");
        foreach (string marker in new[]{"Kontakt","Feuer","Weg","Planwechsel","Zug 2","B erobert"})
            Require(loaded.Attack!.Moments.Any(m=>m.Event.Contains(marker)),marker+" im Rückblick");
        var frames=loaded.Attack!.Moments;
        int taken=Array.FindIndex(frames.ToArray(),m=>m.Event.Contains("B erobert"));
        Require(taken>0 && frames[taken].KeyAfter(frames[taken-1]),"Besitzwechsel als Wendepunkt");
        var log=new FieldLog();
        var initial=Start(Side.Blue).View;
        log.Record(initial);
        for (int tick=1;tick<=320;tick++)
            log.Record(initial with { Tick=tick },tick==6 ? "Planwechsel" : "Weg");
        Require(log.Moments.Count<=128 && log.Moments[0].Tick==0 && log.Moments[^1].Tick==320 &&
            log.Moments.Any(m=>m.Event=="Planwechsel" && m.Tick==6),"Wendepunkt trotz dichter Zeitleiste");
        var losses=new FieldLog();
        losses.Record(initial);
        var exchanged=initial with { Tick=1, Impacts=[new(default,default,Kind.Field,true,Kind.Infantry,Side.Blue)] };
        losses.Record(exchanged);
        losses.Record(exchanged,"Planwechsel");
        Require(losses.TroopLosses==1 && losses.Moments[1].Event.Contains("Ausfall") &&
            losses.Moments[1].KeyAfter(losses.Moments[0]),"Verlust bei gleichzeitiger Verstärkung einmal zählen");
        Console.WriteLine($"Reserve · B nach {Capture(early)/4d} oder {Capture(late)/4d} s");
        early.Restart();
        Require(early.Match.Tick==0 && early.Match.Seed==1916 && early.History.Moments.Count==0 &&
            loaded.Encode()==record && early.Match.Journal!.Report==null,"Bericht bleibt erhalten");
        foreach (var side in Enum.GetValues<Side>())
        {
            var history=new FieldLog();
            var attempt=Start(side);
            var start=attempt.View;
            attempt.BeginPlan();
            attempt.Select([start.Batteries.Single().Guns[0].Id,start.Members(1).First().Id],false);
            attempt.StopBarrage(true);
            Choose(attempt,1);
            attempt.FinishPlan(true);
            Require(attempt.History.Moments.Single().Event.StartsWith("Planwechsel · B1 · Feuerstopp"),
                "Ursprüngliche Batterie trotz Wechsel zu Zug 1");
            Require(attempt.BeginPlan() && attempt.PlanMarch(B(attempt),false,5)==null &&
                attempt.Edit(attempt.Agenda.Single(),0)==null,"Marschzeit für F7 ändern");
            attempt.FinishPlan(true);
            Require(attempt.History.Moments.Count==2 && attempt.History.Moments[^1].Event.Contains("+0 s"),
                "Nur die bestätigte Marschzeit in F7");
            attempt.Step();
            Require(attempt.View.Platoons.Any(g=>g.Order?.Course is { Length:>0 }) &&
                attempt.BeginPlan(),"Laufender Marsch im Planfenster");
            Choose(attempt,1);
            attempt.Order(attempt.Selection,OrderKind.Capture,1);
            attempt.FinishPlan(true);
            Require(attempt.View.Platoons.All(g=>g.Order?.Course==null),"Marsch durch Einnahme ersetzt");
            Require(attempt.History.Moments[^1].Course.Length==0,"Kein alter Marschweg nach dem Planwechsel in F7");
            history.Record(start);
            for (int tick=1;tick<=330;tick++)
            {
                var owner=tick==6 || tick>=280 ? side : side.Other();
                history.Record(start with { Tick=tick,Control=[null,owner,null] },
                    tick==6 ? new string('x',240) : "Planwechsel");
            }
            var report=loaded.Attack with { Moments=[..history.Moments] };
            Require(SerreJournal.Decode(new SerreJournal(report).Encode())!.Attack!.FirstCaptureB(side)==(true,6),
                "Erste Einnahme von B vor der Rückeroberung trotz gekürzter Zeitleiste");
            var old=report with { Moments=[..report.Moments.Where(m=>m.Tick!=6)
                .Select(m=>m.Tick==280 ? m with { Event="B erobert" } : m)] };
            Require(old.Moments.Length>=FieldLog.ShortestExtract && old.Moments.Any(m=>m.Tick==280) &&
                !old.FirstCaptureB(side).Known,"Keine Rückeroberung als erste Zeit in einem alten Auszug");
            var missing=report with { Won=false, Moments=[report.Moments[0],
                report.Moments[^1] with { Owners=[..start.Control],Event="Weg" }] };
            Require(!missing.FirstCaptureB(side).Known,"Lücke ist kein Nachweis für eine ausgebliebene Einnahme");
            Require(!(report with { Moments=[] }).FirstCaptureB(side).Known &&
                !(report with { Moments=[..report.Moments.Skip(1)] }).FirstCaptureB(side).Known &&
                !(report with { Moments=[report.Moments[0],report.Moments[^1] with { Event="Weg · B halten" }] }).FirstCaptureB(side).Known &&
                !(report with { Moments=[report.Moments[0],report.Moments[^1] with { Owners=[] }] }).FirstCaptureB(side).Known,
                "Keine Zeitangabe bei fehlender oder lückenhafter Zeitleiste");
            var follow=new Session(()=>Battle.JournalBattle(loaded.Attack,player:side),side,Difficulty.Normal);
            while (!follow.Ended) follow.Step();
            var next=loaded.Record(follow.Match.Journal!);
            Require(next.Defence!=null && next.Defence.Units.Any(p=>p.Tours==2) &&
                SerreJournal.Decode(next.Encode())?.Encode()==next.Encode(),"Zweiter Einsatz und Ablösung");
            var v=new Session(()=>new Battle(Verdun.Map,1916),side,Difficulty.Normal);
            v.BeginPlan();
            Choose(v,1);
            Require(v.PlanMarch(v.View.Map.Zones[2].Cell,false,1)==null,"Verdun-Marsch planen");
            var copy=Session.LoadVerdun(VerdunSaveChecks.Bytes(v),out _);
            v.FinishPlan(true);
            copy.FinishPlan(true);
            for (int i=0;i<15;i++) { v.Step(); copy.Step(); }
            Require(v.View.Platoons.Any(p=>p.Order?.Course!=null) &&
                VerdunSaveChecks.Bytes(v).SequenceEqual(VerdunSaveChecks.Bytes(copy)),"Verdun-Planversion");
        }
    }
}
