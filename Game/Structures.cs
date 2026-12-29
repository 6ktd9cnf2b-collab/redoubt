using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;
using Side = Redoubt.Side;

internal sealed partial class Troops
{
    private static readonly StringName Damage = "damage";
    private readonly Dictionary<Cell, (MeshInstance3D Node, Condition Stage)> structures = [];
    private FigureMesh.Quality? previousQuality;

    private readonly List<(MeshInstance3D Node, Vector3 Velocity, float Floor, float Spin)> debris = [];
    private readonly Mesh plank = Workshop.Fragment("Splinter");
    private readonly Mesh brick = Workshop.Fragment("BrickChip");

    private static readonly StringName Subsidence = "subsidence";
    private readonly List<(MeshInstance3D Shell,float Time,bool Timber)> collapses=[];

    private void CollapseBuilding(MeshInstance3D standing,bool timber)
    {
        if (collapses.Count>=16 || standing.Mesh==null) return;
        var shell=new MeshInstance3D { Mesh=standing.Mesh, Transform=standing.GlobalTransform };
        holder.AddChild(shell);
        shell.SetInstanceShaderParameter(Subsidence,.001f);
        shell.SetInstanceShaderParameter(Damage,.73f);
        collapses.Add((shell,0,timber));
    }

    private void BreakApart(Vector3 origin, Condition state, bool timber, FigureMesh.Quality quality)
    {
        if (quality==FigureMesh.Quality.Distant && state!=Condition.Ruin) return;
        // The break travels from the nearest eave to the far corner.
        var start = new Vector3(.35f-.143f*(int)state, .632f-.081f*(int)state, .215f);
        int count = lightEffects || quality==FigureMesh.Quality.Distant ? 5 : 4+2*(int)state;
        for (int i = 0; i < count && debris.Count < 72; i++)
        {
            var direction = new Vector3(Mathf.Cos(i*2.4f),0,Mathf.Sin(i*2.4f));
            var part=Reuse(spareDebris,timber || i%3==0 ? plank : brick,origin+start+direction*.102f);
            part.Scale=Vector3.One*(.63f+.28f*(i%3));
            part.Rotation=direction*2.4f;
            var speed = direction*(.47f+.25f*Mathf.Sin(3.1f*i)) + Vector3.Up*(.24f+.19f*(i%5));
            debris.Add((part,speed,origin.Y+.035f,6f*Mathf.Cos(5*i)));
        }
    }

    private void Settle(float dt)
    {
        for (int i=collapses.Count-1;i>=0;i--)
        {
            var (shell,time,timber)=collapses[i];
            float next=time+dt/.74f;
            if (time<.54f && next>=.54f)
            {
                Emit(shell.Position+Vector3.Up*.14f,1.08f);
                BreakApart(shell.Position,Condition.Ruin,timber,FigureMesh.Detail(camera.Size));
            }
            if (next>=1)
            {
                shell.QueueFree();
                collapses.RemoveAt(i);
            }
            else
            {
                shell.SetInstanceShaderParameter(Subsidence,next);
                collapses[i]=(shell,next,timber);
            }
        }
        var gravity = 5.32f*Vector3.Down;
        for (int i = debris.Count-1; i >= 0; i--)
        {
            var (part,velocity,floor,spin) = debris[i];
            part.Position += dt*(velocity + .5f*dt*gravity);
            part.Rotation += new Vector3(.64f,1,-.28f)*spin*dt;
            if (part.Position.Y > floor)
                debris[i] = (part,velocity+gravity*dt,floor,spin);
            else
            {
                Recycle(part,spareDebris);
                debris.RemoveAt(i);
            }
        }
    }

    private static float HouseAngle(Cell cell) => -.064f + .043f*Buildings.Style(cell);

    private void UpdateBuildings(BattleView view, FigureMesh.Quality quality)
    {
        if (ReferenceEquals(view,lastView) && quality == previousQuality)
            return;
        previousQuality = quality;
        if (view.Options.Passages || view.Options.Facilities) UpdateVillage(view,quality);
        foreach (var cell in structures.Keys.Where(c =>
            !view.Houses.ContainsKey(c) && !view.Wrecks.ContainsKey(c)).ToArray())
        {
            structures[cell].Node.QueueFree();
            structures.Remove(cell);
        }
        foreach (var (cell,hp) in view.Houses)
            Show(cell, null, view.Side, Buildings.State(hp, Buildings.HouseHealth));
        foreach (var (cell,wreck) in view.Wrecks)
            Show(cell, wreck.Kind, wreck.Side, Condition.Ruin);

        void Show(Cell cell, Kind? type, Side side, Condition state)
        {
            int style = type == null ? Buildings.Style(cell) : 0;
            bool nimy=view.Map.IsNimy && type==null && (cell==Nimy.LockHouse || Nimy.Industrial(cell));
            if (nimy) style=cell==Nimy.LockHouse ? 0 : style==2 ? 2 : 1;
            bool open = type == null && state != Condition.Ruin && view.Occupant(cell) != null;
            var mesh = view.Map.IsVerdun && type==null && state==Condition.Ruin ?
                VillageRuin(cell,quality) : meshes.Get(type,side,quality,style,state,open,winter:view.Map.IsWinter,nimy:nimy);
            if (!structures.TryGetValue(cell,out var item))
            {
                var area = view.Map.Headquarters(side);
                var center = type==Kind.Factory ? Foundation(view,Footprint.Site(Kind.Factory,cell)) :
                    type==Kind.HQ && cell==area.Anchor ? Foundation(view,area) : Point(view,cell);
                item = (new MeshInstance3D { Position = center },state);
                holder.AddChild(item.Node);
            }
            if (item.Node.Mesh == mesh)
                return;
            if (state > item.Stage && view.Visible(cell))
            {
                if (state==Condition.Ruin) CollapseBuilding(item.Node,view.Map.IsWinter);
                Emit(item.Node.Position+Vector3.Up*.203f, state == Condition.Ruin ? .71f : .415f);
                BreakApart(item.Node.Position,state,view.Map.IsWinter,quality);
            }
            var node = item.Node;
            node.Mesh = mesh;
            node.Rotation = new(0,type == null ? HouseAngle(cell) : 0,0);
            node.SetInstanceShaderParameter(Damage,state == Condition.Ruin ? .73f : .25f*(float)state);
            structures[cell] = (node,state);
        }
    }
}
