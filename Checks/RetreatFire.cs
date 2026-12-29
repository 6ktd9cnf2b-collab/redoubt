using Redoubt;

internal static partial class TrafficChecks
{
    private static readonly MatchOptions Drumfire=new(Artillery:Intensity.Drumfire);

    internal static void RetreatFire(bool details=false)
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            WaitOutsideBlast(side);
            BlockedUnderFire(side);
            RearguardUnderFire(side);
        }
        IEnumerable<Scenario> Layouts(FieldExercises site)
        {
            var maps=Practice.Variants(site.Site).Append(site.Sections).Distinct();
            return details ? maps.Concat([site.Hollow,site.Connection,site.Attack,site.Defence]) : maps;
        }
        foreach (var site in FieldExercises.All)
        foreach (var map in Layouts(site))
        foreach (var side in Enum.GetValues<Side>())
        {
            var original=site.Site.Lines[(int)side];
            var line=map.Lines[(int)side];
            Check(original.Front.Concat(original.Rear).Where(c=>!map.ObjectiveTrench(c))
                .ToHashSet().SetEquals(line.Front.Concat(line.Rear)),map.Name+" · Eigene Gräben "+side);
        }
        var cases=(from site in FieldExercises.All
                   from map in Layouts(site)
                   from side in Enum.GetValues<Side>()
                   select (map,side)).ToArray();
        cases.AsParallel().WithDegreeOfParallelism(4).ForAll(c=>
        {
            EscapeShot(c.map,c.side);
            foreach (var level in Enum.GetValues<Autonomy>())
                ColumnUnderFire(c.map,c.side,level);
        });
        Console.WriteLine($"Trommelfeuer · {cases.Length/2} Kartenvarianten, beide Seiten, je vier Einzel- und Zugrückzüge bestanden.");
        if (!details) return;
        foreach (var site in FieldExercises.All)
        foreach (var side in Enum.GetValues<Side>())
        {
            var game=Battle.ConnectionDrill(terrain:site.Connection).Configure(Drumfire);
            game.RetreatAll(side);
            SettleUnderFire(game,side,$"{site.Site.Name} {side} · Verbindung zu B");
        }
        var waves=(from map in Practice.Maps.Where(m=>!m.IsNimy).SelectMany(Practice.Variants)
                   from side in Enum.GetValues<Side>()
                   from setup in Enumerable.Range(0,map.IsWinter ? CampaignMission.Winter.Count : 1)
                   from step in new[]{40,65,160,205}
                   select (map,side,setup,step)).ToArray();
        waves.AsParallel().WithDegreeOfParallelism(4).ForAll(c=>WaveUnderFire(c.map,c.side,c.setup,c.step));
        Console.WriteLine($"Trommelfeuer · {waves.Length} Gesamtrückzüge im freien Üben und {2*FieldExercises.All.Count} in Verbindung zu B bestanden.");
    }

    private static Battle UnderFire(Scenario map,int seed) =>
        new Battle(map,seed,true,map.Starts.Where(s=>s.Kind==Kind.HQ)).Configure(Drumfire);

    // Put the squad on the far edge one tick before a real random impact.
    // The usual route goes into the blast. A reversible step out is clear.
    private static void EscapeShot(Scenario map,Side side)
    {
        for (int seed=1916;seed<1950;seed++)
        foreach (int away in new[]{-1,1})
        {
            var battery=new OffMapBattery(map,seed,Drumfire);
            var shot=battery.Next();
            var start=shot.At with { X=shot.At.X+2*away };
            var escape=start with { X=start.X+away };
            if (!map.Board.Open(start) || !map.Board.Open(escape) || !map.Board.Open(shot.At) ||
                map.Board.Trenches.Contains(start) || map.Board.Trenches.Contains(escape) ||
                Enumerable.Range(0,Battle.WarningTicks/2).Any(_=>battery.Next().At.Distance(start)<=4)) continue;
            // Use the ordinary first step as the control. In a curved line
            // the nearest available post may lie on either side of the blast.
            var control=new Battle(map,seed,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
            Step(control,side,shot.Tick-1);
            int walker=Place(control,side,start);
            control.Order(side,[walker],OrderKind.Retreat);
            Step(control,side);
            var normal=Unit(control,side,walker).Cell;
            if (normal==start || !ArtilleryEffect.InRange(shot.At,normal)) continue;
            foreach (var level in Enum.GetValues<Autonomy>())
            {
                var game=UnderFire(map,seed);
                Step(game,side,shot.Tick-1);
                int id=Place(game,side,start);
                game.SetAutonomy(side,level,[id]);
                game.Order(side,[id],OrderKind.Retreat);
                var before=Unit(game,side,id);
                var title=$"{map.Name} {side} {level} · {seed} · {start} > {before.Target} · Einschlag {shot.At}";
                Check(before.Target!=null && before.WarningUntil==0 && game.Observe(side).Incoming.Length==0,title);
                Step(game,side);
                var after=Unit(game,side,id);
                // A successful diagonal escape can put the smoke out of sight.
                if (level==Autonomy.Manual)
                    Check(game.Observe(side).Explosions.Any(e=>e.At==shot.At && e.Born==shot.Tick),title);
                Check((level==Autonomy.Manual ? after.Cell==normal :
                    !ArtilleryEffect.InRange(shot.At,after.Cell) && after.Health==before.Health) &&
                    after.Target==before.Target &&
                    after.Assignment==before.Assignment && after.Response==null && after.WarningUntil==0,
                    title+$" · Schritt nach {after.Cell} > {after.Target}");
                SettleUnderFire(game,side,title);
                Check(Unit(game,side,id).Cell==before.Target,title+" · Rückzugsziel gewechselt");
            }
            return;
        }
        throw new Exception(map.Name+" · kein freier Start am Einschlag");
    }

    // Use real shells and the regular firing clock even in the small courses.
    private static Battle FirstImpact(Scenario map,Side side,Cell at)
    {
        for (int seed=0;seed<4096;seed++)
        {
            var battery=new OffMapBattery(map,seed,Drumfire);
            var shot=battery.Next();
            if (shot.At!=at || Enumerable.Range(0,Battle.WarningTicks/2).Any(_=>battery.Next().At.Distance(at)<=5))
                continue;
            var game=UnderFire(map,seed);
            Step(game,side,shot.Tick-1);
            return game;
        }
        throw new Exception("Kein einzelner Treffer auf "+at);
    }

    private static void WaitOutsideBlast(Side side)
    {
        Cell At(int x)=>new(side==Side.Blue ? x : 30-x,6);
        var game=FirstImpact(Course(side).Map,side,At(15));
        int id=Place(game,side,At(18));
        game.Order(side,[id],OrderKind.Retreat);
        var goal=Unit(game,side,id).Target;
        Step(game,side);
        Check(Unit(game,side,id).Cell==At(18) && Unit(game,side,id).Target==goal && goal!=null,
            "Schritt in unmittelbar bevorstehenden Einschlag");
        Step(game,side);
        Check(Unit(game,side,id).Cell!=At(18) && Unit(game,side,id).Target==goal,
            "Marsch nach Einschlag fortsetzen");
    }

    private static void BlockedUnderFire(Side side)
    {
        int X(int x)=>side==Side.Blue ? x : 30-x;
        var map=Course(side,rows=>
        {
            rows[7][X(9)]=rows[5][X(21)]='L';
            rows[6][X(21)]=rows[7][X(21)]=rows[7][X(22)]='~';
        }).Map;
        var game=FirstImpact(map,side,new(X(19),7));
        int trapped=Place(game,side,new(X(21),7));
        int opponent=Place(game,side.Other(),new(X(21),5),Kind.Medic);
        game.Order(side.Other(),[opponent],OrderKind.Hold);
        game.Order(side,[trapped],OrderKind.Retreat);
        var seat=new Cell(X(9),7);
        Check(Unit(game,side,trapped).Waiting && Unit(game,side,trapped).Target==seat,"Platz vor dem Ausweichen");
        Step(game,side);
        var moved=Unit(game,side,trapped);
        Check(moved.Waiting && moved.Target==seat && moved.Cell==new Cell(X(22),7),
            $"Ausweichen bei blockierter Leiter · {side} {moved.Cell} > {moved.Target} {moved.Waiting}");
        Check(game.Command(side.Other(),[opponent],new(X(27),5))==null,"Leiter freigeben");
        Step(game,side,100);
        var arrived=Unit(game,side,trapped);
        Check(arrived.Cell==seat && arrived.Automatic?.AfterRetreat==true,"Reservierter Platz nach dem Ausweichen");
    }

    private static void RearguardUnderFire(Side side)
    {
        Cell At(int x,int y)=>new(side==Side.Blue ? x : 30-x,y);
        foreach (var level in new[]{Autonomy.Manual,Autonomy.Protection})
        {
            var game=FirstImpact(Course(side).Map,side,At(15,6));
            int watch=Place(game,side,At(16,6),Kind.Sniper);
            int other=Place(game,side,At(16,8),Kind.Sniper);
            Place(game,side.Other(),At(19,6),Kind.Nest);
            Check(game.Enlist(side,[watch,other])==null && game.SetAutonomy(side,level)==null,"Nachhut bilden");
            game.RetreatAll(side);
            var goal=Unit(game,side,watch).Target;
            Step(game,side);
            var guard=game.Observe(side).Platoons.Single().Guard;
            Check((guard==null)==(level==Autonomy.Protection) && Unit(game,side,watch).Target==goal,
                $"Nachhut unter Trommelfeuer · {side} {level}");
        }
    }

    private static void ColumnUnderFire(Scenario map,Side side,Autonomy level)
    {
        int seed=1916+(int)level;
        var game=UnderFire(map,seed);
        var centre=new OffMapBattery(map,seed,Drumfire).Next().At;
        var group=map.Board.Cells().Where(c=>map.Board.Open(c) && !map.Board.Trenches.Contains(c))
            .OrderBy(c=>c.Distance(centre)).Where(c=>map.Board.Route(c,map.Base(side))!=null)
            .Take(12).Select(c=>Place(game,side,c)).ToArray();
        var title=$"{map.Name} {side} {level} · Zug bei {centre}";
        Check(game.Enlist(side,group)==null && game.SetAutonomy(side,level)==null,title);
        game.Order(side,group,OrderKind.Retreat);
        Check(game.Observe(side).Platoons.Single().Order?.Task==Mission.Retreat,title);
        SettleUnderFire(game,side,title);
    }

    private static void WaveUnderFire(Scenario map,Side side,int setup,int step)
    {
        var game=Practice.Create(map,1916,setup).Configure(Drumfire);
        var starts=game.Observe(side).Own.Where(p=>p.Kind.GroundTroop()).ToDictionary(p=>p.Id,p=>p.Cell);
        if (map.Lines[(int)side].Front.Count>0) game.Order(side,starts.Keys,OrderKind.Assault);
        else
        {
            var centre=new Cell(map.Board.Width/2,map.Board.Height/2);
            game.Order(side,starts.Keys,OrderKind.Advance,point:map.Zones.MinBy(z=>z.Cell.Distance(centre))!.Cell);
        }
        Step(game,side,step);
        Check(game.Observe(side).Own.Any(p=>p.Kind.GroundTroop() && p.Cell!=starts[p.Id]),
            $"{map.Name} {side} · Vorstoß vor Gesamtrückzug");
        game.RetreatAll(side);
        SettleUnderFire(game,side,$"{map.Name} {side} · Aufstellung {setup} · Gesamtrückzug bei {step}");
    }

    private static void SettleUnderFire(Battle game,Side side,string title)
    {
        var line=game.Map.Lines[(int)side];
        var home=line.Front.Concat(line.Rear).ToHashSet();
        Piece[] Group()=>game.OwnState(side).Own.Where(p=>p.Kind.GroundTroop()).ToArray();
        var group=Group();
        var destinations=group.ToDictionary(p=>p.Id,p=>p.Target ?? p.Cell);
        bool Home(Piece p)=>p.Automatic is {AfterRetreat:true,MedicPost:null} && p.Passage==null && p.Target==null &&
            p.Treating==null && (home.Contains(p.Cell) || p.Underground(game.Tick) ||
                home.Count==0 && p.Cell==destinations[p.Id]);
        Check(group.Length>0 && group.All(p=>p.Withdrawing) &&
            destinations.Values.Distinct().Count()==group.Length,title+" · Rückzugsplätze");
        // Continuous fire can send medics out again while the line is held.
        const int quietTicks=4*Battle.TicksPerSecond;
        int stable=0,limit=game.Tick+480*Battle.TicksPerSecond+quietTicks;
        while (!game.Finished && game.Tick<limit && stable<quietTicks)
        {
            Step(game,side);
            group=Group();
            stable=group.Length>0 && group.All(Home) ? stable+1 : 0;
        }
        Check(stable==quietTicks,title+$" · {group.Length} übrig · "+string.Join(" ",group.Where(p=>!Home(p))
            .Select(p=>$"{p.Id} {p.Cell}>{p.Target} {p.Kind} {destinations[p.Id]} {p.Station} {p.Treating} {p.Waiting}")));
    }
}
