using Godot;
using Redoubt;
using System;
using System.Collections.Generic;

internal sealed partial class Landscape
{
    // One world-space strip per side overlaps the last row of the dense
    // terrain. Neither the extra slopes nor their plants enter the height
    // field used for picking, the tactical map, or the simulation.
    private readonly Node3D outskirts=new();
    private ShaderMaterial? distantSoil;

    internal void BackgroundFog(Godot.Environment sky)
    {
        if (canal!=null) canal.Sky=sky;
        distantSoil?.SetShaderParameter("mist",sky.FogLightColor);
        distantSoil?.SetShaderParameter("fog_depth",new Vector4(sky.FogDepthBegin,sky.FogDepthEnd,
            sky.FogDepthCurve,sky.FogDensity));
    }

    internal void BackgroundEye(Vector3 eye) => distantSoil?.SetShaderParameter("eye",eye);

    private void BuildHinterland(Node3D root)
    {
        root.AddChild(outskirts);
        if (map.Landscape==Scenery.Empty) return;
        var board=map.Board;
        var centre=new Vector3((board.Width-1)*.5f,0,(board.Height-1)*.5f);
        var surface=distantSoil=new ShaderMaterial { Shader=GD.Load<Shader>("res://Hinterland.gdshader") };
        surface.SetShaderParameter("extent",new Vector2(board.Width,board.Height));
        surface.SetShaderParameter("soil",Workshop.Bake(map.IsWinter ? "Drift" : "CutSod"));
        surface.SetShaderParameter("winter",map.IsWinter);
        surface.SetShaderParameter("scarred",map.IsVerdun);
        if (map.IsNimy)
        {
            var lines=new Vector3(Nimy.CanalY,Nimy.RailX+.5f,Nimy.RoadX+.5f);
            surface.SetShaderParameter("nimy",lines);
            soil.SetShaderParameter("nimy",lines);
        }
        BindHeights(surface);
        var strip=Workshop.WithMaterial("Hinterland",surface);
        var random=new Random(19160701);
        List<(Transform3D,Color)> plants=[];
        foreach (var normal in new[]{Vector3.Back,Vector3.Right,Vector3.Forward,Vector3.Left})
        {
            var tangent=Vector3.Up.Cross(normal);
            float length=(normal.Z==0 ? board.Height : board.Width)+9;
            float radius=(normal.Z==0 ? board.Width : board.Height)*.5f;
            const float reach=112;
            var basis=new Basis(tangent*length,Vector3.Up,normal*reach);
            var slope=new MeshInstance3D
            {
                Mesh=strip,Transform=new(basis,centre+normal*(radius+4.5f)),
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                // The shader widens the far end of each strip to meet the
                // neighbouring corners, and lifts it to the outermost grade.
                CustomAabb=new(new(-.5f-reach/length,low-2,0),new(1+2*reach/length,high-low+4,1))
            };
            outskirts.AddChild(slope);
            // Leave broad clearings between irregular groups. An even row
            // of conifers can look like a second boundary in the snow.
            for (float along=6;along<length-5;along+=5+random.NextSingle()*13)
            {
                int count=random.Next(2,map.IsWinter ? 15 : map.IsVerdun ? 4 : 8);
                float depth=2.2f+1.7f*random.NextSingle();
                for (int i=0;i<count;i++)
                {
                    float distance=Mathf.Clamp(depth+1.8f*(random.NextSingle()-.5f),1.85f,4.24f);
                    float offset=.44f*(i-count*.5f)+random.NextSingle()-.5f;
                    var at=centre+tangent*(along-length*.5f+offset)+normal*(radius+distance);
                    // Leave the continuation of roads open.
                    var foot=at-normal*distance;
                    var cell=new Cell(Math.Clamp(Mathf.RoundToInt(foot.X),0,board.Width-1),
                        Math.Clamp(Mathf.RoundToInt(foot.Z),0,board.Height-1));
                    if (map.Terrain(cell) is 'p' or '=' or 'g' or 'W') continue;
                    float size=.36f+.53f*random.NextSingle();
                    var pose=new Basis(Vector3.Up,random.NextSingle()*Mathf.Tau).ScaledLocal(Vector3.One*size);
                    plants.Add((new(pose,Surface(at,-.02f)),new Color(.44f,.48f,.49f)));
                }
            }
        }
        var finish=new StandardMaterial3D { VertexColorUseAsAlbedo=true,Roughness=1,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled };
        string tree=map.IsWinter ? "FirL0" : map.IsVerdun ? "Tree13L0" : map.IsNimy ? "Tree14L0" : "Tree12L0";
        Batch(outskirts,plants,Workshop.WithMaterial(tree,finish),false,region:24);
        // The two cached exposures already contain the entire background.
        // No unit or shell can change it while the camera is stationary.
        if (map.IsVerdun)
            foreach (var node in outskirts.GetChildren())
                if (node is GeometryInstance3D geometry) geometry.Layers=Overview.StaticLayers;
    }
}
