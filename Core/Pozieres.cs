namespace Redoubt;

public enum Intensity : byte { Off, Low, Medium, High, Extreme, Drumfire }
public enum Conditions { Clear, Fog, Rain }

public readonly record struct MatchOptions(Intensity Artillery=0, Intensity Weather=0,
    bool Facilities=false, bool Sectors=false, bool Passages=false, bool Trial=false)
{
    public int? FixedShellIntervalSeconds => Artillery switch
    {
        Intensity.Off=>0, Intensity.Low=>10, Intensity.Medium=>7, Intensity.High=>4, Intensity.Extreme=>2,
        Intensity.Drumfire=>null,
        _=>throw new ArgumentOutOfRangeException(nameof(Artillery))
    };
    internal byte Flags => (byte)((Facilities ? 1 : 0) | (Sectors ? 2 : 0) | (Passages ? 4 : 0));
    internal bool Needs(Kind kind) => kind switch
    {
        Kind.Medic=>Facilities, Kind.Nest=>Sectors, Kind.Pioneer=>Passages, _=>false
    };
    internal bool Valid(bool practice) => Enum.IsDefined(Artillery) && Weather<=Intensity.High &&
        (!Trial || practice && Artillery==Intensity.Off);
}

internal readonly record struct ExternalShot(int Tick,Cell At,Side Origin);

// Keep the target and origin sequence independent of the firing rate.
internal sealed class OffMapBattery(Scenario map,int seed,MatchOptions options)
{
    private readonly Random roll=new(seed ^ 0x206b);
    private readonly Random timing=new(seed ^ 0x206c);
    private readonly Cell[] targets=Targets(map);
    private int tick;
    internal int Rounds { get; private set; }

    internal ExternalShot Next()
    {
        Rounds++;
        tick+=options.FixedShellIntervalSeconds is int seconds ? seconds*Battle.TicksPerSecond :
            timing.Next(Battle.TicksPerSecond/2,Battle.TicksPerSecond+1);
        return new(tick,targets[roll.Next(targets.Length)],(Side)roll.Next(2));
    }

    private static Cell[] Targets(Scenario map)
    {
        // Uschok has no opposing trench lines. Its exercise trenches are
        // objectives, so use the same middle third of the pass in every mode.
        bool pass=map.IsWinter || map.Lines.Any(line=>line.Front.Count==0);
        bool Between(Cell c) => pass ? c.X>=map.Board.Width/3 && c.X<2*map.Board.Width/3 :
            map.Lines.All(l=>l.BeyondFront(c));
        return map.Board.Cells().Where(c=>Between(c) &&
            !map.Starts.Any(p=>p.Cell==c) && !map.Headquarters(Side.Blue).Contains(c) &&
            !map.Headquarters(Side.Gold).Contains(c)).ToArray();
    }
}

public partial record BattleView
{
    public MatchOptions Options { get; init; }
    public Conditions Weather { get; init; }
    public Conditions? Forecast { get; init; }
    public int ChangeIn { get; init; }
}

public sealed partial record Piece
{
    internal bool InFog { get; init; }
    internal bool Lookout { get; init; }
    public int Sight => InFog ? Kind.Airborne() ? Stats.Sight/2 : Math.Min(3,Stats.Sight) :
        Stats.Sight+(Lookout ? 2 : 0);
}

public sealed partial class Battle
{
    public MatchOptions Options { get; private set; }
    private OffMapBattery? batteryOutside;
    private ExternalShot? nextExternal;
    private readonly List<Shell> external=[];
    private CountedStream? forecastRoll;
    private int changeAt;
    private Conditions conditions, nextConditions=Conditions.Fog;
    private bool ClearLineRequired => Map.TerrainSight || Options.Weather!=0 || Options.Sectors || Options.Facilities;

    public Battle Configure(MatchOptions options)
    {
        if (Tick!=0 || Options!=default || Map.IsNimy && options!=default ||
            !options.Valid(Rules==BattleRules.FreePractice && Campaign==null && !IsLesson && !Map.IsHollow))
            throw new ArgumentException("Ungültige Spielregeln.");
        Options=options;
        if (options.Artillery!=Intensity.Off)
        {
            batteryOutside=new(Map,Seed,options);
            nextExternal=batteryOutside.Next();
        }
        if (options.Trial)
        {
            nextExternal=new(20*TicksPerSecond,Map.Sites.Trial,Side.Blue);
            Add(Side.Blue,Kind.Infantry,Map.Sites.Trial,0);
            Add(Side.Blue,Kind.Infantry,Map.Sites.Companion,0);
        }
        if (options.Weather!=0)
        {
            forecastRoll=new(Seed ^ 0x207c);
            changeAt=ClearInterval();
        }
        if (options.Sectors)
        {
            pressure ??= [];
            foreach (var post in pieces.Values.Where(p=>p.Kind==Kind.Nest))
                pieces[post.Id]=post with { Mount=GunMount.Initial(Map,post.Side) };
        }
        if (options.Facilities) CreateFacilities();
        if (options.Passages) CreateObstacles();
        if (options.Passages || options.Facilities || options.Weather!=0) RefreshBoard();
        if (Map.FixedRoster && options.Flags!=0) SupplySpecialists();
        return this;
    }

    // A fixed roster has neither construction nor training. Append missing
    // specialists only after registering the original objective participants.
    private void SupplySpecialists()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            var home=Map.Base(side);
            foreach (var kind in new[]{Kind.Medic,Kind.Pioneer,Kind.Nest})
            {
                if (!Options.Needs(kind) || pieces.Values.Any(p=>p.Side==side && p.Kind==kind)) continue;
                var centre=Map.Lines[(int)side].Behind(home,kind==Kind.Nest ? -7 : -5);
                var at=ExerciseSite(centre,c=>Map.Terrain(c)=='.' && !Map.RoughGround.Contains(c) &&
                    !Map.Zones.Any(z=>z.Contains(c)) && board.Route(home,c)!=null);
                Add(side,kind,at,0);
            }
        }
    }

    private int ClearInterval()
    {
        var (min,max)=Options.Weather switch
        {
            Intensity.Low=>(70,100), Intensity.Medium=>(40,70), _=>(20,40)
        };
        return forecastRoll!.Next(min,max+1)*TicksPerSecond;
    }

    internal void ScheduleImpact(Side origin,Cell at,int tick)
    {
        var from=new Cell(origin==Side.Blue ? -1 : board.Width,at.Y);
        var impact=Explosion.Create(at,from,Kind.Field,tick,0) with { Origin=origin };
        external.Add(new(origin,from,at,impact,houses.GetValueOrDefault(at)>0));
    }

    private void AdvanceConditions()
    {
        // Several drumfire shells can be in flight already on the first tick.
        while (nextExternal is { } next && next.Tick<=Tick+WarningTicks)
        {
            nextExternal=batteryOutside?.Next();
            ScheduleImpact(next.Origin,next.At,next.Tick);
        }
        if (Tick!=changeAt) return;
        var previous=conditions;
        conditions=nextConditions;
        nextConditions=conditions!=Conditions.Clear ? Conditions.Clear :
            previous==Conditions.Fog ? Conditions.Rain : Conditions.Fog;
        changeAt+=conditions==Conditions.Clear ? ClearInterval() : 20*TicksPerSecond;
        if (conditions==Conditions.Rain || previous==Conditions.Rain) RefreshBoard();
        if (conditions==Conditions.Fog || previous==Conditions.Fog)
            foreach (var unit in pieces.Values)
                pieces[unit.Id]=unit with { InFog=conditions==Conditions.Fog };
    }

    private Cell? OpenLink => Options.Passages ? Map.Sites.OpenLink(obstacles) : null;

    // Reprice a new board only on weather/terrain transitions. Older views
    // retain the previous costs and do not look into the next weather phase.
    private void RefreshBoard(IReadOnlySet<Cell>? ruins=null)
    {
        var craters=shellCraters;
        bool rain=conditions==Conditions.Rain;
        var link=OpenLink;
        var source=Map.Board;
        var walls=source.Cells().Where(c=>houses.GetValueOrDefault(c)>0 ||
            !source.Open(c) && Map.Terrain(c)!='#' ||
            Map.IsNimy && Nimy.Crossing(c) is >=0 and var index && !crossings[index].Open);
        ReplaceBoard(new(source.Width,source.Height,walls.Concat(obstacles.Keys),
            link.HasValue ? source.Trenches.Append(link.Value) : source.Trenches,
            link.HasValue ? source.Ladders.Append(link.Value) : source.Ladders,
            !Map.TerrainSight && Options.Weather==0 ? null : (from,to)=>Map.TravelTicks(from,to,craters,rain,link))
            { RuinedWorks=ruins ?? board.RuinedWorks });
    }

    private void ReplaceBoard(Board next)
    {
        board=next;
        if (Map.GroundSight)
            foreach (var unit in pieces.Values)
                pieces[unit.Id]=unit with { SightGround=new(Map,board) };
    }
}
