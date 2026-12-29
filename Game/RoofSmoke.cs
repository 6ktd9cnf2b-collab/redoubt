using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Troops
{
    // Three landmarks have additional smoke even at moderate damage.
    private Cell[]? roofs;
    private Cell GardenRoof => roofs![^1];
    private static readonly StringName RoofFlow = "flow";
    private MultiMeshInstance3D? roofSmoke;
    private ShaderMaterial? roofAsh;
    private MeshInstance3D? roofPlume;
    private ShaderMaterial? plumeAsh;
    private Mesh[] billows = [];
    private bool burning;
    private MeshInstance3D? villageHaze;
    private ShaderMaterial? dustLight;
    private Mesh[] hazeHulls = [];

    private static readonly Vector3 Wind = new(Explosion.WindX,0,Explosion.WindY);
    private readonly MultiMesh fires=new()
    {
        TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
        InstanceCount=64, VisibleInstanceCount=0
    };
    private ShaderMaterial? flames;
    private readonly List<Vector3> hearths=[];

    // Roof smoke is cosmetic. Only battlefield smoke in Core affects sight.
    private void UpdateFires(BattleView view,float zoom)
    {
        if (!ReferenceEquals(view,lastView))
        {
            hearths.Clear();
            foreach (var (cell,hp) in view.Houses)
                if (Buildings.State(hp,Buildings.HouseHealth)==Condition.Gutted && view.Visible(cell))
                    hearths.Add(Point(view,cell)+Vector3.Up*.32f);
            Collect(view.Own);
            Collect(view.Contacts);
        }

        void Collect(Piece[] units)
        {
            foreach (var p in units)
                if (p.Kind is Kind.HQ or Kind.Barracks or Kind.Factory or Kind.Airfield &&
                    p.Ready(view.Tick) && Buildings.State(p.Health,p.Stats.Health)==Condition.Gutted)
                {
                    var origin=p.Opposite!=null ? Foundation(view,p.Area) : Point(view,p.Cell);
                    hearths.Add(origin+Vector3.Up*(p.Kind==Kind.HQ ? .47f : .31f));
                }
        }

        float weight=1-Mathf.SmoothStep(15,26,zoom);
        int count=0, clouds=plumes.VisibleInstanceCount;
        if (hearths.Count>0 && weight>0)
        {
            if (flames==null)
            {
                flames=landscape.GrainMaterial("res://RoofSmoke.gdshader");
                flames.SetShaderParameter("blaze",true);
                holder.AddChild(new MultiMeshInstance3D { Multimesh=fires, MaterialOverride=flames,
                    ExtraCullMargin=2, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
            }
            var mesh=Workshop.Get(zoom<5 ? "BurstInfantry0L1" : "BurstInfantry0L0");
            if (fires.Mesh!=mesh) fires.Mesh=mesh;
            flames.SetShaderParameter(RoofFlow,new Vector2((float)phase,weight));
            foreach (var at in hearths)
            {
                if (count==fires.InstanceCount) break;
                if (!camera.IsPositionInFrustum(at) && !camera.IsPositionInFrustum(at+Wind*5+Vector3.Up)) continue;
                VisibleMotion=true;
                fires.SetInstanceTransform(count++,new Transform3D(Basis.Identity,at));
                float seed=at.X*.732f+at.Z*.357f;
                if (clouds<plumes.InstanceCount)
                {
                    float glow=.34f+.055f*Mathf.Sin(11*(float)phase+seed);
                    plumes.SetInstanceTransform(clouds,new Transform3D(Basis.Identity,at+Vector3.Up*.19f));
                    plumes.SetInstanceCustomData(clouds++,new Color(seed,glow*weight,-2,0));
                }
                int layers=zoom<10 ? 9 : 6;
                for (int i=0;i<layers && clouds<plumes.InstanceCount;i++)
                {
                    float t=Mathf.PosMod((float)phase/6+seed+i/(float)layers,1);
                    float gust=Mathf.Sin(seed+2*(float)phase-8*t);
                    var center=at+Wind*(6*t*t)+new Vector3(.085f*gust,.2f+1.6f*t-.36f*t*t,.095f*gust*t);
                    float size=.35f+1.24f*t;
                    float alpha=weight*.94f*Mathf.SmoothStep(0,.1f,t)*(1-Mathf.SmoothStep(.38f,1,t));
                    plumes.SetInstanceTransform(clouds,new Transform3D(Basis.FromScale(new Vector3(size,size,1)),center));
                    plumes.SetInstanceCustomData(clouds++,new Color(Mathf.PosMod(seed+.173f*i,1),alpha,0,6*t));
                }
            }
        }
        fires.VisibleInstanceCount=count;
        plumes.VisibleInstanceCount=clouds;
    }

    private void UpdateRoofSmoke(BattleView view, FigureMesh.Quality quality)
    {
        roofs??=view.Map.Landscape.Sites(view.Map,GroundCover.Smoke).ToArray();
        if (roofs.Length==0) return;
        if (roofSmoke==null)
        {
            roofAsh = landscape.GrainMaterial("res://RoofSmoke.gdshader");
            var smoke = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = Workshop.Get("BurstInfantry0L0"),
                InstanceCount = roofs.Length, VisibleInstanceCount = 0
            };
            roofSmoke = new MultiMeshInstance3D
            {
                Multimesh = smoke,
                MaterialOverride = roofAsh, ExtraCullMargin = 1,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            System.GC.KeepAlive(smoke);
            holder.AddChild(roofSmoke);
            if (view.Map.TrenchVictory)
            {
                billows = [Workshop.Get("RoofPlume0"),Workshop.Get("RoofPlume1"),Workshop.Get("RoofPlume2")];
                plumeAsh = landscape.GrainMaterial("res://RoofPlume.gdshader");
                roofPlume = new MeshInstance3D
                {
                    // The shader carries the upper wisps beyond the still mesh.
                    MaterialOverride = plumeAsh, ExtraCullMargin = 1,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                };
                holder.AddChild(roofPlume);
                // Ambient dust is independent of the house and its occupants.
                // Draw it behind fire, signal effects and the tactical markers.
                hazeHulls = [Workshop.Get("VillageHaze0"),Workshop.Get("VillageHaze1"),Workshop.Get("VillageHaze2")];
                dustLight = landscape.GrainMaterial("res://VillageHaze.gdshader");
                dustLight.RenderPriority = -2;
                villageHaze = new MeshInstance3D
                {
                    MaterialOverride = dustLight,
                    Position = new(GardenRoof.X-1.65f,view.Map.Grade(GardenRoof.X-1.65f,GardenRoof.Y-.64f)+.72f,GardenRoof.Y-.64f),
                    Scale = new(7.7f,1.53f,3.83f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                };
                holder.AddChild(villageHaze);
            }
        }
        // The tall plume can project beyond the ground fog, so its source
        // must be in sight. It never enters the simulation's smoke list.
        var batch = roofSmoke.Multimesh;
        if (!ReferenceEquals(lastView,view))
        {
            int count = 0;
            burning = false;
            foreach (var cell in roofs)
            {
                if (!view.Houses.TryGetValue(cell,out int hp) || !view.Visible(cell)) continue;
                var stage = Buildings.State(hp,Buildings.HouseHealth);
                if (stage is not (Condition.Broken or Condition.Gutted)) continue;
                if (stage==Condition.Gutted && (cell!=GardenRoof || roofPlume==null)) continue;
                var eave = stage==Condition.Gutted ? .49f : .614f;
                var hearth = Point(view,cell)+new Vector3(.225f,eave,.197f).Rotated(Vector3.Up,HouseAngle(cell));
                if (cell==GardenRoof && roofPlume!=null)
                {
                    roofPlume.Position = hearth;
                    roofPlume.Rotation = new(0,Mathf.Atan2(.49f,1)-Mathf.Atan2(Wind.Z,Wind.X),0);
                    burning = true;
                }
                else batch.SetInstanceTransform(count++,new Transform3D(Basis.Identity,hearth));
            }
            batch.VisibleInstanceCount = count;
        }
        float weight = 1-Mathf.SmoothStep(11,15,camera.Size);
        roofSmoke.Visible = weight>0 && batch.VisibleInstanceCount>0;
        if (roofSmoke.Visible)
            roofAsh!.SetShaderParameter(RoofFlow,new Vector2((float)phase,weight));
        if (roofPlume!=null)
        {
            villageHaze!.Visible = weight>0;
            if (villageHaze.Visible)
            {
                if (villageHaze.Mesh!=hazeHulls[(int)quality]) villageHaze.Mesh = hazeHulls[(int)quality];
                dustLight!.SetShaderParameter(RoofFlow,new Vector2((float)phase,weight));
            }
            roofPlume.Visible = burning && weight>0;
            if (!roofPlume.Visible) return;
            if (roofPlume.Mesh!=billows[(int)quality]) roofPlume.Mesh = billows[(int)quality];
            plumeAsh!.SetShaderParameter(RoofFlow,new Vector2((float)phase,weight));
            if (camera.IsPositionInFrustum(roofPlume.Position)) VisibleMotion = true;
        }
    }
}
