using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Troops
{
    // One draw per kind. Keep slots packed even when a later hit clears
    // an old site. Only the replacement and the vacated slot can move.
    private sealed class Scatter(Node3D root,string prefix,int capacity)
    {
        private readonly Mesh[] levels=[..Enumerable.Range(0,3).Select(i=>Workshop.Fragment(prefix+i))];
        private readonly List<Cell> order=[];
        private readonly Dictionary<Cell,int> slots=[];
        private MultiMesh? batch;
        internal int Count => order.Count;

        internal void Detail(FigureMesh.Quality quality)
        {
            if (batch!=null && batch.Mesh!=levels[(int)quality]) batch.Mesh=levels[(int)quality];
        }

        internal void Add(Cell cell,Transform3D transform)
        {
            if (batch==null)
            {
                batch=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh=levels[0],InstanceCount=capacity,VisibleInstanceCount=0 };
                root.AddChild(new MultiMeshInstance3D { Multimesh=batch,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
            }
            slots.Add(cell,Count);
            batch.SetInstanceTransform(Count,transform);
            order.Add(cell);
            batch.VisibleInstanceCount=Count;
        }

        internal void Remove(Cell cell)
        {
            if (!slots.Remove(cell,out int index)) return;
            int last=Count-1;
            if (index!=last)
            {
                slots[order[last]]=index;
                order[index]=order[last];
                batch!.SetInstanceTransform(index,batch.GetInstanceTransform(last));
            }
            order.RemoveAt(last);
            batch!.VisibleInstanceCount=Count;
        }

        internal void Clear()
        {
            slots.Clear();
            order.Clear();
            if (batch!=null) batch.VisibleInstanceCount=0;
        }
    }

    private const int RegionLimit=4;
    private readonly Dictionary<(int,int),List<Cell>> remains=[];
    private Scatter? carriages, packs;
    internal int Remnants => (carriages?.Count ?? 0)+(packs?.Count ?? 0);

    private void ClearRemnants()
    {
        remains.Clear();
        carriages?.Clear();
        packs?.Clear();
    }

    private void ClearSite(Cell at)
    {
        if (!remains.TryGetValue((at.X/8,at.Y/8),out var sites) || !sites.Remove(at)) return;
        carriages?.Remove(at);
        packs?.Remove(at);
    }

    private void LeaveKit(BattleView view,Impact hit)
    {
        var at=hit.At;
        // A static pack would stay suspended above a turned or broken deck.
        if (view.Map.IsNimy && Nimy.Crossing(at)>=0) return;
        if (!hit.Destroyed || hit.Loss==null || !hit.Kind.Artillery() && !hit.Kind.GroundTroop() ||
            view.Board.Trenches.Contains(at) || view.Houses.ContainsKey(at) || view.Wrecks.ContainsKey(at)) return;
        var region=(at.X/8,at.Y/8);
        if (!remains.TryGetValue(region,out var sites)) remains.Add(region,sites=[]);
        ClearSite(at);
        if (sites.Count==RegionLimit) ClearSite(sites[0]);
        sites.Add(at);
        int capacity=((view.Board.Width+7)/8)*((view.Board.Height+7)/8)*RegionLimit;
        var layer=hit.Kind.Artillery() ? carriages??=new(holder,"SpentCarriage",capacity)
            : packs??=new(holder,"LostKit",capacity);
        var position=Point(view,at);
        position.Y=landscape.FloorAt(position)+.008f;
        layer.Add(at,new(new Basis(Vector3.Up,at.X*1.71f+at.Y*.57f),position));
    }
}
