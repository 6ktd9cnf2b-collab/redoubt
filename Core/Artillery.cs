using System.Collections.Immutable;
using System.Numerics;

namespace Redoubt;

// Only free squads can temporarily hand movement to a response.
public sealed record CoverResponse(Cell? Destination, int Until, bool Shell, bool Maneuver = false, ShelterVisit? Visit = null);

internal readonly record struct Shell(Side Side, Cell From, Cell Aim, Explosion Impact, bool House)
{
    internal bool Threatens(Cell cell) => ArtilleryEffect.InRange(Impact.At,cell);
}
public readonly record struct ShotMark(Vector3 Position, Vector3 Direction)
{
    public const float StartHeight=.36f;
    // Only the owning side may align the first visible arc to its barrel.
    public Cell? Launch { get; init; }
}

public partial record BattleView
{
    // Persistent terrain belongs to this battle, never to the shared scenario.
    public ImmutableHashSet<Cell> ShellCraters { get; init; } = [];
    public bool Crater(Cell cell) => Map.Crater(cell) || ShellCraters.Contains(cell);
    public int TravelTicks(Cell from,Cell to) => Map.TravelTicks(from,to,ShellCraters,
        Weather==Conditions.Rain,OpenLink);

    internal Shell[] Incoming { get; init; } = [];

    public bool ArtilleryWarning(Piece unit) =>
        unit.Side==Side && unit.WarningUntil>Tick && !unit.Underground(Tick);

    public IEnumerable<Cell> FiringGuns() => Incoming
        .Where(s=>s.Side==Side && s.Impact.Born==Tick+Battle.WarningTicks)
        .Select(s=>s.From);

    public IEnumerable<Cell> BlastSounds(BattleView previous)
    {
        foreach (var blast in Explosions)
            if (blast.Born==Tick)
                yield return blast.At;

        // Our own shots are visible throughout flight. At landing only add the
        // sound if the explosion was outside view, without revealing any hit.
        if (previous.Side!=Side || previous.Tick!=Tick-1 || previous.Map!=Map) yield break;
        foreach (var shot in previous.Incoming)
            if (shot.Side==Side && shot.Impact.Born==Tick && !Explosions.Any(e=>e.Id==shot.Impact.Id))
                yield return shot.Impact.At;
    }

    // Sample the existing flight clock. Only the visible marker crosses the
    // view boundary, never a hidden opponent's origin or destination.
    public IEnumerable<ShotMark> Shots(float tickFraction)
    {
        foreach (var shot in Incoming)
        {
            var from = shot.From;
            var to = shot.Impact.At;
            float t = 1-(shot.Impact.Born-Tick-Math.Clamp(tickFraction,0,1))/Battle.WarningTicks;
            var start = new Vector3(from.X,Ground(from)+ShotMark.StartHeight,from.Y);
            var end = new Vector3(to.X,Ground(to)+.04f,to.Y);
            var at = Vector3.Lerp(start,end,t);
            if (shot.Side!=Side && !Visible(new((int)MathF.Round(at.X),(int)MathF.Round(at.Z))))
                continue;
            float lift = Math.Clamp(Vector3.Distance(start,end)*.17f,2.1f,6f);
            at.Y += 4*lift*t*(1-t);
            var direction = end-start+Vector3.UnitY*(4*lift*(1-2*t));
            yield return new(at,Vector3.Normalize(direction))
            {
                Launch=shot.Side==Side && shot.Impact.Born==Tick+Battle.WarningTicks ? from : null
            };
        }
    }
}

public sealed partial class Battle
{
    public const int WarningTicks = 6;
    private ImmutableHashSet<Cell> shellCraters = [];
    private bool Crater(Cell cell) => Map.Crater(cell) || shellCraters.Contains(cell);
    private int TravelTicks(Cell from,Cell to) => Map.TravelTicks(from,to,shellCraters,
        conditions==Conditions.Rain,OpenLink);

    private bool OpenGround(Cell cell) => board.Open(cell) && !board.Trenches.Contains(cell) && !Map.RoughGround.Contains(cell) &&
        !houses.ContainsKey(cell) && WreckAnchor(cell)==null &&
        !pieces.Values.Any(p=>!p.Kind.Mobile() && p.Occupies(cell));

    private readonly List<Shell> incoming = [];
    private readonly Random scatter;
    private readonly Dictionary<int,Piece> smallArms = [];

    private void Launch(Piece post, Cell aim, bool house)
    {
        Cell at = aim;
        if (post.Kind==Kind.Heavy)
        {
            // At a map edge sample only the cells that exist, without
            // concentrating out-of-bounds results on the edge.
            at = new(scatter.Next(Math.Max(0,aim.X-2), Math.Min(board.Width,aim.X+3)),
                     scatter.Next(Math.Max(0,aim.Y-2), Math.Min(board.Height,aim.Y+3)));
        }
        var blast = Explosion.Create(at,post.Cell,post.Kind,Tick+WarningTicks,++explosionId);
        incoming.Add(new(post.Side,post.Cell,aim,blast,house));
        pieces[post.Id] = post with
        {
            LastAttack = Tick,
            FireAt = Tick+post.Stats.Cooldown, LastAim = aim
        };
    }

    private void React()
    {
        foreach (var unit in pieces.Values.Where(p=>p.Kind.GroundTroop() && p.Ready(Tick)).ToArray())
        {
            var response = unit.Response;
            if (unit.Shelter!=null)
                continue;
            if (response?.Until<=Tick || response is {Maneuver:true} && response.Destination==unit.Cell)
                response = null;

            // An incoming sound warns the target and troops in the blast area,
            // including friendly squads walking into it after launch.
            int until = 0;
            foreach (var shot in incoming)
                if (shot.Aim==unit.Cell || shot.Threatens(unit.Cell) ||
                    response?.Destination is Cell goal && shot.Threatens(goal))
                    until = Math.Max(until,shot.Impact.Born);
            // Warnings remain audible and visible even when the squad must
            // finish a command. Never use a response to suspend that command.
            if (unit.Directed || unit.Passage!=null || unit.Automatic?.Prone==true || Level(unit) == Autonomy.Manual ||
                unit.CanFollowPlatoon && FormationOf(unit)?.Order?.Task is Mission.Hold or Mission.Attack)
            {
                if (unit.Response != null || unit.WarningUntil != until)
                    pieces[unit.Id] = unit with { Response = null, WarningUntil = until };
                continue;
            }
            int warning=until;
            bool outside=false;
            foreach (var shot in external)
                if (shot.Threatens(unit.Cell) ||
                    response?.Destination is Cell goal && shot.Threatens(goal))
                {
                    outside=true;
                    until=Math.Max(until,shot.Impact.Born);
                }
            bool lost = response?.Destination is Cell assigned && assigned!=unit.Cell &&
                (!Shelter(assigned) || pieces.Values.Any(p=>p.Occupies(assigned) && p.Kind!=Kind.Biplane));
            if (until>0 && (response is not {Shell:true} || response.Until<until || lost))
            {
                until = Math.Max(until,response?.Until ?? 0);
                response = ShelterBelow(unit,until) ?? new CoverResponse(NearbyCover(unit,until,null,outside),until,true);
            }
            else if (response==null)
                response = Initiative(unit);

            if (response != unit.Response || unit.WarningUntil != warning)
                pieces[unit.Id] = unit with
                {
                    Response = response, WarningUntil = warning,
                    Repairing = response == null ? unit.Repairing : null,
                    // Return after shelter only if the previous D/Z is
                    // complete. An explicit V never leaves in the first place.
                    Target = unit.Assignment is SecuredPosition && response?.Destination!=null
                        ? unit.Target ?? unit.Cell : unit.Target
                };
        }
        smallArms.Clear();
    }

    private Cell? NearbyCover(Piece unit, int deadline, Piece? opponent,bool outside=false)
    {
        if (unit.Garrisoned || Shelter(unit.Cell))
            return null;
        int start = Math.Max(Tick+1,unit.MoveAt);
        if (start>deadline)
            return null;
        // Only a single side step is allowed in a firefight. In a warning
        // interval an unencumbered squad can reach a second tile.
        int delay=unit.ArtilleryDelay(start);
        int reach = opponent!=null || start+3+delay>deadline ? 1 : 2;
        var blocked = pieces.Values.Where(p=>p.Id!=unit.Id && p.Kind!=Kind.Biplane)
            .OccupiedCells();
        var reserved = Reserved(unit);
        var safe = new HashSet<Cell>();
        var exposed = new HashSet<Cell>();
        for (int x=-reach;x<=reach;x++)
        for (int y=-reach;y<=reach;y++)
        {
            var c = new Cell(unit.Cell.X+x,unit.Cell.Y+y);
            if (unit.Cell.Distance(c)>reach || !board.Contains(c) || !Shelter(c) ||
                blocked.Contains(c) || reserved.Contains(c) || incoming.Any(s=>s.Impact.At==c) || outside && external.Any(s=>s.Impact.At==c))
                continue;
            if (unit.Target is Cell previous && unit.Assignment?.Kind!=OrderKind.Hold &&
                board.Trenches.Contains(c) && board.Route(c,previous,breaches:breaches,
                    enterHouse:houses.GetValueOrDefault(previous)>0)==null)
                continue;
            if (opponent!=null && (!unit.Stats.Reaches(c,opponent.Cell) ||
                !ClearSight(unit with { Cell=c },opponent)))
                continue;
            (incoming.Any(s=>s.Impact.Contains(c)) || outside && external.Any(s=>s.Impact.Contains(c)) ? exposed : safe).Add(c);
        }
        foreach (var goals in new[]{safe,exposed})
        {
            var path = board.NearestRoute(unit.Cell,goals,blocked,breaches,false,includeHouses:true);
            if (path is not {Length:>0} || path.Length>reach)
                continue;
            if (path.Length==1 || start+TravelTicks(unit.Cell,path[0])+delay<=deadline)
                return path[^1];
        }
        return null;
    }

    private void PlanCover(Piece unit,CoverResponse response,HashSet<Cell> occupied,List<MovePlan> plans)
    {
        if (response.Destination is not Cell goal || goal==unit.Cell || !response.Maneuver && !Shelter(goal) ||
            occupied.Contains(goal))
            return;
        bool house = houses.GetValueOrDefault(goal)>0;
        var path = board.Route(unit.Cell,goal,occupied,breaches,enterHouse:house);
        if (path is not { Length: >0 and <=2 })
            return;
        plans.Add(new(unit,path,house && path[0]==goal));
    }
}
