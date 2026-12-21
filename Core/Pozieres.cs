namespace Redoubt;

public enum Intensity : byte { Off, Low, Medium, High }
public enum Conditions { Clear, Fog, Rain }

public readonly record struct MatchOptions(Intensity Artillery=0, Intensity Weather=0,
    bool Facilities=false, bool Sectors=false, bool Passages=false, bool Trial=false)
{
    internal byte Flags => (byte)((Facilities ? 1 : 0) | (Sectors ? 2 : 0) | (Passages ? 4 : 0));
    internal bool Needs(Kind kind) => kind switch
    {
        Kind.Medic=>Facilities, Kind.Nest=>Sectors, Kind.Pioneer=>Passages, _=>false
    };
    internal bool Valid(bool practice) => Enum.IsDefined(Artillery) && Enum.IsDefined(Weather) &&
        (!Trial || practice && Artillery==Intensity.Off);
}

internal readonly record struct ExternalShot(int Tick,Cell At,Side Origin);

// Complete one window at a time. Sample without replacement in a compressed
// interval, then insert one second between shots, including across windows.
internal sealed class OffMapBattery(Scenario map,int seed,Intensity level)
{
    private readonly Random roll=new(seed ^ 0x206b);
    private readonly Cell[] targets=Targets(map);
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
    internal int End { get; private set; }

    internal IEnumerable<ExternalShot> Window()
    {
        int n=(int)level+1;
        int start=End;
        int low=50-10*(int)level;
        End+=roll.Next(low,low+11)*Battle.TicksPerSecond;
        const int gap=Battle.TicksPerSecond;
        var times=new SortedSet<int>();
        // Allow the full reaction time even at the start of the match.
        int first=start+(start==0 ? Battle.WarningTicks+1 : gap);
        while (times.Count<n) times.Add(roll.Next(first,End-(n-1)*(gap-1)+1));
        int offset=0;
        foreach (int time in times)
        {
            yield return new(time+offset,targets[roll.Next(targets.Length)],(Side)roll.Next(2));
            offset+=gap-1;
        }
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
    private readonly Queue<ExternalShot> scheduled=[];
    private readonly List<Shell> external=[];
    private Random? forecastRoll;
    private int changeAt;
    private Conditions conditions, nextConditions=Conditions.Fog;
    private bool ClearLineRequired => Map.TerrainSight || Options.Weather!=0 || Options.Sectors || Options.Facilities;

    public Battle Configure(MatchOptions options)
    {
        if (Tick!=0 || Options!=default || !options.Valid(Rules==BattleRules.FreePractice && Campaign==null && !IsLesson && !Map.IsHollow))
            throw new ArgumentException("Ungültige Spielregeln.");
        Options=options;
        if (options.Artillery!=0) batteryOutside=new(Map,Seed,options.Artillery);
        if (options.Trial)
        {
            scheduled.Enqueue(new(20*TicksPerSecond,Map.Sites.Trial,Side.Blue));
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
                pieces[post.Id]=post with { Mount=GunMount.Initial(post.Side) };
        }
        if (options.Facilities) CreateFacilities();
        if (options.Passages) CreateObstacles();
        if (options.Passages || options.Facilities || options.Weather!=0) RefreshBoard();
        if ((Map.IsWinter || Map.IsJournal) && options.Flags!=0) SupplySpecialists();
        return this;
    }

    // A fixed roster has neither construction nor training. Append missing
    // specialists only after registering the original objective participants.
    private void SupplySpecialists()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            var home=Map.Base(side);
            int direction=Math.Sign(Map.Base(side.Other()).X-home.X);
            foreach (var kind in new[]{Kind.Medic,Kind.Pioneer,Kind.Nest})
            {
                if (!Options.Needs(kind) || pieces.Values.Any(p=>p.Side==side && p.Kind==kind)) continue;
                var centre=home with { X=home.X+direction*(kind==Kind.Nest ? 7 : 5) };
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

    private void AdvanceConditions()
    {
        if (batteryOutside!=null && Tick>=batteryOutside.End-WarningTicks)
            foreach (var shot in batteryOutside.Window()) scheduled.Enqueue(shot);
        if (scheduled.TryPeek(out var next) && Tick==next.Tick-WarningTicks)
        {
            scheduled.Dequeue();
            var from=new Cell(next.Origin==Side.Blue ? -1 : board.Width,next.At.Y);
            var impact=Explosion.Create(next.At,from,Kind.Field,next.Tick,0) with { Origin=next.Origin };
            external.Add(new(next.Origin,from,next.At,impact,houses.GetValueOrDefault(next.At)>0));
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
    private void RefreshBoard()
    {
        var craters=shellCraters;
        bool rain=conditions==Conditions.Rain;
        var link=OpenLink;
        var source=Map.Board;
        var walls=source.Cells().Where(c=>houses.GetValueOrDefault(c)>0 ||
            !source.Open(c) && Map.Terrain(c)!='#');
        board=new(source.Width,source.Height,walls.Concat(obstacles.Keys),
            link.HasValue ? source.Trenches.Append(link.Value) : source.Trenches,
            link.HasValue ? source.Ladders.Append(link.Value) : source.Ladders,
            !Map.TerrainSight && Options.Weather==0 ? null : (from,to)=>Map.TravelTicks(from,to,craters,rain,link));
        if (Map.IsHollow)
            foreach (var unit in pieces.Values)
                pieces[unit.Id]=unit with { SightGround=new(Map,board) };
    }
}
