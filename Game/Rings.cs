using Godot;
using Redoubt;

public partial class Main
{
    private static readonly Color UnitBlue = new("34b3fd"), SelectedBlue = new("3acaff");

    private void UpdateRings()
    {
        bool show = hud.Visible && !Inspecting;
        troops.UpdateRingFrame(1 / Pixels);
        foreach (var piece in view.Contacts)
            troops.UpdateRing(piece, Enemy, show);
        foreach (var piece in view.Own)
        {
            bool selected = session.Selection.Contains(piece.Id);
            bool alert = piece.Response is { Shell: true } ||
                selected && TrenchHover && SelectedAttacker(piece) && InTrenchRange(piece);
            bool unit = piece.Kind.Mobile();
            var color = unit ? (selected ? SelectedBlue : UnitBlue) : Ivory;
            if (unit && mapInk>0) color = color.Lerp(PrussianBlue,mapInk);
            troops.UpdateRing(piece, alert ? Enemy : color, show, selected, segmented:unit);
        }
    }
}

internal sealed partial class Troops
{
    private readonly ShaderMaterial ringMaterial = new() { Shader = GD.Load<Shader>("res://Ring.gdshader") };
    private readonly TorusMesh ringMesh = new() { Rings = 96, RingSegments = 10 };
    private readonly ShaderMaterial unitRingMaterial = new() { Shader = GD.Load<Shader>("res://UnitRing.gdshader") };
    private readonly PlaneMesh unitRingMesh = new() { Size = new(1.5f, 1.5f), SubdivideWidth = 23, SubdivideDepth = 23 };
    private static readonly StringName RingStyle = "ring_style", RingFrame = "ring_frame", PixelSize = "pixel_size";
    private float ringPixelSize;

    public void UpdateRingFrame(float pixelSize)
    {
        ringMaterial.SetShaderParameter(RingFrame, new Vector2(pixelSize, (float)phase));
        if (ringPixelSize != pixelSize)
        {
            unitRingMaterial.SetShaderParameter(PixelSize, pixelSize);
            ringPixelSize = pixelSize;
        }
    }

    public void UpdateRing(Piece piece, Color color, bool show, bool selected = false, bool segmented = false)
    {
        var model = figures[piece.Id];
        if (!show || !model.Root.Visible || piece.Garrisoned || !selected && !piece.Kind.GroundTroop())
        {
            model.Ring?.Hide();
            return;
        }
        if (model.Ring == null)
        {
            // Share the lifetime of the model, but keep the ring level when
            // a plane banks or a structure changes scale during construction.
            model.Ring = new MeshInstance3D
            {
                Mesh = segmented ? unitRingMesh : ringMesh, TopLevel = true, ExtraCullMargin = .6f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            model.Root.AddChild(model.Ring);
            if (piece.Opposite!=null)
                model.Ring.SetInstanceShaderParameter("footprint",2f);
        }
        var ring = model.Ring;
        if (!ring.Visible)
            ring.Show();
        if (ring.Position != model.Root.Position)
            ring.Position = model.Root.Position;
        var style = new Vector4(color.R, color.G, color.B, selected ? 1 : 0);
        if (model.RingStyle != style)
        {
            model.RingStyle = style;
            var linear = color.SrgbToLinear();
            ring.SetInstanceShaderParameter(RingStyle, new Vector4(linear.R, linear.G, linear.B, style.W));
        }
    }
}
