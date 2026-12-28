using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    private readonly record struct Sample(Vector2 At, Vector2 Tangent, float Radius, bool Torn)
    {
        public Vector3 Across => new(Tangent.Y,0,-Tangent.X);
    }
    private readonly Dictionary<Cell, List<Sample>> segments = [];
    private readonly Dictionary<Cell, List<Sample>> courses = [];
    private readonly record struct Fitting(Cell Cell, Transform3D Transform, Color Color);
    private readonly Dictionary<Cell,List<(Slot Slot, Transform3D Pose, bool Fill)>> parts = [];
    private readonly Dictionary<Cell,MeshInstance3D> shelters = [];
    private Mesh[] doorways = [];
    private readonly HashSet<Cell> ruined = [];

    // Blend half-edges through each cell with a quadratic curve. The height field,
    // revetments, planks and ladders all use this same centreline.
    private static List<Sample> Course(Vector2 c,Vector2[] ends,bool torn=false)
    {
        var path = new List<Sample>();
        if (ends.Length==0)
            // A lone pit has no neighbour to supply a tangent. Give
            // the floor and ladder the same short north-south course.
            Curve(c-Vector2.Down*.2f,c,c+Vector2.Down*.2f);
        else if (ends.Length==2)
            Curve(ends[0],c,ends[1]);
        else
            foreach (var end in ends)
                Curve(c,(c+end)/2,end);
        return path;

        void Curve(Vector2 a,Vector2 mid,Vector2 b)
        {
            int count = Mathf.CeilToInt((a.DistanceTo(mid)+mid.DistanceTo(b))*7);
            for (int i=0;i<count;i++)
            {
                float t = (i+.5f)/count;
                var left = a.Lerp(mid,t);
                var right = mid.Lerp(b,t);
                var point = left.Lerp(right,t);
                float radius = .464f + .091f * Mathf.Sin(point.Y * .95f + point.X * .57f)
                    + .058f * Mathf.Cos(point.X * 1.3f - point.Y * .56f);
                path.Add(new(point,(right-left).Normalized(),radius,torn));
            }
        }
    }

    private readonly HashSet<Cell> boardedSites=[];
    private readonly Dictionary<Cell,Motif> equipment=[];

    private void PrepareTrenches()
    {
        foreach (var m in map.Landscape.Active(map))
        {
            if (m.Kind==GroundCover.Revetment)
                boardedSites.UnionWith(m.Cells().Where(map.Board.Trenches.Contains));
            if (m.Kind is GroundCover.Cases or GroundCover.Scope or GroundCover.Niche or GroundCover.Telephone)
                foreach (var c in m.Cells().Where(map.Board.Trenches.Contains))
                    equipment.Add(c,m);
        }
        foreach (var cell in map.Board.Trenches)
        {
            var c = new Vector2(cell.X,cell.Y);
            var ends = map.Board.TrenchLinks(cell).Select(n=>(new Vector2(n.X,n.Y)+c)/2).ToArray();
            var path = courses[cell] = Course(c,ends,boardedSites.Contains(cell));
            for (int y=-1;y<=1;y++)
            for (int x=-1;x<=1;x++)
            {
                var key = new Cell(cell.X+x,cell.Y+y);
                if (!segments.TryGetValue(key,out var bucket))
                    segments[key] = bucket = [];
                bucket.AddRange(path);
            }
        }
    }

    // Trace the union of the sampled banks, including forks and enclosed
    // islands. Cache in map coordinates so zoom changes only the projection.
    private readonly Dictionary<Cell,Vector2[][]> outlines = [];
    internal Vector2[][] Outline(Scenario map, Redoubt.Side side, Cell focus)
    {
        if (outlines.TryGetValue(focus,out var cached))
            return cached;
        const int scale = 10;
        var section = map.ObjectiveTrench(focus)
            ? map.Zones.First(z=>z.Contains(focus)).Section
            : Battle.TrenchSection(map,side,focus);
        var field = new Dictionary<Vector2I,float>();
        foreach (var cell in section)
        {
            foreach (var point in courses[cell])
                Add(point.At,point.Radius+.08f);
        }
        void Add(Vector2 center,float radius)
        {
            center *= scale;
            int size = Mathf.CeilToInt(scale*radius)+2;
            var at = (Vector2I)center.Round();
            for (int y=-size;y<=size;y++)
            for (int x=-size;x<=size;x++)
            {
                var key = at+new Vector2I(x,y);
                float d = center.DistanceTo(key)-radius*scale;
                field[key] = Math.Min(d,field.GetValueOrDefault(key,10f));
            }
        }

        // Every crossing is keyed by its grid edge (twice its midpoint).
        var edges = new Dictionary<Vector2I,Vector2I>();
        var vertices = new Dictionary<Vector2I,Vector2>();
        Vector2I[] corners = [Vector2I.Zero,Vector2I.Right,Vector2I.One,Vector2I.Down];
        foreach (var key in field.Keys)
        {
            for (int i=0;i<4;i++)
            {
                var a = key+corners[i];
                var b = key+corners[(i+1)%4];
                float da = field.GetValueOrDefault(a,10f), db = field.GetValueOrDefault(b,10f);
                if (da>=0 || db<0)
                    continue;
                vertices[a+b] = ((Vector2)a).Lerp(b,da/(da-db))/scale;
                for (int j=i+1;j<i+4;j++)
                {
                    var c = key+corners[j%4];
                    var d = key+corners[(j+1)%4];
                    if (field.GetValueOrDefault(d,10f)>=0)
                        continue;
                    edges[a+b] = c+d;
                    break;
                }
            }
        }
        var loops = new List<Vector2[]>();
        while (edges.Count>0)
        {
            var edge = edges.First().Key;
            var path = new List<Vector2> { vertices[edge] };
            while (edges.Remove(edge,out var next))
            {
                path.Add(vertices[next]);
                edge = next;
            }
            loops.Add(path.ToArray());
        }
        var result = loops.ToArray();
        foreach (var cell in section)
            outlines[cell] = result;
        return result;
    }

    // The local +Z axis of a Blender panel or ladder points into the bank.
    private static Basis Facing(Vector3 outward) => new(Vector3.Up.Cross(outward),Vector3.Up,outward);

    // Sample one continuous field across panel seams, including the two
    // rounded ends. A breach in the parapet exposes a wider tongue of spoil.
    private static float Slump(float x,float z) =>
        .56f*Mathf.Sin(4.3f*x+5.1f*z)+.27f*Mathf.Cos(9.8f*z-6.3f*x)+.17f*Mathf.Sin(13.7f*x-9.2f*z);

    private void BuildApron(Node3D root,ShaderMaterial clay)
    {
        var strips = new List<(Transform3D,Color)>();
        var exits = LadderLayout();
        void Scatter(Sample sample,Vector3 normal)
        {
            var edge = Floor(sample)+normal*sample.Radius;
            float slump = Slump(edge.X,edge.Z);
            var crest = edge+normal*(.278f+.142f*slump);
            var ground = Surface(crest);
            var cell = new Cell(Mathf.RoundToInt(ground.X),Mathf.RoundToInt(ground.Z));
            if (!map.Board.Contains(cell) || map.Crater(cell) || map.Terrain(cell)=='=' || Math.Abs(ground.X-CartRoad(ground.Z))<.95f)
                return;
            var point = new Vector2(ground.X,ground.Z);
            // Inside a sharp bend the opposite bank can be closer.
            if (segments.TryGetValue(cell,out var others) &&
                others.Any(p=>p.At.DistanceTo(point)<p.Radius+.105f)) return;
            var basis = Facing(normal).Rotated(Vector3.Up,.43f*slump)
                .ScaledLocal(new(.88f+.38f*slump,1,1.05f+.48f*slump));
            if (InOpening(ground,basis,exits)) return;
            strips.Add((new(basis,ground),Colors.White));
        }
        foreach (var cell in boardedSites)
        {
            var path = courses[cell];
            for (int i=1;i<path.Count;i+=3)
            {
                Scatter(path[i],path[i].Across);
                Scatter(path[i],-path[i].Across);
            }
            if (map.Board.TrenchLinks(cell).Count()!=1) continue;
            var end = path[0];
            var outward = new Vector3(-end.Tangent.X,0,-end.Tangent.Y);
            for (int i=-2;i<=2;i++)
                Scatter(end,outward.Rotated(Vector3.Up,i*.57f));
        }
        ScatterDebris(root,"Spoil2L",clay,strips);
    }

    private void Fit(Node3D root,string asset,ShaderMaterial surface,List<Fitting> pieces,bool fill=false)
    {
        var slots = new Slot[pieces.Count];
        Place(root,asset,surface,pieces.Select(p=>(p.Transform,p.Color)).ToList(),0,slots);
        // Keep the original pose, independent of the current level of detail.
        for (int i=0;i<pieces.Count;i++)
        {
            var p = pieces[i];
            parts[p.Cell].Add((slots[i],p.Transform,fill));
            if (fill) slots[i].Set(p.Transform,false);
        }
    }

    private int Rear(Cell cell,Sample sample) =>
        (cell.X < map.Board.Width/2 ? -1 : 1) * (sample.Tangent.Y >= 0 ? 1 : -1);

    private Vector3 Floor(Sample sample) => Point(sample.At.X,
        map.Grade(sample.At.X,sample.At.Y)-Scenario.TrenchDepth,sample.At.Y);

    private List<Fitting> LadderLayout()
    {
        var ladders = new List<Fitting>();
        foreach (var cell in map.Board.Ladders)
        {
            var path = courses[cell];
            var links = map.Board.TrenchLinks(cell).ToArray();
            if (links.Length>2)
            {
                // Place a ladder in the widest gap between branches, clear of the junction.
                var bearings = links.Select(n=>Mathf.Atan2(n.Y-cell.Y,n.X-cell.X)).Order().ToArray();
                var gaps = bearings.Zip(bearings.Skip(1).Append(bearings[0]+Mathf.Tau));
                var (a,b) = gaps.MaxBy(pair=>pair.Second-pair.First);
                var outward = new Vector3(Mathf.Cos((a+b)/2),0,Mathf.Sin((a+b)/2));
                var floor = Point(cell.X,map.Elevation(cell),cell.Y);
                Add(floor,outward,path.Average(s=>s.Radius)-.13f);
            }
            else
            {
                var mid = path[path.Count/2];
                var rear = mid.Across*Rear(cell,mid);
                Add(Floor(mid),-rear,mid.Radius-.159f);
                if (map.ObjectiveTrench(cell))
                    Add(Floor(mid),rear,mid.Radius-.159f);
            }

            void Add(Vector3 floor,Vector3 direction,float offset) =>
                ladders.Add(new(cell,new(Facing(direction),floor+direction*offset),Colors.White));
        }
        return ladders;
    }

    // Test the footprint of a whole panel against the inclined ladder,
    // including panels on adjacent cells at tight bends.
    private static bool InOpening(Vector3 bank,Basis panel,List<Fitting> ladders)
    {
        foreach (var ladder in ladders)
        {
            var delta = bank-ladder.Transform.Origin;
            if (delta.LengthSquared()>1) continue;
            var frame = ladder.Transform.Basis;
            float Extent(Vector3 axis) =>
                .142f*Math.Abs(panel.X.Dot(axis))+.083f*Math.Abs(panel.Z.Dot(axis));
            if (Math.Abs(delta.Dot(frame.X))<.179f+Extent(frame.X) &&
                Math.Abs(delta.Dot(frame.Z)-.115f)<.17f+Extent(frame.Z))
                return true;
        }
        return false;
    }

    private void BuildBanks(Node3D root)
    {
        List<Fitting> sacks = [], deck = [], walls = [], fill = [], lining = [], repairs = [];
        List<Fitting> crates = [], phones=[], scopes=[], niches=[];
        var ladders = LadderLayout();
        var surface = Models.FieldMaterial();
        void Parapet(Cell cell,Transform3D pose,Color tint,bool outer=false)
        {
            // Part of the second course has slid outwards. Leave short
            // stretches of bare coping between the surviving groups.
            var at = pose.Origin;
            float slip = Slump(at.X,at.Z);
            if (slip>(outer ? .21f : .52f)) return;
            float sag = Mathf.SmoothStep(-.56f,.59f,slip);
            at.Y -= .043f*sag;
            var tilt = pose.Basis.Rotated(Vector3.Up,.34f*slip)
                .ScaledLocal(new(1,.98f-.24f*sag,1-.16f*sag));
            sacks.Add(new(cell,new(tilt,at),tint*(1-.23f*sag)));
        }
        void LineEnd(Cell cell, Sample end)
        {
            // A one-link course starts at the blind end. Fit a short fan of
            // planks into the rounded cut, clear of the two opposed ladders.
            var center = Floor(end);
            var outward = new Vector3(-end.Tangent.X,0,-end.Tangent.Y);
            float radius = end.Radius-.084f;
            int count = Math.Max(3,Mathf.RoundToInt(Mathf.Pi*radius/.26f));
            float width = radius*Mathf.Tan(Mathf.Pi/(2*count))/.14f;
            for (int j=0;j<count;j++)
            {
                var n = outward.Rotated(Vector3.Up,Mathf.Pi*((j+.5f)/count-.5f));
                var at = center+n*radius;
                var basis = Facing(n).ScaledLocal(new(width,1+.03f*Mathf.Cos(j*4),1));
                if (InOpening(at,basis,ladders)) continue;
                (j%3==0 ? repairs : lining).Add(new(cell,new(basis,at),Colors.White));
                var top = at+n*.151f+Vector3.Up*.474f;
                var bag = Facing(n).ScaledLocal(new(width*.302f,.115f,.174f));
                Parapet(cell,new(bag,top),new Color("ac9773").SrgbToLinear());
            }
            for (float d=.131f;d<radius-.05f;d+=.131f)
            {
                float chord = 2*Mathf.Sqrt(radius*radius-d*d);
                var slat = Facing(outward).ScaledLocal(new(chord/.52f,1,1));
                deck.Add(new(cell,new(slat,center+outward*d+Vector3.Up*.014f),new Color("96765a").SrgbToLinear()));
            }
        }

        doorways = Enum.GetValues<FigureMesh.Quality>()
            .Select(level => Workshop.WithMaterial($"Shelter{(int)level}",surface)).ToArray();
        foreach (var (cell, path) in courses)
        {
            parts[cell] = [];
            bool boarded = path[0].Torn;
            void Bag(Vector3 at, Vector3 size, string colour, float yaw,bool outer=false)
            {
                var (pose,tint) = Scatter(at,size,colour,yaw);
                if (boarded) Parapet(cell,pose,tint,outer);
                else sacks.Add(new(cell,pose,tint));
            }

            bool bunker = map.Bunkers.Contains(cell);
            int links = map.Board.TrenchLinks(cell).Count();
            bool fork = links>2;
            if (boarded && links==1) LineEnd(cell,path[0]);
            bool furnished=equipment.TryGetValue(cell,out var fitting) && links==2 &&
                !bunker && !map.Board.Ladders.Contains(cell);
            if (furnished && fitting!.Kind!=GroundCover.Cases)
            {
                var place=path[path.Count/2];
                var normal=place.Across*Rear(cell,place);
                var frame=Facing(normal);
                var foot=Floor(place)+normal*(place.Radius-(boarded ? .19f : .145f))+Vector3.Up*.02f;
                var fixtures=fitting.Kind switch
                {
                    GroundCover.Scope=>scopes, GroundCover.Niche=>niches, _=>phones
                };
                if (place.Radius>.355f && !InOpening(foot,frame,ladders))
                    fixtures.Add(new(cell,new(frame,foot),Colors.White));
            }
            if (furnished && fitting!.Kind==GroundCover.Cases)
            {
                // Tuck the cases against the eastern bank, clear of the paired exits.
                // Allow for the lining, its projecting posts and half the case depth.
                var sample = path[path.Count/2];
                var normal = sample.Across.X<0 ? -sample.Across : sample.Across;
                bool stack = fitting.Scale>1;
                float scale = stack ? 1f : .78f;
                var foot = Floor(sample)+normal*(sample.Radius-.186f-.081f*scale)+Vector3.Up*.031f;
                var frame = Facing(normal);
                crates.Add(new(cell,new(frame.ScaledLocal(Vector3.One*scale),foot),Colors.White));
                if (stack)
                {
                    var lid = foot+Vector3.Up*.154f+frame.X*.012f;
                    var top = frame.Rotated(Vector3.Up,-.094f).ScaledLocal(new(.88f,.76f,.85f));
                    crates.Add(new(cell,new(top,lid),new Color(.72f,.81f,.66f)));
                }
            }
            int rear = Rear(cell,path[path.Count/2]);
            for (int i = 0; i < path.Count; i++)
            {
                var sample = path[i];
                var tangent = sample.Tangent;
                float yaw = Mathf.Atan2(tangent.X,tangent.Y);
                var across = sample.Across;
                var center = Floor(sample);
                var floor = center + Vector3.Up*Random(.010f,.023f) + across*Random(-.034f,.034f);
                // Turn some of the split boards end for end. Their wear
                // and stagger stay fixed when the mesh changes detail.
                float twist = Random(-.072f,.072f);
                float span = sample.Radius*Random(1.01f,1.19f);
                if (boarded) span = Math.Max(span,2*(sample.Radius-.117f));
                var slat = new Basis(Vector3.Up,yaw+twist+(twist>0 ? Mathf.Pi : 0))
                    .ScaledLocal(new(span/.52f,1,Random(.88f,1.08f)));
                var stain = new Color(twist<-.047f ? "a48664" : "886b52").SrgbToLinear()*Random(.74f,1.14f);
                if (boarded) stain *= 1.24f;
                deck.Add(new(cell,new(slat,floor),stain));
                if (fork)
                    continue;
                if (bunker && i==path.Count/2)
                {
                    var foot = center+across*rear*(sample.Radius-.19f);
                    var door = new MeshInstance3D { Mesh = doorways[landmarkLevels[0]], Position = foot,
                        Basis = Facing(-rear*across) };
                    shelters.Add(cell,door);
                    RegisterRegion(door,cell.X,cell.Y,1);
                    root.AddChild(door);
                    var along = new Vector3(tangent.X,0,tangent.Y);
                    for (int j=0;j<9;j++)
                        Bag(foot+along*((j%3-1)*.23f)+across*rear*(.065f+j/3*.20f)+Vector3.Up*.505f,
                            new(.34f,.134f,.32f),j%2==0 ? "7b684d" : "776143",yaw);
                }
                if (i%2!=0) continue;
                // Pair consecutive samples. On the inside of a bend the
                // distance between board ends is shorter than on the outside.
                var next = path[Math.Min(i+1,path.Count-1)];
                var normal = (across+next.Across).Normalized();
                float turn = Mathf.Atan2(-normal.Z,normal.X);
                for (int side=-1;side<=1;side+=2)
                {
                    if (bunker && side==rear && Math.Abs(i-path.Count/2)<=2)
                        continue;
                    var a = center + side*across*(sample.Radius-.066f);
                    var b = Floor(next) + side*next.Across*(next.Radius-.066f);
                    var bank = (a+b)*.5f;
                    float width = i+1==path.Count ? .52f : Mathf.Clamp(a.DistanceTo(b)/.14f,.46f,1.56f);
                    var basis = Facing(side*normal).ScaledLocal(new(width,Random(.90f,1.10f),1));
                    if (boarded)
                    {
                        // Keep the cap just above the earth even on the outside
                        // of a bend. The paired exits must stay open on both banks.
                        bank -= side*normal*.021f;
                        basis.Y = Vector3.Up*(1.012f+.76f*(basis.Y.Y-1));
                    }
                    if (InOpening(bank,basis,ladders)) continue;
                    float tint = Random(.72f,1.13f);
                    var panels = !boarded ? walls : (cell.Y+i/2+side)%3==0 ? repairs : lining;
                    panels.Add(new(cell,new(basis,bank),new(tint,tint,tint)));
                    // Settle groups of sacks together on the earthen lip,
                    // retaining two courses per panel. Stagger the joints
                    // along the bank, except at the ladder openings.
                    float rise = Mathf.Sin(2.7f*bank.X+3.2f*bank.Z);
                    var lip = bank + normal*(side*.157f+Random(-.029f,.029f));
                    lip.Y = Mathf.Clamp(FloorAt(lip),bank.Y+.403f,bank.Y+.46f)
                            + .013f + .018f*rise + Random(-.014f,.014f);
                    bool exit = map.Board.Ladders.Contains(cell);
                    float length = (exit ? .293f : .335f)*Mathf.Clamp(width,.61f,1.34f);
                    // A low western parapet leaves the coping and the duckboards visible.
                    if (boarded) lip += normal*(.032f*side) + Vector3.Up*(side*normal.X<0 ? -.013f : .012f);
                    float size = boarded ? .87f : 1;
                    Bag(lip,new(.22f*size,(Random(.124f,.162f)+.014f*rise)*size,length),
                        tint>.93f ? "b09c7a" : "998768",turn+Random(-.22f,.22f));
                    var offset = new Vector3(-normal.Z,0,normal.X)*(exit ? 0 : length*.23f);
                    float drift = boarded ? .055f*Slump(lip.X,lip.Z) : 0;
                    Bag(lip+offset+normal*((.128f+drift)*side)-Vector3.Up*(.068f+.012f*rise),
                        new(.223f*size,.143f*size,length+.015f),"88775a",turn+Random(-.17f,.17f),outer:true);
                }
            }
            var ground = Point(cell.X,map.Grade(cell.X,cell.Y),cell.Y);
            fill.Add(new(cell,new(new Basis(Vector3.Up,Random(0,Mathf.Tau)),ground),Colors.White));
        }
        var shader = GD.Load<Shader>("res://Banks.gdshader");
        var loam = Workshop.Bake("Loam");
        var timber = new ShaderMaterial { Shader = shader };
        timber.SetShaderParameter("timber",true);
        timber.SetShaderParameter("loam",loam);
        timber.SetShaderParameter("surface_map",Workshop.Bake("Planks"));
        var linen = new ShaderMaterial { Shader = shader };
        linen.SetShaderParameter("loam",loam);
        linen.SetShaderParameter("surface_map",Workshop.Bake("Linen"));
        Fit(root,"Sack",linen,sacks);
        Fit(root,"Duckboard",timber,deck);
        Fit(root,"Revetment",timber,walls);
        if (lining.Count>0) Fit(root,"Lining",timber,lining);
        if (repairs.Count>0) Fit(root,"LiningPatch",timber,repairs);
        if (crates.Count>0) Fit(root,"TrenchCrate",timber,crates);
        if (phones.Count>0) Fit(root,"FieldPhone",surface,phones);
        if (scopes.Count>0) Fit(root,"Scope",surface,scopes);
        if (niches.Count>0) Fit(root,"AmmoNiche",surface,niches);
        Fit(root,"Ladder",timber,ladders);
        Fit(root,"Breach",surface,fill,fill:true);
        var brokenRails=ladders.Select(l=>new Fitting(l.Cell,new(
            l.Transform.Basis.Rotated(Vector3.Up,.43f),
            l.Transform.Origin+Vector3.Up*(Scenario.TrenchDepth-.034f)),Colors.White)).ToList();
        Fit(root,"SnappedRails",surface,brokenRails,fill:true);
        banks=root;
    }

    private Node3D banks=null!;
    private readonly List<MeshInstance3D> shoring=[];
    private (TrenchWork? Work,int Stage) repair;

    private void ShowWork(BattleView view)
    {
        // Only the player's own work site is reported. Until completion
        // the break is still passable and offers no intact parapet.
        var line=view.Connection;
        var work=line?.Work;
        int stage=work==null ? 0 : 3-Math.Clamp((3*(line!.Finish-view.Tick)-1)/
            (work.Seconds*Battle.TicksPerSecond),0,2);
        if (repair==(work,stage)) return;
        repair=(work,stage);
        int used=0;
        if (work!=null)
            foreach (var site in work.Sites)
            {
                if (used==shoring.Count)
                {
                    var node=new MeshInstance3D { Mesh=Workshop.Fragment("Shoring") };
                    banks.AddChild(node);
                    shoring.Add(node);
                }
                var path=courses[site];
                var sample=path[path.Count/2];
                var pose=Facing(sample.Across*Rear(site,sample)).ScaledLocal(new(.38f+.21f*stage,1,1));
                var brace=shoring[used++];
                brace.Transform=new(pose,new(site.X,map.Grade(site.X,site.Y)-.159f+.047f*stage,site.Y));
                brace.Show();
            }
        for (int i=used;i<shoring.Count;i++) shoring[i].Hide();
    }

    private void UpdateBanks(IReadOnlySet<Cell> breaches)
    {
        if (ruined.SetEquals(breaches))
            return;
        ruined.SymmetricExceptWith(breaches);
        foreach (var cell in ruined)
            SetRuined(cell, breaches.Contains(cell));
        ruined.Clear();
        ruined.UnionWith(breaches);
    }

    private void SetRuined(Cell cell, bool broken)
    {
        if (shelters.TryGetValue(cell,out var shelter))
            shelter.Visible = !broken;
        foreach (var (slot,pose,fill) in parts[cell])
            slot.Set(pose,fill==broken);
    }
}
