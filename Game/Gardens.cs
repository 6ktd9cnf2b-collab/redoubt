using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    // Each run follows the boundary between two squares. Leave the path
    // beside the tree and the doorsteps free.
    private static readonly (int Style, float X, float Z, bool AlongZ)[] GardenEdges =
    [
        (0,34,20.5f,false), (1,35,20.5f,false), (2,35.5f,20,true),
        (2,36,20.5f,false),
        (0,37.5f,21,true), (1,37.5f,22,true),
        (3,38,22.5f,false), (1,39,22.5f,false),
        (2,39.5f,22,true), (0,39.5f,21,true), (2,40,21.5f,false),
        (3,42.5f,21,true), (1,43,21.5f,false), (2,43.5f,21,true)
    ];

    private sealed record GardenPiece(Slot Slot, Transform3D Pose, Cell A, Cell B)
    {
        public bool Visible = true;
    }

    private readonly List<GardenPiece> gardenPieces = [];
    private readonly HashSet<Cell> gardenSites = [];

    private void BuildGardens(Node3D root)
    {
        var material = Models.FieldMaterial();
        foreach (var group in GardenEdges.GroupBy(edge=>edge.Style))
        {
            var items = new List<(Transform3D,Color)>();
            foreach (var (_,x,z,alongZ) in group)
            {
                var axis = alongZ ? Vector3.Back : Vector3.Right;
                var at = Surface(new(x,0,z));
                float tilt = FloorAt(at+axis*.5f)-FloorAt(at-axis*.5f);
                var pose = new Basis(axis+Vector3.Up*tilt,Vector3.Up,axis.Cross(Vector3.Up));
                items.Add((new Transform3D(pose,at),Colors.White));
            }
            var slots = new Slot[items.Count];
            Place(root,$"Garden{group.Key}L",material,items,.02f,slots);
            for (int i=0;i<items.Count;i++)
            {
                var pose=items[i].Item1;
                var p=pose.Origin;
                gardenPieces.Add(new(slots[i],pose,new((int)p.X,(int)p.Z),
                    new(Mathf.CeilToInt(p.X),Mathf.CeilToInt(p.Z))));
            }
        }
    }

    private void BuildDebris(Node3D root, ShaderMaterial clay)
    {
        var rng = new Random(2307);
        var heaps = Enumerable.Range(0,3).Select(_=>new List<(Transform3D,Color)>()).ToArray();
        float Scatter(float radius) => (2*rng.NextSingle()-1)*radius;
        void Heap(int style, float x, float z, float yaw, float scale)
        {
            var cell = new Cell(Mathf.RoundToInt(x),Mathf.RoundToInt(z));
            if (map.Crater(cell) || map.Board.Trenches.Contains(cell) || map.Terrain(cell)=='=') return;
            var basis = new Basis(Vector3.Up,yaw).ScaledLocal(new(scale,1,scale));
            heaps[style].Add((new(basis,Surface(new(x,0,z))),Colors.White));
        }

        // A short apron on the fallen side. Lighter fragments travel further.
        foreach (var (style,x,z,alongZ) in GardenEdges)
        {
            float side = rng.Next(2)==0 ? -1 : 1;
            float angle = alongZ ? Mathf.Pi/2 : 0;
            for (int i=0;i<4;i++)
            {
                float across = i==0 ? side*.14f : Scatter(.52f);
                float along = Scatter(.43f);
                Heap(i==0 && style!=3 ? 0 : 2,x+(alongZ ? across : along),z+(alongZ ? along : across),
                    angle+Scatter(i==0 ? .4f : 2),.95f+Scatter(.32f));
            }
        }

        // Roof timbers and masonry spill out towards the garden gate.
        void Collapse(float x,float z,float yaw)
        {
            Heap(1,x,z,yaw,1.16f);
            Heap(0,x+.31f,z+.14f,yaw+1.3f,.93f);
            for (int i=0;i<9;i++)
                Heap(2,x+Scatter(.78f),z+Scatter(.61f),Scatter(3),1.18f+Scatter(.46f));
        }
        Collapse(36.43f,21.32f,-.41f);
        Collapse(40.28f,22.37f,.73f);
        Collapse(41.62f,21.87f,-.9f);
        Collapse(42.89f,21.03f,1.41f);
        Heap(1,46.29f,27.23f,-.26f,1.24f);
        for (int i=0;i<28;i++)
        {
            float z = 25+Scatter(5.3f);
            Heap(2,CartRoad(z)+(i%2==0 ? .79f : -.81f)+Scatter(.17f),z,1.57f+Scatter(.83f),1+Scatter(.44f));
        }

        for (int style=0;style<heaps.Length;style++)
            ScatterDebris(root,$"Debris{style}L",clay,heaps[style]);
    }

    private void BuildForefield(Node3D root, ShaderMaterial clay)
    {
        var scatter = new Random(231907);
        var sod = new List<(Transform3D,Color)>();
        var loam = new List<(Transform3D,Color)>();
        void Scatter(Vector3 p, float angle, float size, bool grassy)
        {
            var cell = new Cell(Mathf.RoundToInt(p.X),Mathf.RoundToInt(p.Z));
            if (map.Terrain(cell)!='.' || segments.ContainsKey(cell) ||
                Math.Abs(p.X-CartRoad(p.Z))<1.12f) return;
            var basis = new Basis(Vector3.Up,angle).ScaledLocal(new(size,1,size));
            (grassy ? sod : loam).Add((new(basis,Surface(p)),Colors.White));
        }

        // Fractured sod lies along the lips. Smaller sprays of clay point
        // away from each impact, leaving intact strips of grass between them.
        foreach (var crater in Somme.PozieresForefield)
        for (int i=0;i<26;i++)
        {
            float angle = 2.4f*i+scatter.NextSingle()*.61f;
            var radial = new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
            float distance = .82f+1.23f*scatter.NextSingle();
            var at = new Vector3(crater.X,0,crater.Y)+radial*distance;
            Scatter(at,angle+(i%3==0 ? Mathf.Pi/2 : 0),.55f+scatter.NextSingle()*.53f,i%3==0);
        }
        for (int i=0;i<67;i++)
        {
            var p = new Vector3(31.5f+scatter.NextSingle()*12.6f,0,23.8f+scatter.NextSingle()*7.45f);
            Scatter(p,.62f+scatter.NextSingle()*1.23f,.48f+.55f*scatter.NextSingle(),i%3!=0);
        }
        ScatterDebris(root,"Spoil0L",clay,sod);
        ScatterDebris(root,"Spoil1L",clay,loam);
    }

    private void ScatterDebris(Node3D root,string prefix,ShaderMaterial clay,List<(Transform3D,Color)> items)
    {
        var slots = new Slot[items.Count];
        Place(root,prefix,clay,items,.52f,slots);
        for (int i=0;i<items.Count;i++)
        {
            var pose = items[i].Item1;
            var cell = new Cell(Mathf.RoundToInt(pose.Origin.X),Mathf.RoundToInt(pose.Origin.Z));
            gardenPieces.Add(new(slots[i],pose,cell,cell));
        }
    }

    // Only observed construction and the current crater map displace a run.
    // Re-use its slot on restart or after demolition.
    private void UpdateGardens(BattleView view)
    {
        if (gardenPieces.Count==0) return;
        gardenSites.Clear();
        void Observe(Piece p)
        {
            if (p.Kind.Mobile() || p.Kind.Airborne()) return;
            if (p.Opposite==null) gardenSites.Add(p.Cell);
            else gardenSites.UnionWith(p.Area.Cells());
        }
        foreach (var p in view.Own) Observe(p);
        foreach (var p in view.Contacts) Observe(p);
        bool Clear(Cell cell) => !gardenSites.Contains(cell) && !view.ShellCraters.Contains(cell)
            && !view.Wrecks.ContainsKey(cell);
        foreach (var piece in gardenPieces)
        {
            bool visible = Clear(piece.A) && Clear(piece.B);
            if (visible==piece.Visible) continue;
            piece.Slot.Set(piece.Pose,visible);
            piece.Visible=visible;
        }
    }
}
