namespace Redoubt;

// World-space vectors. A closed 45° half angle is equivalent to
// |cross| <= dot, including the boundary and excluding the rear half.
public sealed record GunMount(Cell Facing,bool Fixed=false,Cell? TurningTo=null,int ReadyAt=0)
{
    public const int Duration=2*Battle.TicksPerSecond;
    internal static GunMount Initial(Scenario map,Side side) => new(map.Lines[(int)side].Behind(default,-1));
    internal GunMount Observed() => new(Facing);
    public static Cell Direction(Cell from,Cell to) => new(to.X-from.X,to.Y-from.Y);
    public static bool Covers(Cell vector,Cell from,Cell at)
    {
        var d=Direction(from,at);
        return Math.Abs(vector.X*d.Y-vector.Y*d.X)<=vector.X*d.X+vector.Y*d.Y;
    }

    internal GunMount Turn(Cell vector,bool hold,int tick)
    {
        if (Facing.X*vector.Y==Facing.Y*vector.X && Facing.X*vector.X+Facing.Y*vector.Y>0)
            return new(Facing,hold);
        return new(Facing,hold,vector,tick+Duration);
    }
}

public sealed partial record Piece
{
    public GunMount? Mount { get; init; }
    internal bool GroundThreat(int tick) => Ready(tick) && (Kind==Kind.Nest || Kind.Captures());
    internal int GroundRange => InFog ? Math.Min(Stats.Range,Sight) : Stats.Range;
    public bool InSector(Cell at) => Mount==null || GunMount.Covers(Mount.Facing,Cell,at);
    public bool Threatens(Cell at) => Stats.Reaches(Cell,at) && InSector(at) &&
        (!InFog || at.Within(Cell,Sight));
}

public sealed partial class Battle
{
    private readonly HashSet<int> machineGunFire=[];

    internal string? BuildComputerNest(Side side,Cell site,Cell direction)
    {
        if (Build(side,Kind.Nest,site,direction) is string error) return error;
        var post=pieces[nextId-1];
        pieces[post.Id]=post with { Mount=post.Mount! with { Fixed=false } };
        return null;
    }

    public string? AimNest(Side side,int id,Cell? aim)
    {
        if (Paused || Finished || !pieces.TryGetValue(id,out var post) || post.Side!=side ||
            !post.Ready(Tick) || post.Mount is not { } mount) return "Einsatzbereites eigenes MG-Nest wählen";
        if (aim is Cell goal && (!board.Contains(goal) || goal==post.Cell)) return "Schussrichtung wählen";
        pieces[id]=post with { Target=null, Assignment=null,
            Mount=aim is Cell at ? mount.Turn(GunMount.Direction(post.Cell,at),true,Tick) :
                mount.Fixed ? new(mount.Facing) : mount };
        return null;
    }

    private void RotateNests(Piece[] visible)
    {
        foreach (var post in pieces.Values)
        {
            if (post.Mount is not { } mount || !post.Ready(Tick)) continue;
            if (mount.TurningTo is Cell direction)
            {
                if (Tick<mount.ReadyAt) continue;
                mount=new(direction,mount.Fixed);
                pieces[post.Id]=post with { Mount=mount };
            }
            if (mount.Fixed) continue;
            var current=pieces[post.Id];
            if (CanHitHouse(current)) continue;
            var targets=visible.Where(p=>!p.Kind.Airborne() && CanEngage(current,p,ignoreSector:true)).ToArray();
            if (targets.Any(p=>current.InSector(p.AimFrom(current)))) continue;
            if (ChooseTarget(current,targets) is { } enemy)
                pieces[post.Id]=current with { Mount=mount.Turn(GunMount.Direction(post.Cell,enemy.AimFrom(current)),false,Tick) };
        }
    }

    private bool CanHitHouse(Piece actor) => !actor.Entering && actor.Target is Cell site &&
        houses.GetValueOrDefault(site)>0 && actor.Threatens(site) && actor.Mount?.TurningTo==null &&
        (!ClearLineRequired || actor.Sees(site,Tick) && ClearSight(actor.Cell,site));

    // A marching squad sees only candidates already confirmed by its side.
    // Prefer a blocked step, then weapons bearing on the squad or an ally.
    private int MarchPriority(Piece actor,Piece enemy,Cell goal)
    {
        if (enemy.Stats.Power==0) return 4;
        if (queue.TryGetValue(actor.Id,out var wait) && enemy.Occupies(wait.Next)) return 0;
        var step=new Cell(actor.Cell.X+Math.Sign(goal.X-actor.Cell.X),actor.Cell.Y+Math.Sign(goal.Y-actor.Cell.Y));
        if (enemy.Occupies(step)) return 0;
        if (enemy.Threatens(actor.Cell) && ClearSight(enemy,actor)) return 1;
        foreach (var ally in pieces.Values)
            if (ally.Side==actor.Side && ally.Kind.GroundTroop() && !ally.Underground(Tick) &&
                enemy.Threatens(ally.Cell) && ClearSight(enemy,ally)) return 2;
        return 3;
    }

    private Piece? ChooseTarget(Piece actor,IEnumerable<Piece> possible)
    {
        var formation=FormationOf(actor);
        var screen=formation?.Contact;
        int? priority=screen!=null && screen.Includes(actor) ? screen.Enemy : null;
        var guard=formation?.Guard;
        bool covering=guard?.Covering.Contains(actor.Id)==true;
        return possible.MinBy(p => (actor.Assignment is { Kind: OrderKind.Attack } attack
                ? p.Id != attack.ReferenceId : !actor.Directed || actor.Target is not Cell mark || !p.Occupies(mark),
            actor.Kind.GroundTroop() && !covering && priority==null &&
                (actor.Target ?? actor.Station) is Cell goal && goal!=actor.Cell ? MarchPriority(actor,p,goal) : 0,
            p.Kind!=Kind.Flame, covering && !guard!.Threats.Contains(p.Id),
            !Melee(actor,p), priority!=null && p.Id!=priority, p.Stats.Power == 0,
            actor.Cell.Distance(p.Nearest(actor.Cell)), p.Health, p.Id));
    }
}
