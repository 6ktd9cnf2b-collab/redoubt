using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using Cover = Redoubt.GroundCover;

internal sealed partial class Landscape
{
    private readonly Dictionary<Cell,Motif> parcels=[];
    private readonly Dictionary<Cell,Motif> edges=[];
    private readonly Node3D fieldDetails=new();
    private readonly float[] growthWeight=new float[map.Board.Width*map.Board.Height];

    private float GrassWeight(Cell cell) => growthWeight[cell.Y*map.Board.Width+cell.X];
    private readonly bool dawn=map.IsSerre;

    private static int TreeStyle(Motif wood,Random random) => wood.Crown switch
    {
        Canopy.Tall=>9, Canopy.Spreading=>10, Canopy.Split=>11,
        Canopy.Coppiced=>12, Canopy.Shattered=>13, _=>9+random.Next(4)
    };

    // One bilinear table for the whole terrain. R is relative elevation, GB
    // are signed derivatives and A is the scale of the local gradient.
    private void PrepareFields()
    {
        Array.Fill(growthWeight,1);
        var board=map.Board;
        foreach (var motif in map.Landscape.Active(map))
        {
            if (motif.Shape==Geometry.Parcel)
                foreach (var c in motif.Cells()) parcels.Add(c,motif);
            if (motif.Shape==Geometry.Line && motif.Kind is not (Cover.Telephone or Cover.Revetment or Cover.Cartway))
                foreach (var c in motif.Cells()) edges[c]=motif;
        }
        var slope=board.Cells().Select(c=>map.Slope(c.X,c.Y)).ToArray();
        float low=slope.Min(p=>p.Elevation), range=slope.Max(p=>p.Elevation)-low;
        float gradient=slope.Max(p=>MathF.Sqrt(p.East*p.East+p.South*p.South));
        using var terrain=Image.CreateEmpty(board.Width,board.Height,false,Image.Format.Rgba8);
        using var use=Image.CreateEmpty(board.Width,board.Height,false,Image.Format.Rgba8);
        using var cover=Image.CreateEmpty(board.Width,board.Height,false,Image.Format.Rgba8);
        use.Fill(Colors.Transparent);
        cover.Fill(Colors.Transparent);
        foreach (var c in board.Cells())
        {
            int k=c.X+c.Y*board.Width;
            var (h,x,y)=slope[k];
            float height=range>0 ? (h-low)/range : .5f;
            float steep=gradient>0 ? MathF.Sqrt(x*x+y*y)/gradient : 0;
            float normal=gradient>0 ? .5f/gradient : 0;
            terrain.SetPixel(c.X,c.Y,new(height,.5f+normal*x,.5f+normal*y,steep));
            if (map.Landscape==Scenery.Empty) continue;
            // Separate continuous masks from the discrete crop and road IDs.
            // A clearing cuts through a grove even on an otherwise open tile.
            var plot=parcels.GetValueOrDefault(c);
            float shelter=plot?.Kind==Cover.Grove && !edges.ContainsKey(c) ? plot.Density : 0;
            float scar=plot?.Kind==Cover.Scar ? plot.Density : 0;
            float chalk=plot?.Kind==Cover.Chalk ? plot.Density : 0;
            float moisture=dawn ? 1-Mathf.SmoothStep(.025f,.23f,height) : .24f*(1-height);
            cover.SetPixel(c.X,c.Y,new(shelter,scar,chalk,moisture));
            float weight=1.09f-.38f*height+.22f*steep;
            if (edges.TryGetValue(c,out var line))
            {
                weight*=line.Kind is Cover.Clearing or Cover.Lane or Cover.Ditch ? .26f : 1.2f;
                if (map.Terrain(c) is '.' or 'p' or '=')
                    use.SetPixel(c.X,c.Y,Encode(line,Direction(line,c),true));
            }
            else if (parcels.TryGetValue(c,out var patch))
            {
                if (map.Terrain(c) is '.' or 'T' or 'v')
                    use.SetPixel(c.X,c.Y,Encode(patch,patch.Angle,false));
                weight*=patch.Kind switch
                {
                    Cover.Plough=>.08f, Cover.GreenGrain or Cover.RipeGrain=>.36f, Cover.Grove or Cover.Pasture=>1.3f,
                    Cover.Chalk or Cover.Scar=>.24f, _=>1
                };
            }
            growthWeight[k]=weight;
        }
        soil.SetShaderParameter("shaped",map.Landscape!=Scenery.Empty);
        soil.SetShaderParameter("landform",ImageTexture.CreateFromImage(terrain));
        soil.SetShaderParameter("plots",ImageTexture.CreateFromImage(use));
        soil.SetShaderParameter("furrows",Workshop.Bake("Furrows"));
        if (!map.IsWinter)
        {
            soil.SetShaderParameter("scarred",map.IsVerdun);
            soil.SetShaderParameter("cover_map",ImageTexture.CreateFromImage(cover));
            soil.SetShaderParameter("cut_sod",Workshop.Bake("CutSod"));
        }
    }

    private static Color Encode(Motif m,float angle,bool line) =>
        new(((int)m.Kind+1)/255f,Mathf.PosMod(angle,Mathf.Tau)/Mathf.Tau,m.Density,(line ? m.Width : m.Scale)/4);

    private static float Direction(Motif line,Cell c)
    {
        var p=new Vector2(c.X,c.Y);
        float distance=float.MaxValue,yaw=0;
        for (int i=1;i<line.Points.Length;i++)
        {
            var a=new Vector2(line.Points[i-1].X,line.Points[i-1].Y);
            var b=new Vector2(line.Points[i].X,line.Points[i].Y);
            float d=Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p);
            if (d>=distance) continue;
            distance=d;
            yaw=(b-a).Angle();
        }
        return yaw;
    }

    // Occasional stands of long grass on the dry side of a wheel track or
    // along a copse. Keep the centre of a passage and both ladder exits free.
    private void GrowMargins()
    {
        List<(Transform3D,Color)> tufts=[];
        var random=new Random(1071916);
        foreach (var c in map.Board.Cells())
        {
            bool wood=parcels.GetValueOrDefault(c)?.Kind is Cover.Grove or Cover.Orchard;
            if (!wood && !edges.ContainsKey(c) &&
                !Board.Cardinal(c).Any(p=>map.Board.Contains(p) && map.Terrain(p) is 'T' or 'p' or '=')) continue;
            if (!Scenery.Free(map,c) || edges.GetValueOrDefault(c)?.Kind is Cover.Clearing or Cover.Lane) continue;
            float direction=random.NextSingle()*Mathf.Tau;
            for (int j=0;j<4;j++)
            {
                float yaw=direction+random.NextSingle()*1.41f;
                var p=new Vector3(c.X,0,c.Y)+new Vector3(Mathf.Cos(yaw),0,Mathf.Sin(yaw))*(.32f+.13f*random.NextSingle());
                int k=Mathf.RoundToInt((p.Z+6)*Subdivisions)*(columns+1)+Mathf.RoundToInt((p.X+6)*Subdivisions);
                if (tracks[k].X<.63f || surfaces[k].G>.34f || tracks[k].Y>.23f) continue;
                // Allow for the entire bent blade and its movement in wind.
                // The longest blade in RushL measures 24 cm including roots.
                float floor=FloorAt(p);
                float drop=GrassDrop(p,floor,.08f);
                if (drop>.02f) continue;
                float height=Math.Min(.51f+.32f*random.NextSingle(),(19-drop/Troops.Centimetre)/24);
                var pose=new Basis(Vector3.Up,yaw).ScaledLocal(new Vector3(.84f,height,.84f)*Troops.Centimetre);
                var colour=new Color("cda960").Lerp(new Color("657646"),surfaces[k].A).SrgbToLinear();
                p.Y=floor-.003f;
                tufts.Add((new(pose,p),colour));
            }
        }
        if (tufts.Count>0) Place(verge,"RushL",PlantMaterial(false,VergeEnd),tufts,.03f);
    }

    private void PlantFields()
    {
        Vegetation.AddChild(fieldDetails);
        if (map.Landscape==Scenery.Empty) return;
        Dictionary<string,List<(Transform3D,Color)>> batches=[];
        foreach (var m in map.Landscape.Active(map))
        {
            if (m.Kind is not (Cover.Tree or Cover.Snag or Cover.Fence or Cover.Hedge or Cover.Grove or Cover.Orchard or Cover.Margin or Cover.RipeGrain or Cover.GreenGrain or Cover.Rubble))
                continue;
            foreach (var c in m.Cells())
            {
                if (!Scenery.Free(map,c) || m.Kind==Cover.Grove && edges.ContainsKey(c)) continue;
                var random=new Random(m.Seed(c));
                float probability=m.Kind switch { Cover.Grove=>.46f, Cover.Orchard=>.58f, Cover.Margin=>.72f, _=>1 };
                if (random.NextSingle()>probability*m.Density) continue;
                bool line=m.Shape==Geometry.Line;
                float angle=line ? Direction(m,c) : m.Angle;
                float size=m.Scale*(.86f+.23f*random.NextSingle());
                string mesh=m.Kind switch
                {
                    Cover.RipeGrain=>"Wheat", Cover.GreenGrain=>"Oats", Cover.Fence=>"Pale",
                    Cover.Tree when map.IsNimy=>"Tree15",
                    Cover.Orchard when map.IsNimy=>"Tree14",
                    Cover.Tree or Cover.Orchard=>"Tree5", Cover.Snag=>"Tree13", Cover.Rubble=>"Splinter",
                    Cover.Grove=>"Tree"+TreeStyle(m,random),
                    _=>"Tree4"
                };
                if (m.Kind==Cover.Orchard && ((c.X+c.Y)%2!=0 || c.Y%2==0)) continue;
                bool bush=mesh=="Tree4" || m.Kind==Cover.Grove;
                if (map.IsNimy && bush) mesh="Tree14";
                bool woody=mesh.StartsWith("Tree",StringComparison.Ordinal);
                if (map.IsWinter && woody) mesh=random.Next(2)==0 ? "Fir" : "Beech";
                if (woody)
                {
                    size*=bush ? .26f : m.Kind==Cover.Snag ? .73f : .45f;
                    angle+=random.NextSingle()*Mathf.Tau;
                }
                var pos=new Vector3(c.X,0,c.Y);
                // Open ground remains passable. Offset decorative trunks from
                // the route through the cell and keep the centre below boots.
                if (woody || line || m.Kind==Cover.Rubble)
                    pos+=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle))*(.26f+.10f*random.NextSingle());
                var axis=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float tilt=woody ? 0 : FloorAt(pos+axis*.5f)-FloorAt(pos-axis*.5f);
                var basis=new Basis(axis+Vector3.Up*tilt,Vector3.Up,axis.Cross(Vector3.Up)).ScaledLocal(Vector3.One*size);
                float tone=.84f+.29f*random.NextSingle();
                if (!batches.TryGetValue(mesh,out var items)) batches[mesh]=items=[];
                items.Add((new(basis,Surface(pos,-.009f)),map.IsWinter ? new(.79f,.84f,.92f) : new(tone,tone,tone)));
            }
        }
        var plant=new ShaderMaterial { Shader=GD.Load<Shader>("res://Crops.gdshader") };
        plant.SetShaderParameter("extent",new Vector2(map.Board.Width,map.Board.Height));
        plant.SetShaderParameter("scorch",scorch);
        BindHeights(plant);
        var bark=new ShaderMaterial { Shader=GD.Load<Shader>("res://Bark.gdshader") };
        bark.SetShaderParameter("scorch",scorch);
        bark.SetShaderParameter("extent",new Vector2(map.Board.Width,map.Board.Height));
        bark.SetShaderParameter("bark",Workshop.Bake("Bark"));
        if (map.IsWinter)
        {
            bark=new ShaderMaterial { Shader=GD.Load<Shader>("res://WinterWood.gdshader") };
            bark.SetShaderParameter("bark",Workshop.Bake("Bark"));
            bark.SetShaderParameter("drift",Workshop.Bake("Drift"));
            bark.SetShaderParameter("slate",Workshop.Bake("Slate"));
        }
        foreach (var (asset,items) in batches)
        {
            bool tree=asset is "Fir" or "Beech" || asset.StartsWith("Tree",StringComparison.Ordinal);
            var slots=new Slot[items.Count];
            Place(tree ? Vegetation : fieldDetails,asset+"L",tree ? bark : plant,items,.22f,slots);
            for (int i=0;i<items.Count;i++)
            {
                var t=items[i].Item1;
                var c=new Cell(Mathf.RoundToInt(t.Origin.X),Mathf.RoundToInt(t.Origin.Z));
                cropPieces.Add(new(slots[i],t,c,c));
            }
        }
    }
}
