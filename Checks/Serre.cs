using Redoubt;

internal static class SerreChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Serre · "+message);
    }

    internal static void Run()
    {
        SerreSeries.CheckReplay();
        ReinforcementBudget();
        foreach (var side in Enum.GetValues<Side>())
        {
            var map=Somme.SerreSections;
            Comparison(side);
            var empty=new Battle(map,1916,BattleRules.Regular,[]).Observe(side);
            Reports(empty);
            PublicControl(empty);
            HiddenOrders(side);
            foreach (var level in Enum.GetValues<Difficulty>())
                foreach (bool visible in new[]{false,true}) PairedSight(side,level,visible);
            SerreTrial.Boundaries(side);
            foreach (var level in Enum.GetValues<Autonomy>())
            {
                var match=new Session(()=>SerreTrial.Stage.Create(side,1916),side,Difficulty.Schwer);
                match.Match.SetAutonomy(side,level);
                SerreTrial.Individual(match);
            }
            Replacements(side);
            OtherModes(side);
            SerrePlanChecks.Run(side);
            SerreHistoryChecks.Run(side);
        }
        Console.WriteLine("SERRE OK · Befehle, Wiederholung, Schwerpunkt, Sichtverlust, Besitz, Verluste und Spielarten");
    }

    private static void Comparison(Side player)
    {
        var stage=SerreTrial.Stage;
        var fixedPlan=stage.Create(player,1916,true);
        var adaptive=stage.Create(player,1916);
        var computer=player.Other();
        Check(fixedPlan.Rules==adaptive.Rules && fixedPlan.Map==adaptive.Map &&
            fixedPlan.Observe(player).Own.SequenceEqual(adaptive.Observe(player).Own) &&
            fixedPlan.Observe(computer).Own.SequenceEqual(adaptive.Observe(computer).Own),"Vergleichsaufstellung");
        foreach (var game in new[]{fixedPlan,adaptive})
        {
            Check(game.DrillAttacker==null && game.StartRolling(new(player,20,false,false))!=null,"Übung getrennt");
            BattlePlanner.Play(game,computer,Difficulty.Schwer);
        }
        Check(fixedPlan.Observe(computer).Platoons.All(g=>g.Order?.Zone==g.Number-1) &&
            fixedPlan.Campaign!.SerreReport(computer)==null && adaptive.Campaign!.SerreReport(computer)!=null &&
            adaptive.Observe(computer).Platoons.Any(g=>g.Order?.Zone!=g.Number-1),"feste und adaptive Eröffnung");
    }

    private static void ReinforcementBudget()
    {
        var battle=new Battle(Somme.TrenchMaps[0],1917);
        const Side army=Side.Blue;
        BattleView View() => battle.Observe(army);
        for (int n=0;n<2;n++)
        {
            var view=View();
            var site=view.Board.Cells().First(c=>view.CanPlace(Kind.Barracks,c) &&
                Battle.PlacementError(view,Kind.Barracks,c)==null);
            Check(battle.Build(army,Kind.Barracks,site)==null,"Kaserne für Ersatz");
        }
        battle.Add(army,Kind.Infantry,new(25,16),0,1);
        battle.Add(army,Kind.Infantry,new(26,16),0);
        Check(battle.Enlist(army,View().Own.TakeLast(2).Select(p=>p.Id))==null,"Ersatz-Zug");
        battle.Add(Side.Gold,Kind.Nest,new(24,16),0);
        battle.Advance();
        battle.Dismantle(Side.Gold,battle.Observe(Side.Gold).Own.Single(p=>p.Kind==Kind.Nest).Id);
        while (battle.Tick<48) battle.Advance();
        var before=View();
        Check(before.Platoons.Single().Leader!=null && before.Members(1).Count()==1,"Zug bleibt einsatzbereit");
        Check(battle.Reinforce(army,1)==null && View().Pending(1,Kind.Infantry)==1 &&
            View().Supply==before.Supply-Kind.Infantry.Info().Cost,"Nur verlorenen Trupp ersetzen");
    }

    private static void Replacements(Side side)
    {
        var game=SerreTrial.Stage.Create(side,1916);
        var initial=game.Observe(side).Own.First(p=>p.Kind==Kind.Infantry);
        var ledger=game.Campaign!.Serre!;
        foreach (var army in Enum.GetValues<Side>())
        {
            game.Add(army,Kind.Barracks,new(game.Map.Base(army).X,15),0);
            int school=game.Observe(army).Own.Single(p=>p.Kind==Kind.Barracks).Id;
            Check(game.Train(army,school,Kind.Pioneer)==null,"Nachbestellung");
        }
        Check(ledger.Recruited==0,"wartende Ausbildung");
        for (int i=0;i<120;i++) game.Advance();
        var state=game.Observe(side);
        var recruit=state.Own.Single(p=>p.Kind==Kind.Pioneer && p.PlatoonNumber==null);
        Check(ledger.Recruited==1 && ledger.Losses(state)==(0,0,0,0),"eigene fertig ausgebildete Trupps");
        BattleView Without(params int[] ids) => state with { Own=[..state.Own.Where(p=>!ids.Contains(p.Id))] };
        Check(ledger.Losses(Without(recruit.Id))==(0,1,0,0) &&
            ledger.Losses(Without(initial.Id,recruit.Id))==(1,1,initial.PlatoonNumber,1),"getrennte Verluste");
    }

    private static void OtherModes(Side side)
    {
        var entry=LessonBook.Entries.Single(e=>e.Id==LessonBook.Leader);
        var book=new Session(LessonBook.Open(new(entry.Id,entry.Version,side,LessonBook.ReferenceSeed,LessonMode.Guided)));
        var practice=Practice.Create(Somme.SerreSections,1916);
        var duel=Battle.TwoPlayers(new(Practice.Maps.ToList().IndexOf(Somme.Serre),DuelMode.Trenches,side),1916);
        foreach (var battle in new[]{book.Match,practice,duel})
        {
            Check(battle.Map==Somme.SerreSections && battle.Campaign==null && !battle.Rules.Computer,
                "Serre außerhalb der Kampagne");
            for (int i=0;i<16;i++)
            {
                BattlePlanner.Play(battle,side.Other(),Difficulty.Schwer);
                battle.Advance();
            }
            Check(battle.Observe(side.Other()).Platoons.All(p=>p.Order==null),"fremde Zugbefehle");
        }
        Check(practice.Rules.SwitchSides && !duel.Rules.SwitchSides && duel.Rules.Score &&
            book.Attempt!=null,"Regeln für Übung, Duell und Heft");
    }

    private static void Reports(BattleView start)
    {
        var observer=new SerreObserver();
        var other=start.Side.Other();
        var zones=start.Map.Zones;
        var a=zones[0].Cell;
        var b=zones[1].Cell;
        var c=zones[2].Cell;
        Piece Contact(int id,Cell at) => new(id,other,Kind.Infantry,at,140);
        SerreAssessment See(int second,params Piece[] contacts)
        {
            var view=start with { Tick=second*Battle.TicksPerSecond, Contacts=contacts };
            observer.Observe(view);
            var result=observer.Last!;
            var focus=result.Focus is int index ? ((char)('A'+index)).ToString() : "–";
            Console.WriteLine($"SERRE {start.Side} {second} s · Schwerpunkt {focus} · "+
                string.Join(" · ",result.Sections.Select(s=>$"{(char)('A'+s.Zone)} sichtbar {s.Visible}, "+
                    $"näher {s.Approaching}, gemerkt {s.Remembered}, Druck {s.Pressure}")));
            return result;
        }

        var guard=Contact(1,a);
        var first=See(0,guard);
        Check(first.Focus==0 && first.Sections[0].Visible==1,"einzelner Posten bei A");
        var group=Enumerable.Range(0,3).Select(i=>Contact(i+2,new(b.X+4,b.Y+i))).ToArray();
        var mass=See(1,[guard,..group]);
        Check(mass.Focus==1 && mass.Sections[1] is { Visible:3, Approaching:0 },"Schwerpunkt B");
        var advancing=group.Select(p=>p with { Cell=p.Cell with { X=p.Cell.X-1 } }).ToArray();
        var closer=See(2,[guard,..advancing]);
        Check(closer.Sections[1].Approaching==3 && closer.Sections[1].Pressure>mass.Sections[1].Pressure,
            "Vorrücken aus zwei Sichtungen");
        var away=See(3,[guard,..group]);
        Check(away.Sections[1].Pressure<mass.Sections[1].Pressure,"Abmarsch bei gleicher Entfernung");
        var flank=Enumerable.Range(0,4).Select(i=>Contact(i+5,new(c.X+1,c.Y+i))).ToArray();
        var shift=See(4,flank);
        Check(shift.Focus==2 && shift.Sections[1].Remembered==3,"Wechsel nach C");
        var gap=See(5);
        var older=See(8);
        Check(gap.Focus==2 && gap.Sections[2] is { Visible:0, Remembered:4 } &&
            shift.Sections[2].Pressure>gap.Sections[2].Pressure &&
            gap.Sections[2].Pressure>older.Sections[2].Pressure,"alternde Meldung");
        var back=See(9,flank[0] with { Cell=c });
        Check(back.Sections[2] is { Visible:1, Remembered:3, Approaching:0 },
            "Wiederentdeckung ohne Doppelzählung oder erfundene Bewegung");
        Check(See(16).Sections[2].Remembered==1 && See(17).Focus==null,"Verfall nach acht Sekunden");
        Check(first.Sections[0].Visible==1 && first.Focus==0,"frühere Meldung verändert");
    }

    private static void PublicControl(BattleView empty)
    {
        var side=empty.Side;
        var b=empty.Map.Zones[1].Section[0];
        var unit=new Piece(1,side,Kind.Infantry,b,140);
        SerreSection Read(Side? owner,CaptureState capture,params Piece[] own)
        {
            var observer=new SerreObserver();
            observer.Observe(empty with { Own=own, Control=[null,owner,null], Captures=[default,capture,default] });
            return observer.Last!.Sections[1];
        }
        var free=Read(null,default);
        var early=Read(side,new(side.Other(),1,false));
        var late=Read(side,new(side.Other(),Battle.CaptureTicks-1,false));
        Check(early.Pressure>free.Pressure && late.Pressure>early.Pressure &&
            Read(side,new(null,0,true)).Pressure>0,"öffentliche Einnahme und Gegenwehr");
        var lost=Read(side.Other(),default);
        Check(lost.Need>free.Need && Read(side.Other(),new(side,20,false)).Need<lost.Need,
            "Besitzwechsel und eigene Rückeroberung");
        var near=Read(null,default,unit);
        var far=unit with { Cell=b with { X=b.X+4 } };
        var support=Read(null,default,far);
        Check(near.Available==1 && near.Support>support.Support && support.Support>0 &&
            near.Need<support.Need && Read(null,default,far with { Halted=true }).Available==0 &&
            Read(null,default,unit with { Kind=Kind.Medic }).Available==0,"verfügbare eigene Kräfte");
        Console.WriteLine($"SERRE {side} B · Einnahme 1/40 bis 39/40 · Druck {early.Pressure} bis {late.Pressure}"+
            $" · Unterstützung am Graben {near.Support}, auf Abstand {support.Support}");
    }

    private static void PairedSight(Side computer,Difficulty level,bool visible)
    {
        var player=computer.Other();
        var mission=SerreTrial.Stage;
        string trial=$"1916 · KI {computer} · {level} · {(visible ? "sichtbarer Trupp" : "verdeckter Zug")}";
        Session Start(int zone,List<SerreOrder> log)
        {
            var s=new Session(()=>mission.Create(player,1916),player,level);
            s.Match.Campaign!.RecordSerreOrder=log.Add;
            if (visible)
            {
                var b=mission.Map.Zones[1].Cell;
                s.Match.Add(computer,Kind.Balloon,new(41,15),0);
                s.Match.Add(player,Kind.Infantry,b,0);
                var unit=s.View.Own.Single(p=>p.Cell==b);
                var goal=mission.Map.Zones[zone].Cell;
                Check(s.Match.Command(player,[unit.Id],goal)==null && s.View.Own.Single(p=>p.Id==unit.Id).Target==goal &&
                    s.Match.Observe(computer).Contacts.Single(p=>p.Id==unit.Id) is { Target:null,Assignment:null },
                    trial+" · Schritt 0 · geheimes Ziel");
            }
            else
            {
                s.Order(s.View.Members(1).Select(p=>p.Id),OrderKind.Capture,zone);
                Check(s.View.Platoons[0].Order?.Zone==zone,trial+" · Schritt 0 · Auftrag");
            }
            return s;
        }
        List<SerreOrder> a=[],b=[];
        var left=Start(0,a);
        var right=Start(2,b);
        // Passage steps and corners are immutable arrays with distinct backing stores.
        static bool Same(Piece[] x,Piece[] y) => x.Length==y.Length && x.Zip(y).All(pair=>
            pair.First==pair.Second || System.Text.Json.JsonSerializer.Serialize(pair.First)==
                System.Text.Json.JsonSerializer.Serialize(pair.Second));
        bool split=false;
        for (int tick=0;tick<=240;tick++)
        {
            var x=left.Match.Observe(computer);
            var y=right.Match.Observe(computer);
            string label=$"{trial} · Schritt {tick}";
            if (!Same(x.Contacts,y.Contacts) || !x.Control.SequenceEqual(y.Control) ||
                !x.Captures.SequenceEqual(y.Captures))
            {
                Check(visible ? tick>0 : tick>16 && split,label+" · kein verdeckter Vergleich");
                return;
            }
            Check(Same(x.Own,y.Own) && x.Supply==y.Supply && x.Ammunition==y.Ammunition,
                label+" · eigene Lage");
            split|=!left.View.Own.Select(p=>p.Cell).SequenceEqual(right.View.Own.Select(p=>p.Cell));
            // Compare decisions before movement could reveal the first different contact.
            BattlePlanner.Play(left.Match,computer,level);
            BattlePlanner.Play(right.Match,computer,level);
            var first=left.Match.Campaign!.SerreReport(computer)!;
            var second=right.Match.Campaign!.SerreReport(computer)!;
            Check(first.Tick==second.Tick && first.Sections.SequenceEqual(second.Sections),label+" · Einschätzung");
            if (!a.SequenceEqual(b))
            {
                int i=a.Zip(b).TakeWhile(p=>p.First==p.Second).Count();
                throw new Exception($"{label} · Befehl {i+1} · A {a.ElementAtOrDefault(i)} / C {b.ElementAtOrDefault(i)}");
            }
            var u=left.Match.Observe(computer);
            var v=right.Match.Observe(computer);
            Check(Same(u.Own,v.Own) && u.Platoons.Select(g=>g.Order).SequenceEqual(v.Platoons.Select(g=>g.Order)),
                label+" · erteilte Aufträge");
            left.Match.Advance();
            right.Match.Advance();
        }
        throw new Exception(trial+" · bis Schritt 240 ohne sichtbaren Unterschied");
    }

    private static void HiddenOrders(Side computer)
    {
        var mission=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
        var player=computer.Other();
        Session Start(int zone)
        {
            var game=new Session(()=>mission.Create(player,1916),player,Difficulty.Schwer);
            // Both games show the same contact at B while the first player
            // platoon advances, still out of sight, towards a different flank.
            game.Match.Add(computer,Kind.Balloon,new(41,15),0);
            game.Match.Add(player,Kind.Infantry,mission.Map.Zones[1].Cell,0);
            game.Order(game.View.Members(1).Select(p=>p.Id),OrderKind.Capture,zone);
            Check(game.View.Platoons[0].Order?.Zone==zone,"verdeckter Testauftrag fehlt");
            return game;
        }
        var first=Start(0);
        var second=Start(2);
        bool different=false;
        for (int tick=0;tick<=4*Battle.TicksPerSecond;tick++)
        {
            var x=first.Match.Observe(computer);
            var y=second.Match.Observe(computer);
            Check(x.Contacts.SequenceEqual(y.Contacts) && x.Control.SequenceEqual(y.Control) &&
                x.Captures.SequenceEqual(y.Captures) && x.Own.Select(p=>p.Cell).SequenceEqual(y.Own.Select(p=>p.Cell)),
                "ungleiche sichtbare Vergleichslage");
            different|=!first.View.Own.Select(p=>p.Cell).SequenceEqual(second.View.Own.Select(p=>p.Cell));
            first.Step();
            second.Step();
            var left=first.Match.Campaign!.SerreReport(computer)!;
            var right=second.Match.Campaign!.SerreReport(computer)!;
            Check(left.Tick==tick-tick%Battle.TicksPerSecond && left.Focus==1 && left.Sections[1].Visible==1 &&
                left.Focus==right.Focus &&
                left.Sections.SequenceEqual(right.Sections) &&
                first.Match.Observe(computer).Platoons.Select(g=>g.Order)
                    .SequenceEqual(second.Match.Observe(computer).Platoons.Select(g=>g.Order)),
                "verdeckter Befehl verändert Lagebild oder Auftrag");
        }
        Check(different && first.Match.Campaign!.SerreReport(player)==null,"verdeckte Wege und getrennte Seiten");
        first.Match.Add(player,Kind.Infantry,mission.Map.Zones[1].Section[1],0);
        for (int i=0;i<Battle.TicksPerSecond;i++)
        {
            first.Step();
            second.Step();
        }
        var extra=first.Match.Campaign!.SerreReport(computer)!.Sections[1];
        var original=second.Match.Campaign!.SerreReport(computer)!.Sections[1];
        Check(extra.Visible==2 && original.Visible==1 && extra.Pressure>original.Pressure,
            "sichtbare Verstärkung verändert die Einschätzung");
        first.Restart();
        Check(first.Match.Campaign!.SerreReport(computer)==null && second.Match.Campaign!.SerreReport(computer)!=null,
            "getrennte Partien beim Neustart");
    }
}
