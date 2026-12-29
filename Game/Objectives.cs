using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    private int[] lastCapture = [];
    private const int CaptureNoticeTicks = 4 * Battle.TicksPerSecond;

    // On the practice board the side switch occupies the right side of
    // the objective plate. Leave the entire countdown hit box clear of F3.
    internal Vector2 ZoneBadge(int i) =>
        new(Size.X*.5f - (PracticeObjectives ? 68 : 0) +
            (i-(Location.Zones.Count-1)*.5f)*(VerdunPractice ? 45 : Location.IsNimy ? 59 : Location.IsVerdun ? 49 : Location.TrenchVictory ? 78 : 46),
            Location.TrenchVictory ? 24 : 30);

    // Keep progress arcs, the active front and contested badges clear of the frame.
    private int HeaderRadius => view.Front!=null ? 13 : Location.TrenchVictory ? 14 : 20;
    private static readonly Vector2 HeaderContestOffset=new(16,-8);

    private int Remaining(CaptureState capture,int zone) =>
        Mathf.CeilToInt((Location.CaptureDuration(zone)-capture.Ticks)*Session.StepSeconds);

    internal string Countdown(int i)
    {
        if (!Location.TrenchVictory || view.Captures[i] is not { Contested:false, Claimant:Redoubt.Side taking } capture)
            return "";
        if (Location.IsVerdun || Location.IsNimy) return $"{Remaining(capture,i)} s";
        return $"{(taking==Player ? "Du" : "Gegner")} {Remaining(capture,i)} s";
    }

    private void HeaderObjective(int i)
    {
        var at=ZoneBadge(i);
        ZoneMarker(i,at,HeaderRadius,inHeader:true);
        if (!Location.TrenchVictory) return;
        if (Guide.Zone==i)
        {
            Arrow(at-Vector2.Right*28,1,Brass);
            Arrow(at+Vector2.Right*28,-1,Brass);
        }
        if (Location.IsNimy && view.Captures[i].Claimant==null)
        {
            if (view.BridgeScores(i))
            {
                Text("Offen +1",at.X,52,12,ZoneColor(i),true);
                return;
            }
            string label=i==3 ? "Straße" : view.Bridges[i].Status;
            Text(label,at.X,52,12,i==3 || view.Bridges[i].Open ? Ivory : Brass,true);
            return;
        }
        if (i==1 && session.Match.Campaign is { Serre:not null } run)
        {
            if (run.Held>0) Text(Seconds(run.Held),at.X,52,13,Mine,true);
            else if (view.Captures[i].Claimant is Redoubt.Side side)
                Text(Seconds(Battle.CaptureTicks-view.Captures[i].Ticks),at.X,52,13,side==Player ? Mine : Enemy,true);
        }
        else
            Text(Countdown(i),at.X,52,13,view.Captures[i].Claimant==Player ? Mine : Enemy,true);
    }

    private (Vector2 Edge,Vector2 Badge) MarkerPosition(Zone zone)
    {
        var center = Screen(zone.Cell);
        if (zone.Section.IsEmpty)
            return (center,center-Vector2.Down*Math.Max(26,Pixels*1.05f));
        if (Pixels<32)
        {
            // Put the badge beside the section, clear of the next objective.
            var axis = Screen(zone.Section[^1])-Screen(zone.Section[0]);
            var normal = new Vector2(-axis.Y,axis.X).Normalized();
            float radius = zone.Section.Max(c=>(Screen(c)-center).Dot(normal));
            return (center,center+normal*(radius+26));
        }
        var edge = zone.Section.Select(Screen).MinBy(p=>p.Y);
        return (edge,edge-Vector2.Down*Math.Max(25,Pixels*.66f));
    }

    internal Vector2 MapBadge(int i) => MarkerPosition(Location.Zones[i]).Badge;

    private Rect2 ObjectiveLabel(Vector2 marker,string detail)
    {
        var label=new Rect2(marker+new Vector2(26,-13),
            new Vector2(interfaceFont.GetStringSize(detail,fontSize:14).X+22,26));
        if (label.End.X>Size.X-10 || AttackOverlay.Intersects(label))
            label.Position-=Vector2.Right*(label.Size.X+52);
        return label;
    }

    private Vector2 MiniPoint(Cell cell) => MiniMap.Position +
        new Vector2(cell.X+.5f,cell.Y+.5f) * MiniMap.Size / new Vector2(Location.Board.Width,Location.Board.Height);

    internal Vector2 MiniBadge(int i)
    {
        var spot = MiniPoint(Location.Zones[i].Cell);
        if (Location.IsNimy) return spot+new Vector2(i==3 ? -12 : 12,0);
        if (Location.IsVerdun) return spot.Clamp(MiniMap.Position+Vector2.One*9,MiniMap.End-Vector2.One*9);
        if (Location.IsWinter) return new(spot.X,Math.Max(MiniMap.Position.Y+10,spot.Y-12));
        // Keep the starting formation clear. Pin the labels to the far side
        // of the trenches so they never jump when selection or orders change.
        if (Location.TrenchVictory)
        {
            float side=Player==Redoubt.Side.Blue ? 1 : -1;
            float offset=Math.Max(14,12+(MiniMap.GetCenter().X-spot.X)*side);
            return spot+Vector2.Right*(side*offset);
        }
        // Keep the centre of the minimap clear for ordinary camera trips.
        return spot + Vector2.Right * (spot.X < MiniMap.GetCenter().X ? -13 : 13);
    }

    private int? ZoneAt(Vector2 point)
    {
        int halfWidth=VerdunPractice ? 22 : Location.IsNimy ? 29 : Location.IsVerdun ? 24 : 38;
        for (int i=0; i<Location.Zones.Count; i++)
        {
            if (point.DistanceSquaredTo(ZoneBadge(i)) <= 22*22 ||
                Location.TrenchVictory && new Rect2(ZoneBadge(i).X-halfWidth,38,halfWidth*2,21).HasPoint(point))
                return i;
            if (blueprint!=null || Targeting || expanded!=null) continue;
            if (MiniMap.HasPoint(point) && point.DistanceSquaredTo(MiniBadge(i)) <= 8*8) return i;
            if (!OnMap(point)) continue;
            var badge=MapBadge(i);
            if (InField(badge) && point.DistanceSquaredTo(badge)<=17*17) return i;
        }
        return null;
    }

    private static string Letter(int index) => ((char)('A'+index)).ToString();

    private string ZoneStatus(int i)
    {
        string owner = view.Control[i] == null ? "Neutral" : view.Control[i] == Player ? "Eigener Besitz" : "In Gegnerhand";
        if (view.BridgeBattle)
            owner+=i>=view.Bridges.Count ? "   ·   Kreuzung ohne Punkte" :
                view.BridgeScores(i) ? "   ·   +1 Punkt/s" : $"   ·   {view.Bridges[i].Status}   ·   Keine Punkte";
        var capture = view.Captures[i];
        if (capture.Contested) return owner + "   ·   Umkämpft";
        if (capture.Claimant == null) return owner;
        string remaining = i==1 && session.Match.Campaign?.Serre!=null ?
            Seconds(Battle.CaptureTicks-capture.Ticks) : $"{Remaining(capture,i)} s";
        string who = capture.Claimant == Player ? "Eigene Einnahme" : "Gegner übernimmt";
        return $"{owner}   ·   {who} in {remaining}";
    }

    private void ZoneMarker(int i, Vector2 center, float size, bool inHeader=false)
    {
        var tint = ZoneColor(i);
        if (view.Front?.Active==i)
            canvas.DrawArc(center,size+5,0,Mathf.Tau,40,Ivory,2,true);
        Diamond(center,size,tint);
        Text(Letter(i),center.X,center.Y+5,15,tint,true);
        // A dot for our side, a cross for the opponent. Readable without hue.
        var symbol = center+new Vector2(0,size-5);
        if (view.Control[i]==Player)
            canvas.DrawCircle(symbol,2.4f,tint);
        else if (view.Control[i]!=null)
        {
            Line(symbol+new Vector2(-2,-2),symbol+new Vector2(2,2),tint,1.8f);
            Line(symbol+new Vector2(2,-2),symbol+new Vector2(-2,2),tint,1.8f);
        }
        var capture = view.Captures[i];
        if (capture.Contested)
        {
            var badge = center+(inHeader ? HeaderContestOffset : new Vector2(12,-12));
            canvas.DrawCircle(badge,8,Ink);
            Text("!",badge.X,badge.Y+5,14,Brass,true);
        }
        else if (capture.Claimant != null)
        {
            float progress = (float)capture.Ticks/Location.CaptureDuration(i);
            canvas.DrawArc(center,size+2,-Mathf.Pi/2,Mathf.Tau*progress-Mathf.Pi/2,40,
                capture.Claimant==Player ? Mine : Enemy,3,true);
        }
    }

    private void DrawCaptureNotice()
    {
        int recent = lastCapture.Count(t=>t>0 && view.Tick-t<CaptureNoticeTicks);
        if (recent==0) return;
        float right=AttackOverlay.HasArea() ? AttackBox.Position.X : FieldArea.End.X;
        float left = (FieldArea.Position.X+right)*.5f-recent*104;
        for (int i=0; i<lastCapture.Length; i++)
        {
            if (lastCapture[i]==0 || view.Tick-lastCapture[i]>=CaptureNoticeTicks) continue;
            bool held = view.Control[i]==Player;
            var box = new Rect2(left+3,Header+10,202,32);
            Fill(box,Ink);
            Frame(box,held ? Mine : Enemy);
            string type=Location.IsNimy || Location.IsWinter && !Location.WinterExercise ? "Ziel" : "Graben";
            Text(held ? $"{type} {Letter(i)} erobert" : $"Gegner hält {type} {Letter(i)}",
                box.GetCenter().X,box.GetCenter().Y+5,15,held ? Mine : Enemy,true);
            left += 208;
        }
    }

    private void DrawObjectiveScores(Vector2 center,int count)
    {
        for (int i=0; i<count; i++)
        {
            float x = center.X+(i-(count-1)*.5f)*198;
            float y = center.Y+16;
            Fill(new(x-94,y-21,188,42),Slate);
            Text(Letter(i),x-71,y+6,17,Brass,true);
            Text(view.Points[i].ToString(),x-31,y+6,17,Mine,true);
            Text("zu",x+10,y+6,14,Muted,true);
            Text(view.RivalPoints[i].ToString(),x+55,y+6,17,Enemy,true);
        }
    }

    private void DrawObjectives()
    {
        if (Stage?.Exit is { } exit && InField(Screen(exit.Cell)))
        {
            Ellipse(Screen(exit.Cell),Pixels*1.28f,Brass,2);
            DrawWinterExit(Screen(exit.Cell),false);
        }
        for (int i=0; i<Location.Zones.Count; i++)
        {
            var zone = Location.Zones[i];
            var at = Screen(zone.Cell);
            var tint = ZoneColor(i);
            if (!Location.TrenchVictory || Location.IsNimy || Location.IsWinter && !Location.WinterExercise)
            {
                Ellipse(at,Pixels*1.28f,new Color(tint,.85f),2);
                var badge=MapBadge(i);
                if (InField(badge)) ZoneMarker(i,badge,17);
                continue;
            }

            // Follow the irregular banks, including breached cells. Reuse
            // the same contour as the trench renderer in every camera angle.
            if (!FieldBounds.Grow(Pixels*5+70).HasPoint(at)) continue;
            if (!PozieresTrenchMatch || view.Control[i]!=null || view.Captures[i].Contested)
            {
                foreach (var loop in landscape.Outline(Location,Player,zone.Cell))
                {
                    var outline = loop.Select(p=>camera.UnprojectPosition(new Vector3(p.X,Location.SurfaceHeight(p.X,p.Y)+.04f,p.Y))).ToArray();
                    canvas.DrawPolyline(outline,new Color(Ink,.64f),4,true);
                    canvas.DrawPolyline(outline,new Color(tint,.92f),1.8f,true);
                }
            }
            var (edge,marker) = MarkerPosition(zone);
            if (!InField(marker)) continue;
            Line(edge,marker,tint,1.6f);
            ZoneMarker(i,marker,17);
            if (Pixels < 32) continue;
            string detail = PozieresTrenchMatch && view.Control[i]==null && view.Captures[i] is { Contested:false, Claimant:not null } timer
                ? $"{Remaining(timer,i)} s" : ZoneStatus(i);
            if (PozieresTrenchMatch && view.Captures[i].Claimant is Redoubt.Side taking)
                tint = taking==Player ? Mine : Enemy;
            var label=ObjectiveLabel(marker,detail);
            Fill(label,Ink);
            Frame(label,tint);
            Text(detail,label.Position.X+11,label.Position.Y+18,14,PozieresTrenchMatch ? tint : Ivory);
        }
    }
}
