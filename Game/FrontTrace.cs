using Godot;
using System;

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
    private readonly record struct FrameSample(int Tick,float Zoom,float Angle,int Level,
        Vector2I Size,float Scale,double Interval,double Cpu,double Gpu,int Blasts);

    private FrameSample Sample(double interval,double cpu,double gpu)
    {
        var size=fieldRect.HasArea() ? fieldViewport!.Size : GetWindow().Size;
        float factor=fieldRect.HasArea() ? size.X/(float)fieldRect.Size.X : GetWindow().Scaling3DScale;
        return new(view.Tick,camera.Size,yaw,(int)FigureMesh.Detail(camera.Size),
            size,factor,interval,cpu,gpu,view.Explosions.Count);
    }

    private static void ReportTrace(FrameSample[] trace)
    {
        foreach (var f in trace)
            GD.Print(FormattableString.Invariant(
                $"BILD {f.Tick},{f.Zoom:F4},{f.Angle:F5},{f.Level},{f.Size.X},{f.Size.Y},{f.Scale:F3},{f.Interval:F3},{f.Cpu:F3},{f.Gpu:F3},{f.Blasts}"));
    }
}
