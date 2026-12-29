using System.Collections.Immutable;
using System.Numerics;

namespace Redoubt;

public enum Flag { UnionJack, AustralianBlueEnsign, BlackWhiteRed, AustriaHungary, Russia, France }

public record Deployment(Side Side, Cell Cell, Kind Kind);

public sealed class Scenario
{
    public string Name { get; }
    public string Date { get; }
    public string Introduction { get; }
    public string AlliedUnit { get; }
    public string GermanUnit { get; }
    public Flag AlliedFlag { get; init; } = Flag.UnionJack;
    public bool IsWinter { get; }
    public bool IsNimy { get; }
    public bool IsJournal { get; private init; }
    public bool IsSerre => Profile!=null && ReferenceEquals(Profile,Somme.Serre.Profile);
    public bool IsPozieres => ReferenceEquals(Profile,Relief.Pozieres);
    public string? FixedRosterReason => IsNimy ? "Feste Einsatzgruppe am Kanal von Nimy" :
        IsVerdun ? "Verstärkung kommt über die Forts" :
        IsJournal ? "Im Zugbuch ist die Einsatzgruppe vorgegeben" :
        IsWinter ? "Am Uschok-Pass sind Trupps und Gebäude fest vorgegeben" : null;
    public bool FixedRoster => FixedRosterReason!=null;
    public RuleSites Sites => IsVerdun ? RuleSites.Verdun : IsWinter ? RuleSites.Uschok : IsPozieres ? RuleSites.Pozieres :
        IsSerre ? RuleSites.Serre : Profile==Relief.Beaumont ? RuleSites.Beaumont :
        Profile==Somme.LaBoisselle.Profile ? RuleSites.LaBoisselle :
        Profile==Somme.Longueval.Profile ? RuleSites.Longueval :
        throw new InvalidOperationException($"Für {Name} fehlen die Standorte der freien Regeln.");
    public bool IsHollow { get; }
    public bool IsConnection { get; private init; }
    public bool WinterExercise => IsWinter && Zones[1].Section.Length>0;
    public Cell Post { get; }
    public Cell RunnerStart => new(Post.X+1,Post.Y-6);
    public Cell RunnerTurn => new(Post.X-6,Post.Y);
    public Cell RunnerGoal => new(Post.X+1,Post.Y+5);
    public bool IsVerdun { get; }
    public int CaptureDuration(int zone) => IsVerdun && zone>=Verdun.Douaumont ?
        120*Battle.TicksPerSecond : IsNimy ? 6*Battle.TicksPerSecond : Battle.CaptureTicks;
    internal bool GroundSight => IsHollow || IsVerdun || IsNimy;
    private readonly int[]? sightHeights;
    internal int SightHeight(Cell c) => sightHeights!=null && (uint)c.Y<rows.Length && (uint)c.X<rows[0].Length
        ? sightHeights[c.Y*rows[0].Length+c.X] : SampleHeight(c);
    private int SampleHeight(Cell c) => (int)MathF.Round(100*Grade(c.X,c.Y));
    internal bool TerrainSight => IsWinter || GroundSight;
    public bool Allows(Side side,Kind kind) => IsNimy ?
        kind is Kind.Infantry or Kind.HQ or Kind.Pioneer || side==Side.Blue && kind==Kind.Nest : IsVerdun ?
        kind is Kind.Infantry or Kind.Field or Kind.HQ : !IsWinter || kind is Kind.Infantry or Kind.HQ || side==Side.Blue && kind==Kind.Light ||
        WinterExercise && kind is Kind.Pioneer or Kind.Medic or Kind.Field or Kind.Nest or Kind.Sandbags;
    public Flag OpposingFlag { get; init; } = Flag.BlackWhiteRed;
    public Flag Ensign(Side side) => side==Side.Blue ? AlliedFlag : OpposingFlag;
    public Board Board { get; }
    public IReadOnlySet<Cell> Bunkers { get; private init; }
    internal IReadOnlySet<Cell> RoughGround { get; }
    internal TrenchLine[] Lines { get; }
    private readonly Stats light, fieldGun;
    public Stats Info(Kind kind) => kind switch
    {
        Kind.Light when IsWinter => light with { Name="Gebirgskanone", Description="Zerlegbar   ·   Straße und Pfade", Range=12 },
        Kind.HQ when IsWinter => kind.Info() with { Description="Gefechtsstand   ·   feste Einsatzgruppe" },
        Kind.HQ when IsVerdun => kind.Info() with { Name="Gefechtsstand", Description="Geschützt   ·   Verstärkung über die Forts" },
        Kind.HQ when IsNimy => kind.Info() with { Name="Gefechtsstand", Description="Geschützt   ·   Feste Einsatzgruppe" },
        Kind.Pioneer when IsNimy => kind.Info() with { Description="Bedient, sprengt und repariert Brücken" },
        Kind.HQ when TrenchVictory => kind.Info() with { Description = "Unzerstörbare Basis   ·   Gräben bringen Siegpunkte" },
        Kind.Light => light,
        Kind.Field => fieldGun,
        _ => kind.Info()
    };
    private readonly Footprint[] bases;
    public Footprint Headquarters(Side side) => bases[(int)side];
    public Cell Base(Side side) => Headquarters(side).Anchor;
    public IReadOnlyList<Zone> Zones { get; }
    public bool TrenchVictory { get; }
    public LargeCrater? Landmark { get; }
    public Scenery Landscape
    {
        get;
        init
        {
            value.Validate(this);
            field=value;
        }
    } = Scenery.Empty;
    internal Relief? Profile { get; init; }
    public bool ObjectiveTrench(Cell cell) => TrenchVictory && Zones.Any(z => z.Contains(cell));
    public IReadOnlyList<Deployment> Starts { get; }
    private readonly string[] rows;
    private readonly List<(Vector2 Start,Vector2 End)> valley = [];
    private readonly int valleyStart;

    public Scenario(string name, string date, string introduction, string allied, string german,
        params string[] terrain)
        : this(name, date, introduction, allied, german, terrain, null) { }

    internal Scenario(string name, string date, string introduction, string allied, string german,
        string[] terrain, Zone[]? sections, Relief? winter=null, Relief? hollow=null,Cell? post=null,
        Scenario? original=null, bool extended=false, Relief? verdun=null,bool nimy=false)
    {
        IsNimy=nimy;
        IsWinter=winter!=null;
        IsHollow=hollow!=null;
        Post=post ?? HollowRoute.Lookout;
        IsVerdun=verdun!=null;
        Profile=winter ?? hollow ?? verdun;
        if (terrain.Length == 0 || terrain.Any(row => row.Length != terrain[0].Length) ||
            string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(date) ||
            string.IsNullOrWhiteSpace(introduction) || string.IsNullOrWhiteSpace(allied) ||
            string.IsNullOrWhiteSpace(german))
            throw new ArgumentException("Kartendaten oder Szenarioangaben fehlen.");
        rows = [.. terrain];
        valleyStart = rows[0].Length;
        // Paired rows trace the two western arms. The long pair also
        // carries the eastward stem. Never infer a valley on another map.
        Vector2? previous = null;
        for (int y=0; y<rows.Length; y++)
        {
            int left = rows[y].IndexOf('v');
            if (left<0) continue;
            valleyStart = Math.Min(valleyStart,left-2);
            int right = rows[y].LastIndexOf('v');
            var centre = new Vector2(left+.5f,y+.5f);
            if (previous is Vector2 start) valley.Add((start,centre));
            if (right-left>1) valley.Add((centre,new(right-.5f,centre.Y)));
            previous = centre;
            y++;
        }
        HasTracks = rows.Any(row=>row.Contains('p'));
        IsVillage = rows.Any(row=>row.Contains('=')) || HasTracks && rows.Any(row=>row.Contains('#'));
        Name = name;
        Date = date;
        Introduction = introduction;
        AlliedUnit = allied;
        GermanUnit = german;
        var walls = new List<Cell>();
        var trenches = new List<Cell>();
        var ladders = new List<Cell>();
        var starts = new List<Deployment>();
        List<Cell>[] wings = [[],[]];
        Kind Role(Side side) => IsWinter ? Kind.Infantry : starts.Count(s => s.Side == side && s.Kind != Kind.HQ) switch
        {
            0 => Kind.Infantry, 1 => Kind.Sniper, _ => Kind.Flame
        };
        TrenchVictory = sections != null;
        var zones = new List<Zone>(sections ?? []);
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
        {
            var cell = new Cell(x, y);
            switch (Terrain(cell))
            {
                case 'W' when nimy: walls.Add(cell); break;
                case 'g' or 'b' when nimy: break;
                case 'A': starts.Add(new Deployment(Side.Blue, cell, Role(Side.Blue))); break;
                case 'D': starts.Add(new Deployment(Side.Gold, cell, Role(Side.Gold))); break;
                case 'H': starts.Add(new Deployment(Side.Blue, cell, Kind.HQ)); break;
                case 'Q': starts.Add(new Deployment(Side.Gold, cell, Kind.HQ)); break;
                case 'h': wings[(int)Side.Blue].Add(cell); break;
                case 'q': wings[(int)Side.Gold].Add(cell); break;
                case '*': zones.Add(new Zone(cell)); break;
                case '#' or 'T' or 'w' or 'f': walls.Add(cell); break;
                case 'L': ladders.Add(cell); goto case '~';
                case '~': trenches.Add(cell); break;
                case 'C' when Landmark == null: Landmark = new(cell); break;
                case '.' or 'p' or '=' or 'v' or 'O' or 'r': break;
                default: throw new ArgumentException($"Unbekanntes Gelände bei {cell}.");
            }
        }
        var rough = new HashSet<Cell>();
        if (Landmark is { } crater)
            foreach (var c in crater.Footprint())
            {
                if (c.X<0 || c.X>=rows[0].Length || c.Y<0 || c.Y>=rows.Length || Terrain(c) is not ('.' or 'C'))
                    throw new ArgumentException($"Großkrater überlagert Gelände oder Kartenrand bei {c}.");
                if (crater.Basin(c)) walls.Add(c);
                rough.Add(c);
            }
        // Cache only the fixed grade. Sight still checks the current board
        // for obstructions and ruined works on every line of sight.
        if (GroundSight)
        {
            int width=rows[0].Length;
            sightHeights=new int[width*rows.Length];
            for (int y=0;y<rows.Length;y++)
            for (int x=0;x<width;x++)
                sightHeights[y*width+x]=SampleHeight(new(x,y));
        }
        Board = new Board(rows[0].Length, rows.Length, walls, trenches, ladders,
            TerrainSight ? (from,to)=>TravelTicks(from,to) : null);
        if (zones.Count != (extended ? 7 : nimy ? 4 : TrenchVictory ? 3 : 2) || Enum.GetValues<Side>().Any(side =>
            starts.Count(s => s.Side == side) != (IsVerdun || nimy ? 1 : 4) ||
            starts.Count(s => s.Side == side && s.Kind == Kind.HQ) != 1) ||
            starts.Any(s => zones.Any(z => Board.Route(s.Cell, z.Cell) == null)))
            throw new ArgumentException($"Startplätze oder erreichbare Zonen fehlen in {name}.");
        bases = Enum.GetValues<Side>().Select(side => Footprint.Read(
            starts.Single(s => s.Side==side && s.Kind==Kind.HQ).Cell,wings[(int)side])).ToArray();
        Starts = starts.AsReadOnly();
        Zones = zones.AsReadOnly();
        rough.UnionWith(Board.Cells().Where(c=>Terrain(c) is '~' or 'L' or 'O' or 'v'));
        RoughGround = rough;
        // An exercise can move a neutral objective or add supply trenches.
        // Neither the old objective nor the new links become a home line.
        Lines = [new(this,Side.Blue,original),new(this,Side.Gold,original)];
        // Measure the open cells between the two front lines in matching
        // lanes. Use one fixed radius per map, including the step from the
        // reference emplacement immediately behind the friendly trench.
        var gaps = Lines[0].Front.Join(Lines[1].Front, Lines[0].Lane, Lines[1].Lane,
            (a,b) => a.Distance(b) - 1).ToArray();
        double gap = gaps.Length == 0 ? 0 : gaps.Average();
        Stats WithRange(Kind kind, double fraction)
        {
            var stats = kind.Info();
            int range = 1 + (int)Math.Round(gap * fraction, MidpointRounding.AwayFromZero);
            // Small practice fixtures without two distinct fronts use the roster.
            if (extended) return stats with { Range=kind==Kind.Field ? 25 : 15 };
            return range > stats.MinimumRange ? stats with { Range = range } : stats;
        }
        light = WithRange(Kind.Light, .30);
        fieldGun = WithRange(Kind.Field, .50);
        Bunkers = Battle.PlaceBunkers(Board).Except(Zones.SelectMany(z => z.Section));
    }

    // One x coordinate per consecutive row. Keep the historical scenario
    // unchanged and reject any overlay that would erase an existing feature.
    internal Scenario WithObjectives(params (int Row, int[] Columns)[] paths) => WithObjectives([],[],paths);

    internal Scenario WithObjectives(IReadOnlyList<Cell> craters, IReadOnlyList<Cell> trees,
        params (int Row, int[] Columns)[] paths)
    {
        var terrain = rows.Select(r => r.Replace('*', '.').ToCharArray()).ToArray();
        void Place(Cell c, char feature)
        {
            if (!Board.Contains(c) || Terrain(c)!='.' || terrain[c.Y][c.X]!='.')
                throw new ArgumentException($"Ungültiges Gelände {feature} in {Name} bei {c}");
            terrain[c.Y][c.X] = feature;
        }
        foreach (var c in craters) Place(c,'O');
        foreach (var c in trees) Place(c,'T');
        var sections = new List<Zone>();
        foreach (var (row, columns) in paths)
        {
            var path = columns.Select((x, i) => new Cell(x, row + i)).ToArray();
            if (path.Length < 3)
                throw new ArgumentException("Grabenabschnitt zu kurz");
            for (int i = 0; i < path.Length; i++)
            {
                var cell = path[i];
                if (!Board.Contains(cell) || terrain[cell.Y][cell.X] != '.' ||
                    i > 0 && Math.Abs(cell.X - path[i-1].X) > 1)
                    throw new ArgumentException($"Ungültiger Graben in {Name} bei {cell}");
                terrain[cell.Y][cell.X] = i == 0 || i == path.Length-1 || i == path.Length/2 ? 'L' : '~';
            }
            sections.Add(new Zone(path[path.Length/2]) { Section = [.. path] });
        }
        return new(Name, Date, Introduction, AlliedUnit, GermanUnit,
            terrain.Select(row => new string(row)).ToArray(), sections.ToArray(),IsWinter ? Profile : null)
            { Landscape=Landscape, Profile=Profile, AlliedFlag=AlliedFlag, OpposingFlag=OpposingFlag };
    }

    // At Serre the second mission falls back to the existing British line.
    // The other sites defend the same objective as in the first mission.
    internal Scenario JournalMap(bool defend)
    {
        var objectives=Zones.ToArray();
        if (defend && IsSerre)
        {
            var line=Enumerable.Range(16,7).Select(y=>Board.Trenches.Single(c=>c.Y==y && c.X<28)).ToArray();
            objectives[1]=new(line[3]) { Section=[..line] };
        }
        return new(Name,Date,Introduction,IsSerre ? "11th East Lancashire" : AlliedUnit,GermanUnit,
            rows,objectives,IsWinter ? Profile : null,original:this)
            { Landscape=Landscape, Profile=Profile, IsJournal=true, AlliedFlag=AlliedFlag, OpposingFlag=OpposingFlag };
    }

    internal Scenario WithHollow(Cell? post=null) => new(Name,Date,Introduction,AlliedUnit,GermanUnit,
        rows,Zones.ToArray(),IsWinter ? Profile : null,Profile,post)
        { Landscape=Landscape, AlliedFlag=AlliedFlag, OpposingFlag=OpposingFlag };

    internal Scenario WithConnection(Cell? centre=null)
    {
        var copy=rows.ToArray();
        var objectives=Zones.ToArray();
        var front=centre ?? Zones[1].Cell;
        // The original B may run through a village or crater field. Mark a
        // clear training position instead, keeping the old trench as cover.
        if (front!=Zones[1].Cell)
        {
            var line=Enumerable.Range(front.Y-3,7).Select(y=>new Cell(front.X,y)).ToArray();
            foreach (var c in line)
            {
                var cells=copy[c.Y].ToCharArray();
                if (cells[c.X]!='.') throw new InvalidOperationException($"Belegtes Übungsfeld {Name} {c}");
                cells[c.X]=Math.Abs(c.Y-front.Y)%3==0 ? 'L' : '~';
                copy[c.Y]=new(cells);
            }
            objectives[1]=new(front) { Section=[..line] };
        }
        var row=copy[front.Y].ToCharArray();
        foreach (var side in Enum.GetValues<Side>())
        foreach (var c in SupplyLine.Route(side,front).SkipLast(1))
        {
            if (row[c.X]!='.') throw new InvalidOperationException($"Verbindung überlagert Gelände bei {c}");
            row[c.X]=c==SupplyLine.Rear(side,front) ? 'L' : '~';
        }
        copy[front.Y]=new(row);
        // The short supply trench adds no new shelters.
        return new(Name,Date,Introduction,AlliedUnit,GermanUnit,copy,objectives,IsWinter ? Profile : null,original:this)
            { Landscape=Landscape, Profile=Profile, Bunkers=Bunkers, AlliedFlag=AlliedFlag, OpposingFlag=OpposingFlag, IsConnection=true };
    }

    public char Terrain(Cell cell) => rows[cell.Y][cell.X];
    public string Unit(Side side) => side == Side.Blue ? AlliedUnit : GermanUnit;
    public Battle Create() => new(this);

    public const float CraterDepth = .235f;
    public const int CraterExitTicks = 2;
    public bool Crater(Cell cell) => Board.Contains(cell) && Terrain(cell) == 'O';
    public const float TrenchDepth = .35f;
    public const float ValleyDepth = .48f;
    public float Grade(float x, float y) => IsNimy ? Nimy.Grade(x,y) : IsVerdun ? Verdun.Grade(x,y) :
        (Profile?.Height(x/(rows[0].Length-1), y/(rows.Length-1)) ?? 0) + (Landmark?.Height(x,y) ?? 0)
        + (IsHollow ? HollowRoute.Rim(x-Post.X+25,y-Post.Y+16) : 0);

    // Continuous relief for both views. Earthworks and small craters are
    // stamped into the mesh separately and never enter the contour lines.
    public float SurfaceHeight(float x,float y) => Grade(x,y)-ValleyDepth*ValleyWeight(x,y);

    public (float Elevation,float East,float South) Slope(float x,float y)
    {
        float left=Math.Max(0,x-.5f),right=Math.Min(Board.Width-1,x+.5f);
        float top=Math.Max(0,y-.5f),bottom=Math.Min(Board.Height-1,y+.5f);
        return (SurfaceHeight(x,y),
            right>left ? (SurfaceHeight(right,y)-SurfaceHeight(left,y))/(right-left) : 0,
            bottom>top ? (SurfaceHeight(x,bottom)-SurfaceHeight(x,top))/(bottom-top) : 0);
    }

    public float ValleyWeight(float x, float y)
    {
        if (x<valleyStart || valley.Count==0) return 0;
        var point = new Vector2(x,y);
        float distance = 4;
        foreach (var (a,b) in valley)
        {
            if (Math.Abs(y-a.Y)>4) continue;
            var dir = b-a;
            float t = Math.Clamp(Vector2.Dot(point-a,dir)/dir.LengthSquared(),0,1);
            distance = Math.Min(distance,Vector2.DistanceSquared(point,a+dir*t));
        }
        float trace = .086f*MathF.Cos(y*2.12f+x)+.061f*MathF.Sin(y-x*2.21f);
        float bank = Math.Clamp((MathF.Sqrt(distance)+trace-.61f)/.98f,0,1);
        return 1-bank*bank*(3-2*bank);
    }

    public float Elevation(Cell cell) => Grade(cell.X, cell.Y) -
        (Terrain(cell) switch
        {
            '~' or 'L' => TrenchDepth, 'O' => CraterDepth,
            _ => ValleyDepth*ValleyWeight(cell.X,cell.Y)
        });

    private int WinterTicks(Cell from,Cell to)
    {
        int baseTicks=Terrain(to) switch { 'p'=>2, '='=>3, _=>5 };
        if (from.X!=to.X && from.Y!=to.Y) baseTicks=(baseTicks*14+5)/10;
        return baseTicks+Math.Max(0,Uschok.Rise(from,to)+7)/16;
    }

    public int TravelTicks(Cell from, Cell to, IReadOnlySet<Cell>? shellCraters=null,bool rain=false,Cell? link=null)
    {
        // The board prices its links during construction. Read the source
        // cells here, before the finished board is available.
        bool trench=Terrain(from) is '~' or 'L' || link==from;
        bool entering=Terrain(to) is '~' or 'L' || link==to;
        bool wet=rain && !trench && !entering && Terrain(to) is '.' or 'A' or 'D' or '*' &&
            shellCraters?.Contains(to)!=true;
        if (IsWinter) return WinterTicks(from,to)+(wet ? 1 : 0);
        int slope=GroundSight ? HollowRoute.Climb(this,from,to) : 0;
        if (trench && !entering)
            return 5+slope;
        int ticks = entering ? 4 : shellCraters?.Contains(to)==true ? 3 : Terrain(to) switch
        {
            '=' or 'p' or 'g'=>2, 'b' when to.X>=Nimy.RoadX=>2,
            '~' or 'L' or 'v'=>4, _=>3
        };
        if (from.X != to.X && from.Y != to.Y && !trench)
            ticks = (int)Math.Round(ticks * Math.Sqrt(2));
        return ticks + (wet ? 1 : 0) + slope + (Terrain(from)=='O' || shellCraters?.Contains(from)==true ? CraterExitTicks : 0);
    }

    // Both approaches span 19 columns, 14 more than on the original
    // 48-column map. Keep the centre and the two ends at their own scale.
    public static float RoadAxis(float x) =>
        x - Math.Clamp((x-13)*14/19,0,14) - Math.Clamp((x-45)*14/19,0,14);

    public static float AvenueDistance(float x,float z) => z+RoadAxis(x)*.515f-24.25f;

    public bool IsVillage { get; }
    public bool HasTracks { get; }

    internal Scenario ClosePassage(Cell site)
    {
        if (Terrain(site)!='r') throw new ArgumentException("Durchgang fehlt");
        var copy = rows.ToArray();
        var row = copy[site.Y].ToCharArray();
        row[site.X] = '#';
        copy[site.Y] = new(row);
        return new(Name,Date,Introduction,AlliedUnit,GermanUnit,copy) { Landscape=Landscape, Profile=Profile, AlliedFlag=AlliedFlag };
    }
}

public static partial class Somme
{
    // A/D starts, H/Q headquarters with h/q extensions, * zone, ~ trench, L ladder, v depression, = road, # village building, T tree, O crater.
    public static ImmutableArray<Cell> PozieresForefield { get; } = [new(34,27),new(40,28)];
    public static ImmutableArray<Cell> PozieresGardenTrees { get; } = [new(38,22),new(36,21)];
    public static readonly Scenario Beaumont = new("Beaumont-Hamel", "1. Juli 1916",
        "Vom Höhenzug fällt das offene Gelände zur Y-Schlucht ab. Zwischen den Gräben stehen nur noch einzelne Baumreste.",
        "Newfoundland Regiment", "Reserve-Infanterie-Regiment 119",
        "......~.....~.............O................................O...~..............",
        "......~.....~..O......O....OO.O..........O....O.......OO........~......vv.....",
        ".......L.....L.....................................O............L......vv.....",
        "........~.....~...............T......O...................O.....~.....vv.......",
        "........~.....~................O.....O..O.........O.O.........~......vv.......",
        "........~....~......O.............................O.....O....~.....vv.........",
        ".......~....~.......................................O..O.....~.....vv.........",
        "...A..~.....~......................*.....O....................~..vv....D......",
        "......L......L..................O.................O............L.vv...........",
        ".....~~~....~.~..................O...T.......O.........O.......~.vv...........",
        "..hh.~..L~~L...~.....................O.......O................~..vv...........",
        "..hH..~........~.......O.....................O...O...O........~..vv...........",
        ".......~.......~......................O..............O...O.....~.vv...........",
        ".......~......~........................O.......O................~..vv....Qq...",
        "........L....L...O...................O.....O....................L..vv....qq...",
        "...A....~...~............O..........................O..O.......~...vvvvvvvvvv.",
        ".......~....~................O....O..........O..O...O.........~....vvvvvvvvvv.",
        ".......~....~..O.......TO...O......O........O................~.....vv.........",
        "......~......~..............................................~......vv.........",
        "......~~~.....~...O.O..............O..O.O..*..............O.~....vv....D......",
        "......L..L...L~L...........O......................O..........L...vv...........",
        ".......~..~~~..~...........OO..........O......................~..vv...........",
        "........~.....~...............O.......O....O..................~..vv...........",
        "...A....~....~............O....................................~...vv.........",
        ".......~....~...................................O..............~...vv.........",
        "......~....~..........................O....O..................~......vvD......",
        ".....L.....L.........O.....................O.....O...........L.......vv.......",
        ".....~......~................O.....O............T............~.........vv.....",
        ".....~.......~..............OO.O..............................~........vv.....",
        "......~.......~.................T.O......O.....................~.........vv...",
        ".......L......L....O.....O.....................O................L........vv...",
        ".......~.....~...........O......................................~.............")
        { Landscape=Landscapes.Beaumont, Profile = Relief.Beaumont };

    public static readonly Scenario Pozieres = new("Pozières", "23. Juli 1916",
        "Die Straße von Albert nach Bapaume führt durch das Dorf. Zwischen beschädigten Häusern und Gärten steigt das Gelände zum Höhenrücken an.",
        "1. australische Division", "Infanterie-Regiment 157",
        "........~............................................T...O.....~...........=",
        ".........~.............TO....OT........T...............O.......~.........==.",
        ".........L...........TT....................O..........O.........L......==...",
        ".....T....~............O....O.O..#.......#..............T....D...~...==.....",
        ".......O...~......O..............#...=...#.....TOO.....O.........~.==.......",
        "...........~.#...................##..=................T.##......~==..Qq.....",
        "..........~..#........O....O.....#...=.............##...====O===~....qqO....",
        ".........~.......O....O......T.......=...##........======......~...##O...D..",
        "........L..................O.........=...#...======...........L....#........",
        "........~..####............T...T.....=.....==.................~##.O.........",
        ".........~.#.#.............O.........=...==..=..##TO.#O........~............",
        ".......T..~.........O................*.==....#.......#......###.~....O......",
        "...........~................O........==......#.....O.........#..~...........",
        ".........##~.....T......T..#.......===.......=..O.T............T.~..........",
        ".........#L........O...T...#.....==..........=....................L.........",
        "..........~##.......##O....O======.....##....=......T.............~#.....D..",
        "...........~...........======..........#.....=...O...............~.#........",
        "............~.=========....T.....##........*.=...OO............#~...........",
        "............=~=....T...O###...#..#...........=.................#~...........",
        ".......#..==.~................#.....O##O.....=.....T..O.....O..~.....O......",
        ".......#==....L........O.....O.......#.......=.OO.........O....L............",
        "......==.....T.~...............###.......##..=O...O.............~T..........",
        "....==.........~..........OT...#.#O.O....#..O=...................~..........",
        "..==.....A....~...O..OO..............O.......=..O.................~.........",
        "==....hh.....~........O..O.O.................=.....................~........",
        ".....AhH....~.......O.O..T.....#.............=....T..............O.~........",
        "............L.......T..........#.............=.O...T..............L.........",
        ".......O...T.~.....A.........................=T.....O.............~.........",
        "..............~..O.....O.....................=...................~..........",
        "...............~...O.........................=...O..............~...........",
        "...............L.........O...................=........O...O.....L...........",
        "..............~......O.......OO..............=......O............~..........")
        { Landscape=Landscapes.Pozieres, Profile = Relief.Pozieres, AlliedFlag = Flag.AustralianBlueEnsign };

    public static readonly Scenario LaBoisselle = BuildLaBoisselle();
    public static readonly Scenario Longueval = BuildLongueval();
    public static readonly Scenario Serre = BuildSerre();
    public static readonly Scenario SerreSections = Serre.WithObjectives(
        (5,[36,36,37,37,36,36,37]),(16,[41,42,42,41,41,40,40]),(29,[45,44,44,45,46,46,45]));
    public static readonly Scenario SerreHollow = SerreSections.WithHollow();
    public static readonly Scenario SerreAttack = SerreSections.WithHollow(new(33,16));
    public static readonly Scenario SerreConnection = SerreSections.WithConnection();
    public static IReadOnlyList<Scenario> Maps { get; } = [Beaumont, Pozieres];
    public static IReadOnlyList<Scenario> PracticeMaps { get; } = [.. Maps, LaBoisselle, Longueval, Serre];
    public static IReadOnlyList<Scenario> TrenchMaps { get; } =
    [
        Beaumont.WithObjectives((3, [38,38,37,37,38,39,39]), (13, [36,36,37,37,36,36,37]),
            (24, [38,37,37,38,38,39,39])),
        Pozieres.WithObjectives(PozieresForefield,PozieresGardenTrees,
            (2, [36,35,35,36,36,35,35]), (12, [41,41,42,42,41,41,42]),
            (24, [42,42,41,41,42,43,43]))
    ];
}
