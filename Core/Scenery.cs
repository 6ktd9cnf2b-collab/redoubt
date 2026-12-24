using System.Collections.Immutable;

namespace Redoubt;

// Cartographic descriptions only. Board, sight, construction and orders never
// query these layers. Coordinates are always cell centres, including the ends.
public enum GroundCover
{
    Pasture, GreenGrain, RipeGrain, Plough, Orchard, Grove, Chalk, Scar, Drift,
    Margin, Hedge, Ditch, Fence, Lane, Clearing, Cartway, Revetment, Telephone,
    Tree, Snag, Rubble, Wall, OrchardTree, Impact, Smoke, Cases, Scope, Niche, Caption
}

public enum MapLight { Default, Dawn, Village, Ridge, Overcast, Winter }
public enum Geometry { Parcel, Line, Sites }
public enum Canopy { Mixed, Tall, Spreading, Split, Coppiced, Shattered }

public sealed record Motif(string Id,GroundCover Kind,Geometry Shape,ImmutableArray<Cell> Points)
{
    public float Density { get; init; } = 1;
    public float Scale { get; init; } = 1;
    public float Angle { get; init; }
    public float Width { get; init; } = 1;
    public ImmutableArray<Cell> Gaps { get; init; } = [];
    public int Priority { get; init; }
    public Canopy Crown { get; init; }

    public static Motif Area(string id,GroundCover kind,int x,int y,int right,int bottom) =>
        new(id,kind,Geometry.Parcel,[new(x,y),new(right,bottom)]);
    public static Motif Line(string id,GroundCover kind,params Cell[] path) =>
        new(id,kind,Geometry.Line,[..path]);
    public static Motif Group(string id,GroundCover kind,params Cell[] sites) =>
        new(id,kind,Geometry.Sites,[..sites]);
    public static Motif Label(string name,int x,int y,int priority=0) =>
        Group(name,GroundCover.Caption,new Cell(x,y)) with { Priority=priority };

    public int Seed(Cell cell,int start=1916)
    {
        // String.GetHashCode changes between processes. Never borrow the match RNG.
        unchecked
        {
            uint h=2166136261u ^ (uint)start;
            foreach (char c in Id) h=(h^c)*16777619u;
            return (int)(((h^(uint)cell.X)*16777619u^(uint)cell.Y)*16777619u);
        }
    }

    public IEnumerable<Cell> Cells()
    {
        if (Shape==Geometry.Sites) return Points;
        return (Shape==Geometry.Line ? Path().Distinct() : Rectangle()).Where(c=>!Gaps.Contains(c));
    }

    private IEnumerable<Cell> Rectangle()
    {
        for (int y=Points[0].Y;y<=Points[1].Y;y++)
        for (int x=Points[0].X;x<=Points[1].X;x++) yield return new(x,y);
    }

    private IEnumerable<Cell> Path()
    {
        for (int i=1;i<Points.Length;i++)
        {
            var a=Points[i-1];
            int dx=Points[i].X-a.X,dy=Points[i].Y-a.Y;
            int steps=Math.Max(Math.Abs(dx),Math.Abs(dy));
            for (int j=0;j<=steps;j++)
                yield return new(a.X+(int)Math.Round((double)j*dx/steps),a.Y+(int)Math.Round((double)j*dy/steps));
        }
    }

    internal void Validate(Scenario map)
    {
        void Fail(string why) => throw new ArgumentException($"{map.Name} · {Id} · {why}");
        if (string.IsNullOrWhiteSpace(Id) || !Enum.IsDefined(Kind) || !Enum.IsDefined(Shape)) Fail("Baustein unbekannt");
        if (!Enum.IsDefined(Crown) || Crown!=Canopy.Mixed && Kind!=GroundCover.Grove) Fail("Unpassende Baumkrone");
        var expected=Kind switch
        {
            <= GroundCover.Drift => Geometry.Parcel,
            <= GroundCover.Revetment => Geometry.Line,
            _ => Geometry.Sites
        };
        if (Shape!=expected || Points.IsDefaultOrEmpty || Gaps.IsDefault ||
            Shape==Geometry.Line && Points.Length<2 ||
            Shape==Geometry.Parcel && (Points.Length!=2 || Points[0].X>Points[1].X || Points[0].Y>Points[1].Y) ||
            Shape==Geometry.Sites && Gaps.Length!=0 ||
            Shape!=Geometry.Parcel && Points.Distinct().Count()!=Points.Length) Fail("Unzulässige Geometrie");
        foreach (var c in Points.Concat(Gaps))
            if (!map.Board.Contains(c)) Fail($"Außerhalb der Karte bei {c}");
        if (Density is not (>0 and <=1) || Scale is not (>0 and <=2) ||
            Width is not (>0 and <=4) || !float.IsFinite(Angle)) Fail("Ungültige Abmessungen oder Dichte");
        if (!Cells().Any()) Fail("Leerer Eintrag");
        if (Gaps.Length>0 && Gaps.Except((this with { Gaps=[] }).Cells()).Any()) Fail("Lücke außerhalb des Eintrags");
    }
}

public sealed record Scenery(MapLight Light,ImmutableArray<Motif> Items)
{
    public static readonly Scenery Empty=new(MapLight.Default,[]);
    public float ChalkExposure { get; init; }=.45f;
    public ImmutableArray<Motif> Sections { get; init; } = [];
    public ImmutableArray<Motif> Connections { get; init; } = [];
    public IEnumerable<Cell> Sites(Scenario map,GroundCover kind) =>
        Active(map).Where(m=>m.Kind==kind).SelectMany(m=>m.Cells());

    public IEnumerable<Motif> Active(Scenario map)
    {
        IEnumerable<Motif> active=map.TrenchVictory ? Items.Concat(Sections) : Items;
        return map.IsConnection ? active.Concat(Connections) : active;
    }

    internal void Validate(Scenario map)
    {
        if (!Enum.IsDefined(Light) || ChalkExposure is not (>=0 and <=1) ||
            Items.IsDefault || Sections.IsDefault || Connections.IsDefault)
            throw new ArgumentException($"{map.Name} · Geländeprofil ungültig");
        HashSet<string> ids=[];
        Dictionary<(int Layer,Cell Site),string> occupied=[];
        foreach (var entry in Items.Concat(Sections).Concat(Connections))
        {
            entry.Validate(map);
            if (!ids.Add(entry.Id)) throw new ArgumentException($"{map.Name} · {entry.Id} · Doppelte Kennung");
            // Paint below edges below details. Labels and intersecting paths
            // can coincide. A second crop or tree at one site is an error.
            int layer=entry.Kind switch
            {
                <=GroundCover.Drift => 1,
                GroundCover.Tree or GroundCover.Snag or GroundCover.OrchardTree => 2,
                GroundCover.Fence or GroundCover.Hedge or GroundCover.Wall => 3,
                GroundCover.Cases or GroundCover.Scope or GroundCover.Niche or GroundCover.Telephone => 4,
                _ => 0
            };
            if (entry.Kind==GroundCover.Wall)
                foreach (var corner in entry.Points)
                    if (!map.Board.Contains(new(corner.X+10,corner.Y+3)))
                        throw new ArgumentException($"{map.Name} · {entry.Id} · Garten überschreitet Kartenrand bei {corner}");
            if (layer==0) continue;
            foreach (var site in entry.Cells())
            {
                if (!occupied.TryAdd((layer,site),entry.Id))
                    throw new ArgumentException($"{map.Name} · {entry.Id} · Überschneidung mit {occupied[(layer,site)]} bei {site}");
            }
        }
    }

    public static bool Free(Scenario map,Cell c)
    {
        if (!map.Board.Contains(c) || map.Terrain(c)!='.' || map.Landmark?.Contains(c)==true ||
            map.Zones.Any(z=>z.Contains(c)) || map.Bunkers.Contains(c)) return false;
        foreach (var n in Board.Cardinal(c))
            if (map.Board.Contains(n) && map.Terrain(n) is 'L' or '#' or 'H' or 'Q' or 'h' or 'q') return false;
        return true;
    }
}
