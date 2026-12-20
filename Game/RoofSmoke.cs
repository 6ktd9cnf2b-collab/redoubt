using Godot;
using Redoubt;

internal sealed partial class Troops
{
    // Scenery on the village map. Only these three already damaged roofs
    // smoulder. Neither an occupant nor a hidden shot can start a fire.
    private static readonly Cell[] SmoulderingRoofs = [new(34,5),new(27,14),new(41,21)];
    private static readonly StringName RoofFlow = "flow";
    private MultiMeshInstance3D? roofSmoke;
    private ShaderMaterial? roofAsh;

    private void UpdateRoofSmoke(BattleView view)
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
        }
        // The tall plume can project beyond the ground fog, so its source
        // must be in sight. It never enters the simulation's smoke list.
        var batch = roofSmoke.Multimesh;
        if (!ReferenceEquals(lastBuildings,view))
        {
            int count = 0;
            foreach (var cell in SmoulderingRoofs)
            {
                if (!view.Houses.TryGetValue(cell,out int hp) || !view.Visible(cell)) continue;
                var stage = Buildings.State(hp,Buildings.HouseHealth);
                if (stage is not (Condition.Broken or Condition.Gutted)) continue;
                var eave = stage==Condition.Gutted ? .49f : .614f;
                var hearth = Point(view,cell)+new Vector3(.225f,eave,.197f).Rotated(Vector3.Up,HouseAngle(cell));
                batch.SetInstanceTransform(count++,new Transform3D(Basis.Identity,hearth));
            }
            batch.VisibleInstanceCount = count;
        }
        float weight = 1-Mathf.SmoothStep(11,15,camera.Size);
        roofSmoke.Visible = weight>0 && batch.VisibleInstanceCount>0;
        if (roofSmoke.Visible)
            roofAsh!.SetShaderParameter(RoofFlow,new Vector2((float)phase,weight));
    }
}
