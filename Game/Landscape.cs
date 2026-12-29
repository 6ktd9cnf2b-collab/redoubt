using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape(Scenario map)
{
    private readonly Random rng = new(map.IsVillage ? 23 : 1);
    private readonly List<(Transform3D Transform, Color Color)> rocks = [];
    private readonly List<(Transform3D Transform, Color Color)> grasses = [];
    private readonly List<(Transform3D Transform, Color Color)> seedHeads = [];
    private ImageTexture? heightField;
    private byte[]? heightBytes;
    internal readonly Node3D Ground = new();
    private readonly Node3D horizon = new() { Visible=false };
    private readonly Node3D stones = new();
    private readonly List<(ShaderMaterial Material,float End)> grassesByRange=[];
    private ShaderMaterial? rubble;
    private readonly Node3D newRims = new();
    internal readonly Node3D Vegetation = new();
    private readonly ImageTexture grain = Grain();
    private ShaderMaterial soil = null!;
    private Vector4 shadedArea = new(0,0,1,1);
    private readonly Node3D meadow = new();
    private readonly Node3D herbs = new();
    private readonly Node3D verge = new();
    internal const float NearGrassEnd = 10, VergeEnd = 18, FarGrassEnd = 25;
    private readonly bool village = map.IsVillage;
    private const int Subdivisions = 8;
    private readonly int columns = (map.Board.Width + 12) * Subdivisions;
    private readonly int rows = (map.Board.Height + 12) * Subdivisions;
    private readonly int PatchSpan = (map.IsVerdun ? 4 : 12)*Subdivisions;
    private readonly Dictionary<(int X,int Z),ArrayMesh> patches = [];
    private const int BroadSpan=16*Subdivisions;
    private readonly Dictionary<(int X,int Z),ArrayMesh> broad = [];
    private bool reduced;
    internal bool Reduced => reduced;
    private float[] heights = [];
    private Color[] surfaces = [];
    private Vector2[] tracks = [];
    private float low, high, waterLevel;
    internal float VerticalRadius { get; private set; }

    // Godot distance thresholds don't track zoom on an orthographic camera.
    // The shader tapers the last few pixels before the whole batch is hidden.
    internal void Detail(float span)
    {
        fieldDetails.Visible=span<FarGrassEnd;
        meadow.Visible = span < (reduced ? 19 : FarGrassEnd);
        herbs.Visible = span < (reduced ? 7 : NearGrassEnd);
        verge.Visible = span < VergeEnd;
        stones.Visible = !reduced || span<24;
        bool distant=reduced && span>=38 && broad.Count!=0;
        Ground.Visible=!distant;
        horizon.Visible=distant;
        DetailScenery(span);
        canal?.Detail(span);
    }

    internal void ReduceDistance(bool enabled,float span)
    {
        if (enabled==reduced) return;
        reduced=enabled;
        // Shrink the last blades and stones before culling their batches.
        foreach (var (material,end) in grassesByRange)
            material.SetShaderParameter("fade_end",enabled ? end*.65f : end);
        rubble?.SetShaderParameter("fade_rubble",enabled);
        Detail(span);
    }

    internal void ShadeGround(Vector4 bounds)
    {
        if (bounds==shadedArea) return;
        shadedArea = bounds;
        soil.SetShaderParameter("field_area",bounds);
    }

    internal void BindHeights(ShaderMaterial material)
    {
        if (heightField==null) UploadHeights();
        material.SetShaderParameter("terrain", heightField!);
        material.SetShaderParameter("height_grid", new Vector2(Subdivisions, 6 * Subdivisions + .5f));
    }

    private void UploadHeights()
    {
        var data=heightBytes??=new byte[heights.Length*sizeof(float)];
        Buffer.BlockCopy(heights,0,data,0,data.Length);
        using var field=Image.CreateFromData(columns+1,rows+1,false,Image.Format.Rf,data);
        if (heightField==null) heightField=ImageTexture.CreateFromImage(field);
        else heightField.Update(field);
    }

    public float FloorAt(Vector3 point)
    {
        float x = Mathf.Clamp((point.X + 6) * Subdivisions, 0, columns - 1);
        float z = Mathf.Clamp((point.Z + 6) * Subdivisions, 0, rows - 1);
        int start = (int)z * (columns + 1) + (int)x;
        int end = start + columns + 1;
        float u = x - (int)x, v = z - (int)z;
        // Interpolate within the same triangle as the rendered ground.
        return u > v ? heights[start] * (1 - u) + heights[start + 1] * (u - v) + heights[end + 1] * v
            : heights[start] * (1 - v) + heights[end] * (v - u) + heights[end + 1] * u;
    }

    // The projected terrain is no longer a plane. Construction previews and their pick rays
    // use the uncut grade. A steep near bank can otherwise project across
    // two construction cells. For a ground click find the front face of
    // the local relief first, including the near bank of a depression.
    internal Vector3 Intersect(Vector3 origin, Vector3 direction, bool detail)
    {
        float near = (high-origin.Y)/direction.Y, far = (low-origin.Y)/direction.Y;
        if (detail)
        {
            const float stride = .5f/Subdivisions;
            while (near+stride < far && origin.Y+direction.Y*(near+stride) >
                FloorAt(origin+direction*(near+stride)))
                near += stride;
            far = Math.Min(near+stride,far);
        }
        for (int i=0; i<17; i++)
        {
            float t = (near+far)*.5f;
            var p = origin+direction*t;
            if (p.Y > (detail ? FloorAt(p) : map.Grade(p.X,p.Z)))
                near = t;
            else
                far = t;
        }
        return origin+direction*((near+far)*.5f);
    }

    private float Random(float min, float max) => rng.NextSingle() * (max - min) + min;
    private static Vector3 Point(float x, float y, float z) => new(x, y, z);

    // Keep one height field for gameplay and rendering. Meshes share the
    // samples at their edges, including normals from the neighbouring tile.
    // Godot can then cull each patch before shading its triangles.
    private List<ArrayMesh> BuildGround(Node3D root, ShaderMaterial soil)
    {
        // Keep the managed mesh wrappers alive until both views own each
        // tile. Looking them up on the nodes can race Godot's GC handles.
        var tiles = new List<ArrayMesh>();
        int stride = columns+1;
        heights = new float[stride*(rows+1)];
        surfaces = new Color[heights.Length];
        tracks = new Vector2[heights.Length];
        for (int j = 0; j <= rows; j++)
        for (int i = 0; i <= columns; i++)
        {
            float x = i / (float)Subdivisions - 6;
            float z = j / (float)Subdivisions - 6;
            var cell = new Cell(Mathf.RoundToInt(x), Mathf.RoundToInt(z));
            int index = j*stride+i;
            heights[index] = Height(x,z,cell,out surfaces[index],out tracks[index]);
        }
        low = heights.Min()-.1f;
        high = heights.Max()+.1f;
        float centre = map.SurfaceHeight((map.Board.Width-1)*.5f,(map.Board.Height-1)*.5f);
        VerticalRadius = Math.Max(high-centre,centre-low);
        for (int z=0;z<rows;z+=PatchSpan)
        for (int x=0;x<columns;x+=PatchSpan)
        {
            var mesh=new ArrayMesh();
            patches[(x,z)]=mesh;
            DrawPatch(x,z,mesh);
            var tile=new MeshInstance3D { Mesh = mesh, MaterialOverride = soil };
            root.AddChild(tile);
            RegisterRegion(tile,x/Subdivisions-6,z/Subdivisions-6,PatchSpan/Subdivisions);
            tiles.Add(mesh);
        }
        // The large battlefield needs fewer draw calls and fewer subpixel
        // triangles at the horizon. Both levels share height and normal data.
        if (map.IsVerdun)
            for (int z=0;z<rows;z+=BroadSpan)
            for (int x=0;x<columns;x+=BroadSpan)
            {
                var mesh=broad[(x,z)]=new ArrayMesh();
                DrawPatch(x,z,mesh,2);
                horizon.AddChild(new MeshInstance3D { Mesh=mesh, MaterialOverride=soil,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
            }
        return tiles;
    }

    private void DrawPatch(int x,int z,ArrayMesh mesh,int step=1)
    {
        int stride=columns+1;
        int span=step==1 ? PatchSpan : BroadSpan;
        int width = Math.Min(span,columns-x)/step, height = Math.Min(span,rows-z)/step;
        int count = (width+1)*(height+1);
        var vertices = new Vector3[count];
        var normals = new Vector3[count];
        var groundZ = new float[count];
        var colors = new Color[count];
        var uv = new Vector2[count];
        var vergeWeights = GardenEdges.Length>0 || dawn ? new Vector2[count] : null;
        var faces = new int[width*height*6];
        int index = 0;
        for (int j=0; j<=height; j++)
        for (int i=0; i<=width; i++)
        {
            int u = x+i*step, v = z+j*step;
            int sample = v*stride+u, k = j*(width+1)+i;
            vertices[k] = new(u/(float)Subdivisions-6,heights[sample],v/(float)Subdivisions-6);
            if (map.IsNimy) vertices[k].Y=NimyCanal.Bed(vertices[k]);
            groundZ[k] = vertices[k].Z;
            colors[k] = surfaces[sample];
            uv[k] = tracks[sample];
            if (vergeWeights!=null)
                vergeWeights[k] = new(VergeWeight(vertices[k],colors[k]),0);
            float dx = u==0 || u==columns ? 0 : heights[sample-1]-heights[sample+1];
            float dz = v==0 || v==rows ? 0 : heights[sample-stride]-heights[sample+stride];
            normals[k] = new Vector3(dx,2f/Subdivisions,dz).Normalized();
            if (i==0 || j==0) continue;
            // Same diagonal as FloorAt() for the troops and their rings.
            int top = k-width-1;
            faces[index++] = top-1;
            faces[index++] = top;
            faces[index++] = k;
            faces[index++] = top-1;
            faces[index++] = k;
            faces[index++] = k-1;
        }
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        if (vergeWeights!=null) arrays[(int)Mesh.ArrayType.TexUV2] = vergeWeights;
        arrays[(int)Mesh.ArrayType.Index] = faces;
        mesh.ClearSurfaces();
        arrays[(int)Mesh.ArrayType.Custom0] = groundZ;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,flags:ScalarAttribute);
    }

    // Keep this repeating field independent of the scenery and simulation.
    private static ImageTexture Grain()
    {
        const int side = 512;
        var noise = new byte[side*side];
        new Random(1916).NextBytes(noise);
        using var field = Image.CreateFromData(side,side,false,Image.Format.R8,noise);
        return ImageTexture.CreateFromImage(field);
    }

    internal ShaderMaterial GrainMaterial(string shader)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(shader) };
        material.SetShaderParameter("grain_grid",grain);
        return material;
    }

    public void Build(Node3D root)
    {
        var pond=map.Board.Cells().Where(c=>map.Terrain(c)=='w').ToArray();
        if (pond.Length>0) waterLevel=map.Grade((float)pond.Average(c=>c.X),(float)pond.Average(c=>c.Y));
        PrepareGardens();
        PrepareTrenches();
        foreach (var cell in map.Board.Cells().Where(map.Crater)) PrepareCrater(cell);
        soil = GrainMaterial(map.IsWinter ? "res://Snow.gdshader" : "res://Ground.gdshader");
        marks.Fill(new Color(0,0,0,0));
        scorch = ImageTexture.CreateFromImage(marks);
        soil.SetShaderParameter("scorch",scorch);
        soil.SetShaderParameter("loam",Workshop.Bake("Loam"));
        if (map.IsWinter)
        {
            soil.SetShaderParameter("drift",Workshop.Bake("Drift"));
            soil.SetShaderParameter("slate",Workshop.Bake("Slate"));
            PrepareRoad();
        }
        else
        {
            soil.SetShaderParameter("soil_scan", GD.Load<Texture2D>("res://Soil.png"));
            soil.SetShaderParameter("meadow_scan", GD.Load<Texture2D>("res://Meadow.png"));
            soil.SetShaderParameter("sward",Workshop.Bake("Sward"));
            soil.SetShaderParameter("chalk",map.Landscape.ChalkExposure);
        }
        soil.SetShaderParameter("extent", new Vector2(map.Board.Width, map.Board.Height));
        PrepareFields();
        if (!map.IsWinter)
        {
            if (map.Landmark is {} mine) soil.SetShaderParameter("mine",
                new Vector4(mine.Center.X,mine.Center.Y,LargeCrater.BasinRadius,LargeCrater.OuterRadius));
            if (cart!=null) soil.SetShaderParameter("cart_start",new Vector2(cart.Points[0].X,cart.Points[0].Y));
            if (impacts.Length>0) soil.SetShaderParameter("torn_centre",new Vector2(impacts[0].X+3.25f,impacts[0].Y+.7f));
        }
        root.AddChild(Ground);
        root.AddChild(horizon);
        root.AddChild(stones);
        root.AddChild(newRims);
        Vegetation.AddChild(meadow);
        meadow.AddChild(herbs);
        meadow.AddChild(verge);
        var tiles = BuildGround(Ground,soil);
        BuildHinterland(root);
        PlantFields();
        if (map.IsWinter)
        {
            root.AddChild(Vegetation);
            BuildScenery(root);
            BuildBanks(root);
            BuildWinter(root);
            return;
        }
        BuildRelief(tiles);
        if (map.IsNimy) canal=new NimyCanal(this,root);

        for (int y = 0; y < map.Board.Height; y++)
        for (int x = 0; x < map.Board.Width; x++)
        {
            var cell = new Cell(x, y);
            if (map.Landmark?.Contains(cell)==true) continue;
            var position = new Vector3(x, map.Elevation(cell), y);
            switch (map.Terrain(cell))
            {
                case 'T' or 'O' or '~' or 'L' or 'f' or 'w' or 'W' or 'b' or 'g': break;
                case '=' or 'p' or 'r': Rubble(position, 3); break;
                default:
                    Rubble(position, 5);
                    Grass(position, cell);
                    break;
            }
        }
        var stone = rubble = new ShaderMaterial { Shader = GD.Load<Shader>("res://Surface.gdshader") };
        stone.SetShaderParameter("rubble", true);
        BindHeights(stone);
        Batch(stones,rocks,Workshop.WithMaterial("Flint",stone),region:map.IsVerdun ? 6 : 12);
        root.AddChild(Vegetation);
        Batch(meadow, grasses, Plants("Turf",FarGrassEnd), false, region:6);
        Batch(herbs, grasses, Plants("Blades",NearGrassEnd), false, region:6);
        Batch(herbs, seedHeads, Plants("Ears",NearGrassEnd), false, region:6);
        if (GardenEdges.Length>0 || dawn) GrowVerge();
        if (map.Landscape!=Scenery.Empty) GrowMargins();
        BuildScenery(root);
        rocks.Clear();
        grasses.Clear();
        seedHeads.Clear();
        BuildBanks(root);
    }

    private float Height(float x, float z, Cell cell, out Color surface, out Vector2 tracks)
    {
        int maxX = map.Board.Width - 1, maxZ = map.Board.Height - 1;
        float gx = Math.Clamp(x, 0, maxX), gz = Math.Clamp(z, 0, maxZ);
        float grade = map.SurfaceHeight(gx, gz);
        char tile = map.Board.Contains(cell) ? map.Terrain(cell) : '.';
        float avenue = map.IsNimy ? NimyLane(x,z,cell) :
            map.HasTracks ? TrackDistance(x,z,cell) : village ? Scenario.AvenueDistance(x,z) : 2;
        // A deployment square interrupts the path in the rules. Show only
        // faint wheel impressions across the intervening grass.
        if (dawn && tile=='A' && edges.GetValueOrDefault(cell)?.Kind==GroundCover.Lane)
            avenue=Math.Min(avenue,Math.Abs(x-cell.X));
        // The cart road winds around the garden craters. Keep the centre
        // of each travel cell on its metalled surface and the junction fixed.
        float lane = cart!=null && Math.Abs(x-cart.Points[0].X)<1.6f ? Mathf.SmoothStep(cart.Points[0].Y,cart.Points[0].Y+4,z) : 0;
        float street = lane>0 ? Math.Abs(x-CartRoad(z)) : village && !map.HasTracks ? SideRoad(x,z) : 2;
        float distance = Mathf.Min(Mathf.Abs(avenue),street);
        float road = Mathf.Max(1 - Mathf.SmoothStep(.29f,.72f,distance),tile == '=' && !map.IsWinter ? .29f*(1-lane) : 0);
        if (dawn && tile=='A') road*=.56f+.44f*Mathf.SmoothStep(.1f,.5f,Math.Abs(z-cell.Y));
        float rut = 1 - Mathf.SmoothStep(.018f,.108f+.023f*lane,
            Mathf.Min(Mathf.Abs(Mathf.Abs(avenue)-.194f),Mathf.Abs(street-(.194f+.022f*lane))));
        float ripple = Mathf.Sin(x*1.41f+z*.87f)+.57f*Mathf.Cos(z*3.1f-x*1.6f);
        float roughness = Mathf.Sin(14*x-5*z+ripple)*Mathf.Cos(12*z+4*x-1.6f*ripple);
        float growth = Growth(x,z);
        if (map.IsNimy) growth=Math.Min(1,growth+.124f);
        if (parcels.GetValueOrDefault(cell)?.Kind==GroundCover.Grove)
            growth = Mathf.Lerp(growth,1,.35f*(1-road));
        float height = grade + (roughness * .017f + (growth-.5f) * .068f +
            Mathf.Sin(z * 8 + x * 5) * .011f) * (1-.76f*road) - (.032f+.018f*lane)*rut;
        height += road*((.01f+.012f*lane)*(1-rut)+.008f*roughness-.013f*rut*ripple);
        float mud = map.ValleyWeight(x, z), pool = 0;
        if (map.IsVerdun)
        {
            float torn=Verdun.Scars(x,z);
            growth*=.79f-.72f*torn;
            mud=torn*(.34f+.12f*roughness)*(1-road);
        }
        if (map.IsWinter)
        {
            // A narrow packed trail has no wheel ruts. The raised banks of
            // the pass road break up where the two paths meet.
            float trail = TrackDistance(x,z,cell,'=');
            pool = 1-Mathf.SmoothStep(.093f,.32f,trail);
            float bank = 1-Mathf.SmoothStep(.04f,.32f,Math.Abs(distance-.58f));
            float drift = Mathf.Sin(1.17f*x+4.4f*z+.73f*Mathf.Cos(2*x));
            height = grade + (.047f*drift+.017f*roughness+.053f*(growth-.5f))*(1-.89f*road) -
                .032f*rut + (.093f+.029f*drift)*bank;
            height = Mathf.Lerp(height,grade-.011f,pool*(1-road)*.89f);
            growth = 0;
        }
        float spoil = 0;
        if (map.Landmark is { } crater)
        {
            float radius = crater.Radius(x,z)+.09f*roughness+.16f*(growth-.5f);
            float bare = 1-Mathf.SmoothStep(LargeCrater.OuterRadius-.7f,LargeCrater.OuterRadius+.13f,radius);
            growth *= 1-bare;
            mud = Math.Max(mud,bare);
            spoil = 1.24f*(1-Mathf.SmoothStep(.49f,1.52f,Math.Abs(radius-LargeCrater.Crest+.08f)));
        }
        float ridge=0, hollow=0;
        for (int j = cell.Y - 1; j <= cell.Y + 1; j++)
        for (int i = cell.X - 1; i <= cell.X + 1; i++)
        {
            var c = new Cell(i, j);
            if (!map.Board.Contains(c))
                continue;
            char t = map.Terrain(c);
            if (t=='w')
            {
                float wet=1-Mathf.SmoothStep(.43f,.78f,new Vector2(x-i,z-j).Length());
                pool=Math.Max(pool,wet);
                mud=Math.Max(mud,wet);
                height=Mathf.Lerp(height,waterLevel-.08f,wet);
                continue;
            }
            if (t=='T' && map.IsWinter)
                growth = Math.Max(growth,1-Mathf.SmoothStep(.21f,1.05f,new Vector2(x-i,z-j).Length()));
            if (t is not ('O' or '#' or 'r') && !shells.Contains(c)) continue;
            float dx = x - i, dz = z - j;
            if (t is '#' or 'r')
            {
                float r = Mathf.Sqrt(dx*dx+dz*dz) + .057f*roughness;
                mud = Math.Max(mud,1-Mathf.SmoothStep(.31f,.86f,r));
                continue;
            }
            var bowl = craters[c];
            var stamp = bowl.Sample(dx,dz);
            // The higher lip survives at a seam. Do not accumulate a
            // double ridge or raise the floor beneath a neighbouring bowl.
            ridge=Math.Max(ridge,stamp.X);
            hollow=Math.Max(hollow,-stamp.X);
            height=Mathf.Lerp(height,CraterFloor(c),Math.Max(-stamp.X,0));
            mud = Math.Max(mud,stamp.Y);
            spoil = Math.Max(spoil,stamp.Z);
            if (bowl.Wet && !map.IsWinter) pool = Math.Max(pool,stamp.W);
        }
        height+=Scenario.CraterDepth*ridge*(1-Mathf.SmoothStep(0,.47f,hollow));
        if (segments.TryGetValue(cell, out var samples))
        {
            float edge = float.MaxValue;
            bool torn = false;
            var point = new Vector2(x, z);
            foreach (var sample in samples)
            {
                float d = point.DistanceTo(sample.At)-sample.Radius;
                if (d>=edge) continue;
                edge = d;
                torn = sample.Torn;
            }
            float rim = edge + .024f * roughness;
            mud = Math.Max(mud, 1 - Mathf.SmoothStep(.07f, .52f, rim));
            float lip = .104f * (1 - Mathf.SmoothStep(.01f, .23f, Mathf.Abs(rim - .093f)));
            float width = .49f, chalk = 1;
            if (torn)
            {
                // Shape only the outer earthwork. Preserve the cut along
                // the planks, the walking surface and the ladder footings.
                float slip = Slump(x,z);
                float broken = .5f+.5f*slip;
                float shoulder = rim-.09f-.075f*slip;
                lip = (.128f-.052f*broken+.035f*roughness)*
                    (1-Mathf.SmoothStep(.012f,.177f+.178f*broken,Math.Abs(shoulder)));
                width += .21f*slip+.09f*roughness;
                chalk += .39f*slip+.28f*roughness;
            }
            else if (!map.IsWinter)
            {
                float slough=.58f*roughness+.42f*Slump(x,z);
                lip*=1+.27f*slough;
                width+=.145f*slough;
                chalk*=.83f+.37f*slough;
            }
            spoil = Math.Max(spoil,chalk*(1-Mathf.SmoothStep(.085f,width,Mathf.Abs(rim-.143f))));
            float cut = 1 - Mathf.SmoothStep(-.116f, .095f, rim);
            height = Mathf.Lerp(height + lip, grade - Scenario.TrenchDepth, cut);
        }
        // Keep the centre of every playable tile on the simulation surface.
        // Level the foundations without moving the street or the neighbours.
        if (map.Board.Contains(cell))
        {
            float offset = Math.Max(Math.Abs(x-cell.X),Math.Abs(z-cell.Y));
            bool foundation = tile is '#' or 'H' or 'Q';
            float blend = foundation ? Mathf.SmoothStep(.35f,.5f,offset) : Mathf.SmoothStep(0,.27f,offset);
            if (blend<1) height = Mathf.Lerp(shells.Contains(cell) ? CraterFloor(cell) : map.Elevation(cell),height,blend);
        }
        surface = new Color(road, mud, pool, growth);
        tracks = new(distance,spoil);
        return map.IsNimy ? NimyCanal.Floor(x,z,height) : height;
    }

    private readonly record struct Slot(MultiMesh Batch, int Index)
    {
        public void Set(Transform3D transform, bool visible)
        {
            if (!visible)
                transform = new(Basis.Identity.Scaled(Vector3.One * .001f), transform.Origin - Vector3.Up * 2);
            Batch.SetInstanceTransform(Index, transform);
        }
    }

    // Godot culls a MultiMesh as a whole. Group nearby props so a close
    // view doesn't submit grass, rubble and trench walls across the map.
    private void Batch(Node3D root, List<(Transform3D Transform, Color Color)> instances,
        Mesh mesh, bool shadows = true, Slot[]? slots = null, int region = 12,
        List<MultiMesh>? levels = null, float margin = 0)
    {
        var groups = Enumerable.Range(0, instances.Count).GroupBy(i =>
        {
            var p = instances[i].Transform.Origin;
            return (X:(int)p.X / region, Z:(int)p.Z / region);
        });
        foreach (var group in groups)
        {
            var batch = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = mesh,
                InstanceCount = group.Count()
            };
            int index = 0;
            foreach (int i in group)
            {
                batch.SetInstanceTransform(index, instances[i].Transform);
                batch.SetInstanceColor(index, instances[i].Color);
                if (slots != null)
                    slots[i] = new(batch, index);
                index++;
            }
            levels?.Add(batch);
            var node = new MultiMeshInstance3D
            {
                Multimesh = batch, ExtraCullMargin = margin,
                CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
            };
            // Godot 4.8 passes only a pointer to SetMultimesh. Keep the
            // wrapper alive until the native instance owns its reference.
            GC.KeepAlive(batch);
            if (shadows && root!=localRims)
                RegisterRegion(node,group.Key.X*region,group.Key.Z*region,region);
            root.AddChild(node);
        }
    }

    // Follow the same cells that carry the reduced walking time, including
    // diagonal junctions. The older village keeps its continuous road axis.
    private static readonly Cell[] TrackDirections=[new(1,0),new(0,1),new(1,1),new(1,-1)];

    private float TrackDistance(float x,float z,Cell nearest,char terrain='p')
    {
        if (map.IsWinter && terrain=='p') return RoadDistance(x,z,nearest);
        float distance = 2;
        var point = new Vector2(x,z);
        for (int j=nearest.Y-1;j<=nearest.Y+1;j++)
        for (int i=nearest.X-1;i<=nearest.X+1;i++)
        {
            var c = new Cell(i,j);
            if (!map.Board.Contains(c) || map.Terrain(c)!=terrain) continue;
            var at = new Vector2(i,j);
            distance = Math.Min(distance,at.DistanceTo(point));
            foreach (var offset in TrackDirections)
            {
                var d=new Cell(i+offset.X,j+offset.Y);
                if (map.Board.Contains(d) && map.Terrain(d)==terrain)
                    distance = Math.Min(distance,Geometry2D.GetClosestPointToSegment(point,at,new(d.X,d.Y)).DistanceTo(point));
            }
            if (terrain=='=' && trailEnds.TryGetValue(c,out var end))
                distance = Math.Min(distance,Geometry2D.GetClosestPointToSegment(point,at,end).DistanceTo(point));
        }
        return distance;
    }

    private float CartRoad(float z)
    {
        if (cart==null) return float.PositiveInfinity;
        var start=cart.Points[0];
        float bend = -.39f+.49f*Mathf.SmoothStep(start.Y+4,cart.Points[^1].Y,z)+.043f*Mathf.Sin(1.34f*z);
        return start.X+Mathf.SmoothStep(start.Y,start.Y+4,z)*bend;
    }

    private float SideRoad(float x,float z)
    {
        float distance=2;
        foreach (var lane in lanes)
            if (z>lane.Points[0].Y-.35f && z<lane.Points[^1].Y+.15f)
                distance=Math.Min(distance,Math.Abs(x-lane.Points[0].X));
        return distance;
    }

    private (Transform3D Transform, Color Color) Scatter(Vector3 at, Vector3 size, string color, float yaw)
    {
        var basis = Basis.FromEuler(new Vector3(Random(-.11f, .11f), yaw, Random(-.13f, .13f))).ScaledLocal(size);
        return (new Transform3D(basis, at), new Color(color).SrgbToLinear() * Random(.68f, 1.12f));
    }

    // Broad swathes of dry grass, bare patches and pockets of greener growth.
    // The same weights drive the surface material and placement of real blades.
    private float Growth(float x, float z)
    {
        float u = x + .93f*Mathf.Sin(z*.71f + x*.45f);
        float v = z + .59f*Mathf.Cos(x*1.67f - z*.37f)+.71f*Mathf.Sin(z*.29f-x*.48f);
        float density = village ? .42f : .53f;
        if (dawn)
        {
            // The wet hollow runs out into an open, heavily shelled incline.
            float front=Mathf.SmoothStep(20,33,x)*(1-Mathf.SmoothStep(57,66,x));
            density+=.095f-.33f*front;
        }
        return Mathf.Clamp(density +
            .21f*Mathf.Cos(u*.77f + v*.59f) + .13f*Mathf.Sin(v*1.87f - u*.55f) +
            .14f*Mathf.Cos(u*3.4f + v*1.8f)*Mathf.Sin(v*4.7f - u*2.4f),0,1);
    }

    private Mesh Plants(string name, float fadeEnd) => Workshop.WithMaterial(name,PlantMaterial(name=="Ears",fadeEnd));

    private ShaderMaterial PlantMaterial(bool seeds, float fadeEnd)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Meadow.gdshader") };
        BindHeights(material);
        material.SetShaderParameter("seeds",seeds);
        material.SetShaderParameter("fade_end",fadeEnd);
        if (fadeEnd is NearGrassEnd or FarGrassEnd) grassesByRange.Add((material,fadeEnd));
        material.SetShaderParameter("scorch",scorch);
        material.SetShaderParameter("extent",new Vector2(map.Board.Width,map.Board.Height));
        return material;
    }

    // Two scales of broken patches rather than a uniform lawn. Sample the
    // same field for the colour under the leaves and for their distribution.
    private static float VergeWeight(Vector3 p, Color surface)
    {
        float u=p.X+.38f*Mathf.Sin(3.1f*p.Z+.7f*p.X);
        float v=p.Z+.27f*Mathf.Cos(2.6f*p.X-.5f*p.Z);
        float tufts=.28f*Mathf.Sin(6.6f*u+4.3f*v)+.19f*Mathf.Cos(9.1f*v-1.6f*u)
            +.17f*Mathf.Sin(16*u-9*v)*Mathf.Cos(14*v+3*u);
        float weight=Mathf.SmoothStep(.27f,.85f,surface.A+tufts+.1f);
        return weight*(1-Mathf.SmoothStep(.05f,.32f,surface.R))*(1-Mathf.SmoothStep(.12f,.56f,surface.G));
    }

    private float GrassDrop(Vector3 p,float floor,float radius)
    {
        float drop=0;
        for (int j=-1;j<=1;j++)
        for (int k=-1;k<=1;k++)
            drop=Math.Max(drop,Math.Abs(floor-FloorAt(p+new Vector3(j*radius,0,k*radius))));
        return drop;
    }

    private void GrowVerge()
    {
        int Sample(Vector3 p) => Mathf.RoundToInt((p.Z+6)*Subdivisions)*(columns+1)
            + Mathf.RoundToInt((p.X+6)*Subdivisions);

        // Keep this stream independent from the placement of stones and trees.
        var scatter=new Random(23071916);
        var leaves=new List<(Transform3D,Color)>();
        var flowers=new List<(Transform3D,Color)>();
        var straw=new Color("d0ab61");
        var green=new Color("718134");
        var scrub=new List<(Transform3D,Color)>();
        foreach (var cell in map.Board.Cells())
        {
            if (map.Terrain(cell) is not ('.' or 'T' or '=')) continue;
            bool garden=Board.Cardinal(cell).Any(c=>map.Board.Contains(c) && map.Terrain(c) is '#' or 'T' or '=');
            bool hasScrub=false;
            for (int i=0;i<38;i++)
            {
                var p=new Vector3(cell.X+scatter.NextSingle()-.5f,0,cell.Y+scatter.NextSingle()-.5f);
                int sample=Sample(p);
                var surface=surfaces[sample];
                float density=VergeWeight(p,surface);
                if (density<.12f || density<scatter.NextSingle() || tracks[sample].Y>.57f) continue;
                float floor=FloorAt(p);
                float drop=GrassDrop(p,floor,.055f);
                if (drop>.021f) continue;
                float height=Math.Min(.69f+.31f*scatter.NextSingle(),1-(drop-.003f)/(19*Troops.Centimetre));
                float width=.74f+.3f*scatter.NextSingle();
                var basis=new Basis(Vector3.Up,scatter.NextSingle()*Mathf.Tau)
                    .ScaledLocal(new Vector3(width,height,width)*Troops.Centimetre);
                p.Y=floor-.003f;
                var tint=straw.Lerp(green,Mathf.Clamp(surface.A+.3f*scatter.NextSingle(),0,1))
                    .SrgbToLinear()*(.81f+.59f*scatter.NextSingle());
                bool flower=density>.69f && scatter.Next(7)==0;
                (flower ? flowers : leaves).Add((new Transform3D(basis,p),tint));
                // A few spreading woody stems on the edge of a garden.
                // Leave the middle of the square and all exits unobstructed.
                if (hasScrub || surface.G>.22f || tracks[sample].X<.66f ||
                    Math.Max(Math.Abs(p.X-cell.X),Math.Abs(p.Z-cell.Y))<.32f ||
                    scatter.Next(garden ? 3 : 31)!=0) continue;
                int cluster=2+scatter.Next(4);
                var colour=new Color(.44f,.56f,.37f).Lerp(new Color(.96f,.75f,.5f),scatter.NextSingle());
                float radius=.07f+scatter.NextSingle()*.12f;
                for (int k=0;k<cluster;k++)
                {
                    var q=k==0 ? p : p+new Vector3(radius*Mathf.Sin(2.4f*k),0,radius*Mathf.Cos(2.4f*k));
                    int index=Sample(q);
                    if (Math.Abs(q.X-cell.X)>.47f || Math.Abs(q.Z-cell.Y)>.47f ||
                        tracks[index].X<.66f || surfaces[index].G>.22f) continue;
                    q.Y=FloorAt(q)-.007f;
                    float size=.42f+.66f*scatter.NextSingle();
                    float spread=.52f+size;
                    var twigs=new Basis(Vector3.Up,scatter.NextSingle()*Mathf.Tau)
                        .ScaledLocal(new Vector3(spread,size,spread)*Troops.Centimetre);
                    scrub.Add((new Transform3D(twigs,q),colour));
                    hasScrub=true;
                }
            }
        }
        Batch(verge,leaves,Plants("BentGrass",VergeEnd),false,region:5);
        Batch(verge,flowers,Plants("MeadowFlower",VergeEnd),false,region:5);
        // A little denser against the sheltered ends of the garden walls.
        foreach (var (style,x,z,alongZ) in GardenEdges)
        {
            var axis = alongZ ? Vector3.Back : Vector3.Right;
            var side = axis.Cross(Vector3.Up);
            for (int i=0;i<5;i++)
            {
                var at = new Vector3(x,0,z)+axis*((style%2==0 ? -.38f : .38f)+scatter.NextSingle()*.26f-.13f)
                    +side*(i<3 ? .136f : -.143f);
                var cell = new Cell(Mathf.RoundToInt(at.X),Mathf.RoundToInt(at.Z));
                if (map.Terrain(cell)!='.' || surfaces[Sample(at)].G>.37f) continue;
                float size=.57f+scatter.NextSingle()*.62f;
                var pose=new Basis(Vector3.Up,i*2.4f).ScaledLocal(new Vector3(1.37f,size,1.37f)*Troops.Centimetre);
                scrub.Add((new Transform3D(pose,Surface(at,-.008f)),new Color(.49f,.5f,.29f)));
            }
        }
        var hedges=new Node3D();
        meadow.AddChild(hedges);
        Place(hedges,"ScrubL",PlantMaterial(false,FarGrassEnd),scrub,.02f);
    }

    private void Grass(Vector3 p, Cell cell)
    {
        int count = 12 + (int)(21*Growth(p.X,p.Z));
        count=(int)(count*GrassWeight(cell));
        if (map.IsVerdun) count=(int)(count*(1-.92f*Verdun.Scars(p.X,p.Z)));
        for (int i = 0; i < count; i++)
        {
            float x = p.X + Random(-.5f, .5f), z = p.Z + Random(-.5f, .5f);
            Height(x, z, cell, out var ground,out _);
            float patch = ground.A;
            if (ground.R > .3f || ground.G > .49f || patch < Random(.09f,.38f))
                continue;
            // All three Blender meshes use the same centimetres as the figures.
            // Keep the entire footprint off steep banks and sink the roots slightly.
            var foot = new Vector3(x,0,z);
            float h = FloorAt(foot);
            float drop=GrassDrop(foot,h,.04f);
            if (drop>.025f) continue;
            float size = Random(.65f,1) * (.58f+.42f*patch);
            float height = Math.Min(size, 1-(drop-.003f)/(19*Troops.Centimetre));
            float width = Random(.78f,1.04f);
            var basis = new Basis(Vector3.Up,Random(0,Mathf.Tau))
                .ScaledLocal(new Vector3(width,height,width)*Troops.Centimetre);
            var color = new Color("c6aa69").Lerp(new Color("657633"),patch).SrgbToLinear()*Random(.77f,1.28f);
            var transform = new Transform3D(basis,new Vector3(x,h-.003f,z));
            grasses.Add((transform,color));
            if (patch>.46f && rng.Next(6)==0)
                seedHeads.Add((transform,new Color("c0a463").SrgbToLinear()*Random(.63f,1.22f)));
        }
    }

    private Vector3 Surface(Vector3 p, float lift = 0) => new(p.X, FloorAt(p) + lift, p.Z);

    private void Rubble(Vector3 p, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float scale = Random(.013f, .047f);
            rocks.Add(Scatter(Surface(p + Point(Random(-.48f, .48f), 0, Random(-.48f, .48f))),
                new(scale, scale * .68f, scale), i % 2 == 0 ? "75644c" : "ab9475", Random(0, 3)));
        }
    }
}
