using Redoubt;

internal static class VerdunSaveChecks
{
    internal static readonly VerdunCamera Camera=new(61,27,15,.35f,true,true,4,true);
    internal static byte[] Bytes(Session s)=>s.SaveVerdun(Camera,DateTimeOffset.UnixEpoch);
    private static Session Restore(Session s)
    {
        var data=Bytes(s);
        var copy=Session.LoadVerdun(data,out var slot);
        if (!copy.Match.Paused || slot.Camera!=Camera) throw new Exception("Kamera oder Pause");
        copy.Step();
        Equal(s,copy);
        data[^2]^=1;
        try { Session.LoadVerdun(data,out _); throw new Exception("Beschädigte Datei akzeptiert"); }
        catch (InvalidDataException) { }
        copy.Match.Paused=s.Match.Paused;
        return copy;
    }

    private static void Equal(Session a,Session b)
    {
        if (a.Ended || b.Ended)
        {
            if (a.View.Outcome!=b.View.Outcome || a.Match.Checksum()!=b.Match.Checksum())
                throw new Exception("Ergebnis nach Laden");
            return;
        }
        var x=Bytes(a);
        var y=Bytes(b);
        if (x.SequenceEqual(y)) return;
        int n=Enumerable.Range(32,Math.Min(x.Length,y.Length)-32).FirstOrDefault(i=>x[i]!=y[i],32);
        throw new Exception($"Stand {a.Match.Tick} bei {n} verschieden "+
            System.Text.Encoding.UTF8.GetString(x.Skip(Math.Max(32,n-80)).Take(200).ToArray())+" / "+
            System.Text.Encoding.UTF8.GetString(y.Skip(Math.Max(32,n-80)).Take(200).ToArray()));
    }

    internal static void Run()
    {
        FreeRules();
        var incompatible=Bytes(new Session(()=>new Battle(Verdun.Map,1916),Side.Blue,Difficulty.Normal));
        var json=incompatible.AsSpan(32);
        int start=json.IndexOf("\"Version\":1"u8);
        if (start<0) throw new Exception("Formatversion fehlt");
        json[start+10]=(byte)'9';
        System.Security.Cryptography.SHA256.HashData(json,incompatible.AsSpan(0,32));
        try { Session.LoadVerdun(incompatible,out _); throw new Exception("Unbekannte Version akzeptiert"); }
        catch (InvalidDataException e) when (e.Message=="Andere Spielstandversion") { }
        foreach (var side in Enum.GetValues<Side>())
        {
            TimedDeparture(side);
            ChangeOfCommand(side);
            var training=new Session(()=>Practice.Create(Verdun.Map,1916),side,Difficulty.Normal);
            var network=new Duel(new DuelSettings(6,DuelMode.Verdun,side),side,1916);
            foreach (var forbidden in new[]{training,network.Session})
            {
                try { Bytes(forbidden); throw new Exception("Unerlaubter Spielstand"); }
                catch (InvalidOperationException) { }
            }
            var a=new Session(()=>new Battle(Verdun.Map,1916),side,Difficulty.Normal);
            var guns=a.View.Batteries.Single().Guns.Select(p=>p.Id).ToArray();
            a.BeginPlan();
            a.Select(a.View.Members(1).Select(p=>p.Id),false);
            a.Order(a.Selection,OrderKind.Capture,0);
            a.Order(a.Selection,OrderKind.Capture,1,append:true);
            a.Order(guns,OrderKind.Barrage,point:Verdun.Map.Zones[2].Cell);
            a.Submit(new(PlayerAction.Relieve,3,2));
            var b=Restore(a);
            a.FinishPlan(true);
            b.FinishPlan(true);
            for (int i=0;i<500;i++)
            {
                if (i is 5 or 90 or 255) b=Restore(a);
                a.Step();
                b.Step();
                if (i%15==0) Equal(a,b);
            }
            var retreat=new Session(()=>new Battle(Verdun.Map,1916),side,Difficulty.Normal);
            if (retreat.Submit(new(PlayerAction.Relieve,1,1))!=null)
                throw new Exception("Ablösung vor dem Rückzug");
            retreat.RetreatAll();
            var resumed=Restore(retreat);
            retreat.Step();
            resumed.Step();
            Equal(retreat,resumed);
            Console.WriteLine($"VERDUN DATEI {side} OK");
        }
    }

    private static void ChangeOfCommand(Side side)
    {
        var s=new Session(()=>new Battle(Verdun.Map,1916),side,Difficulty.Normal);
        int Add(int y,int health)
        {
            s.Match.Add(side,Kind.Infantry,new(12,y),0,health);
            return s.View.Own.Max(p=>p.Id);
        }
        int a=Add(12,1),b=Add(14,60);
        if (s.Match.Enlist(side,[a,b])!=null) throw new Exception("Testzug Verdun");
        var group=s.View.Platoons.Single(g=>g.Leader==a);
        Cell first=new(23,12),second=new(27,12);
        s.Select([a,b],false);
        s.Command(first);
        s.Command(second,append:true);
        s.Match.Add(side.Other(),Kind.Infantry,new(11,12),0,1);
        for (int i=0;i<3;i++) s.Step();
        Platoon Current()=>s.View.Platoons.Single(g=>g.Identity==group.Identity);
        if (Current().Leader!=b || Current().Order?.Goal!=first || !s.Waypoints.SequenceEqual([second]))
            throw new Exception($"Verdun 1916 {side} · Schritt 3 · Führungswechsel");
        var copy=Restore(s);
        bool reached=false;
        for (int i=0;i<120;i++)
        {
            s.Step();
            copy.Step();
            Equal(s,copy);
            reached|=Current().Order?.Goal==second && !s.Waypoints.Any();
        }
        if (!reached || copy.Match.Tick!=123) throw new Exception("Folgeauftrag nach dem Laden");
    }

    private static void TimedDeparture(Side side)
    {
        var s=new Session(()=>new Battle(Verdun.Map,1916),side,Difficulty.Normal);
        var view=s.View;
        var group=view.Platoons.Single(p=>p.Number==1);
        var scout=view.Members(1).First(p=>p.Id!=group.Leader);
        var turn=Board.Cardinal(scout.Cell).First(c=>Battle.PatrolPath(view,scout.Cell,c)!=null &&
            !view.Own.Any(p=>p.Occupies(c)));
        s.Order([scout.Id],OrderKind.Patrol,point:scout.Cell,end:turn);
        s.Order([scout.Id],OrderKind.Hold,append:true);
        s.BeginPlan();
        s.Select(view.Members(1).Select(p=>p.Id),false);
        var goal=view.Map.Zones[2].Cell;
        var next=view.Map.Zones[3].Cell;
        if (s.PlanMarch(goal,false,5)!=null) throw new Exception("Abmarsch planen");
        s.Order(s.Selection,OrderKind.Capture,3,append:true);
        if (s.Edit(s.Agenda.Single(),0)!=null) throw new Exception("Abmarsch vorziehen");
        s=Restore(s);
        if (!s.RoutePreview.SequenceEqual([(goal,false),(next,true)])) throw new Exception("Geänderte Marschfolge laden");
        s.FinishPlan(true);
        s.Step();
        var copy=Restore(s);
        if (s.Agenda.Length!=0 || s.View.Platoons.Single(g=>g.Number==1).Order?.Course==null ||
            s.View.Own.Single(p=>p.Id==scout.Id).Assignment?.Kind!=OrderKind.Patrol)
            throw new Exception("Persönlicher Folgeauftrag blockiert pünktlichen Abmarsch");
        s.Step();
        copy.Step();
        Equal(s,copy);
    }

    private static void FreeRules()
    {
        var options=new MatchOptions(Intensity.Drumfire,Intensity.High,true,true,true);
        var a=new Session(()=>new Battle(Verdun.Map,1916).Configure(options),Side.Blue,Difficulty.Normal);
        var sites=Verdun.Map.Sites;
        var fort=Verdun.Forts[0].Center;
        // Save with work in progress, an occupied post and shells in flight.
        var game=a.Match;
        game.Add(a.Player,Kind.Infantry,new(sites.Lookout.X-1,sites.Lookout.Y),0);
        int guard=a.View.Own.Last().Id;
        game.Add(a.Player,Kind.Pioneer,new(sites.Link.X-1,sites.Link.Y),0);
        int crew=a.View.Own.Last().Id;
        if (game.Command(a.Player,[guard],sites.Lookout,occupy:true)!=null ||
            game.OpenPassage(a.Player,[crew],sites.Link)!=null ||
            game.AimNest(a.Player,a.View.Own.Single(p=>p.Kind==Kind.Nest).Id,sites.Wall)!=null)
            throw new Exception("Freie Regeln einrichten");
        var road=Verdun.Map.Board.Cells().First(c=>Verdun.Map.Terrain(c)=='p');
        var trench=Verdun.Map.Zones[0].Cell;
        game.ScheduleImpact(Side.Gold,road,1);
        game.ScheduleImpact(Side.Gold,trench,1);
        for (int i=0;i<12;i++) game.ScheduleImpact(Side.Gold,fort,1);
        a.Step();
        if (!a.View.Own.Any(p=>p.Assignment is PassageWork) || !a.View.Board.RuinedWorks.Contains(fort))
            throw new Exception("Pionierauftrag und Ruine");
        var b=Restore(a);
        if (!b.View.ShellCraters.Contains(road) || !b.View.Breaches.Contains(trench) ||
            b.View.Cover(trench) || !b.View.Cover(road) || !b.View.Board.RuinedWorks.Contains(fort))
            throw new Exception("Trichter, Bresche oder Werk nach Laden");
        bool fog=false,rain=false;
        for (int step=1;step<500;step++)
        {
            a.Step();
            b.Step();
            var view=a.View;
            if (view.Tick==30 && (!view.Facilities[0].Active || !view.Shelter(sites.Link)))
                throw new Exception("Posten und Verbindungsgang nach Laden");
            if (view.Tick%25==0) Equal(a,b);
            if (view.Weather==Conditions.Fog && !fog || view.Weather==Conditions.Rain && !rain)
            {
                Equal(a,b);
                b=Restore(a);
                fog|=view.Weather==Conditions.Fog;
                rain|=view.Weather==Conditions.Rain;
            }
        }
        if (b.View.Tick!=500 || !fog || !rain || !b.View.Board.RuinedWorks.Contains(fort) || b.View.Options!=options)
            throw new Exception("Wetterwechsel, Ruinen und Regeln nach Laden");
        int originalSeed=b.Match.Seed;
        b.Restart(originalSeed);
        if (b.View.Tick!=0 || b.Match.Seed!=originalSeed || b.View.Options!=options ||
            b.View.Obstacles.Count!=3 || b.View.Board.RuinedWorks.Count!=0)
            throw new Exception("Neustart mit gespeicherten Regeln");
        b.Restart(originalSeed+1);
        if (b.Match.Seed!=originalSeed+1 || b.View.Options!=options || b.View.Tick!=0)
            throw new Exception("Neuer Startwert nach Laden");
        Console.WriteLine("VERDUN DATEI · Freie Regeln OK");
    }

    internal static void Late(int seed,Side side)
    {
        var a=new Session(()=>new Battle(Verdun.Map,seed),side,Difficulty.Normal);
        var trial=new VerdunTrial();
        while (!a.Ended && a.Match.Tick<100*VerdunTrial.Minute) trial.Step(a,Difficulty.Normal);
        if (a.Ended) throw new Exception("Bereits entschieden");
        var b=Restore(a);
        var c=Restore(a);
        var alternate=trial.Fork();
        var reference=new VerdunTrial();
        Console.WriteLine($"Späte Lage {a.Match.Tick}, {Bytes(a).Length} Bytes");
        while (!a.Ended && a.Match.Tick<VerdunTrial.Limit)
        {
            trial.Step(a,Difficulty.Normal);
            reference.Step(b,Difficulty.Normal);
            if (a.Match.Tick%240==0 || a.Ended) Equal(a,b);
        }
        Console.WriteLine(trial.Result(a,Difficulty.Normal));
        while (!c.Ended && c.Match.Tick<VerdunTrial.Limit)
        {
            if (c.Match.Tick%(3*VerdunTrial.Minute)==0)
            {
                var v=c.View;
                var group=v.Platoons.Where(p=>p.Leader!=null).MaxBy(g=>v.Members(g.Number).Count());
                if (group!=null) c.Match.DirectPlatoon(side,group.Number,Mission.Capture,zone:2);
            }
            alternate.Step(c,Difficulty.Normal);
        }
        Console.WriteLine(alternate.Result(c,Difficulty.Normal));
    }
}
