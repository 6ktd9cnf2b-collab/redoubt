using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    private NimyCanal? canal;

    private float NimyLane(float x,float z,Cell nearest)
    {
        // Continue both towpaths into the road and through the track bed.
        // At crossings the diagonal shortcut would print triangular ruts.
        static bool Bridge(int i,int j) => i==Nimy.LockX && Math.Abs(j-Nimy.CanalY)<=2;
        bool Road(int i,int j)
        {
            if (Math.Abs(j-Nimy.CanalY)==4 || Bridge(i,j)) return true;
            if (i is Nimy.RoadX or Nimy.RoadX+1) return true;
            return map.Terrain(new(Math.Clamp(i,0,Nimy.Width-1),Math.Clamp(j,0,Nimy.Height-1))) is 'p' or '=';
        }
        float distance=2;
        var point=new Vector2(x,z);
        for (int j=nearest.Y-1;j<=nearest.Y+1;j++)
        for (int i=nearest.X-1;i<=nearest.X+1;i++)
        {
            if (!Road(i,j)) continue;
            var at=new Vector2(i,j);
            distance=Math.Min(distance,at.DistanceTo(point));
            foreach (var offset in TrackDirections)
            {
                int u=i+offset.X, v=j+offset.Y;
                if (!Road(u,v) || u!=i && v!=j && (Road(u,j) || Road(i,v))) continue;
                distance=Math.Min(distance,Geometry2D.GetClosestPointToSegment(point,at,new(u,v)).DistanceTo(point));
            }
        }
        float avenue=Math.Abs(x-Nimy.RoadX-.5f);
        return avenue<.92f ? Math.Abs(avenue-.5f) : distance;
    }

    internal void UpdateCanal(BattleView view,float fraction)
    {
        if (canal==null) return;
        canal.Update(view,fraction);
        if (canal.Sky is not {} sky || canal.Mist==view.Mist) return;
        canal.Mist=view.Mist;
        sky.FogDepthBegin=47-12*view.Mist;
        sky.FogDepthEnd=82-15*view.Mist;
        sky.FogLightColor=new Color("c2d2cc");
        sky.FogDensity=.11f+.216f*view.Mist;
        BackgroundFog(sky);
    }

    private sealed class NimyCanal
    {
        private const float Level=-.37f, Pivot=1.19f;
        private static readonly Vector3 Axes=new(Nimy.LockX,Nimy.RailX+.5f,Nimy.RoadX+.5f);
        private readonly List<(MeshInstance3D Node,Mesh[] Meshes)> moving=[];
        private readonly MeshInstance3D[] decks=new MeshInstance3D[3], broken=new MeshInstance3D[3], charges=new MeshInstance3D[3];
        private readonly MeshInstance3D northLeaf;
        private readonly ShaderMaterial water;
        private readonly float[] previous=new float[3], current=new float[3];
        private BattleView? last;
        private int lod;
        internal Godot.Environment? Sky;
        internal float Mist=-1;

        // Walkers, rings and pick rays use deck height. The actual terrain
        // beneath the independent meshes drops away even when a span is lost.
        internal static float Floor(float x,float z,float ground)
        {
            float bank=Math.Abs(z-Nimy.CanalY);
            float rail=Math.Abs(x-Axes.Y);
            if (bank<=2.5f)
            {
                float edge=Math.Min(Math.Abs(x-Axes.X)+.5f,Math.Min(rail,Math.Abs(x-Axes.Z)));
                return Level*Mathf.SmoothStep(.93f,1.08f,edge)*(1-Mathf.SmoothStep(2.31f,2.50f,bank));
            }
            return ground*Mathf.SmoothStep(.97f,1.16f,rail)*Mathf.SmoothStep(2.5f,2.82f,bank);
        }

        internal static float Bed(Vector3 p)
        {
            float bank=Math.Abs(p.Z-Nimy.CanalY);
            if (bank<2.5f) return -.72f;
            return Mathf.Lerp(-.103f,p.Y,Mathf.SmoothStep(.97f,1.09f,Math.Abs(p.X-Axes.Y)));
        }

        internal NimyCanal(Landscape field,Node3D root)
        {
            var finish=Models.FieldMaterial();
            MeshInstance3D Model(string name,Vector3 position,ShaderMaterial? material=null)
            {
                var levels=Enumerable.Range(0,3).Select(i=>Workshop.WithMaterial(name+i,material??finish)).ToArray();
                var node=new MeshInstance3D { Mesh=levels[0], Position=position };
                moving.Add((node,levels));
                root.AddChild(node);
                return node;
            }

            water=field.GrainMaterial("res://NimyWater.gdshader");
            water.SetShaderParameter("axes",Axes);
            water.SetShaderParameter("pivot",Pivot);
            water.SetShaderParameter("canal_y",(float)Nimy.CanalY);
            water.SetShaderParameter("edge",Nimy.Width-.5f);
            root.AddChild(new MeshInstance3D
            {
                Mesh=Workshop.WithMaterial("NimyWater0",water),
                Position=new((Nimy.Width-1)*.5f,Level,Nimy.CanalY),
                Scale=new(Nimy.Width+232,1,5.25f),
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            });
            for (int i=0;i<3;i++)
            {
                var at=new Vector3(Axes[i],0,Nimy.CanalY);
                Model($"NimyFoot{i}L",at);
                decks[i]=Model($"NimySpan{i}L",at);
                broken[i]=Model($"NimyBroken{i}L",at);
                charges[i]=Model("NimyChargeL",at+new Vector3(i==0 ? .661f : 1.128f,.087f,2.62f));
            }
            northLeaf=Model("NimySpan0L",decks[0].Position);

            List<(Transform3D,Color)> railway=[], quay=[], farRail=[], farQuay=[];
            for (int z=-16;z<Nimy.Height+16;z++)
                if (Math.Abs(z-Nimy.CanalY)>2)
                {
                    int distance=Math.Max(-z,z-Nimy.Height+1);
                    float fade=Mathf.SmoothStep(0,7,distance);
                    var rail=distance>5 ? farRail : railway;
                    rail.Add((new(Basis.Identity,new(Axes.Y,-.065f*fade,z)),Colors.White.Lerp(new Color("514d4b"),fade)));
                }
            // Fit whole masonry courses between the abutments. Neither a
            // sawn-off coping nor a mooring post should sit in the road.
            void Quay(float from,float to)
            {
                int count=Mathf.RoundToInt((to-from)/4);
                float span=(to-from)/count;
                var scale=new Vector3(span/4,1,1);
                for (int i=0;i<count;i++)
                {
                    float x=from+span*(i+.5f);
                    float distance=Math.Max(-x,x-Nimy.Width+1);
                    var blocks=distance>5 ? farQuay : quay;
                    var dye=Colors.White.Lerp(new Color("413a35"),Mathf.SmoothStep(0,16,distance));
                    blocks.Add((new(Basis.Identity.ScaledLocal(scale),new(x,0,Nimy.CanalY-2.5f)),dye));
                    var south=new Basis(Vector3.Up,Mathf.Pi).ScaledLocal(scale);
                    blocks.Add((new(south,new(x,0,Nimy.CanalY+2.5f)),dye));
                }
            }
            Quay(-37,Axes.X-.72f);
            Quay(Axes.X+.72f,Axes.Y-1.22f);
            Quay(Axes.Y+1.22f,Axes.Z-1.20f);
            Quay(Axes.Z+1.20f,Nimy.Width+37);
            field.Place(root,"NimyRailsL",finish,railway,.04f);
            field.Place(root,"NimyQuayL",finish,quay,.04f);
            field.Batch(root,farQuay,Workshop.WithMaterial("NimyQuayL0",finish),false,region:20);
            field.Batch(root,farRail,Workshop.WithMaterial("NimyRailsL0",finish),false,region:20);
            field.NimyVillage(root,finish);
            var west=Model("NimyBargeL",new(22,Level-.084f,Nimy.CanalY-1.65f));
            west.Rotation=new(.21f,.16f,.053f);
            var east=Model("NimyBargeL",new(68,Level-.107f,Nimy.CanalY+1.52f));
            east.Rotation=new(-.28f,-.243f,-.061f);
            var engine=Model("NimyEngineL",new(Nimy.RailX,0,Nimy.Height+1.5f));
            var steam=Model("NimySteamL",engine.Position+new Vector3(0,1.066f,-.703f),
                field.GrainMaterial("res://NimySteam.gdshader"));
            steam.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            steam.ExtraCullMargin=3.7f;
        }

        internal void Detail(float span)
        {
            int level=(int)FigureMesh.LandmarkDetail(span);
            if (level==lod) return;
            lod=level;
            foreach (var (node,meshes) in moving) node.Mesh=meshes[level];
        }

        // The simulation owns the hinge positions. Interpolate only between
        // consecutive observations, and snap to a finished walkable deck.
        internal void Update(BattleView view,float fraction)
        {
            bool redraw=!ReferenceEquals(last,view);
            if (redraw)
            {
                for (int i=0;i<3;i++)
                {
                    var b=view.Bridges[i];
                    previous[i]=last?.Tick+1==view.Tick && !b.Open && !b.Destroyed ? current[i] : b.OpenFraction;
                    current[i]=b.OpenFraction;
                    decks[i].Visible=!b.Destroyed;
                    charges[i].Visible=b.Prepared;
                    broken[i].Visible=b.Destroyed;
                }
                northLeaf.Visible=decks[0].Visible;
                last=view;
            }
            if (!redraw && previous[0]==current[0] && previous[2]==current[2]) return;
            float Turn(int i) => Mathf.SmoothStep(0,1,1-Mathf.Lerp(previous[i],current[i],fraction));
            float lift=Turn(0)*1.12f;
            var hinge=Vector3.Back*2.49f;
            var liftBasis=new Basis(Vector3.Right,lift);
            var pivot=hinge-liftBasis*hinge;
            var centre=new Vector3(Axes.X,0,Nimy.CanalY);
            decks[0].Transform=new(liftBasis,centre+pivot);
            var opposite=new Basis(Vector3.Up,Mathf.Pi);
            northLeaf.Transform=new(opposite*liftBasis,centre+opposite*pivot);
            float angle=Turn(2)*Mathf.Pi*.5f;
            var swing=new Basis(Vector3.Up,angle);
            var hub=Vector3.Back*Pivot;
            decks[2].Transform=new(swing,new Vector3(Axes.Z,0,Nimy.CanalY)+hub-swing*hub);
            water.SetShaderParameter("spans",new Vector3(decks[0].Visible ? Mathf.Cos(lift) : 0,
                decks[1].Visible ? 1 : 0,decks[2].Visible ? angle : -1));
        }
    }

    private void NimyVillage(Node3D root,ShaderMaterial surface)
    {
        List<(Transform3D,Color)> walls=[], plots=[], poles=[], wires=[];
        var sides=new HashSet<Vector2>();
        foreach (var c in map.Board.Cells())
        {
            if (map.Terrain(c)!='#') continue;
            var north=new Cell(c.X,c.Y-1);
            if (map.Terrain(north)!='.' || map.Zones.Any(z=>z.Contains(north))) continue;
            // Preserve a path up the middle of the plot, away from the
            // low parapets at the edges of the neighbouring cells.
            if (Nimy.Industrial(c))
                Wall(new(c.X,0,c.Y-1.5f),Vector3.Right);
            else
            {
                plots.Add((new(Basis.Identity,Surface(new(c.X,0,c.Y-1))),Colors.White));
                if ((c.X+c.Y)%3!=0) Wall(new(c.X,0,c.Y-1.5f),Vector3.Right);
            }
            for (int d=-1;d<=1;d+=2)
            {
                var other=new Cell(c.X+d,c.Y-1);
                if (map.Terrain(other) is not ('.' or '#')) continue;
                if (Nimy.Industrial(other with { Y=c.Y })) continue;
                Wall(new(c.X+d*.5f,0,c.Y-1),Vector3.Back);
            }
        }

        void Wall(Vector3 p,Vector3 along)
        {
            if (!sides.Add(new(p.X,p.Z))) return;
            float dy=FloorAt(p+.5f*along)-FloorAt(p-.5f*along);
            var pose=new Basis(along+Vector3.Up*dy,Vector3.Up,along.Cross(Vector3.Up));
            walls.Add((new(pose,Surface(p)),Colors.White));
        }

        void Telegraph(float x,float first,int spans)
        {
            var a=Surface(new(x,0,first));
            poles.Add((new(Basis.Identity,a),Colors.White));
            for (int i=1;i<=spans;i++)
            {
                var b=Surface(new(x,0,first+i*3));
                poles.Add((new(Basis.Identity,b),Colors.White));
                // Shear the sagging wires so both insulators remain joined.
                var pose=new Basis(Vector3.Right,Vector3.Up,(b-a)/3);
                wires.Add((new(pose,(a+b)*.5f),Colors.White));
                a=b;
            }
        }
        Telegraph(Nimy.RailX-.68f,1.42f,5);
        Telegraph(Nimy.RailX-.68f,26.42f,6);
        Telegraph(Nimy.RoadX+1.68f,1.42f,5);
        Telegraph(Nimy.RoadX+1.68f,26.42f,6);
        Place(root,"NimyWallL",surface,walls,.04f);
        var planted=new Slot[plots.Count];
        Place(root,"NimyPlotL",surface,plots,.04f,planted);
        for (int i=0;i<plots.Count;i++)
        {
            var pose=plots[i].Item1;
            var cell=new Cell((int)pose.Origin.X,(int)pose.Origin.Z);
            cropPieces.Add(new(planted[i],pose,cell,cell));
        }
        Place(root,"NimyMastL",surface,poles,.04f);
        Place(root,"NimyCableL",surface,wires,.04f);
    }
}
