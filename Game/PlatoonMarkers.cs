using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;
using Side = Redoubt.Side;

public partial class Main
{
    internal readonly record struct PlatoonMarker(int Number, int Count, int Selected, int Total, string Caption,
        Vector2 Center, Rect2 Label);
    internal readonly List<PlatoonMarker> Markers=[];
    private readonly HashSet<int> clustered=[];

    internal static string PlatoonCount(int total,int selected,int strength) => selected>0 && selected<total ?
        $"{selected}/{total}" : $"{total}/{strength}";

    internal static string PlatoonLabel(Platoon group,Piece[] members,int selected) =>
        $"{group.Number}. Zug · {PlatoonCount(members.Length,selected,group.Strength.Length)} · {group.CombatPercent(members)} %";

    private int? HoveredPlatoon => !Stopped && blueprint==null && !Targeting &&
        drag==null && OnMap(cursor) ? Markers.Where(m=>m.Label.HasPoint(cursor))
            .Select(m=>(int?)m.Number).FirstOrDefault() : null;

    // Only the dense centre is grouped. The label selects the entire platoon.
    private void GroupMarkers()
    {
        Markers.Clear();
        clustered.Clear();
        batteryLabels.Clear();
        // In close view only a visible battery can need label space.
        // Avoid projecting every section of the map on each animation frame.
        if (camera.Size<20 || view.Platoons.Length==0)
        {
            bool visibleBattery=false;
            foreach (var battery in BatteryRows)
                foreach (var gun in battery.Guns)
                    if (InField(Marker(gun))) visibleBattery=true;
            if (!visibleBattery) return;
        }
        var reserved=new List<Rect2>();
        if (LeftEdge>0) reserved.Add(VisibleRail);
        for (int i=0;i<Location.Zones.Count;i++)
            reserved.Add(new(MapBadge(i)-Vector2.One*21,Vector2.One*42));
        foreach (var p in view.Own)
        {
            if (p.WarningUntil>view.Tick && !p.Underground(view.Tick))
                reserved.Add(new(Marker(p)+new Vector2(5,-34),new(24,24)));
            // A platoon label intercepts clicks, including Shift-selection.
            if (p.Kind.Artillery())
                reserved.Add(new Rect2(Marker(p),Vector2.Zero).Grow(5));
        }
        BatteryMarkers(reserved);
        if (camera.Size<20) return;
        foreach (var platoon in view.Platoons)
        {
            var members=view.Members(platoon.Number).ToArray();
            var visible=members.Where(p=>!p.Garrisoned && !p.Underground(view.Tick) && InField(Marker(p))).ToArray();
            if (visible.Length<3) continue;
            var middle=visible.MaxBy(p=>visible.Count(q=>q.Cell.Within(p.Cell,4)))!;
            var nearby=visible.Where(p=>p.Cell.Within(middle.Cell,4)).ToArray();
            if (nearby.Length<3) continue;
            var center=nearby.Aggregate(Vector2.Zero,(sum,p)=>sum+Marker(p))/nearby.Length;
            // Put the label outside the formation, away from objectives,
            // warnings and other labels, even at the edge of the viewport.
            int selected=members.Count(p=>session.Selection.Contains(p.Id));
            string caption=PlatoonLabel(platoon,members,selected);
            float width=platoonFont.GetStringSize(caption,fontSize:12).X+14;
            Rect2? label=null;
            foreach (int row in new[]{0,-1,1,-2,2,-3,3})
            {
                foreach (int sign in new[]{-1,1})
                {
                    var box=new Rect2(center+new Vector2(sign>0 ? 50 : -50-width,row*30-10),new Vector2(width,20));
                    if (!FieldBounds.Encloses(box.Grow(3)) || reserved.Any(r=>r.Intersects(box.Grow(2)))) continue;
                    label=box;
                    break;
                }
                if (label!=null) break;
            }
            if (label==null) continue;
            reserved.Add(label.Value);
            foreach (var p in nearby) clustered.Add(p.Id);
            Markers.Add(new(platoon.Number,nearby.Length,selected,members.Length,caption,center,label.Value));
        }
    }

    private void DrawPlatoons()
    {
        DrawBatteries();
        if (camera.Size is >=6 and <20) DrawMarchLabels();
        int? highlighted=HoveredPlatoon;
        if (highlighted is int number)
            foreach (var member in view.Members(number))
            {
                var point=Marker(member);
                if (InField(point))
                    canvas.DrawArc(point,9,0,Mathf.Tau,20,Brass,2,true);
            }
        foreach (var mark in Markers)
        {
            bool full=mark.Selected==mark.Total;
            bool some=mark.Selected>0;
            var box=mark.Label;
            var edge=new Vector2(mark.Center.X>box.End.X ? box.End.X : box.Position.X,box.GetCenter().Y);
            Line(mark.Center,edge,new Color(Ink,.6f),2.5f);
            Line(mark.Center,edge,some ? Ivory : Mine);
            bool hot=highlighted==mark.Number;
            Fill(box,hot ? Brass : new Color(full ? Ivory : Ink,.86f));
            Frame(box,full ? Ink : some ? Ivory : Mine,some ? 1.5f : 1);
            PlatoonText(mark.Caption,box.GetCenter().X,box.GetCenter().Y+4,12,full || hot ? Ink : Ivory,true);
        }
    }

    // At tactical zoom leave the figures individually selectable. A short
    // caption follows the guide. Unlike the overview tags it takes no clicks.
    private readonly List<Rect2> occupiedLabels=[];
    private void DrawMarchLabels()
    {
        occupiedLabels.Clear();
        if (LeftEdge>0) occupiedLabels.Add(VisibleRail);
        for (int i=0;i<Location.Zones.Count;i++)
        {
            var badge=MapBadge(i);
            if (!InField(badge)) continue;
            occupiedLabels.Add(new(badge-new Vector2(26,26),new(52,52)));
            if (Location.TrenchVictory && Pixels>=32) occupiedLabels.Add(ObjectiveLabel(badge,ZoneStatus(i)));
        }
        foreach (var unit in view.Own.Concat(view.Contacts))
        {
            if (unit.Underground(view.Tick) || unit.Garrisoned) continue;
            if (session.Selection.Contains(unit.Id) && unit.Target is Cell goal)
                occupiedLabels.Add(new(Screen(goal)-Vector2.One*13,Vector2.One*26));
            var at=Marker(unit);
            if (!InField(at)) continue;
            float top=camera.Size<10 || session.Selection.Contains(unit.Id) ? Pixels*.61f+32 : 36;
            occupiedLabels.Add(new(at-new Vector2(26,top),new(52,top+36)));
        }
        foreach (var group in view.Platoons)
        {
            if (group.Order is not { } job || group.Leader is not int id) continue;
            var guide=view.Own.First(p=>p.Id==id);
            if (guide.Underground(view.Tick) || guide.Garrisoned) continue;
            var anchor=Marker(guide);
            if (!InField(anchor)) continue;
            bool blocked=false, moving=false;
            foreach (var unit in view.Members(group.Number))
            {
                if (!unit.CanFollowPlatoon && !unit.Withdrawing) continue;
                blocked|=unit.Waiting;
                moving|=!unit.Waiting && unit.MoveAt>view.Tick;
            }
            string state=job.Task switch
            {
                Mission.Cover => "Deckung",
                Mission.Retreat => blocked ? "Rückweg stockt" : "Rückzug",
                Mission.Capture when view.Captures[job.Zone].Contested => $"{(char)('A'+job.Zone)} umkämpft",
                Mission.Capture when view.Control[job.Zone]==Player => $"{(char)('A'+job.Zone)} sichern",
                _ when blocked && !moving => "Weg blockiert",
                _ when group.Contact is { } contact && view.Contacts.Any(p=>p.Id==contact.Enemy) => "Feindkontakt",
                Mission.Capture or Mission.Position when moving => "Rückt vor",
                _ => job.Label
            };
            string label=$"{group.Number}. Zug · {state}";
            float width=platoonFont.GetStringSize(label,fontSize:12).X+16;
            int rear=Player==Side.Blue ? -1 : 1;
            foreach (int row in new[]{-1,1,-2,2,0})
            {
                bool placed=false;
                for (int side=0;side<2;side++)
                {
                    int sign=side==0 ? rear : -rear;
                    var box=new Rect2(anchor+new Vector2(sign>0 ? 44 : -44-width,47*row-11),new(width,22));
                    if (!FieldBounds.Encloses(box.Grow(4)) || occupiedLabels.Any(r=>r.Intersects(box.Grow(3)))) continue;
                    var edge=new Vector2(sign>0 ? box.Position.X : box.End.X,box.GetCenter().Y);
                    var start=anchor+anchor.DirectionTo(edge)*13;
                    var tint=blocked && !moving ? Brass : Mine;
                    Line(start,edge,new Color(Ink,.6f),2.5f);
                    Line(start,edge,tint);
                    Fill(box,new Color(Ink,.8f));
                    Frame(box,tint,session.Selection.Contains(id) ? 1.5f : 1);
                    PlatoonText(label,box.GetCenter().X,box.GetCenter().Y+4,12,Ivory,true);
                    occupiedLabels.Add(box);
                    placed=true;
                    break;
                }
                if (placed) break;
            }
        }
    }

    private void DrawSelection(Vector2 center,float size)
    {
        var box=new Rect2(center-Vector2.One*size/2,Vector2.One*size);
        Fill(box.Grow(1.5f),Ink);
        Frame(box,Ivory,2);
        Fill(new(center-Vector2.One,Vector2.One*2),Mine);
    }
}
