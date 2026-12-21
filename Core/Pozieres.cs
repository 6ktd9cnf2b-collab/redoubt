namespace Redoubt;

public enum Intensity : byte { Off, Low, Medium, High }
public enum Conditions { Clear, Fog, Rain }

public readonly record struct PozieresRules(Intensity Artillery=0, Intensity Weather=0,
    bool Facilities=false, bool Sectors=false, bool Passages=false, bool Trial=false)
{
    internal byte Flags => (byte)((Facilities ? 1 : 0) | (Sectors ? 2 : 0) | (Passages ? 4 : 0));
    internal bool Valid(Scenario map,bool practice) => this==default ||
        map.IsPozieres && Enum.IsDefined(Artillery) && Enum.IsDefined(Weather) &&
        (!Trial || practice && Artillery==Intensity.Off);
}

internal readonly record struct ExternalShot(int Tick,Cell At,Side Origin);

// Complete one window at a time. Sample without replacement in a compressed
// interval, then insert one second between shots, including across windows.
internal sealed class OffMapBattery(Scenario map,int seed,Intensity level)
{
    private readonly Random roll=new(seed ^ 0x206b);
    private readonly Cell[] targets=map.Board.Cells().Where(c=>map.Lines.All(l=>l.BeyondFront(c)) &&
        !map.Starts.Any(p=>p.Cell==c) && !map.Headquarters(Side.Blue).Contains(c) &&
        !map.Headquarters(Side.Gold).Contains(c)).ToArray();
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
    public PozieresRules Options { get; init; }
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
    public PozieresRules Options { get; private set; }
    private OffMapBattery? batteryOutside;
    private readonly Queue<ExternalShot> scheduled=[];
    private readonly List<Shell> external=[];
    private Random? forecastRoll;
    private int changeAt;
    private Conditions conditions, nextConditions=Conditions.Fog;
    private bool ClearLineRequired => Map.TerrainSight || Options.Weather!=0 || Options.Sectors || Options.Facilities;

    public Battle Configure(PozieresRules options)
    {
        if (Tick!=0 || Options!=default || Campaign!=null || !options.Valid(Map,Rules.SwitchSides))
            throw new ArgumentException("Ungültige Variante für Pozières.");
        Options=options;
        if (options.Artillery!=0) batteryOutside=new(Map,Seed,options.Artillery);
        if (options.Trial)
        {
            scheduled.Enqueue(new(20*TicksPerSecond,new(36,27),Side.Blue));
            Add(Side.Blue,Kind.Infantry,new(36,27),0);
            Add(Side.Blue,Kind.Infantry,new(37,27),0);
        }
        if (options.Weather!=0)
        {
            forecastRoll=new(Seed ^ 0x207c);
            changeAt=ClearInterval();
        }
        if (options.Sectors)
        {
            pressure=[];
            foreach (var post in pieces.Values.Where(p=>p.Kind==Kind.Nest))
                pieces[post.Id]=post with { Mount=GunMount.Initial(post.Side) };
        }
        if (options.Passages) CreateObstacles();
        if (options.Passages || options.Weather!=0) RefreshBoard();
        return this;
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

    // Reprice a new board only on weather/terrain transitions. Older views
    // retain the previous costs and do not look into the next weather phase.
    private void RefreshBoard()
    {
        var craters=shellCraters;
        bool rain=conditions==Conditions.Rain;
        bool trench=Options.Passages && !obstacles.ContainsKey(PassageWork.Link);
        var source=Map.Board;
        var walls=source.Cells().Where(c=>!source.Open(c) && (Map.Terrain(c)!='#' || houses.GetValueOrDefault(c)>0));
        board=new(source.Width,source.Height,walls.Concat(obstacles.Keys),
            trench ? source.Trenches.Append(PassageWork.Link) : source.Trenches,
            trench ? source.Ladders.Append(PassageWork.Link) : source.Ladders,
            Options.Weather==0 ? null : (from,to)=>Map.TravelTicks(from,to,craters,rain,trench));
    }
}
