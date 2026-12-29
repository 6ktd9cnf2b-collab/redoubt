using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;
using Side = Redoubt.Side;

public partial class Main
{
    internal string? ColumnMark(int id,bool full)
    {
        if (view.Column==null || !view.Column.TryGetValue(id,out var goal)) return null;
        return goal switch
        {
            ColumnGoal.A => full ? "L · Weiter zu A" : "L→A",
            ColumnGoal.B => full ? "L · A erreicht → B" : "A→B",
            ColumnGoal.Sianki => full ? "L · A und B erreicht → Sianki" : "B→S",
            ColumnGoal.Mons => full ? "R · Mit T nach Mons" : "R",
            _ => Stage!.Id==Chapter.Supply ? "L" : "R"
        };
    }

    internal readonly record struct ColumnTag(int Id,Vector2 Anchor,Rect2 Box,string Label,bool Full);

    internal List<ColumnTag> ColumnTags()
    {
        var tags=new List<ColumnTag>();
        if (view.Column is not { Count:>0 } column) return tags;
        var units=(Player==Side.Blue ? view.Own : view.Contacts)
            .Where(p=>column.ContainsKey(p.Id) && !p.Garrisoned && !p.Underground(view.Tick))
            .Select(p=>(Unit:p,At:Marker(p))).Where(p=>InField(p.At)).ToArray();
        if (units.Length==0) return tags;
        var occupied=Markers.Select(m=>m.Label).ToList();
        if (LeftEdge>0) occupied.Add(VisibleRail);
        foreach (var zone in Location.Zones)
            occupied.Add(new Rect2(MarkerPosition(zone).Badge,Vector2.Zero).Grow(22));
        if (Stage?.Exit is {} exit) occupied.Add(ExitButton(Screen(exit.Cell)));
        foreach (var unit in view.Own.Concat(view.Contacts))
        {
            var point=Marker(unit);
            occupied.Add(new Rect2(point,Vector2.Zero).Grow(11));
            if (view.ArtilleryWarning(unit)) occupied.Add(new(point+new Vector2(5,-34),new(24,24)));
            if (session.Selection.Contains(unit.Id) || camera.Size<10)
                occupied.Add(new(point-new Vector2(19,Pixels*.61f+11),new(38,8)));
        }
        // The three carriers may stand on adjacent tiles. Place the middle
        // tag first and fan the neighbours out before trying another row.
        float mid=units.Average(p=>p.At.X);
        foreach (var (unit,at) in units.OrderBy(p=>Mathf.Abs(p.At.X-mid)))
        {
            bool selected=session.Selection.Contains(unit.Id);
            bool full=selected && session.Selection.Count==1;
            string label=ColumnMark(unit.Id,full)!+(full ? " · "+unit.Name : "");
            float width=label.Length==1 ? 20 : interfaceFont.GetStringSize(label,fontSize:full ? 13 : 14).X+12;
            var anchor=at-Vector2.Down*(selected || camera.Size<10 ? Pixels*.61f+14 : 11);
            int step=at.X<mid ? -44 : 44;
            foreach (int row in new[]{-1,-2,-3,1,2,3})
            {
                float y=row<0 ? anchor.Y+24*row : at.Y+1+24*row;
                bool placed=false;
                foreach (int offset in new[]{0,step,-step})
                {
                    var box=new Rect2(Mathf.Clamp(at.X+offset-width/2,4,Size.X-width-4),y,width,20);
                    if (!FieldBounds.Encloses(box) || occupied.Any(r=>r.Intersects(box.Grow(2)))) continue;
                    tags.Add(new(unit.Id,row<0 ? anchor : at,box,label,full));
                    occupied.Add(box);
                    placed=true;
                    break;
                }
                if (placed) break;
            }
        }
        return tags;
    }

    private void DrawColumnTags()
    {
        var tags=ColumnTags();
        foreach (var tag in tags)
            Line(tag.Anchor,tag.Box.GetCenter(),Brass);
        foreach (var tag in tags)
        {
            var center=tag.Box.GetCenter();
            if (tag.Label.Length==1) canvas.DrawCircle(center,10,Ink);
            else Fill(tag.Box,Ink);
            Text(tag.Label,center.X,center.Y+5,tag.Full ? 13 : 14,tag.Full ? Mine : Brass,true);
        }
    }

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
            Text(Stage.IsNimy ? "↓" : forward ? "→" : "←",at.X,at.Y+5,16,Brass,true);
            return;
        }
        var button=ExitButton(at);
        Line(at,button.GetCenter(),Brass,2);
        Fill(button,button.HasPoint(cursor) ? Hover : Ink);
        Frame(button,Brass);
        Text(Stage.IsNimy ? "Mons ↓" : forward ? "Sianki →" : "← Ungtal",at.X,button.Position.Y+19,15,Brass,true);
    }

    private bool WinterClick(bool right,bool extend)
    {
        if (Stage?.Exit is not { } exit) return false;
        if (ColumnButtons && !right && (ColumnButton(false).HasPoint(cursor) || ColumnButton(true).HasPoint(cursor)))
        {
            bool escort=ColumnButton(true).HasPoint(cursor);
            var ids=view.Column!;
            session.Select(view.Own.Where(p=>p.Kind.GroundTroop() && p.Ready(view.Tick) &&
                ids.ContainsKey(p.Id)!=escort).Select(p=>p.Id),extend);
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
