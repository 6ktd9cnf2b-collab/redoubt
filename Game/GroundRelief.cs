using Godot;
using System.Collections.Generic;

internal sealed partial class Landscape
{
    internal const Mesh.ArrayFormat ScalarAttribute = (Mesh.ArrayFormat)((ulong)Mesh.ArrayCustomFormat.RFloat <<
        (int)Mesh.ArrayFormat.FormatCustom0Shift);

    private SubViewport relief = null!;
    private readonly List<(ArrayMesh Mesh,Rid Item)> reliefTiles=[];
    private int visibleTiles;
    private ShaderMaterial bakeRelief = null!;
    private (Transform3D, float, Vector2I, Viewport.Msaa) reliefProjection;
    private Transform3D? baked;
    private Vector2 reliefOffset;
    internal bool PanningRelief => baked!=null && reliefOffset!=Vector2.Zero;
    private int stillFrames;

    // Share the terrain meshes with an unlit canvas. Its single RGBA16F
    // target holds only static detail, at the same resolution as the scene.
    // The ordinary material still handles weather, puddles and all damage.
    private void BuildRelief(List<ArrayMesh> tiles)
    {
        relief = new SubViewport
        {
            Disable3D = true, UseHdr2D = true, TransparentBg = true, Size = new(2,2),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
        };
        Ground.AddChild(relief);
        bakeRelief = GrainMaterial("res://GroundRelief.gdshader");
        bakeRelief.SetShaderParameter("loam",soil.GetShaderParameter("loam"));
        bakeRelief.SetShaderParameter("soil_scan",soil.GetShaderParameter("soil_scan"));
        bakeRelief.SetShaderParameter("meadow_scan",soil.GetShaderParameter("meadow_scan"));
        foreach (var tile in tiles)
        {
            var sheet = new MeshInstance2D { Mesh = tile, Material = bakeRelief };
            relief.AddChild(sheet);
            // The vertex shader projects the mesh. Its XY bounds in world
            // units are unrelated to the part of the screen it covers.
            var item=sheet.GetCanvasItem();
            RenderingServer.CanvasItemSetCustomRect(item,true,new Rect2(0,0,1,1));
            reliefTiles.Add((tile,item));
        }
        soil.SetShaderParameter("relief",relief.GetTexture());
    }

    private void DropRelief()
    {
        stillFrames=0;
        if (baked==null) return;
        baked=null;
        soil.SetShaderParameter("reuse_relief",false);
    }

    // Orthographic translation is independent of depth. Always project
    // from the original capture to avoid accumulating subpixel errors.
    internal void PrepareRelief(Camera3D camera, Vector2I size, Viewport.Msaa msaa)
    {
        if (map.IsWinter) return;
        int settle = reduced ? 40 : 12;
        var pose=camera.GlobalTransform;
        var projection = (pose,camera.Size,size,msaa);
        if (horizon.Visible || msaa!=Viewport.Msaa.Disabled || !pose.IsFinite() ||
            !float.IsFinite(camera.Size) || camera.Size<=0 || size.X<2 || size.Y<2 ||
            (long)size.X*size.Y>10*1024*1024)
        {
            DropRelief();
            return;
        }
        if (reliefProjection!=projection)
        {
            if (baked is {} old && old.Basis==pose.Basis && reliefProjection.Item2==camera.Size &&
                reliefProjection.Item3==size)
            {
                var delta=old.Basis.Transposed()*(pose.Origin-old.Origin)/camera.Size;
                reliefOffset=new(delta.X*size.Y/size.X,-delta.Y);
                if (reliefOffset.IsFinite() && Mathf.Abs(reliefOffset.X)<1 && Mathf.Abs(reliefOffset.Y)<1)
                    soil.SetShaderParameter("relief_offset",reliefOffset);
                else DropRelief();
            }
            else DropRelief();
            stillFrames = 0;
            reliefProjection = projection;
        }
        if (baked==pose || ++stillFrames<settle) return;
        Bake(camera,size,false);
        baked=pose;
        reliefOffset=Vector2.Zero;
        soil.SetShaderParameter("relief_offset",reliefOffset);
        soil.SetShaderParameter("reuse_relief",true);
    }

    internal void ProjectOverview(Camera3D camera,Vector2I size,ShaderMaterial target)
    {
        DropRelief();
        Bake(camera,size,true);
        target.SetShaderParameter("surface",relief.GetTexture());
    }

    private void Bake(Camera3D camera,Vector2I size,bool overview)
    {
        bakeRelief.SetShaderParameter("overview",overview);
        relief.Size = size;
        var projection=camera.GetCameraProjection();
        var clip=projection*new Projection(camera.GetCameraTransform().AffineInverse());
        bakeRelief.SetShaderParameter("world_to_clip",clip);
        // The shader projects XYZ, so canvas culling by XY would be wrong.
        // Re-read the mesh bounds after damage and keep a one-pixel margin.
        // Set visibility on the retained commands before this single draw.
        bool cull=!overview && projection.IsOrthogonal();
        var transform=(Transform3D)clip;
        float right=1+2f/size.X, top=1+2f/size.Y;
        visibleTiles=0;
        foreach (var (mesh,item) in reliefTiles)
        {
            bool visible=true;
            if (cull)
            {
                var box=transform*mesh.GetAabb();
                visible=box.Position.X<=right && box.End.X>=-right &&
                    box.Position.Y<=top && box.End.Y>=-top;
            }
            RenderingServer.CanvasItemSetVisible(item,visible);
            if (visible) visibleTiles++;
        }
        bakeRelief.SetShaderParameter("pixels",new Vector2(size.X,size.Y));
        relief.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
}
