using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

internal sealed partial class Landscape
{
    internal void CheckHinterland()
    {
        var nodes=outskirts.GetChildren();
        if (nodes.OfType<MeshInstance3D>().Count()!=4 ||
            nodes.OfType<GeometryInstance3D>().Any(g=>g.CastShadow!=GeometryInstance3D.ShadowCastingSetting.Off))
            throw new Exception("Randstreifen fehlen oder werfen Schatten");
        int plants=0;
        foreach (var group in nodes.OfType<MultiMeshInstance3D>())
        {
            var batch=group.Multimesh;
            for (int i=0;i<batch.InstanceCount;i++)
            {
                var p=batch.GetInstanceTransform(i).Origin;
                if (map.Board.Contains(new(Mathf.RoundToInt(p.X),Mathf.RoundToInt(p.Z))))
                    throw new Exception($"Hinterlandbaum im Spielfeld bei {p}");
                plants++;
            }
        }
        if (plants==0) throw new Exception("Hinterland ohne Bewuchs");
    }

    internal byte[] GroundMarks() => marks.GetData();
    internal Transform3D[] Trees() => scenery.Where(s=>s.Prefix.StartsWith("Tree",StringComparison.Ordinal))
        .SelectMany(s=>s.Batches).SelectMany(b=>Enumerable.Range(0,b.InstanceCount).Select(b.GetInstanceTransform)).ToArray();
}

public partial class Main
{
    private void CheckHiddenMovement(Cell target)
    {
        var enemy=Player.Other();
        var trees=landscape.Trees();
        (byte[] Ground,object[] Effects) Run(bool march)
        {
            var effects=new System.Collections.Generic.List<object>();
            var match=Redoubt.Practice.Create(Location,1916);
            var runner=match.Observe(enemy).Own.First(p=>p.Kind==Kind.Infantry);
            if (march && match.Command(enemy,[runner.Id],target) is string error)
                throw new Exception($"Verdeckter Marsch abgelehnt · {error}");
            var before=match.Observe(Player);
            troops.Reset();
            landscape.Update(before);
            for (int i=0;i<24;i++)
            {
                match.Advance();
                var seen=match.Observe(Player);
                landscape.Update(seen,before);
                troops.Update(seen,false,0,10);
                // Both headquarters are public even at the start of a battle.
                effects.AddRange(troops.EffectPoses());
                if (seen.Contacts.Any(p=>p.Kind!=Kind.HQ) || !troops.OnlyObserved(seen))
                    throw new Exception($"Unerwartete Figur in Schritt {seen.Tick} · {seen.Contacts.Length} Kontakte");
                before=seen;
            }
            if (march && match.Observe(enemy).Own.Single(p=>p.Id==runner.Id).Cell==runner.Cell)
                throw new Exception("Verdeckter Trupp hat sich nicht bewegt");
            return (landscape.GroundMarks(),effects.ToArray());
        }
        // Friendly platoons can leave tracks as they form up in both runs.
        var still=Run(false);
        var moved=Run(true);
        if (trees.Length==0 || !still.Ground.SequenceEqual(moved.Ground) ||
            !still.Effects.SequenceEqual(moved.Effects) || !trees.SequenceEqual(landscape.Trees()))
            throw new Exception("Verdeckter Marsch verändert Bewuchs oder Bodenspuren");
    }

    internal async Task CheckBorders(string key,Cell centre)
    {
        Resume();
        if (Player==Side.Gold) RotateMap(Mathf.Pi);
        var b=Location.Board;
        landscape.CheckHinterland();
        camera.Size=10;
        foreach (var (edge,normal) in new (Cell,Vector3)[] {
            (new(0,b.Height/2),Vector3.Left),(new(b.Width-1,b.Height/2),Vector3.Right),
            (new(b.Width/2,0),Vector3.Forward),(new(b.Width/2,b.Height-1),Vector3.Back) })
        {
            Center(edge);
            cursor=MiniMap.Position+MiniMap.Size*new Vector2((edge.X+.5f)/b.Width,(edge.Y+.5f)/b.Height);
            var outside=focus+normal*3;
            outside.Y=landscape.FloorAt(outside);
            if (MiniCell()!=edge || Pick(Screen(edge))!=edge || b.Contains(Pick(camera.UnprojectPosition(outside))))
                throw new Exception($"Falsche Feldgrenze bei {edge}");
        }
        Center(centre);
        var start=focus;
        cursor=GetViewport().GetVisibleRect().Size*new Vector2(.999f,.5f);
        RearmEdge();
        for (int i=0;i<16;i++) ScrollEdge(.05f);
        StopEdge();
        if ((focus-start).Dot(RightAxis)<1) throw new Exception("Randscrollen ohne Bewegung");
        camera.Size=overview;
        Aim();
        if (Math.Abs(focus.X-(b.Width-1)*.5f)>.001 || Math.Abs(focus.Z-(b.Height-1)*.5f)>.001)
            throw new Exception("Übersicht verschoben");
        if (key=="Serre")
        {
            landscape.CheckFittings();
            landscape.CheckGrass();
            foreach (var at in new Cell[]{new(17,17),new(28,18),centre})
            {
                Center(at);
                for (int i=0;i<=64;i++)
                {
                    RotateMap(Mathf.Tau/64);
                    camera.Size=10-8*Mathf.Cos(Mathf.Tau*i/64);
                    Aim();
                    _Process(0);
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    if (Pick(Screen(at))!=at) throw new Exception($"Zielversatz bei Drehung über {at}");
                }
            }
            CheckHiddenMovement(centre);
        }
        CheckBuildingFlags(session.View with { Own=[], Contacts=[] },Player);
        GD.Print($"GEBÄUDEFLAGGEN OK · {key} {Player}");
        GD.Print($"RAND OK {key} {Player}");
    }
}
