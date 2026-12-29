using Godot;
using Redoubt;
using System;

public partial class Main
{
    private double? tabSeconds;
    private Cell? tripTarget;
    // A deliberate jump may put an edge tile in the centre at any zoom.
    // Zooming back out to fit restores the ordinary movement boundaries.
    private bool freeFocus;
    internal bool Tactical => tabSeconds>=.22;
    internal Rect2 TacticalRect
    {
        get
        {
            var cells=new Vector2(view.Board.Width,view.Board.Height);
            var space=Size-Vector2.Right*(Location.IsVerdun ? FrontWidth : 0);
            var extent=cells*Mathf.Min((space.X-64)/cells.X,(Size.Y-144)/cells.Y);
            return new((space-extent)*.5f,extent);
        }
    }

    private void CancelTactical()
    {
        tabSeconds=null;
        tripTarget=null;
        supplyNote="";
        StopCamera();
        hud.QueueRedraw();
    }

    private void AdvanceTab(double delta)
    {
        if (tabSeconds==null || Tactical) return;
        tabSeconds+=delta;
        if (Tactical) hud.QueueRedraw();
    }

    private bool TacticalInput(InputEvent input)
    {
        if (input is InputEventKey { Keycode:Key.Tab } key)
        {
            if (tabSeconds==null && (!key.Pressed || key.Echo || key.AltPressed || key.MetaPressed ||
                key.CtrlPressed || Stopped && !Inspecting || drag!=null || lineDrag!=null)) return false;
            if (key.Pressed)
            {
                if (!key.Echo)
                {
                    StopCamera();
                    tabSeconds=0;
                }
                return true;
            }
            bool held=Tactical;
            var target=tripTarget;
            CancelTactical();
            if (!held)
            {
                overhead=!overhead;
                ResizeCamera();
            }
            else if (target is Cell to)
            {
                freeFocus=true;
                focus=new(to.X,0,to.Y);
                Aim();
            }
            return true;
        }
        if (tabSeconds==null) return false;
        if (Tactical && showRoutes && input is InputEventMouseMotion) dialogs.QueueRedraw();
        if (input is InputEventKey { Pressed:true, Keycode:Key.Escape })
            CancelTactical();
        else if (Tactical && input is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left } layer &&
            ToggleLayer(layer.Position)) return true;
        else if (input is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left } click &&
            Location.IsVerdun && Tactical && FrontClick(click.Position))
            hud.QueueRedraw();
        else if (input is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left } jump &&
            TacticalRect.HasPoint(jump.Position))
        {
            tabSeconds=.22;
            var point=(jump.Position-TacticalRect.Position)/TacticalRect.Size;
            tripTarget=new(Math.Min(view.Board.Width-1,(int)(point.X*view.Board.Width)),
                Math.Min(view.Board.Height-1,(int)(point.Y*view.Board.Height)));
            hud.QueueRedraw();
        }
        return true;
    }

    private void DrawTacticalBase()
    {
        Fill(new(Vector2.Zero,Size),Ink);
        Text(Location.Name,32,41,FitTextSize(Location.Name,182,20),Ivory,false,182);
        if (Location.IsNimy)
            for (int i=0;i<view.Bridges.Count;i++)
            {
                var bridge=view.Bridges[i];
                Text($"{Letter(i)}  {bridge.Status}"+(bridge.Prepared ? " · Ladung" : ""),
                    582+i*177,39,15,bridge.Open && !bridge.Prepared ? Ivory : Brass);
            }
        if (Location.IsWinter)
        {
            Text("N",Size.X-78,42,19,Brass);
            var north = new Vector2(.56f,-.31f).Normalized();
            var tip = new Vector2(Size.X-32,29);
            Line(tip-north*23,tip,Brass,2);
            foreach (var angle in new[] { -.52f,.52f })
                Line(tip,tip-north.Rotated(angle)*9,Brass,2);
        }
        else Text("N   ↑",Size.X-78,42,19,Brass);
    }

    private void DrawTacticalKey()
    {
        DrawMapKey();
        if (view.FrontReport is FrontReport report)
        {
            DrawFrontPanel(report);
            Text("Abschnitt oder Zug anklicken    ·    Tab loslassen zum Springen    ·    Esc zurück",32,Size.Y-23,15,Ivory);
            return;
        }
        Text(tripTarget==null ? "Klick wählt den Ausschnitt   ·   Tab loslassen zum Zurückkehren" :
            "Tab loslassen zum Springen   ·   Esc verwirft die Auswahl",Size.X/2,Size.Y-29,17,Ivory,true);

    }

    private void DrawSymbol(Piece unit,Vector2 at,Color tint)
    {
        if (unit.Kind==Kind.HQ)
        {
            Fill(new(at-new Vector2(22,14),new(44,28)),Ink);
            Frame(new(at-new Vector2(22,14),new(44,28)),tint,2);
            Text("HQ",at.X,at.Y+6,16,tint,true);
            return;
        }
        if (unit.Side!=Player) Diamond(at,10,tint);
        else
        {
            var box=new Rect2(at-Vector2.One*7,Vector2.One*14);
            Fill(box,Ink);
            Frame(box,tint,2);
        }
        if (unit.Kind.GroundTroop()) canvas.DrawCircle(at,2.7f,tint);
        else Line(at-Vector2.Right*4,at+Vector2.Right*4,tint,3);
    }
}
