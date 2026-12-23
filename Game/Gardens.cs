using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    // Each run follows the boundary between two squares. Leave the path
    // beside the tree and the doorsteps free.
    private readonly Cell[] impacts=map.Landscape.Sites(map,GroundCover.Impact).ToArray();
    private readonly Cell[] yards=map.Landscape.Sites(map,GroundCover.Wall).ToArray();
    private readonly Motif? cart=map.Landscape.Active(map).FirstOrDefault(m=>m.Kind==GroundCover.Cartway);
    private readonly Motif[] lanes=map.Landscape.Active(map).Where(m=>m.Kind==GroundCover.Lane).ToArray();
    private (int Style,float X,float Z,bool AlongZ)[] GardenEdges=[];

    private void PrepareGardens()
    {
        (int Style,float X,float Z,bool AlongZ)[] plan=
        [
            (0,0,.5f,false),(1,1,.5f,false),(2,1.5f,0,true),(2,2,.5f,false),
            (0,3.5f,1,true),(1,3.5f,2,true),(3,4,2.5f,false),(1,5,2.5f,false),
            (2,5.5f,2,true),(0,5.5f,1,true),(2,6,1.5f,false),
            (3,8.5f,1,true),(1,9,1.5f,false),(2,9.5f,1,true)
        ];
        bool Allowed(Cell c) => map.Board.Contains(c) && !map.Board.Trenches.Contains(c)
            && !map.Zones.Any(z=>z.Contains(c)) && map.Terrain(c) is not ('p' or '=');
        GardenEdges=[..from yard in yards from e in plan
            let x=yard.X+e.X let z=yard.Y+e.Z
            where Allowed(new((int)x,(int)z)) && Allowed(new(Mathf.CeilToInt(x),Mathf.CeilToInt(z)))
            select (e.Style,x,z,e.AlongZ)];
    }

    private sealed record GardenPiece(Slot Slot, Transform3D Pose, Cell A, Cell B)
    {
        public bool Visible = true;
    }

    private readonly List<GardenPiece> gardenPieces = [], cropPieces=[];
    private HashSet<Cell> gardenSites = [], previousSites=[];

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
            if (!map.Board.Contains(cell) || map.Crater(cell) || map.Board.Trenches.Contains(cell) || map.Terrain(cell) is '=' or 'p') return;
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
        foreach (var yard in yards)
        {
            Collapse(yard.X+2.43f,yard.Y+1.32f,-.41f);
            Collapse(yard.X+6.28f,yard.Y+2.37f,.73f);
            Collapse(yard.X+7.62f,yard.Y+1.87f,-.9f);
            Collapse(yard.X+8.89f,yard.Y+1.03f,1.41f);
        }
        if (cart!=null)
        {
            var end=cart.Points[^1];
            Heap(1,end.X+1.29f,end.Y-3.77f,-.26f,1.24f);
            for (int i=0;i<28;i++)
            {
                float z=end.Y-6+Scatter(5.3f);
                Heap(2,CartRoad(z)+(i%2==0 ? .79f : -.81f)+Scatter(.17f),z,1.57f+Scatter(.83f),1+Scatter(.44f));
            }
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
            if (!map.Board.Contains(cell) || map.Terrain(cell)!='.' || segments.ContainsKey(cell) ||
                Math.Abs(p.X-CartRoad(p.Z))<1.12f) return;
            var basis = new Basis(Vector3.Up,angle).ScaledLocal(new(size,1,size));
            (grassy ? sod : loam).Add((new(basis,Surface(p)),Colors.White));
        }

        // Fractured sod lies along the lips. Smaller sprays of clay point
        // away from each impact, leaving intact strips of grass between them.
        foreach (var crater in impacts)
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
            var p = new Vector3(impacts[0].X-2.5f+scatter.NextSingle()*12.6f,0,impacts[0].Y-3.2f+scatter.NextSingle()*7.45f);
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
        if (gardenPieces.Count==0 && cropPieces.Count==0) return;
        gardenSites.Clear();
        void Observe(Piece p)
        {
            if (p.Kind.Mobile() || p.Kind.Airborne()) return;
            if (p.Opposite==null) gardenSites.Add(p.Cell);
            else gardenSites.UnionWith(p.Area.Cells());
        }
        foreach (var p in view.Own) Observe(p);
        foreach (var p in view.Contacts) Observe(p);
        gardenSites.UnionWith(view.Wrecks.Keys);
        gardenSites.UnionWith(view.Obstacles.Keys);
        gardenSites.UnionWith(view.ShellCraters);
        gardenSites.UnionWith(view.Breaches);
        foreach (var (cell,health) in view.Houses)
            if (health==0) gardenSites.Add(cell);
        if (previousSites.SetEquals(gardenSites)) return;
        (previousSites,gardenSites)=(gardenSites,previousSites);
        foreach (var piece in gardenPieces.Concat(cropPieces))
        {
            bool visible = !previousSites.Contains(piece.A) && !previousSites.Contains(piece.B);
            if (visible==piece.Visible) continue;
            piece.Slot.Set(piece.Pose,visible);
            piece.Visible=visible;
        }
    }
}
