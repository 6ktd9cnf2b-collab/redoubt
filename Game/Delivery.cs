using Godot;
using Redoubt;
using System;

public partial class Main
{
    // The battle knows a due time, never an exact wagon position. Use a short
    // animated vignette at the visible handover, independently of the camera
    // and of the sector currently being inspected in the tactical panel.
    private MeshInstance3D? transport;
    private ShaderMaterial? deliveryMaterial;
    private BattleView? deliveryView;
    private (Cell From,Cell To,bool Wagon)? handover;

    private static (Cell From,Cell To,bool Wagon)? Transfer(BattleView state)
    {
        if (OwnSupply(state) is not { Open:true, Arrival:int due } shipment || due<=state.Tick) return null;
        var path=shipment.Path;
        (Cell,Cell,bool)? fallback=null;
        for (int i=1;i<Math.Min(path.Count,17);i++)
        {
            var a=path[i-1];
            var b=path[i];
            if (!state.Board.Open(a) || !state.Board.Open(b) || !state.Visible(a) || !state.Visible(b) ||
                state.Breaches.Contains(a) || state.Breaches.Contains(b) || state.Ruin(a) || state.Ruin(b) ||
                state.Crater(a) || state.Crater(b)) continue;
            bool wagon=state.Map.Terrain(a)=='p' && state.Map.Terrain(b)=='p';
            if (wagon) return (a,b,true);
            if (fallback==null || state.Board.Trenches.Contains(fallback.Value.Item1) &&
                !state.Board.Trenches.Contains(a) && !state.Board.Trenches.Contains(b))
                fallback=(a,b,false);
        }
        return fallback;
    }

    private void DrawDelivery()
    {
        if (transport?.Visible!=true) return;
        var point=camera.UnprojectPosition(transport.Position);
        if (!FieldArea.HasPoint(point)) return;
        string route=view.Connection?.Detour==true || view.FrontReport?.Line.Detour==true ? "Umweg" : "Nachschub";
        string text=$"{route} · Symbol · {view.DeliverySeconds} s";
        float width=interfaceFont.GetStringSize(text,fontSize:14).X+16;
        float x=Mathf.Clamp(point.X-width*.5f,FieldArea.Position.X,FieldArea.End.X-width);
        float y=Mathf.Clamp(point.Y-Mathf.Clamp(Pixels*.6f,28,180)-24,FieldArea.Position.Y,FieldArea.End.Y-24);
        Fill(new(x,y,width,24),Ink);
        Text(text,x+8,y+17,14,Brass);
    }

    private void UpdateDelivery()
    {
        if (view.FrontReport==null && view.Connection==null && transport==null) return;
        if (!ReferenceEquals(deliveryView,view))
        {
            deliveryView=view;
            handover=Transfer(view);
        }
        if (!showSupply || Tactical || session.Ended || camera.Size>20 || handover is not {} spot)
        {
            if (transport!=null) transport.Visible=false;
            return;
        }
        var a=new Vector3(spot.From.X,0,spot.From.Y);
        var b=new Vector3(spot.To.X,0,spot.To.Y);
        var anchor=(a+b)*.5f;
        anchor.Y=landscape.FloorAt(anchor);
        if (!camera.IsPositionInFrustum(anchor))
        {
            if (transport!=null) transport.Visible=false;
            return;
        }
        if (transport==null)
        {
            deliveryMaterial=new ShaderMaterial { Shader=GD.Load<Shader>("res://Delivery.gdshader") };
            transport=new MeshInstance3D { MaterialOverride=deliveryMaterial };
            AddChild(transport);
        }
        float seconds=(float)(view.Tick*Session.StepSeconds+elapsed);
        float phase=Mathf.PosMod(seconds+1.5f,3)/3;
        float radius=spot.Wagon ? .88f : .68f;
        float roll=(phase-.5f)*.56f;
        var centre=a.Lerp(b,.5f+roll);
        var forward=(b-a).Normalized();
        // Seat both ends of the axle on the road. Pitch towards the front
        // hooves or, for a litter, between the two men's footprints.
        var across=forward.Cross(Vector3.Up);
        float reach=radius*(spot.Wagon ? .32f : .224f);
        float halfTrack=radius*(spot.Wagon ? .207f : .04f);
        var axle=centre-forward*reach;
        float left=landscape.FloorAt(axle-across*halfTrack);
        float right=landscape.FloorAt(axle+across*halfTrack);
        float rear=(left+right)*.5f;
        float front=landscape.FloorAt(centre+forward*reach);
        centre.Y=(front+rear)*.5f;
        var along=forward*(2*reach)+Vector3.Up*(front-rear);
        var transverse=across*(2*halfTrack)+Vector3.Up*(right-left);
        var up=transverse.Cross(along).Normalized();
        var basis=new Basis(up.Cross(transverse).Normalized(),up,transverse.Normalized());
        float fade=Mathf.SmoothStep(0,.1f,Math.Min(phase,1-phase));
        transport.Transform=new(basis.ScaledLocal(Vector3.One*(radius*Math.Max(.001f,fade))),centre);
        transport.Visible=true;
        var mesh=Workshop.Get((spot.Wagon ? "LimberL" : "PortersL")+(int)FigureMesh.Detail(camera.Size));
        if (transport.Mesh!=mesh) transport.Mesh=mesh;
        deliveryMaterial!.SetShaderParameter("step_phase",seconds*6.28f);
        deliveryMaterial.SetShaderParameter("roll",roll/radius);
        if (!Stopped) Motion?.Invoke();
    }
}
