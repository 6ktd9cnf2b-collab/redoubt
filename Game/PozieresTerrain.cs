using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;
using Side = Redoubt.Side;

internal sealed partial class Troops
{
    private readonly Dictionary<Cell,MeshInstance3D> additions=[];
    private readonly Dictionary<string,Mesh> scenery=[];
    private ShaderMaterial? fieldFinish;

    private void UpdateVillage(BattleView view,FigureMesh.Quality quality)
    {
        if (view.Options.Passages)
        {
            var wire=PassageWork.Wire;
            Show(wire,view.Obstacles.ContainsKey(wire) ? meshes.Get(Kind.Wire,view.Side,quality,0) : null);
            Show(PassageWork.Wall,MeshFor(view.Obstacles.ContainsKey(PassageWork.Wall) ? "GardenWall" : "GardenGap"));
            Show(PassageWork.Link,MeshFor(view.Obstacles.ContainsKey(PassageWork.Link) ? "BuriedLink" : "OpenLink"));
        }
        foreach (var post in view.Facilities)
        {
            bool raised=post.Active && view.StandingHouse(post.Cell);
            Show(post.Cell,raised ? MeshFor("PostFlag") : null);
            if (raised && post.Side is Side owner)
                additions[post.Cell].SetInstanceShaderParameter("ensign",(int)view.Map.Ensign(owner));
        }

        Mesh MeshFor(string name)
        {
            string key=name+(int)quality;
            return scenery.TryGetValue(key,out var mesh) ? mesh :
                scenery[key]=Workshop.WithMaterial(key,fieldFinish ??= Models.FieldMaterial());
        }

        void Show(Cell at,Mesh? mesh)
        {
            if (mesh==null)
            {
                if (additions.Remove(at,out var previous)) previous.QueueFree();
                return;
            }
            if (!additions.TryGetValue(at,out var node))
            {
                additions[at]=node=new MeshInstance3D();
                holder.AddChild(node);
            }
            node.Position=Point(view,at);
            if (at==PassageWork.Wire) node.Rotation=Vector3.Up*Mathf.Pi/2;
            if (node.Mesh!=mesh) node.Mesh=mesh;
        }
    }
}
