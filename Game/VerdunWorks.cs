using Godot;
using Redoubt;
using System.Collections.Generic;

internal sealed partial class Troops
{
    private readonly Dictionary<int,MeshInstance3D> forts=[];
    private readonly Dictionary<string,Mesh> fortModels=[];
    private ShaderMaterial? masonry;

    private Mesh FortModel(Verdun.Work work,FigureMesh.Quality quality,Condition state)
    {
        string ruin=state==Condition.Ruin ? "Ruin" : "";
        string name=$"Fort{Verdun.Names[work.Zone]}{ruin}L{(int)quality}";
        if (!fortModels.TryGetValue(name,out var mesh))
            fortModels[name]=mesh=Workshop.WithMaterial(name,masonry ??= Models.FieldMaterial());
        return mesh;
    }

    internal void CheckForts(BattleView view)
    {
        foreach (var quality in System.Enum.GetValues<FigureMesh.Quality>())
        {
            foreach (var owner in new Redoubt.Side?[]{Redoubt.Side.Blue,Redoubt.Side.Gold,null})
            {
                var control=(Redoubt.Side?[])view.Control.Clone();
                System.Array.Fill(control,owner);
                UpdateForts(view with { Control=control },quality);
                foreach (var work in Verdun.Forts)
                {
                    var node=forts[work.Zone];
                    if (owner is Redoubt.Side side ?
                        node.GetInstanceShaderParameter("ensign").AsInt32()!=(int)view.Map.Ensign(side) :
                        node.Mesh!=FortModel(work,quality,Condition.Ruin))
                        throw new System.Exception("Falsche Flagge am Werk");
                }
            }
        }
        UpdateForts(view,FigureMesh.Quality.Distant);
    }

    private void UpdateForts(BattleView view,FigureMesh.Quality quality)
    {
        foreach (var work in Verdun.Forts)
        {
            if (!forts.TryGetValue(work.Zone,out var node))
            {
                var cell=work.Center;
                float z=cell.Y+work.Offset;
                forts[work.Zone]=node=new MeshInstance3D
                {
                    Position=new(cell.X,view.Map.Grade(cell.X,z),z)
                };
                holder.AddChild(node);
            }
            var owner=view.Control[work.Zone];
            // The playable cut has occupied works from the start. The
            // flagless ruin also supplies a neutral silhouette for fixtures.
            var state=owner==null ? Condition.Ruin : work.Damage;
            var mesh=FortModel(work,quality,state);
            if (node.Mesh!=mesh)
            {
                node.Mesh=mesh;
                node.SetInstanceShaderParameter(Damage,(int)state*.19f);
            }
            if (owner is Redoubt.Side side && state!=Condition.Ruin)
            {
                node.SetInstanceShaderParameter("ensign",(int)view.Map.Ensign(side));
                float clock=(float)phase+work.Zone;
                node.SetInstanceShaderParameter(Drift,
                    new Vector3(clock*2.7f,clock*3.1f,.036f*Mathf.Sin(2.6f*clock)));
            }
        }
    }
}
