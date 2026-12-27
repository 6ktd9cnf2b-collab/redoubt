using Redoubt;

internal static class VerdunChecks
{
    private static void Check(bool success,string reason)
    {
        if (!success) throw new Exception(reason);
    }

    internal static void Trial(int seed)
    {
        var battle=new Battle(Verdun.Map,seed);
        Console.WriteLine("seconds,france,franceReserve,franceLost,germanReserve,germanLost,contact,outcome");
        int held=-1;
        bool contact=false;
        while (!battle.Finished && battle.Tick<3*3600*Battle.TicksPerSecond)
        {
            foreach (var side in Enum.GetValues<Side>())
                BattlePlanner.Play(battle,side,Difficulty.Normal);
            battle.Advance();
            var view=battle.Observe(Side.Blue);
            var count=view.Control.Count(s=>s==Side.Blue);
            bool seen=view.Contacts.Any(p=>p.Kind.GroundTroop());
            if (!battle.Finished && held==count && (contact || !seen) && battle.Tick%1200!=0) continue;
            contact|=seen;
            held=count;
            var a=view.VerdunStatus!;
            var b=battle.Observe(Side.Gold).VerdunStatus!;
            Console.WriteLine(FormattableString.Invariant($"{battle.Tick/4d:F2},{held},{a.Reserves},{a.Losses},{b.Reserves},{b.Losses},{contact},{view.Outcome}"));
        }
    }

    internal static void Run()
    {
        var map=Verdun.Map;
        var board=map.Board;
        Check(board.Width==180 && board.Height==90 && map.Zones.Count==7,"Maße");
        foreach (var c in board.Cells())
            Check(map.SightHeight(c)==(int)MathF.Round(100*map.Grade(c.X,c.Y)),
                "Geländehöhe für Marsch und Sicht");
        var game=map.Create();
        foreach (var side in Enum.GetValues<Side>())
        {
            var view=game.Observe(side);
            Check(view.Platoons.Length==4 && view.Batteries.Single().Guns.Length==2,"Aufstellung");
            Check(view.Control.Count(s=>s==side)==(side==Side.Blue ? 5 : 2),"Ausgangslage");
            Check(view.Own.All(p=>map.Allows(side,p.Kind) && board.Open(p.Cell)),"Ausrüstung");
            var duplicate=map.Create();
            using (var profile=new SimulationProfile())
            {
                Check(duplicate.DirectPlatoon(side,3,Mission.Capture,zone:2)==null &&
                    duplicate.DirectPlatoon(side,3,Mission.Capture,zone:2)==null &&
                    profile.Paths.Calls==1,"Gleicher Zugauftrag prüft denselben Weg doppelt");
            }
            foreach (var z in map.Zones)
            {
                var route=board.Route(map.Base(side),z.Cell);
                Check(route!=null && z.Section.All(board.Open),"Zugang");
                int ticks=route!.Prepend(map.Base(side)).Zip(route!,(u,v)=>map.TravelTicks(u,v)).Sum();
                Console.WriteLine($"{side} → {z.Cell} {ticks*.25:F1} s");
            }
        }
        foreach (var (a,b) in new[]{(0,1),(1,2),(2,3),(1,4),(3,5),(2,6)})
        {
            var start=map.Zones[a].Cell;
            var target=map.Zones[b].Cell;
            int Time(Cell[]? path)
            {
                if (path==null || path[^1]!=target || !path.All(board.Open)) throw new Exception("Abschnittsweg");
                return path.Prepend(start).Zip(path,(u,v)=>map.TravelTicks(u,v)).Sum();
            }
            int direct=Time(board.Route(start,target));
            int offRoad=Time(board.Route(start,target,allowed:c=>map.Terrain(c)!='p'));
            Console.WriteLine($"{Verdun.Names[a]} → {Verdun.Names[b]} {direct*.25:F1} s / {offRoad*.25:F1} s");
        }
        foreach (var work in Verdun.Forts)
        {
            var gate=map.Zones[work.Zone];
            Check(!board.Open(work.Center) && gate.Section.All(board.Trenches.Contains),"Festungsmauer und Zugang");
            var north=gate.Cell with { Y=Math.Max(0,gate.Cell.Y-work.Widths.Length-1) };
            Check(!new HollowSight(map,board).Clear(north,gate.Cell),"Keine Sicht durch das Werk");
            foreach (var side in Enum.GetValues<Side>())
            {
                foreach (var cell in gate.Section)
                    Check(board.Route(map.Base(side),cell)!=null,"Zugang "+cell);
                var blockedExit=new HashSet<Cell>{gate.Cell};
                Check(board.Route(map.Base(side),gate.Section[0],blockedExit)!=null &&
                    board.Route(gate.Section[1],map.Base(side),blockedExit)!=null,"Ausweichzugang");
            }
        }
        Check(!board.Open(new(128,32)) && board.Route(new(0,0),new(179,89))!=null,"Teich und Kartenrand");
        Check(!new HollowSight(map,board).Clear(new(26,58),new(60,58)),"Höhenrücken");
        var holds=map.Starts.Where(x=>x.Kind==Kind.HQ).ToArray();
        Battle Fixture(IEnumerable<Deployment> extra)=>new(map,42,BattleRules.Regular with { Computer=false },holds.Concat(extra));
        var empty=new Battle(map,42,BattleRules.Regular,holds.Append(new(Side.Blue,new(10,10),Kind.Infantry)),reserves:0);
        empty.Advance();
        Check(empty.Finished && empty.Observe(Side.Blue).Outcome=="Sieg" &&
            empty.Observe(Side.Gold).VerdunStatus?.Reserves==0,"Reserve erschöpft");
        var fort=map.Zones[Verdun.Souville].Cell;
        var blocked=Fixture(board.Cells().Where(c=>c.Within(fort,4) && board.Open(c) && !board.Trenches.Contains(c))
            .Select(c=>new Deployment(Side.Blue,c,Kind.Field))
            .Append(new(Side.Blue,fort,Kind.Infantry)).Append(new(Side.Gold,new(10,10),Kind.Infantry)));
        for (int i=0;i<map.CaptureDuration(Verdun.Souville)+5;i++) blocked.Advance();
        Check(!blocked.Finished && blocked.Observe(Side.Blue).VerdunStatus is {Access:true,Reserves:Battle.InitialReserves},
            "Blockierte Reserve");
        // No score or clock victory. A late counterattack can still take a vacant sector.
        var position=map.Zones[2].Cell;
        var late=Fixture([new(Side.Blue,position,Kind.Infantry),new(Side.Gold,new(10,10),Kind.Infantry)]);
        for (int i=0;i<Battle.CaptureTicks;i++) late.Advance();
        var defender=late.Observe(Side.Blue).Own.Single(p=>p.Kind==Kind.Infantry);
        Check(late.Command(Side.Blue,[defender.Id],new(33,80))==null,"Abmarsch");
        for (int i=0;i<Battle.VictoryScore*Battle.TicksPerSecond;i++) late.Advance();
        Check(!late.Finished && late.Observe(Side.Blue).Control[2]==Side.Blue &&
            late.Observe(Side.Blue).Score==0 && !late.Observe(Side.Blue).Own.Any(p=>map.Zones[2].Contains(p.Cell)),"Patt");
        late.Add(Side.Gold,Kind.Infantry,position,late.Tick);
        for (int i=0;i<Battle.CaptureTicks;i++) late.Advance();
        Check(late.Observe(Side.Gold).Control[2]==Side.Gold,"Späte Rückeroberung");
        var challenge=Fixture([new(Side.Blue,fort,Kind.Infantry),new(Side.Gold,new(10,10),Kind.Infantry)]);
        for (int i=1;i<map.CaptureDuration(Verdun.Souville);i++) challenge.Advance();
        Check(challenge.Observe(Side.Blue).Captures[Verdun.Souville].Ticks==map.CaptureDuration(Verdun.Souville)-1,
            "Fort vor der Einnahme");
        challenge.Add(Side.Gold,Kind.Infantry,map.Zones[Verdun.Souville].Section[0],challenge.Tick);
        challenge.Advance();
        Check(challenge.Observe(Side.Blue).Captures[Verdun.Souville] is { Contested:true,Ticks:0 },"Gegenwehr am Tor");
        var both=Fixture([]);
        both.Advance();
        Check(both.Finished && both.Observe(Side.Blue).Outcome=="Unentschieden","Gleichzeitige Erschöpfung");
        foreach (var side in Enum.GetValues<Side>())
        {
            var end=Fixture(map.Zones.Select(z=>new Deployment(side,z.Cell,Kind.Infantry))
                .Append(new(side.Other(),new(10,10),Kind.Infantry)));
            end.Paused=true;
            end.Advance();
            Check(end.Tick==0,"Pause");
            end.Paused=false;
            for (int i=0;i<map.CaptureDuration(Verdun.Souville);i++) end.Advance();
            Check(end.Finished && end.Observe(side).Outcome=="Sieg","Durchbruch");
        }
        for (int i=0;i<Battle.WaveInterval;i++) game.Advance();
        Check(!game.Finished && game.Observe(Side.Blue).VerdunStatus?.Reserves==Battle.InitialReserves-6,"Erste Ablösung");
        Console.WriteLine("VERDUN OK");
    }
}
