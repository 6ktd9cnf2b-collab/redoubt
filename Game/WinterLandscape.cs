using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    private readonly Dictionary<Cell,List<(Vector2 Start,Vector2 End)>> roadSegments = [];
    private readonly Dictionary<Cell,Vector2> trailEnds = [];
    private MultiMesh prints = null!;
    private MultiMeshInstance3D flurries = null!;
    private ShaderMaterial snow = null!;
    private Godot.Environment winterSky = null!;
    private int transition;
    private bool snowing;
    private float lastStrength = -1;

    // Rounding a rasterized road creates false diagonal links at a hairpin.
    // Use the very same bends as Core, reducing each corner to a short
    // quadratic arc. At most .43 tiles separate an apex from its centre.
    private void PrepareRoad()
    {
        static Vector2 Point(Cell c) => new(c.X,c.Y);
        var way = Uschok.Road;
        var start = Point(way[0]);
        void LineTo(Vector2 end)
        {
            // Index once for the 8x8 height samples in each cell. The
            // shoulder reaches .90 tiles from the centre of the carriageway.
            for (int j=Mathf.FloorToInt(Math.Min(start.Y,end.Y))-1;j<=Mathf.CeilToInt(Math.Max(start.Y,end.Y))+1;j++)
            for (int i=Mathf.FloorToInt(Math.Min(start.X,end.X))-1;i<=Mathf.CeilToInt(Math.Max(start.X,end.X))+1;i++)
            {
                var cell = new Cell(i,j);
                if (!roadSegments.TryGetValue(cell,out var pieces)) roadSegments[cell]=pieces=[];
                pieces.Add((start,end));
            }
            start = end;
        }
        for (int i=1;i<way.Count-1;i++)
        {
            var bend = Point(way[i]);
            var incoming = Point(way[i-1])-bend;
            var outgoing = Point(way[i+1])-bend;
            float radius = Math.Min(.86f,.45f*Math.Min(incoming.Length(),outgoing.Length()));
            var a = bend + incoming.Normalized()*radius;
            var b = bend + outgoing.Normalized()*radius;
            LineTo(a);
            for (int j=1;j<=10;j++)
            {
                float t = j*.1f;
                LineTo(a.Lerp(bend,t).Lerp(bend.Lerp(b,t),t));
            }
        }
        LineTo(Point(way[^1]));

        // At a junction the shared cell is drawn as road. Join adjacent
        // path cells to the curve so no deep snow separates the two masks.
        foreach (var cell in map.Board.Cells())
        {
            if (map.Terrain(cell)!='=' || !roadSegments.TryGetValue(cell,out var pieces)) continue;
            var at = Point(cell);
            float best = 2.01f;
            foreach (var (a,b) in pieces)
            {
                var end = Geometry2D.GetClosestPointToSegment(at,a,b);
                float squared = at.DistanceSquaredTo(end);
                if (squared>=best || squared==0) continue;
                trailEnds[cell] = end;
                best = squared;
            }
        }
    }

    private float RoadDistance(float x,float z,Cell cell)
    {
        if (!roadSegments.TryGetValue(cell,out var pieces)) return 2;
        var p = new Vector2(x,z);
        float distance = 4;
        foreach (var (a,b) in pieces)
        {
            var d = b-a;
            float t = Mathf.Clamp((p-a).Dot(d)/d.LengthSquared(),0,1);
            distance = Math.Min(distance,p.DistanceSquaredTo(a+d*t));
        }
        return Mathf.Sqrt(distance);
    }

    private void BuildWinter(Node3D root)
    {
        var wood = new ShaderMaterial { Shader = GD.Load<Shader>("res://WinterWood.gdshader") };
        wood.SetShaderParameter("bark",Workshop.Bake("Bark"));
        wood.SetShaderParameter("drift",Workshop.Bake("Drift"));
        wood.SetShaderParameter("slate",Workshop.Bake("Slate"));
        var firs = new List<(Transform3D,Color)>();
        var beeches = new List<(Transform3D,Color)>();
        var stones = new List<(Transform3D,Color)>();
        var posts = new List<(Transform3D,Color)>();
        var logs = new List<(Transform3D,Color)>();
        var random = new Random(1915);
        float Range(float low,float high) => Mathf.Lerp(low,high,random.NextSingle());
        foreach (var cell in map.Board.Cells())
        {
            var centre = new Vector3(cell.X,0,cell.Y);
            if (map.Terrain(cell)=='T')
            {
                // All stems are inside impassable terrain. Stagger the
                // edge of the canopy to keep neighbouring troops readable.
                float angle = Range(0,Mathf.Tau);
                int count = random.Next(2,4);
                for (int i=0;i<count;i++)
                {
                    bool fir = random.Next(5)<2;
                    float scale = i==0 ? Range(.74f,.95f) : Range(.42f,.69f);
                    var p = centre + Vector3.Right.Rotated(Vector3.Up,angle+Mathf.Tau*i/count)
                        * (i==0 ? .14f : .32f);
                    var pose = new Basis(Vector3.Up,Range(0,Mathf.Tau))
                        .ScaledLocal(new(scale,scale*Range(.83f,1.08f),scale));
                    float value = Range(.72f,1.04f);
                    (fir ? firs : beeches).Add((new(pose,Surface(p)),new Color(value,value,value)));
                }
            }
            else if (map.Terrain(cell)=='.' && random.Next(13)==0)
            {
                // Low outcrops only, clear of the travelled centre.
                var p = centre + Vector3.Right.Rotated(Vector3.Up,Range(0,Mathf.Tau))*.398f;
                float scale = Range(.24f,.56f);
                var pose = new Basis(Vector3.Up,Range(0,Mathf.Tau)).Scaled(Vector3.One*scale);
                stones.Add((new(pose,Surface(p)),Colors.White));
            }
            else if (map.Terrain(cell)=='p' && (cell.X+cell.Y*3)%4==0)
            {
                var p = centre + Vector3.Back*((cell.X%2==0 ? 1 : -1)*.52f);
                if (TrackDistance(p.X,p.Z,cell)>.38f)
                    posts.Add((new(Basis.Identity,Surface(p)),Colors.White));
            }
            else if (Uschok.Shelter(cell))
            {
                // The log screens sit beside the eaves. They remain visible
                // as ground clutter if the roof and walls are destroyed.
                foreach (int side in new[] { -1,1 })
                {
                    var p = Surface(centre+Vector3.Right*(.45f*side));
                    var along = Vector3.Back*side;
                    float grade = (FloorAt(p+.32f*along)-FloorAt(p-.32f*along))/.64f;
                    var pose = new Basis(along+Vector3.Up*grade,Vector3.Up,along.Cross(Vector3.Up));
                    logs.Add((new(pose,p),Colors.White));
                }
            }
        }
        Place(Vegetation,"FirL",wood,firs,.02f);
        Place(Vegetation,"BeechL",wood,beeches,.02f);
        Place(Ground,"ScreeL",wood,stones,.02f);
        Place(Ground,"PostL",wood,posts,.02f);
        Place(Ground,"LogsL",wood,logs,.02f);

        // Only one track can end at each cell. Recycle those slots every
        // tick from the filtered BattleView, without retaining enemy history.
        var stamp = new ShaderMaterial { Shader = GD.Load<Shader>("res://SnowPrint.gdshader") };
        BindHeights(stamp);
        var soles = Enum.GetValues<FigureMesh.Quality>()
            .Select(level=>Workshop.WithMaterial($"BootsL{(int)level}",stamp)).ToArray();
        prints = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = soles[0], InstanceCount = map.Board.Width*map.Board.Height, VisibleInstanceCount = 0
        };
        Ground.AddChild(new MultiMeshInstance3D
        {
            Multimesh=prints, ExtraCullMargin=1,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        scenery.Add(("BootsL",soles,[prints]));

        snow = new ShaderMaterial { Shader = GD.Load<Shader>("res://Snowfall.gdshader") };
        BindHeights(snow);
        snow.SetShaderParameter("extent",new Vector2(map.Board.Width,map.Board.Height));
        var flakes = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = Workshop.WithMaterial("Snowflake",snow), InstanceCount = 13200
        };
        for (int i=0;i<flakes.InstanceCount;i++)
            flakes.SetInstanceTransform(i,new(Basis.Identity,new Vector3(random.NextSingle(),random.NextSingle(),random.NextSingle())));
        flurries = new MultiMeshInstance3D
        {
            Multimesh=flakes, Visible=false,
            CustomAabb=new Aabb(new(-6,low,-6),new(map.Board.Width+12,high-low+5,map.Board.Height+12)),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        GC.KeepAlive(flakes);
        root.AddChild(flurries);
    }

    private readonly Dictionary<Cell,int> observedPrints=[];
    private void UpdateFootprints(BattleView view)
    {
        if (view.Tick==0 || snowing!=view.Whiteout)
        {
            transition = view.Tick;
            snowing = view.Whiteout;
        }
        int count = 0;
        foreach (var track in view.Tracks)
        {
            if (track.Tick==view.Tick) observedPrints[track.Cell]=track.Tick;
            if (observedPrints.GetValueOrDefault(track.Cell,-1)!=track.Tick) continue;
            var from = new Vector3(track.From.X,map.Elevation(track.From),track.From.Y);
            var step = new Vector3(track.Cell.X-track.From.X,0,track.Cell.Y-track.From.Y);
            // The hard road takes no imprint. Start halfway across the
            // segment at the cost boundary, even on a diagonal departure.
            if (map.Terrain(track.From)=='p')
            {
                step *= .5f;
                from += step;
            }
            var basis = new Basis(Vector3.Up.Cross(step).Normalized(),Vector3.Up,step);
            prints.SetInstanceTransform(count,new(basis,from));
            float age = (view.Tick-track.Tick)/(float)SnowTrack.Lifetime(snowing);
            prints.SetInstanceColor(count++,new Color(Colors.White,1-.75f*Mathf.SmoothStep(.14f,1,age)));
        }
        prints.VisibleInstanceCount = count;
        HasTracks = count>0;
    }

    internal void WinterLight(Godot.Environment environment)
    {
        winterSky = environment;
        winterSky.FogDepthBegin = 45;
        winterSky.FogDepthEnd = 73;
        winterSky.FogDensity = .17f;
    }

    internal bool Snowfall(BattleView view,Vector3 centre,float span,float elapsed)
    {
        // Only the visual blend uses the sub-tick time. Contacts and
        // footsteps come from the simulation even while the game is paused.
        float t = (view.Tick-transition)/(float)Battle.TicksPerSecond + elapsed;
        float fade = Mathf.SmoothStep(0,1.2f,t);
        float strength = snowing ? fade : transition==0 ? 0 : 1-fade;
        if (lastStrength!=strength)
        {
            lastStrength = strength;
            flurries.Visible = strength>0;
            snow.SetShaderParameter("storm",strength);
            winterSky.FogDepthBegin = 45-6*strength;
            winterSky.FogDepthEnd = 73-12*strength;
            winterSky.FogDensity = .17f+.29f*strength;
            BackgroundFog(winterSky);
        }
        if (strength<=0) return false;
        snow.SetShaderParameter("anchor",new Vector2(centre.X,centre.Z));
        snow.SetShaderParameter("span",span);
        snow.SetShaderParameter("seconds",view.Tick/(float)Battle.TicksPerSecond+elapsed);
        return true;
    }
}
