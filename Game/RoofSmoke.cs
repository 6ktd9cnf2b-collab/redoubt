using Godot;
using Redoubt;

internal sealed partial class Troops
{
    // Scenery on the village map. Only these three already damaged roofs
    // smoulder. Neither an occupant nor a hidden shot can start a fire.
    private static readonly Cell GardenRoof = new(41,21);
    private static readonly Cell[] SmoulderingRoofs = [new(34,5),new(27,14),GardenRoof];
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

    private void UpdateRoofSmoke(BattleView view, FigureMesh.Quality quality)
    {
        if (view.Map!=Somme.Pozieres && view.Map!=Somme.TrenchMaps[1]) return;
        if (roofSmoke==null)
        {
            roofAsh = landscape.GrainMaterial("res://RoofSmoke.gdshader");
            roofSmoke = new MultiMeshInstance3D
            {
                Multimesh = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh = Workshop.Get("BurstInfantry0L0"),
                    InstanceCount = SmoulderingRoofs.Length, VisibleInstanceCount = 0
                },
                MaterialOverride = roofAsh, ExtraCullMargin = 1,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            holder.AddChild(roofSmoke);
            if (view.Map==Somme.TrenchMaps[1])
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
                    Position = new(39.35f,view.Map.Grade(39.35f,20.36f)+.72f,20.36f),
                    Scale = new(7.7f,1.53f,3.83f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                };
                holder.AddChild(villageHaze);
            }
        }
        // The tall plume can project beyond the ground fog, so its source
        // must be in sight. It never enters the simulation's smoke list.
        var batch = roofSmoke.Multimesh;
        if (!ReferenceEquals(lastBuildings,view))
        {
            int count = 0;
            burning = false;
            foreach (var cell in SmoulderingRoofs)
            {
                if (!view.Houses.TryGetValue(cell,out int hp) || !view.Visible(cell)) continue;
                var stage = Buildings.State(hp,Buildings.HouseHealth);
                if (stage is not (Condition.Broken or Condition.Gutted)) continue;
                var eave = stage==Condition.Gutted ? .49f : .614f;
                var hearth = Point(view,cell)+new Vector3(.225f,eave,.197f).Rotated(Vector3.Up,HouseAngle(cell));
                if (cell==GardenRoof && roofPlume!=null)
                {
                    roofPlume.Position = hearth;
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
