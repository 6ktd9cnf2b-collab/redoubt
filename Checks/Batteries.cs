using Redoubt;

internal static class BatteryChecks
{
    private const Side Army=Side.Blue;
    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new Exception("Batterie · "+detail);
    }

    private static Battle Course()
    {
        var rows=Enumerable.Repeat(new string('.',35),20).ToArray();
        rows[0]="HAAA...........................DDDQ";
        rows[18]="...........*...........*...........";
        rows[9]=".....L..................L..........";
        var map=new Scenario("Test","1916","Batterien","Blau","Gold",rows);
        return new Battle(map,1916,BattleRules.FreePractice with { UnlimitedSupply=false },
            map.Starts.Where(s=>s.Kind==Kind.HQ));
    }

    private static int Place(Battle battle,int number,int x,int y=5,Kind kind=Kind.Field)
    {
        battle.Add(Army,kind,new(x,y),0,health:100+number,batteryNumber:number);
        return battle.Observe(Army).Own.Single(p=>p.Cell==new Cell(x,y)).Id;
    }

    internal static void Run()
    {
        Fire();
        Replacements();
        Transfer();
        foreach (var reason in new[]{"gleichartige","Sollstärke","Ersatz","Fahrweg","Reservierung"}) Rejected(reason);
        FollowUp();
        DuelOrders();
        Console.WriteLine("Batterien · Auswahl, Feuerstoß, Teilreichweite, Zusammenführung, Wege, Ersatz und Duell bestanden.");
    }

    private static void Fire()
    {
        var game=Course();
        var session=new Session(()=>game,Army,Difficulty.Normal);
        int rear=Place(game,1,2), center=Place(game,1,3), front=Place(game,1,4);
        session.Select([rear,center],false);
        Check(session.Selection.SetEquals([rear,center,front]),"Rahmen wählt einmalig die ganze Batterie");
        session.Select([front],true);
        Check(session.Selection.Count==0,"Umschalt entfernt die Batterie");
        session.Select([center],false);
        int range=session.View.Own.Single(p=>p.Id==rear).Stats.Range;
        var aim=new Cell(3+range,5);
        var close=new Cell(2+range,5);
        session.Order(session.Selection,OrderKind.Barrage,point:close);
        var active=session.View.Batteries.Single();
        Check(active.Guns.All(p=>p.Target==close),"Gemeinsames Feld");
        session.Order(session.Selection,OrderKind.Salvo,point:new(33,3));
        Check(active.Guns.SequenceEqual(session.View.Batteries.Single().Guns),"Ungültiger Feuerstoß behält Auftrag");
        session.Order([front],OrderKind.Salvo,point:aim);
        var accepted=session.View.Batteries.Single();
        Check(accepted.Guns[0].Assignment==null && accepted.Guns[0].Target==null &&
            accepted.Guns.Count(p=>p.Target==aim)==2 && session.View.Ammunition==Battle.StartingAmmunition,
            "Außer Reichweite weitergefeuert oder vorzeitig abgerechnet");
        for (int i=0;i<32;i++) session.Step();
        var done=session.View;
        Check(done.Ammunition==Battle.StartingAmmunition-4 &&
            done.Batteries.Single().Guns.All(p=>p.Assignment==null && p.Target==null &&
                p.LastAim==(p.Id==rear ? null : aim)),"Zwei Schüsse, vier Munition, automatisches Ende");
        Check(done.Batteries.Single().Guns[2].LastAttack-done.Batteries.Single().Guns[1].LastAttack==
            Kind.Field.Info().Cooldown/2,"Feuerstoß hält den zweiten Schusstermin ein");
        session.Command(new(7,6));
        Check(session.View.Batteries.Single().Guns.Select(p=>p.Target).Distinct().Count()==3 &&
            !session.View.Batteries.Single().Guns.Any(session.View.GunReady),"Verlegung und Feuerbereitschaft");
    }

    private static void Replacements()
    {
        var battle=Course();
        var session=new Session(()=>battle,Army,Difficulty.Normal);
        int original=Place(battle,4,8);
        battle.Add(Army,Kind.Factory,new(2,12),0);
        session.Select([original],false);
        var before=session.View;
        Check(session.Submit(new(PlayerAction.RefillBattery,4))==null &&
            session.View.Batteries is [{Number:4,Pending:2,Missing:0}] &&
            session.View.Supply==before.Supply-Kind.Field.Info().Cost,"Ersatzkosten und Reservierung");
        Check(session.Submit(new(PlayerAction.RefillBattery,4))!=null,"Doppelbestellung");
        for (int i=0;i<2*Kind.Field.Info().BuildTicks-1;i++) session.Step();
        Check(session.View.Batteries is [{Guns.Length:2,Pending:1}] && session.Selection.Count==2,
            "Erster Ersatz tritt der Auswahl bei");
        session.Step();
        Check(session.View.Batteries is [{Number:4,Guns.Length:3,Pending:0}] && session.Selection.Count==3 &&
            session.View.Supply==before.Supply+2*Kind.Field.Info().Seconds*Battle.BaseIncome-2*Kind.Field.Info().Cost,
            "Vollzählig und stückweise bezahlt");
        for (int i=0;i<120;i++) session.Step();
        Check(session.View.Batteries.Single().Guns.All(p=>p.Cell.Within(new(8,5),2) && p.Assignment==null),
            "Ersatz erreicht die Stellung");
        battle.Order(Army,[original],OrderKind.Barrage,point:new(14,5));
        Check(session.View.Batteries.Single().Guns.All(p=>p.Assignment is FireOrder) &&
            battle.Command(Army,[original],null)==null && session.View.Batteries.Single().Fire==null,
            "Direkter Halt der ganzen Batterie");
    }

    private static void Transfer()
    {
        var game=Course();
        var session=new Session(()=>game,Army,Difficulty.Normal);
        int a=Place(game,2,4),b=Place(game,2,4,6),c=Place(game,1,9);
        game.Order(Army,[a],OrderKind.Barrage,point:new(10,5));
        game.Order(Army,[c],OrderKind.Barrage,point:new(15,5));
        session.Step();
        var before=session.View;
        var donor=before.Own.Single(p=>p.Id==c);
        session.Select([c,b],false);
        Check(game.PreviewBatteryMerge(Army,session.Selection,out var label)==null && label.Contains("B2 · 3/3") &&
            label.Contains("Trommelfeuer") && session.View.Own.SequenceEqual(before.Own),"Vorschau");
        Check(session.Submit(new(PlayerAction.MergeBatteries,Units:[a,b,c]))==null,"Übernahme");
        var after=session.View;
        var guns=after.Batteries.Single().Guns;
        Check(guns.All(p=>p.BatteryNumber==2) && guns[2].Assignment is GunMove && guns[2].Health==donor.Health &&
            guns[2].FireAt==donor.FireAt && before.Ammunition==after.Ammunition && after.Supply==before.Supply &&
            before.Own.Contains(guns[0]) && before.Own.Contains(guns[1]),"Nummer, Auftrag, Schäden und Kosten");
        for (int i=0;i<80;i++) session.Step();
        Check(session.View.Own.Single(p=>p.Id==c) is { Target:{X:10,Y:5},Assignment:FireOrder },
            "Ankunft am gemeinsamen Feuerauftrag");
        game.Add(Army,Kind.Factory,new(2,12),0);
        int factory=session.View.Own.Single(p=>p.Kind==Kind.Factory).Id;
        Check(game.Train(Army,factory,Kind.Heavy)==null &&
            session.View.Training[factory].Batches[0] is { BatteryNumber:1,Count:2 },"Freie Nummer neu vergeben");
    }

    private static void Rejected(string reason)
    {
        var game=Course();
        int a=Place(game,1,3),b=Place(game,1,4),c=Place(game,2,10,5,reason=="gleichartige" ? Kind.Light : Kind.Field);
        var ids=new HashSet<int>{a,b,c};
        if (reason=="Sollstärke") ids.Add(Place(game,2,10,6));
        if (reason=="Fahrweg")
            foreach (var cell in Board.Cardinal(new(10,5))) game.Add(Army,Kind.Nest,cell,0);
        if (reason is "Ersatz" or "Reservierung")
        {
            game.Add(Army,Kind.Factory,new(2,12),0);
            int number=reason=="Ersatz" ? 2 : 1;
            Check(game.RefillBattery(Army,number)==null && game.RefillBattery(Army,number)!=null,"Ersatz einmalig");
        }
        game.Order(Army,[a],OrderKind.Barrage,point:new(10,5));
        var state=game.Checksum();
        string? error=game.MergeBatteries(Army,ids,out _);
        Check(error!=null && error.Contains(reason=="Reservierung" ? "Sollstärke" : reason,
            StringComparison.OrdinalIgnoreCase) && state==game.Checksum(),"Ablehnung "+reason+" · "+error);
    }

    private static void FollowUp()
    {
        var battle=Course();
        var session=new Session(()=>battle,Army,Difficulty.Normal);
        int a=Place(battle,1,2),b=Place(battle,2,7);
        session.Select([a],false);
        session.Command(new(4,5));
        session.Command(new(6,5),append:true);
        session.Select([b],false);
        session.Command(new(9,5),append:true);
        session.Select([a,b],false);
        Check(session.Submit(new(PlayerAction.MergeBatteries,Units:[a,b]))==null,"Gleichstand");
        session.RetreatAll();
        Check(session.Waypoints.SequenceEqual([new Cell(6,5)]),"Folgebefehl der aufnehmenden Batterie");
        for (int i=0;i<80;i++) session.Step();
        Check(session.View.Batteries.Single().Guns.All(g=>g.BatteryNumber==1 && g.Cell.Within(new(6,5),2)),
            "Gemeinsamer Folgeauftrag");
        session.Command(new(3,5));
        session.Command(new(10,5),true,true);
        Check(session.Waypoints.SequenceEqual([new Cell(10,5)]) && session.View.Batteries.Single().Fire==null,
            "Umschalt + Alt hängt das Feld an");
    }

    private static void DuelOrders()
    {
        var options=new DuelSettings(0,DuelMode.Headquarters,Army);
        var left=new Duel(options,Army,1916);
        var right=new Duel(options,Army.Other(),1916);
        foreach (var duel in new[]{left,right})
        {
            var match=duel.Session.Match;
            match.Add(Army,Kind.Factory,new(1,6),0);
            Place(match,1,4);
            Place(match,2,5);
        }
        void Turn(PlayerCommand command)
        {
            Check(left.Session.Submit(command)==null,"Netzwerkauftrag");
            var a=left.Seal();
            var b=right.Seal();
            left.Complete(b[2..]);
            right.Complete(a[2..]);
            Check(left.Session.Match.Checksum()==right.Session.Match.Checksum(),"Duell synchron");
        }
        var ids=left.Session.View.Batteries.SelectMany(b=>b.Guns).Select(p=>p.Id).ToArray();
        Turn(new(PlayerAction.MergeBatteries,Units:ids));
        Turn(new(PlayerAction.RefillBattery,1));
        Check(left.Session.View.Batteries is [{ Guns.Length:2,Pending:1 }],"Ersatz im Duell");
        Turn(new(PlayerAction.Order,(int)OrderKind.Salvo,Units:ids,Point:new(13,5)));
        Check(left.Session.View.Ammunition==Battle.StartingAmmunition-2,"Erster Abschuss im Duell");
    }
}
