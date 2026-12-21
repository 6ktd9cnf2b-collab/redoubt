using Godot;
using Redoubt;

public partial class Main
{
    // Keep input in viewport pixels and zoom in log space. An equal number
    // of wheel steps in each direction returns to the same scale.
    private Vector2 pendingPan, zoomAnchor;
    private bool trackpad;
    private float ScrollScale => Mathf.SmoothStep(2, 24, camera.Size);
    private float? desiredZoom;
    private readonly record struct CameraTrip(Vector3 From, Vector3 To, float Size);
    private CameraTrip? trip;
    private float tripTime;
    private bool edgeActive, followScreenTop;
    private Vector2 edgeSpeed;

    internal bool CameraShake { get; init; } = true;
    private Vector2 shakePixels;

    // Displace a fresh projection, never the map pivot. Simultaneous hits
    // share one bounded impulse. Only use effects known to this player.
    internal static Vector2 Shock(BattleView seen,Vector3 centre,float span,float fraction)
    {
        float gain=0;
        Vector2 impulse=default;
        foreach (var hit in seen.Explosions)
        {
            if (hit.Kind is not (Kind.Heavy or Kind.Field)) continue;
            float age=hit.Age(seen.Tick)+fraction;
            if (age<0 || age>=.38f) continue;
            float dx=hit.At.X-centre.X, dz=hit.At.Y-centre.Z;
            float weight=(hit.Kind==Kind.Heavy ? 2.8f : 1.65f) *
                (1-Mathf.SmoothStep(1,Mathf.Min(8,span*.68f+1),Mathf.Sqrt(dx*dx+dz*dz))) *
                (1-Mathf.SmoothStep(10,24,span)) * Mathf.Pow(1-age/.38f,2);
            if (weight<=gain || !seen.Visible(hit.At)) continue;
            gain=weight;
            impulse=new Vector2(.51f*Mathf.Sin(53*age+hit.Id),Mathf.Cos(68*age))*gain;
        }
        return impulse;
    }

    private void UpdateShock()
    {
        var offset=CameraShake && !Stopped && !Tactical && drag==null && lineDrag==null
            ? Shock(view,focus,camera.Size,(float)elapsed) : Vector2.Zero;
        if (offset==shakePixels) return;
        shakePixels=offset;
        Aim();
    }

    private void StopEdge()
    {
        edgeActive = followScreenTop = false;
        edgeSpeed = Vector2.Zero;
    }

    private void RearmEdge()
    {
        // AdvanceCamera finishes a minimap trip before scrolling. Remember
        // a pointer that already reached the edge during that transition.
        if (drag==null && lineDrag==null && (!Stopped || Inspecting))
            edgeActive=true;
    }

    // On a Mac with a camera housing the fullscreen window starts below
    // the display edge. Godot sends MouseExited before the pointer gets there.
    private void LeaveWindow()
    {
        StopEdge();
        // Exiting at any other edge keeps the usual window behaviour.
        if (ScreenTopPointer(GetViewport().GetVisibleRect())==null) return;
        RearmEdge();
        followScreenTop = edgeActive;
    }

    internal static Vector2? TopEdgePoint(Vector2I mouse, int screenTop, Rect2I content, Rect2 viewport)
    {
        if (mouse.Y<screenTop || mouse.Y>content.Position.Y ||
            mouse.X<content.Position.X || mouse.X>=content.End.X) return null;
        float x = (mouse.X-content.Position.X)/(float)content.Size.X;
        return viewport.Position+new Vector2(x*viewport.Size.X,0);
    }

    private Vector2? ScreenTopPointer(Rect2 viewport)
    {
        // Motion events can stop in the menu bar. Only project the pointer
        // for panning, never for clicking the controls below it.
        var win = GetWindow();
        if (!win.HasFocus() || !Lobby.IsFullscreen(win) || DisplayServer.MouseGetButtonState()!=0)
            return null;
        int top = DisplayServer.ScreenGetPosition(win.CurrentScreen).Y;
        return TopEdgePoint(DisplayServer.MouseGetPosition(),top,new(win.Position,win.Size),viewport);
    }

    private void ScrollEdge(float dt)
    {
        if (!edgeActive) return;
        var window = GetViewport().GetVisibleRect();
        var pointer = followScreenTop ? ScreenTopPointer(window) : cursor;
        if (pointer is not Vector2 point || point!=point.Clamp(window.Position,window.End))
        {
            StopEdge();
            return;
        }

        // Only the right edge has no toolbar between the field and the
        // window. Keep its gradual ramp and the full-speed outer margin.
        bool onMap = OnMap(point);
        float band = Mathf.Clamp(FieldArea.Size.Y*.055f,28,44);
        var start = point-window.Position;
        var end = window.End-point;
        float right = end.X<8 ? 1 : onMap ? Mathf.SmoothStep(0,band,band-end.X) : 0;
        const float margin = 4;
        bool left = start.X<margin && (Inspecting || !FoldButton.HasPoint(point));
        var heading = new Vector2(left ? -1 : right,
            start.Y<margin ? -1 : end.Y<margin ? 1 : 0).LimitLength();
        if (!onMap && heading==Vector2.Zero)
        {
            StopEdge();
            return;
        }
        // Stop immediately when moving from the outer strip back towards a button.
        if (heading.Y==0) edgeSpeed.Y=0;
        if (heading.X>=0 && edgeSpeed.X<0) edgeSpeed.X=0;
        dt = Mathf.Min(.06f,dt);
        float speed = 1.3f * Mathf.Lerp(460,710,ScrollScale);
        edgeSpeed = edgeSpeed.Lerp(heading*speed,1-Mathf.Exp(-dt/.105f));
        if (edgeSpeed.LengthSquared()>.25f)
            Pan(edgeSpeed*dt);
    }

    private void StopCamera()
    {
        StopEdge();
        trip = null;
        pendingPan = Vector2.Zero;
        desiredZoom = null;
    }

    private void DragMap(Vector2 amount)
    {
        StopEdge();
        trip = null;
        trackpad = false;
        if (amount.X*pendingPan.X < 0)
            pendingPan.X = 0;
        if (amount.Y*pendingPan.Y < 0)
            pendingPan.Y = 0;
        pendingPan = (pendingPan+amount).LimitLength(115);
    }

    private void ScrollTrackpad(Vector2 delta)
    {
        StopEdge();
        trip = null;
        trackpad = true;
        // macOS already sends momentum events. Keep a short, bounded distance
        // in screen pixels and let small opposite deltas brake it smoothly.
        float scale = ScrollScale;
        pendingPan = (pendingPan + delta * Mathf.Lerp(2.8f, 6, scale))
            .LimitLength(Mathf.Lerp(44, 80, scale));
    }

    private void RotateMap(float radians)
    {
        yaw = Mathf.Wrap(yaw + radians, -Mathf.Pi, Mathf.Pi);
        ResizeCamera();
    }

    private void RequestZoom(float amount, Vector2 position)
    {
        StopEdge();
        trip = null;
        cursor = position;
        RearmEdge();
        zoomAnchor = position;
        float start = desiredZoom ?? camera.Size;
        if ((start-camera.Size)*amount < 0)
            start = camera.Size;
        desiredZoom = Mathf.Clamp(start*Mathf.Exp(amount),.92f,overview);
    }

    private void MapTrip(Cell destination)
    {
        StopCamera();
        trip = new CameraTrip(focus,new Vector3(destination.X,0,destination.Y),camera.Size);
        tripTime = 0;
    }

    // Runs at render rate, independently of the four simulation steps per second.
    internal void AdvanceCamera(float dt)
    {
        if (trip is CameraTrip jump)
        {
            tripTime += dt;
            float t = Mathf.SmoothStep(0,.36f,tripTime);
            focus = jump.From.Lerp(jump.To,t);
            camera.Size = Mathf.Lerp(jump.Size,Mathf.Min(jump.Size,10),t);
            Aim();
            if (t >= 1)
                trip = null;
            return;
        }
        if (desiredZoom==null && pendingPan==Vector2.Zero)
            ScrollEdge(dt);
        if (desiredZoom is float target)
        {
            float remaining = Mathf.Log(target/camera.Size);
            float step = Mathf.Clamp(remaining*(1-Mathf.Exp(-dt/.085f)),-3.6f*dt,3.6f*dt);
            if (Mathf.Abs(remaining-step)<.0003f)
            {
                desiredZoom = null;
                step = remaining;
            }
            Zoom(Mathf.Exp(step),zoomAnchor);
        }
        if (pendingPan != Vector2.Zero)
        {
            var step = pendingPan*(1-Mathf.Exp(-dt/(trackpad ? .095f : .062f)));
            pendingPan -= step;
            if (pendingPan.LengthSquared()<.01f)
            {
                step += pendingPan;
                pendingPan = Vector2.Zero;
            }
            Pan(step);
        }
    }
}
