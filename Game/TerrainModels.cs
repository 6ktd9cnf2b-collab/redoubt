using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.Immutable;

internal sealed partial class Landscape
{
    // One sculpt per shape, shared by every map. Decode using positions,
    // since the glTF importer may reorder vertices when indexing the grid.
    private sealed class Bowl
    {
        private const int Half = 16, Width = Half*2+1;
        private readonly Vector4[] profile = new Vector4[Width*Width];

        public Bowl(int style)
        {
            using var arrays = Workshop.Get($"Bowl{style}").SurfaceGetArrays(0);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var colours = arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            var filled = new bool[profile.Length];
            for (int i=0; i<vertices.Length; i++)
            {
                var p = vertices[i];
                int x = Mathf.RoundToInt((p.X+1)*Half), z = Mathf.RoundToInt((p.Z+1)*Half);
                if (x<0 || z<0 || x>=Width || z>=Width || filled[z*Width+x])
                    throw new InvalidOperationException($"Ungültiges Trichterraster {style} bei {p}");
                var c = colours[i];
                profile[z*Width+x] = new(p.Y,c.R,c.G,c.B);
                filled[z*Width+x] = true;
            }
            if (filled.Contains(false) || profile[profile.Length/2].X>-.999f)
                throw new InvalidOperationException($"Unvollständige Trichterform {style}");
        }

        public Vector4 Sample(Vector3 local)
        {
            float x = (local.X+1)*Half, z = (local.Z+1)*Half;
            if (x<0 || z<0 || x>=Width-1 || z>=Width-1) return default;
            int k = (int)z*Width+(int)x;
            float u = x-(int)x, v = z-(int)z;
            return profile[k].Lerp(profile[k+1],u).Lerp(
                profile[k+Width].Lerp(profile[k+Width+1],u),v);
        }
    }

    private readonly record struct Crater(int Style, Transform3D Rim, Basis ToLocal, bool Wet)
    {
        public Vector4 Sample(float dx,float dz) => Bowls[Style].Sample(ToLocal*new Vector3(dx,0,dz));
    }

    private const int ImpactShapes = 3;
    private static readonly Bowl[] Bowls = [new(0),new(1),new(2),new(3),new(4)];
    private readonly Dictionary<Cell,Crater> craters = [];
    private readonly List<(string Prefix, Mesh[] Meshes, List<MultiMesh> Batches)> scenery = [];
    private readonly int[] sceneryLevels=new int[map.IsVerdun ? FigureMesh.ZoomGroups : 1];
    private readonly int[] landmarkLevels=new int[map.IsVerdun ? FigureMesh.ZoomGroups : 1];
    private int firstRim;
    private Node3D? localRims, distantRims;
    private ShaderMaterial? rimClay;
    private float buried;

    private ImmutableHashSet<Cell> shells = [];
    private readonly Dictionary<(int Style,int X,int Y),MultiMesh> shellRims = [];
    private float CraterFloor(Cell cell) => map.Grade(cell.X,cell.Y)-Scenario.CraterDepth;

    internal static bool WetBowl(Scenario map,Cell cell) =>
        (cell.X+cell.Y*3)%4!=0 || map.Landscape.Sites(map,GroundCover.Impact).Contains(cell);

    private void PrepareCrater(Cell cell)
    {
        // Derive shape and orientation from location. Changes to the
        // vegetation or game mode must not move any of the rims.
        var random = new Random(cell.X*7919+cell.Y*31);
        int foreground = Array.IndexOf(impacts,cell);
        int style = foreground<0 ? random.Next(ImpactShapes) : ImpactShapes+foreground%(Bowls.Length-ImpactShapes);
        float scale = .79f+.37f*random.NextSingle();
        var rotation = new Basis(Vector3.Up,random.NextSingle()*Mathf.Tau);
        float width=.78f+.37f*random.NextSingle();
        var basis = rotation.ScaledLocal(foreground<0 ? new(scale,1,width) : new(1.23f,1,1.08f));
        var center = new Vector3(cell.X,map.Grade(cell.X,cell.Y),cell.Y);
        craters[cell] = new(style, new(basis,center),basis.Inverse(),WetBowl(map,cell));
    }

    // Only the patches touching a changed bowl and the normals along their
    // seams need rebuilding. The 2D relief pass shares these same meshes.
    private void UpdateCraters(ImmutableHashSet<Cell> current)
    {
        if (shells==current) return;
        // The set normally grows by a single cell. Avoid constructing
        // another immutable tree for the difference on the first hit.
        var changed=new List<Cell>();
        foreach (var cell in current)
            if (!shells.Contains(cell))
            {
                PrepareCrater(cell);
                changed.Add(cell);
            }
        foreach (var cell in shells)
            if (!current.Contains(cell))
            {
                craters.Remove(cell);
                changed.Add(cell);
            }
        shells=current;
        if (changed.Count==0) return;
        // Height samples the rounded cell and its eight neighbours.
        const int radius=Subdivisions+Subdivisions/2;
        var dirty=new HashSet<(int X,int Z)>();
        foreach (var cell in changed)
        {
            int x=(cell.X+6)*Subdivisions, z=(cell.Y+6)*Subdivisions;
            for (int j=z-radius;j<=z+radius;j++)
            for (int i=x-radius;i<=x+radius;i++)
            {
                float u=i/(float)Subdivisions-6, v=j/(float)Subdivisions-6;
                int index=j*(columns+1)+i;
                float h=Height(u,v,new(Mathf.RoundToInt(u),Mathf.RoundToInt(v)),out surfaces[index],out tracks[index]);
                heights[index]=h;
                low=Math.Min(low,h-.1f);
                high=Math.Max(high,h+.1f);
            }
            // Include the normal on each side of a shared patch boundary.
            for (int j=(z-radius-2)/PatchSpan*PatchSpan;j<=z+radius+1;j+=PatchSpan)
            for (int i=(x-radius-2)/PatchSpan*PatchSpan;i<=x+radius+1;i+=PatchSpan)
                dirty.Add((i,j));
        }
        ChangedPatches=dirty.Count;
        foreach (var origin in dirty) DrawPatch(origin.X,origin.Z,patches[origin]);
        if (broad.Count!=0)
            foreach (var (x,z) in dirty.Select(p=>(p.X/BroadSpan*BroadSpan,p.Z/BroadSpan*BroadSpan)).Distinct())
                DrawPatch(x,z,broad[(x,z)],2);
        UploadHeights();
        // Cached scans contain only world-space grain. Reject displaced
        // surfaces by height in the shader. Shadows are always drawn live.
        stillFrames=0;
        foreach (var (x,y) in changed.Select(c=>(c.X/8,c.Y/8)).Distinct())
            UpdateRims(x,y);
    }

    private void UpdateRims(int regionX,int regionY)
    {
        // Only repack the affected 8 × 8 tiles, including on restart.
        for (int style=0;style<Bowls.Length;style++)
            if (shellRims.TryGetValue((style,regionX,regionY),out var old)) old.VisibleInstanceCount=0;
        for (int y=regionY*8;y<regionY*8+8;y++)
        for (int x=regionX*8;x<regionX*8+8;x++)
        {
            var cell=new Cell(x,y);
            if (!shells.Contains(cell)) continue;
            var crater=craters[cell];
            var key=(crater.Style,cell.X/8,cell.Y/8);
            if (!shellRims.TryGetValue(key,out var batch))
            {
                var (_,meshes,batches)=scenery[firstRim+crater.Style];
                batch=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh=meshes[sceneryLevels[batches.Count%sceneryLevels.Length]],InstanceCount=64,VisibleInstanceCount=0 };
                newRims.AddChild(new MultiMeshInstance3D { Multimesh=batch, ExtraCullMargin=.52f });
                batches.Add(batch);
                shellRims[key]=batch;
            }
            batch.SetInstanceTransform(batch.VisibleInstanceCount,crater.Rim);
            batch.VisibleInstanceCount++;
        }
    }

    private void BuildScenery(Node3D root)
    {
        var clay = GrainMaterial("res://Rim.gdshader");
        BindHeights(clay);
        clay.SetShaderParameter("scorch",scorch);
        clay.SetShaderParameter("extent",new Vector2(map.Board.Width,map.Board.Height));
        clay.SetShaderParameter("loam",Workshop.Bake("Loam"));
        clay.SetShaderParameter("soil_scan",GD.Load<Texture2D>("res://Soil.png"));
        clay.SetShaderParameter("chalk",Math.Min(1,map.Landscape.ChalkExposure+.12f));
        int shapes = impacts.Length>0 ? Bowls.Length : ImpactShapes;
        // In the overview hundreds of small static crater batches would be
        // visible at once. Pack the same transforms in larger regions there.
        // Rims made during the battle still have a single mutable set of slots.
        if (craters.Count>=256)
        {
            if (map.IsVerdun) rimClay=clay;
            root.AddChild(localRims=new Node3D());
            root.AddChild(distantRims=new Node3D { Visible=false });
        }
        firstRim=scenery.Count;
        for (int i=0;i<shapes;i++)
        {
            var rims=craters.Values.Where(c=>c.Style==i).Select(c=>(c.Rim,Colors.White)).ToList();
            Place(localRims ?? root,$"Rim{i}L",clay,rims,.52f,distant:distantRims);
        }
        if (GardenEdges.Length>0)
        {
            BuildGardens(root);
            BuildDebris(root,clay);
        }
        if (impacts.Length>0) BuildForefield(root,clay);
        if (boardedSites.Count>0) BuildApron(root,clay);
        if (map.Landmark is { Center: var center })
        {
            var origin = new Vector3(center.X,map.Elevation(center),center.Y);
            Place(root,"LochnagarL",clay,[(new Transform3D(Basis.Identity,origin),Colors.White)],2.5f);
        }

        if (map.IsWinter) return;
        var bark = new ShaderMaterial { Shader = GD.Load<Shader>("res://Bark.gdshader") };
        bark.SetShaderParameter("scorch",scorch);
        bark.SetShaderParameter("extent",new Vector2(map.Board.Width,map.Board.Height));
        bark.SetShaderParameter("bark",Workshop.Bake("Bark"));
        var orchardSites=map.Landscape.Sites(map,GroundCover.OrchardTree).ToArray();
        var snags=map.Landscape.Sites(map,GroundCover.Snag).ToHashSet();
        var trees = new List<(int Style, Transform3D Transform, Color Color)>();
        foreach (var cell in map.Board.Cells().Where(c=>map.Terrain(c)=='T'))
        {
            int orchard = Array.IndexOf(orchardSites,cell);
            var origin = new Vector3(cell.X,map.Elevation(cell),cell.Y);
            if (orchard>=0)
            {
                var pose = new Basis(Vector3.Up,orchard==0 ? .25f : -1.08f);
                trees.Add((map.IsNimy ? 14 : 5+orchard%2,new(pose,origin),Colors.White));
                continue;
            }
            var random = new Random(cell.X*761+cell.Y*373);
            int style = snags.Contains(cell) ? 13 : map.IsVerdun ? 7+random.Next(2) : random.Next(village ? 4 : 3);
            if (parcels.GetValueOrDefault(cell) is { Kind: GroundCover.Grove } wood)
                style=TreeStyle(wood,random);
            if (map.IsNimy) style=style==9 || random.Next(3)==0 ? 15 : 14;
            float width = .81f+random.NextSingle()*.29f;
            float height = .79f+random.NextSingle()*.34f;
            // Low broken wood beside the ladders leaves the rungs visible
            // from either side. Tall crowns are rooted only on blocked cells.
            if (map.HasTracks && style<4) { height *= .49f; width *= .55f; }
            if (style>=9)
            {
                height*=.78f;
                width*=.83f;
                if (Board.Cardinal(cell).Any(map.Board.Ladders.Contains))
                    (style,width,height)=(13,.63f,.44f);
            }
            var basis = new Basis(Vector3.Up,random.NextSingle()*Mathf.Tau)
                .ScaledLocal(new(width,height,width));
            float tint = .75f+.41f*random.NextSingle();
            trees.Add((style,new(basis,origin),new Color(tint,tint,tint)));
        }
        foreach (var group in trees.GroupBy(t=>t.Style))
            Place(Vegetation,$"Tree{group.Key}L",bark,group.Select(t=>(t.Transform,t.Color)).ToList(),.025f);
    }

    private void Place(Node3D root,string prefix,ShaderMaterial surface,
        List<(Transform3D Transform, Color Color)> items,float margin,Slot[]? slots = null,Node3D? distant=null)
    {
        var meshes = Enum.GetValues<FigureMesh.Quality>()
            .Select(level=>Workshop.WithMaterial(prefix+(int)level,surface)).ToArray();
        var batches = new List<MultiMesh>();
        Batch(root,items,meshes[0],slots:slots,region:slots==null ? 8 : 5,levels:batches,margin:margin);
        if (distant!=null)
            Batch(distant,items,meshes[(int)FigureMesh.Quality.Distant],region:48,margin:margin);
        scenery.Add((prefix,meshes,batches));
    }

    // At a given orthographic span the projected height is proportional
    // to mesh size. Keep the outline and the narrow rungs at play zoom.
    internal static bool Landmark(string prefix) =>
        prefix is "FirL" or "BeechL" or "Garden0L" or "Garden1L" or "Garden2L" or "Garden3L"
            or "LochnagarL" or "Ladder" or "Lining" or "LiningPatch" or "TrenchCrate" or "Revetment"
            or "Scope" or "FieldPhone" or "AmmoNiche" || prefix.StartsWith("Tree",StringComparison.Ordinal);

    private void DetailScenery(float span)
    {
        if (localRims!=null && distantRims!=null)
        {
            // At overview scale most individual clods cover less than a
            // pixel. Sink them into the bowl before culling both batches.
            // The crater, its raised lip, water and damage remain in the mesh.
            float fade=reduced && rimClay!=null ? Mathf.SmoothStep(60,Overview.MinimumSpan,span) : 0;
            if (fade!=buried)
            {
                rimClay!.SetShaderParameter("burial",.32f*fade);
                buried=fade;
            }
            localRims.Visible=span<60;
            distantRims.Visible=span>=60 && fade<1;
            newRims.Visible=fade<1;
        }
        for (int group=0;group<sceneryLevels.Length;group++)
            DetailGroup(FigureMesh.GroupSpan(span,group),group);
    }

    private void DetailGroup(float span,int group)
    {
        int level=(int)FigureMesh.Detail(span);
        int large=(int)FigureMesh.LandmarkDetail(span);
        if (level==sceneryLevels[group] && large==landmarkLevels[group]) return;
        ulong begin=TraceChanges ? FrontClock.Now : 0;
        foreach (var (prefix,meshes,batches) in scenery)
        {
            bool important=Landmark(prefix);
            if (important ? large==landmarkLevels[group] : level==sceneryLevels[group]) continue;
            var mesh=meshes[important ? large : level];
            for (int index=group;index<batches.Count;index+=sceneryLevels.Length)
                batches[index].Mesh=mesh;
        }
        if (group==0 && large!=landmarkLevels[0])
            foreach (var shelter in shelters.Values)
                shelter.Mesh=doorways[large];
        sceneryLevels[group]=level;
        landmarkLevels[group]=large;
        if (begin!=0) ChangeCpu+=FrontClock.Now-begin;
    }
}
