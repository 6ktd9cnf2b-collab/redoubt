using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    internal readonly List<(GeometryInstance3D Node,int X,int Y,int Size)> Regions=[];

    private void RegisterRegion(GeometryInstance3D node,int x,int y,int size)
    {
        if (!map.IsVerdun) return;
        node.Layers=Overview.TerrainLayers;
        Regions.Add((node,x,y,size));
    }

    internal IEnumerable<Cell> Changes()
    {
        foreach (var c in burnt) yield return c;
        foreach (var c in impressions.Keys) yield return c;
        foreach (var (x,y) in worn.Keys) yield return new(x/Texels,y/Texels);
    }
}

internal sealed partial class Troops
{
    // Use the poses already filtered for this observer. In particular a
    // shell can come into view between simulation steps.
    internal IEnumerable<Vector3> FlyingShells()
    {
        for (int i=0;i<ShownShots;i++) yield return traces[i].Position;
    }

    internal IEnumerable<Vector3> Aftermath()
    {
        foreach (var sites in remains.Values)
            foreach (var site in sites) yield return new(site.X,landscape.FloorAt(new(site.X,0,site.Y)),site.Y);
        foreach (var model in falling) yield return model.Root.Position;
        foreach (var wreck in gunWrecks) yield return wreck.Node.Position;
        foreach (var item in debris) yield return item.Node.Position;
        foreach (var item in collapses) yield return item.Shell.Position;
        foreach (var puff in smoke) yield return puff.Puff.Position;
    }
}

// For a settled orthographic camera the screen projections of the static
// scenery are invariant. Capture both ends of the passing cloud light once.
// Only the live camera ever sees troops, effects or mutable crater rims.
internal sealed class Overview
{
    internal const float MinimumSpan=90;
    // The ordinary camera sees all layers. Only the settled view restricts
    // it to layer 1. Layers 2 and 4 correspond to Weather.gdshaderinc.
    private const uint Live=1, Shade=2, Sun=4;
    internal const uint StaticLayers=Shade|Sun;
    internal const uint TerrainLayers=Live|StaticLayers;
    private const int Settle=3;
    private readonly Landscape landscape;
    private readonly SubViewport field;
    private readonly Camera3D lens;
    private readonly Node2D picture;
    private readonly SubViewport[] exposures;
    private readonly ShaderMaterial finish;
    private (Transform3D,float,float,float,Vector2I,Viewport.Msaa,Viewport.ScreenSpaceAAEnum,Redoubt.Side) projection;
    private readonly uint allLayers;
    private Vector3 slope;
    private bool moving;
    private int frames;
    private BattleView? drawn;
    private ImageTexture? mask;
    private byte[] active=[];
    private byte[] previous=[];
    private readonly bool[] last;

    internal bool Active => drawn!=null;
    internal int LiveCells => previous.AsSpan().Count((byte)255);
    internal bool LiveAt(Cell c) => drawn!=null && previous[c.Y*drawn.Board.Width+c.X]!=0;

    internal Overview(Landscape scene,SubViewport field,Camera3D lens,Node2D picture)
    {
        landscape=scene;
        this.field=field;
        this.lens=lens;
        allLayers=lens.CullMask;
        this.picture=picture;
        finish=scene.GrainMaterial("res://Overview.gdshader");
        exposures=[Capture("shade",Shade),Capture("sun",Sun)];
        last=new bool[landscape.Regions.Count];
        Array.Fill(last,true);
    }

    private SubViewport Capture(string parameter,uint layer)
    {
        var pass=new SubViewport { Size=new(2,2),GuiDisableInput=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled };
        pass.AddChild(new Camera3D { CullMask=layer });
        field.AddChild(pass);
        finish.SetShaderParameter(parameter,pass.GetTexture());
        return pass;
    }

    internal void Reset()
    {
        if (frames==0) return;
        frames=0;
        picture.Material=null;
        lens.CullMask=allLayers;
        drawn=null;
    }

    internal bool Prepare(BattleView state,Troops troops,bool use)
    {
        var next=(lens.GlobalTransform,lens.Size,lens.Near,lens.Far,field.Size,field.Msaa3D,field.ScreenSpaceAA,state.Side);
        use &= (long)field.Size.X*field.Size.Y<=10*1024*1024;
        if (!use || next!=projection || drawn!=null && drawn.Tick>state.Tick)
        {
            Reset();
            projection=next;
            if (!use) return false;
        }
        if (!Active)
        {
            int frame=frames++;
            if (frame<Settle) return false;
            if (frame-Settle<exposures.Length)
            {
                if (frame==Settle) landscape.ProjectOverview(lens,field.Size,finish);
                var pass=exposures[frame-Settle];
                pass.Size=field.Size;
                pass.Msaa3D=field.Msaa3D;
                pass.ScreenSpaceAA=field.ScreenSpaceAA;
                var copy=pass.GetChild<Camera3D>(0);
                copy.GlobalTransform=lens.GlobalTransform;
                copy.ForceUpdateTransform();
                copy.SetOrthogonal(lens.Size,lens.Near,lens.Far);
                pass.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
                return true;
            }
            // Orthographic rays are parallel. Project onto y=0, then
            // correct by the height of the terrain at each screen pixel.
            slope=lens.GlobalBasis.Z/lens.GlobalBasis.Z.Y;
            Vector3 Plane(float x,float y)
            {
                var point=lens.GlobalTransform*new Vector3(x*lens.Size*field.Size.X/field.Size.Y,y*lens.Size,0);
                return point-slope*point.Y;
            }
            var origin=Plane(-.5f,.5f);
            finish.SetShaderParameter("plane",new Transform3D(new Basis(
                Plane(.5f,.5f)-origin,Plane(-.5f,-.5f)-origin,slope),origin));
            picture.Material=finish;
            lens.CullMask=Live;
        }
        bool motion=troops.ShownShots>0 || troops.EffectsMoving;
        if (!ReferenceEquals(state,drawn) || motion || moving)
        {
            Refresh(state,troops);
            drawn=state;
            moving=motion;
        }
        return true;
    }

    private void Refresh(BattleView state,Troops troops)
    {
        int w=state.Board.Width,h=state.Board.Height;
        if (active.Length!=w*h)
        {
            active=new byte[w*h];
            previous=new byte[w*h];
        }
        Array.Clear(active);
        void Draw(Cell center,int r=2)
        {
            int x=Math.Max(0,center.X-r),right=Math.Min(w,center.X+r+1);
            if (x>=right) return;
            for (int y=Math.Max(0,center.Y-r);y<Math.Min(h,center.Y+r+1);y++)
                Array.Fill(active,(byte)255,y*w+x,right-x);
        }
        void Project(Vector3 point,int radius)
        {
            var ground=point-slope*(point.Y-landscape.FloorAt(point));
            Draw(new(Mathf.RoundToInt(ground.X),Mathf.RoundToInt(ground.Z)),radius);
        }
        foreach (var point in troops.FlyingShells()) Project(point,6);
        foreach (var point in troops.Aftermath()) Project(point,2);
        foreach (var piece in state.Own.Concat(state.Contacts)) Draw(piece.Cell,piece.Kind==Kind.HQ?4:2);
        foreach (var work in Verdun.Forts) Draw(work.Center,5);
        foreach (var cell in state.Houses.Keys.Concat(state.Wrecks.Keys)) Draw(cell,3);
        foreach (var cell in state.ShellCraters.Concat(state.Breaches)) Draw(cell,3);
        foreach (var cell in landscape.Changes().Distinct()) Draw(cell,3);
        foreach (var blast in state.Explosions)
        {
            // The outer billows move past the impact cell. Cover the
            // drift and the expanding quads until the next simulation step.
            float age=blast.Age(state.Tick)+(float)Session.StepSeconds;
            var centre=new Cell(Mathf.RoundToInt(blast.X(age)),Mathf.RoundToInt(blast.Y(age)));
            Draw(centre,Mathf.CeilToInt(blast.Radius(age)*1.7f)+2);
        }
        foreach (var toss in state.Throws) Draw(toss.Impact.At,4);
        foreach (var hit in state.Impacts)
        {
            Draw(hit.At);
            if (!Troops.Traced(hit)) continue;
            foreach (var cell in Battle.FireLine(hit.From,hit.At)) Draw(cell);
        }
        if (mask!=null && previous.AsSpan().SequenceEqual(active)) return;

        // Keep a full cell around each mask edge for the terrain normals,
        // shadows, occlusion and filtering at the join.
        for (int i=0;i<last.Length;i++)
        {
            var (node,x,y,size)=landscape.Regions[i];
            bool visible=false;
            int x1=Math.Max(0,x-1),x2=Math.Min(w,x+size+2);
            if (x2>x1)
                for (int row=Math.Max(0,y-1);row<Math.Min(h,y+size+2);row++)
                    if (Array.IndexOf(active,(byte)255,row*w+x1,x2-x1)>=0)
                    {
                        visible=true;
                        break;
                    }
            if (last[i]==visible) continue;
            node.Layers=visible ? TerrainLayers : StaticLayers;
            last[i]=visible;
        }
        using var img=Image.CreateFromData(w,h,false,Image.Format.R8,active);
        if (mask==null)
        {
            mask=ImageTexture.CreateFromImage(img);
            finish.SetShaderParameter("live",mask);
        }
        else mask.Update(img);
        (active,previous)=(previous,active);
    }
}
