using Godot;
using System.Linq;

public partial class Main
{
    // Keep the window camera and its projection for input, the HUD and sound.
    // The second camera shares the world and renders only the exposed pixels.
    private SubViewport? fieldViewport;
    private Rect2I fieldRect;
    private bool fullFrame;
    private Overview? backdrop;
    private int? testScale;
    internal int DisplayFps { get; init; }

    private void SetupField(string[] args)
    {
        var window = GetWindow();
        // The optional renderer probes and the empty HUD comparison
        // require the original, single viewport.
        bool enabled = !window.Disable3D && !args.Any(arg => arg is "--vollbild-3d" or
            "--scissor" or "--kompakt-ao" or "--join-outlines" or "--canvas-profile" ||
            arg.StartsWith("--canvas="));
        if (!enabled)
        {
            void PrepareRelief() => landscape.PrepareRelief(camera,window.Size,window.Msaa3D);
            RenderingServer.FramePreDraw += PrepareRelief;
            TreeExiting += () => RenderingServer.FramePreDraw -= PrepareRelief;
            return;
        }

        var field = new SubViewport
        {
            Size = new(2,2), GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
        };
        var lens = new Camera3D { Projection = camera.Projection };
        field.AddChild(lens);
        AddChild(field);
        fieldViewport = field;
        int fps=DisplayFps!=0 ? DisplayFps : Engine.MaxFps;
        var quality=new FieldQuality();
        bool adaptive=fps is 30 or 40 or 60 && !args.Any(arg=>arg is "--nativ-3d" or "--feldtest" or "--alles-3d"
            || arg.StartsWith("--ohne="));
        var sun=GetChildren().OfType<DirectionalLight3D>().Single();
        float shadow=1;
        if (adaptive) RenderingServer.ViewportSetMeasureRenderTime(field.GetViewportRid(),true);
        // Changing the filter after adding a draw command queues a redraw,
        // which would clear the texture on the next frame.
        var picture = new Node2D { TextureFilter = CanvasItem.TextureFilterEnum.Linear };
        AddChild(picture);
        var texture = field.GetTexture();
        if (Location.IsVerdun && !args.Contains("--alles-3d"))
            backdrop = new Overview(landscape,field,lens,picture);
        var item = picture.GetCanvasItem();
        Vector2I previous = default;
        void Prepare()
        {
            var size = window.Size;
            bool scaled=adaptive || testScale!=null || window.Scaling3DScale!=1;
            var rect = size==previous ? FieldPixels(window,size,scaled) : default;
            previous = size;
            if (rect.HasArea() && fieldRect.HasArea() && adaptive && testScale==null)
                quality.Measure(RenderingServer.ViewportGetMeasuredRenderTimeGpu(field.GetViewportRid()),
                    fps,camera.GlobalBasis!=lens.GlobalBasis || lens.Size!=camera.Size/size.Y*rect.Size.Y,
                    backdrop?.Active==true);
            int level=testScale ?? quality.Scale;
            bool reduced=testScale!=null ? level<FieldQuality.Native : quality.Reduced;
            landscape.ReduceDistance(reduced && rect.HasArea(),camera.Size);
            // Only the reduced, wide view drops the distant shadow pass.
            // Fade before switching it off. Contact shading stays live.
            float opacity=reduced && rect.HasArea() ? 1-Mathf.SmoothStep(70,Overview.MinimumSpan,camera.Size) : 1;
            if (opacity!=shadow)
            {
                if ((opacity==0)!=(shadow==0)) sun.ShadowEnabled=opacity>0;
                sun.ShadowOpacity=shadow=opacity;
            }
            bool resize=false;
            if (rect.HasArea())
            {
                float scale=Mathf.Min(window.Scaling3DScale,level/(float)FieldQuality.Native);
                // Godot floors the logical canvas size. Match the aspect
                // used by UnprojectPosition, even on a fractional Retina scale.
                int width=Mathf.RoundToInt(rect.Size.X*scale);
                var aspect=window.GetVisibleRect().Size.Aspect();
                var pixels=scaled ? new Vector2I(width,Mathf.RoundToInt(width*rect.Size.Y/(aspect*size.Y))) : rect.Size;
                resize=field.Size!=pixels;
                if (resize) field.Size=pixels;
            }
            if (rect!=fieldRect || resize)
            {
                fieldRect = rect;
                RenderingServer.CanvasItemClear(item);
                window.Disable3D = rect.HasArea();
                if (rect.HasArea())
                {
                    field.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
                    // Set the canvas command here. QueueRedraw would leave
                    // the previous frame on screen for one more draw.
                    var transform = window.GetFinalTransform()*picture.GetGlobalTransformWithCanvas();
                    RenderingServer.CanvasItemAddTextureRect(item,transform.AffineInverse()*(Rect2)rect,texture.GetRid());
                }
                else field.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
                UpdateGroundArea();
            }
            var msaa = window.Msaa3D;
            if (!rect.HasArea())
            {
                backdrop?.Reset();
                landscape.PrepareRelief(camera,size,msaa);
                return;
            }
            if (field.Msaa3D!=msaa) field.Msaa3D = msaa;
            if (field.ScreenSpaceAA!=window.ScreenSpaceAA) field.ScreenSpaceAA = window.ScreenSpaceAA;
            // Orthographic Size is the vertical span. Translate along the
            // camera axes by the offset between the two pixel centres.
            float pixel = camera.Size / size.Y;
            Vector2 shift = (Vector2)rect.Position + ((Vector2)rect.Size - size)*.5f;
            var pose = camera.GlobalTransform.TranslatedLocal(new(shift.X*pixel,-shift.Y*pixel,0));
            if (pose!=lens.GlobalTransform)
            {
                lens.GlobalTransform = pose;
                lens.ForceUpdateTransform();
            }
            float span = pixel*rect.Size.Y;
            if (lens.Size!=span || lens.Near!=camera.Near || lens.Far!=camera.Far)
                lens.SetOrthogonal(span,camera.Near,camera.Far);
            bool compositing=backdrop?.Active==true;
            if (backdrop!=null && backdrop.Prepare(view,troops,!reduced && camera.Size>=Overview.MinimumSpan &&
                saturation==0 && view.Weather==Redoubt.Conditions.Clear))
            {
                if (!compositing && backdrop.Active) quality.BeginComposite();
                return;
            }
            landscape.PrepareRelief(lens,field.Size,msaa);
        }

        RenderingServer.FramePreDraw += Prepare;
        TreeExiting += () =>
        {
            RenderingServer.FramePreDraw -= Prepare;
            if (fieldRect.HasArea()) window.Disable3D = false;
        };
    }

    private Rect2I FieldPixels(Window window, Vector2I size,bool scaled)
    {
        if (fullFrame || Stopped || Tactical || Inspecting || !header.IsVisibleInTree() ||
            !orders.IsVisibleInTree() || !groups.IsVisibleInTree() || window.UseXR ||
            window.DebugDraw!=Viewport.DebugDrawEnum.Disabled ||
            size.X<2 || size.Y<2 || !scaled && camera.Size<5) return default;
        var transform = window.GetFinalTransform()*hud.GetGlobalTransformWithCanvas();
        // Preserve the SSAO neighbourhood and the longest FXAA edge search.
        // Fixed zoom bands avoid resizing render buffers on each zoom frame.
        float span = camera.Size>=20 ? 20 : camera.Size>=10 ? 10 : 5;
        int guard = scaled ? 48 : 21 + Mathf.CeilToInt(OcclusionRadius*size.Y/span);
        var area = (transform*RenderArea).Grow(guard);
        // Keep the four-pixel SSAO grid and its five rotation patterns aligned.
        var start = (Vector2I)(area.Position/20).Floor()*20;
        var end = (Vector2I)(area.End/4).Ceil()*4;
        var rect = new Rect2I(start,end-start).Intersection(new Rect2I(default,size));
        if (scaled && rect.Size.X>=24 && rect.Size.Y>=24) return rect;
        return rect.Size==size || rect.Size.X<2 || rect.Size.Y<2 ? default : rect;
    }
}
