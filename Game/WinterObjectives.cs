using Godot;
using Redoubt;
using System.Linq;
using Side = Redoubt.Side;

public partial class Main
{
    private bool ColumnButtons => Stage?.Exit!=null && Player==Side.Blue;
    internal Rect2 ColumnButton(bool escort) => new(ObjectivePlate.GetCenter().X+(escort ? 123 : -249),13,126,35);

    private void DrawColumnButtons()
    {
        bool supply=Stage!.Id==Chapter.Supply;
        void Draw(bool escort,string label)
        {
            var button=ColumnButton(escort);
            Fill(button,button.HasPoint(cursor) ? Hover : Slate);
            Frame(button,Brass);
            Text(label,button.GetCenter().X,36,15,Ivory,true);
        }
        Draw(false,supply ? "Lasttrupps" : "Rückzügler");
        Draw(true,supply ? "Eskorte" : "Nachhut");
    }

    private static Rect2 ExitButton(Vector2 at) => new(at.X-44,at.Y-48,88,27);

    private void DrawWinterExit(Vector2 at,bool mini)
    {
        bool forward=Stage!.Id==Chapter.Supply;
        if (mini)
        {
            canvas.DrawCircle(at,10,Ink);
            Text(forward ? "→" : "←",at.X,at.Y+5,16,Brass,true);
            return;
        }
        var button=ExitButton(at);
        Line(at,button.GetCenter(),Brass,2);
        Fill(button,button.HasPoint(cursor) ? Hover : Ink);
        Frame(button,Brass);
        Text(forward ? "Sianki →" : "← Ungtal",at.X,button.Position.Y+19,15,Brass,true);
    }

    private bool WinterClick(bool right,bool extend)
    {
        if (Stage?.Exit is not { } exit) return false;
        if (ColumnButtons && !right && (ColumnButton(false).HasPoint(cursor) || ColumnButton(true).HasPoint(cursor)))
        {
            bool escort=ColumnButton(true).HasPoint(cursor);
            var ids=session.Match.Campaign!.ConvoyIds;
            session.Select(view.Own.Where(p=>p.Kind.GroundTroop() && p.Ready(view.Tick) &&
                ids.Contains(p.Id)!=escort).Select(p=>p.Id),extend);
            hud.QueueRedraw();
            return true;
        }
        if (Targeting || blueprint!=null) return false;
        bool mini=MiniMap.HasPoint(cursor) && MiniPoint(exit.Cell).DistanceSquaredTo(cursor)<=100;
        if (!mini && (!OnMap(cursor) || !InField(Screen(exit.Cell)) || !ExitButton(Screen(exit.Cell)).HasPoint(cursor)))
            return false;
        if (right) GiveOrder(exit.Cell);
        else if (mini) MapTrip(exit.Cell);
        else Center(exit.Cell);
        return true;
    }
}
