namespace Redoubt;

public sealed record GunMove(bool Automatic,bool Joining=false) : Assignment(OrderKind.Advance);

public sealed partial class Battle
{
    public const int RollTicks = 2 * TicksPerSecond;

    public static IEnumerable<Cell> Exits(Footprint site)
    {
        yield return new(site.Left,site.Bottom+1);
        yield return new(site.Right,site.Bottom+1);
    }

    private static bool GunGround(Board board, Scenario map, IReadOnlySet<Cell> craters, Cell cell) =>
        board.Open(cell) && !board.Trenches.Contains(cell) && (!map.IsWinter || map.Terrain(cell) is 'p' or '=') && !map.RoughGround.Contains(cell) && !craters.Contains(cell);

    public static string? GunDestinationError(BattleView view, IReadOnlySet<int> selected, Cell goal)
    {
        if (view.Map.IsWinter && view.Board.Contains(goal) && view.Map.Terrain(goal) is not ('p' or '='))
            return "Gebirgskanone nur an Passstraße oder Pfad aufstellen";
        if (!GunGround(view.Board,view.Map,view.ShellCraters,goal)) return "Geschütze brauchen ebenen Boden";
        if (view.Own.Any(p=>selected.Contains(p.Id) && p.Kind.Artillery() && p.Cell==goal)) return null;
        return view.Own.Concat(view.Contacts).Any(p=>p.Kind!=Kind.Biplane && p.Occupies(goal)) ? OccupiedSite : null;
    }

    private bool DeployGun(Piece post, Batch job, HashSet<Cell> occupied)
    {
        foreach (var door in Exits(post.Area))
        {
            if (!GunGround(board,Map,shellCraters,door) || occupied.Contains(door))
                continue;
            int id = nextId;
            Add(post.Side,job.Kind,door,Tick,batteryNumber:job.BatteryNumber);
            pieces[id] = pieces[id] with { RollFrom=post.Cell, MoveAt=Tick+RollTicks,
                Assignment=new GunMove(true,Joining:true), Target=GunPosition(pieces[id]) };
            return true;
        }
        return false;
    }

    private static HashSet<Cell> GunObstacles(BattleView view,Piece? gun=null)
    {
        var blocked = gun==null ? view.Own.Concat(view.Contacts).Where(p=>p.Kind!=Kind.Biplane).OccupiedCells() :
            TravelObstacles(view,gun);
        // Blocking these cells also bars cutting across their corners.
        blocked.UnionWith(view.Map.RoughGround);
        blocked.UnionWith(view.ShellCraters);
        return blocked;
    }

    private static Func<Cell,bool>? GunPath(Scenario map,Piece? gun) => map.IsWinter
        ? c=>map.Terrain(c)=='p' || gun?.Kind==Kind.Light && map.Terrain(c)=='='
        : null;

    public static Cell[]? GunRoute(BattleView view, Cell start, Cell goal)
    {
        var gun=view.Own.FirstOrDefault(p=>p.Kind.Artillery() && p.Cell==start);
        var blocked=GunObstacles(view,gun);
        return blocked.Contains(goal) ? null : view.Board.Route(start,goal,blocked,allowed:GunPath(view.Map,gun),firstStep:GunObstacles(view));
    }

    private static Cell GunPost(Piece gun) => gun.Assignment is GunMove ? gun.Target ?? gun.Cell : gun.Cell;

    private Cell? GunPosition(Piece gun)
    {
        var view = Observe(gun.Side);
        var line = Map.Lines[(int)gun.Side];
        var blocked = GunObstacles(view);
        var peers = view.Own.Where(p=>p.Id!=gun.Id && p.Kind.Artillery())
            .Select(GunPost).ToArray();
        var reserved = view.Own.Where(p=>p.Kind==Kind.Factory).SelectMany(p=>Exits(p.Area))
            .Concat(peers).ToHashSet();
        reserved.UnionWith(Reserved(gun));
        var leader=view.Own.FirstOrDefault(p=>p.Id!=gun.Id && p.BatteryNumber==gun.BatteryNumber);
        if (leader!=null)
        {
            var goal=GunPost(leader);
            var near=Nearby(goal,2).Where(c=>GunGround(board,Map,shellCraters,c) && !blocked.Contains(c) &&
                    !reserved.Contains(c)).OrderBy(c=>c.Distance(goal)).ThenBy(c=>c.Distance(gun.Cell))
                .Where(c=>board.Route(gun.Cell,c,blocked,allowed:GunPath(Map,gun))!=null)
                .Cast<Cell?>().FirstOrDefault();
            if (near!=null) return near;
        }
        // A continuous front can wall off the first row. Search the friendly
        // support line too, with exactly the same obstacles as the actual move.
        var sites = new Dictionary<Cell,int>();
        foreach (var row in new[] {line.Front,line.Rear})
        for (int depth=1;depth<=3;depth++)
        foreach (var trench in row)
        {
            var c = line.Behind(trench,depth);
            if (board.Open(c) && !blocked.Contains(c) && !reserved.Contains(c))
                sites.TryAdd(c,depth);
        }
        if (sites.Count==0) return null;
        var reachable = board.CostsTo(gun.Cell,sites.Keys.ToHashSet(),blocked,breaches,false,int.MaxValue);
        if (reachable.Count==0) return null;
        int Spacing(Cell c) => peers.Length==0 ? -Math.Abs(2*line.Lane(c)-line.First-line.Last) :
            peers.Min(other=>Math.Abs(line.Lane(other)-line.Lane(c)));
        return reachable.Keys.MinBy(c=>(-Spacing(c),sites[c],reachable[c],c.X,c.Y));
    }

    public string Relocate(Side side, IEnumerable<int> ids, Cell goal) => Relocate(side,ids,goal,false);

    internal string Relocate(Side side,IEnumerable<int> ids,Cell goal,bool alongsideTroops)
    {
        if (Paused || Finished) return "Partie angehalten";
        var view = Observe(side);
        var selected = view.CompleteBatteries(ids);
        var guns = view.Own.Where(p=>selected.Contains(p.Id) && p.Kind.Artillery() && p.Ready(Tick))
            .OrderBy(p=>p.Cell.Distance(goal)).ThenBy(p=>p.Id).ToArray();
        if (guns.Length==0 || guns.Length!=selected.Count) return "Einsatzbereite Geschütze wählen";
        if (GunDestinationError(view,selected,goal) is string error) return error;
        var blocked = GunObstacles(view);
        var reserved = new HashSet<Cell>();
        // The infantry or its guide must reach the waypoint before the
        // selection can continue. Deploy the battery around that field.
        if (alongsideTroops) reserved.Add(goal);
        var moves = new List<Piece>();
        var candidates = Nearby(goal,(int)Math.Ceiling(Math.Sqrt(guns.Length+reserved.Count)))
            .OrderBy(c=>c.Distance(goal)).ToArray();
        foreach (var gun in guns)
        {
            var lane=GunObstacles(view,gun);
            var taken=Reserved(gun);
            foreach (var c in candidates)
            {
                if (!GunGround(board,Map,shellCraters,c) || reserved.Count==0 && c!=goal || reserved.Contains(c) ||
                    (blocked.Contains(c) || taken.Contains(c)) && c!=gun.Cell || board.Route(gun.Cell,c,lane,allowed:GunPath(Map,gun))==null)
                    continue;
                reserved.Add(c);
                moves.Add(gun with { Target=c==gun.Cell ? null : c,
                    Packed=Map.IsWinter && (gun.Packed || c!=gun.Cell),
                    MoveAt=Map.IsWinter && !gun.Packed && c!=gun.Cell ? Tick+RollTicks : gun.MoveAt,
                    Assignment=c==gun.Cell ? null : new GunMove(false), LastAim=null });
                break;
            }
        }
        if (moves.Count!=guns.Length) return "Kein freier Fahrweg für die ganze Auswahl";
        foreach (var move in moves)
        {
            pieces[move.Id]=move;
            if (!LegacyMovement) queue.Remove(move.Id);
        }
        return $"Geschütze verlegen   ·   {moves.Count} von {guns.Length} bestätigt";
    }

    private void PlanGun(Piece gun,HashSet<Cell> occupied,List<MovePlan> plans)
    {
        if (gun.RollFrom!=null)
            pieces[gun.Id] = gun = gun with { RollFrom=null };
        if (gun.Assignment is not GunMove order) return;
        if (gun.Target is not Cell goal)
        {
            if (order.Automatic && (Tick+gun.Id) % (2*TicksPerSecond)==0)
                pieces[gun.Id] = gun with { Target=GunPosition(gun) };
            return;
        }
        var blocked=Map.TerrainSight ? TravelObstacles(Observe(gun.Side),gun) : TravelObstacles(board,gun,Tick,pieces.Values);
        blocked.UnionWith(Map.RoughGround);
        blocked.UnionWith(shellCraters);
        if (!blocked.Contains(goal) && board.Route(gun.Cell,goal,blocked,allowed:GunPath(Map,gun),firstStep:occupied) is {Length:>0} path)
        {
            // A squad with a movement order can itself be stuck in traffic.
            if (path.Length>1 && Stalled(gun,path[0]) && pieces.Values.Any(p=>p.Side==gun.Side &&
                p.Cell==path[0] && queue.TryGetValue(p.Id,out var wait) && wait.Next!=gun.Cell))
            {
                blocked.Add(path[0]);
                path=board.Route(gun.Cell,goal,blocked,allowed:GunPath(Map,gun),firstStep:occupied) ?? path;
            }
            plans.Add(new(gun,path));
        }
        else
            pieces[gun.Id] = gun with { Target=null, MoveAt=Map.IsWinter ? Tick+RollTicks : gun.MoveAt,
                Assignment=order.Automatic ? order : null };
    }

    // Two guns cannot swap or share a field. Move just one off the line
    // so the other can leave, even when it occupies the first gun's goal.
    private bool GiveWay(Piece gun,MovePlan oncoming,HashSet<Cell> occupied)
    {
        var reserved=Reserved(gun);
        var allowed=GunPath(Map,gun);
        var from=oncoming.Unit.Cell;
        foreach (var step in Board.Cardinal(gun.Cell))
        {
            if (occupied.Contains(step) || reserved.Contains(step) || oncoming.Path.Contains(step) ||
                !GunGround(board,Map,shellCraters,step) || allowed?.Invoke(step)==false ||
                incoming.Any(s=>s.Threatens(step))) continue;
            if (from.X!=gun.Cell.X && from.Y!=gun.Cell.Y && (step.X==from.X || step.Y==from.Y)) continue;
            StepGun(gun,step,occupied);
            return true;
        }
        return false;
    }

    private void StepGun(Piece gun,Cell next,HashSet<Cell> occupied)
    {
        occupied.Remove(gun.Cell);
        occupied.Add(next);
        if (Map.IsWinter) Footsteps(gun.Cell,next);
        pieces[gun.Id]=gun with { Cell=next, MoveAt=Tick+2*Map.TravelTicks(gun.Cell,next,shellCraters)+
                (Map.IsWinter && next==gun.Target ? RollTicks : 0),
            Target=next==gun.Target ? null : gun.Target, Assignment=next==gun.Target ? null : gun.Assignment };
        if (next==gun.Target && gun.Assignment is GunMove { Joining:true }) ArriveAtBattery(pieces[gun.Id]);
    }
}
