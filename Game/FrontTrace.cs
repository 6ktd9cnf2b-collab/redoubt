using Godot;
using Redoubt;
using System;
using System.Runtime.InteropServices;

// Darwin CLOCK_THREAD_CPUTIME_ID excludes time blocked on the GPU or descheduled.
internal static class FrontClock
{
    [DllImport("libSystem.B.dylib")]
    private static extern ulong clock_gettime_nsec_np(int id);
    internal static ulong Now => clock_gettime_nsec_np(16);
}

internal sealed partial class Landscape
{
    internal bool TraceChanges;
    internal ulong ChangeCpu;
}

internal sealed partial class Troops
{
    internal bool TraceAnimation;
    internal bool TraceChanges, FixedFigures;
    internal ulong ChangeCpu;
    internal int ChangedSquads;
    internal int ActiveEffects
    {
        get
        {
            int active=shownBursts+ShownShots+smoke.Count+debris.Count+collapses.Count+gunWrecks.Count+
                falling.Count+plumes.VisibleInstanceCount+clods.VisibleInstanceCount+splinters.VisibleInstanceCount+
                fires.VisibleInstanceCount+rounds.VisibleInstanceCount;
            foreach (var batch in fragments.Values) active+=batch.VisibleInstanceCount;
            return active;
        }
    }
    private long AnimationTicks;
    internal readonly record struct Counts(int Squads,int Figures,int Walking,int Crews,double Milliseconds);

    // Measure placement separately. Projection and counting here cost time
    // in the frame but are deliberately excluded from the animation timer.
    internal Counts CountFigures(Vector2 size,Rect2 field,Rect2 rail)
    {
        int squads=0,men=0,moving=0,crews=0;
        var eye=camera.GlobalTransform.AffineInverse();
        float scale=size.Y/camera.Size;
        bool InView(Vector3 world)
        {
            var at=eye*world;
            var point=size*.5f+new Vector2(at.X,-at.Y)*scale;
            return field.HasPoint(point) && !rail.HasPoint(point);
        }
        foreach (var model in figures.Values)
        {
            if (!model.Root.Visible) continue;
            if (model.Kind.Outpost())
            {
                if (InView(model.Root.Position)) crews++;
                continue;
            }
            if (model.Soldiers.Length==0) continue;
            var pose=model.Root.GlobalTransform;
            int before=men;
            foreach (ref var man in model.Soldiers.AsSpan())
                if (InView(pose*(man.Position+Vector3.Up*(FigureMesh.Hip*FigureMesh.Scale*man.Scale)))) men++;
            if (men==before) continue;
            squads++;
            if (model.Walk>0) moving++;
        }
        return new(squads,men,moving,crews,AnimationTicks*1000d/System.Diagnostics.Stopwatch.Frequency);
    }
}

public partial class Main
{
    // Absolute keyframes prevent accumulated rounding differences between
    // the 30, 40 and 60 Hz runs. The stops include the first settled frames.
    private void Tour(float time,Vector3 start,float angle)
    {
        float turn=Mathf.SmoothStep(1.75f,2.75f,time)-Mathf.SmoothStep(3.25f,4.25f,time);
        yaw=angle+.52f*turn;
        var board=Location.Board;
        overview=FitSize(board.Width,board.Height,2,landscape.VerticalRadius);
        float wide=Mathf.SmoothStep(0,1.75f,time)-Mathf.SmoothStep(3.25f,5.75f,time);
        float close=Mathf.SmoothStep(3.25f,5.75f,time)-Mathf.SmoothStep(6.25f,8,time);
        camera.Size=10*Mathf.Pow(overview/10,wide)*Mathf.Pow(.2f,close);
        float travel=Mathf.SmoothStep(0,1.75f,time)-2*Mathf.SmoothStep(3.25f,5.75f,time)
            +Mathf.SmoothStep(6.25f,8,time);
        focus=start+Vector3.Right*(2*travel);
        Aim();
        hud.QueueRedraw();
    }

    // Capture numbers only. Formatting and writing during the benchmark
    // would distort the very frame intervals we are trying to measure.
    private int memoryTick=-1, damageTick=-1;
    private double workingMiB;
    private readonly record struct DamageSample(int Active,int Remnants,int Craters,int Breaches,
        int Texels,int Patches,int Live,double Memory);

    private DamageSample DamageNow()
    {
        // RSS includes native allocations. Query it once per simulated
        // second, keeping the value until the next sample.
        int second=view.Tick/Battle.TicksPerSecond;
        if (second!=memoryTick)
        {
            memoryTick=second;
            workingMiB=System.Environment.WorkingSet/1048576d;
        }
        bool changed=damageTick!=view.Tick;
        damageTick=view.Tick;
        int live=backdrop?.Active==true ? backdrop.LiveCells : view.Board.Width*view.Board.Height;
        return new(troops.ActiveEffects,troops.Remnants,view.ShellCraters.Count,view.Breaches.Count,
            changed ? landscape.Painted : 0,changed ? landscape.ChangedPatches : 0,live,workingMiB);
    }

    private readonly record struct FrameSample(int Tick,float Zoom,float Angle,int Level,
        Vector2I Size,float Scale,double Interval,double Cpu,double Gpu,int Blasts,Troops.Counts Units,DamageSample Damage);

    private FrameSample Sample(double interval,double cpu,double gpu)
    {
        var size=fieldRect.HasArea() ? fieldViewport!.Size : GetWindow().Size;
        float factor=fieldRect.HasArea() ? size.X/(float)fieldRect.Size.X : GetWindow().Scaling3DScale;
        return new(view.Tick,camera.Size,yaw,(int)FigureMesh.Detail(camera.Size),
            size,factor,interval,cpu,gpu,view.Explosions.Count,troops.CountFigures(Size,FieldBounds,VisibleRail),DamageNow());
    }

    private static void ReportTrace(FrameSample[] trace)
    {
        foreach (var f in trace)
        {
            GD.Print(FormattableString.Invariant(
                $"BILD {f.Tick},{f.Zoom:F4},{f.Angle:F5},{f.Level},{f.Size.X},{f.Size.Y},{f.Scale:F3},{f.Interval:F3},{f.Cpu:F3},{f.Gpu:F3},{f.Blasts}"));
            var a=f.Units;
            GD.Print(FormattableString.Invariant(
                $"TRUPP {f.Tick},{a.Squads},{a.Figures},{a.Walking},{a.Crews},{a.Milliseconds:F5}"));
            var d=f.Damage;
            GD.Print(FormattableString.Invariant(
                $"SCHADEN {f.Tick},{d.Active},{d.Remnants},{d.Craters},{d.Breaches},{d.Texels},{d.Patches},{d.Live},{d.Memory:F2}"));
        }
    }
}
