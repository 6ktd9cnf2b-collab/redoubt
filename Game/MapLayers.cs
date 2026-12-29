using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private bool showRelief=true,showSight,showRoutes=true,showSupply=true,showPost=true;
    private enum Overlay { Relief, Sight, Routes, Supply, Post }

    private IEnumerable<(Overlay Layer,string Name,bool Active,Rect2 Button)> MapButtons()
    {
        float left=226;
        Rect2 Button()
        {
            var button=new Rect2(left,16,104,34);
            left+=111;
            return button;
        }
        yield return (Overlay.Relief,"Relief",showRelief,Button());
        yield return (Overlay.Sight,"Sicht",showSight,Button());
        yield return (Overlay.Routes,"Wege",showRoutes,Button());
        if (view.FrontReport!=null || view.Connection!=null)
            yield return (Overlay.Supply,"Nachschub",showSupply,Button());
        if (HollowDrill) yield return (Overlay.Post,"Posten",showPost,Button());
    }

    private bool ToggleLayer(Vector2 point)
    {
        foreach (var (layer,_,active,button) in MapButtons())
        {
            if (!button.HasPoint(point)) continue;
            switch (layer)
            {
                case Overlay.Relief: showRelief=!active; miniBase.QueueRedraw(); break;
                case Overlay.Sight: showSight=!active; break;
                case Overlay.Routes: showRoutes=!active; break;
                case Overlay.Supply: showSupply=!active; break;
                case Overlay.Post: showPost=!active; break;
            }
            hud.QueueRedraw();
            return true;
        }
        return false;
    }

    private void DrawMapKey()
    {
        foreach (var (_,name,active,button) in MapButtons())
        {
            Fill(button,active ? new("424b40") : Ink);
            Frame(button,active ? Brass : Hairline,1.5f);
            Text(name,button.GetCenter().X,button.Position.Y+23,15,active ? Ivory : Muted,true);
        }
        float width=Size.X-(view.FrontReport==null ? 0 : FrontWidth);
        string info=Location.IsNimy ?
            "■  Eigene    ◆  Gegner    Lücke  Gesperrt    ×  Zerstört    Gold  Ladung" :
            "■  Eigene    ◆  Gegner    ○  Trichter    ×  Ruine";
        if (showSight) info+="    Dunkel außerhalb der Sicht";
        if (showRoutes) info+="    ─  Marsch";
        if (showSupply && (view.Connection!=null || view.FrontReport!=null))
            info+="    ━  Frei    ┄  Umweg    ×  Gesperrt";
        if (showSupply && view.FrontReport is {} front && SupplyComparison(front).Planned!=null)
            info+="    • • •  Geplant";
        if (HollowDrill && Player==InitialSide && showRoutes)
        {
            string Route(bool via) => HollowRoute.Preview(view,via) is {} p ?
                $"{Seconds(p.Walk.Ticks)} · {p.Exposed}/{p.Walk.Path.Length}" : "–";
            info=$"─  Hang  {Route(false)}     ┄  Mulde  {Route(true)}"+
                (showPost ? "      Schraffur im Blick des Postens" : "");
        }
        if (view.Own.Any(view.ArtilleryWarning)) info+="    △ !  Artillerie";
        var rect=TacticalRect;
        var tile=rect.Size/new Vector2(view.Board.Width,view.Board.Height);
        Vector2 At(Cell c) => rect.Position+new Vector2(c.X+.5f,c.Y+.5f)*tile;
        var strip=new Rect2(32,Size.Y-70,width-44,24);
        string? hint=showRoutes ? FollowHint(GetViewport().GetMousePosition(),At,strip,false) : null;
        Text(hint ?? info,32,Size.Y-52,FitTextSize(hint ?? info,width-44,width<940 ? 13 : 15),
            hint==null ? Ivory : Brass,false,width-44);
    }

    // Keep an outline on each warned squad and share the larger warning sign
    // where several squads are close together at the current map scale.
    private readonly List<(Vector2 Anchor,Vector2 Badge)> mapWarnings=[];
    private readonly HashSet<int> warnedMiniBadges=[];
    private static float WarningRadius(bool large) => large ? 12 : 8;

    private void PlaceMapWarning(Vector2 anchor,Rect2 rect,bool large,Func<Cell,Vector2> at)
    {
        // A mini-map objective can hide a squad even if its group sign is elsewhere.
        if (!large)
            for (int i=0;i<Location.Zones.Count;i++)
                if (MiniBadge(i).DistanceSquaredTo(anchor)<=8*8) warnedMiniBadges.Add(i);
        float radius=WarningRadius(large);
        foreach (var warning in mapWarnings)
            if (warning.Anchor.DistanceTo(anchor)<=2*radius) return;
        var space=rect.Grow(-radius-2);
        if (!large && Stage?.Id==Chapter.PassAttack && session.Match.Campaign!=null)
            space.Size-=Vector2.Down*16;
        bool Free(Vector2 pos)
        {
            if (!space.HasPoint(pos)) return false;
            foreach (var warning in mapWarnings)
                if (pos.DistanceTo(warning.Badge)<2*radius+3) return false;
            foreach (var unit in view.Own)
                if (session.Selection.Contains(unit.Id) && !unit.Underground(view.Tick) &&
                    pos.DistanceTo(at(unit.Cell))<radius+(large ? 15 : 8)) return false;
            for (int i=0;i<Location.Zones.Count;i++)
            {
                var badge=large ? SectorMarker(i,at(Location.Zones[i].Cell)) : MiniBadge(i);
                if (pos.DistanceTo(badge)<radius+(large ? 24 : 12)) return false;
            }
            if (Stage?.Exit is {} exit)
            {
                var point=at(exit.Cell);
                if (large ? ExitButton(point).Grow(radius).HasPoint(pos) : pos.DistanceTo(point)<radius+11) return false;
            }
            return true;
        }
        for (int step=0;step<2;step++)
        for (int i=0;i<8;i++)
        {
            var point=anchor+Vector2.FromAngle((i-1)*Mathf.Pi/4)*(radius*(2+step));
            if (!Free(point)) continue;
            mapWarnings.Add((anchor,point));
            Line(anchor,point,Ink,3);
            Line(anchor,point,Enemy,1.5f);
            return;
        }
    }

    private void DrawMapWarning(Vector2 at,bool large)
    {
        float r=WarningRadius(large);
        void Triangle(float size,Color color) => canvas.DrawColoredPolygon(
            [at+Vector2.Up*size,at+new Vector2(1,.8f)*size,at+new Vector2(-1,.8f)*size],color);
        Triangle(r+2,Ink);
        Triangle(r,Enemy);
        Line(at+Vector2.Up*r*.35f,at+Vector2.Down*r*.16f,Ink,r*.23f);
        canvas.DrawCircle(at+Vector2.Down*r*.47f,.14f*r,Ink);
    }

    private readonly record struct Delivery(IReadOnlyList<Cell> Path,bool Open,bool Detour,int? Arrival);

    private static Delivery? OwnSupply(BattleView state,int? inspected=null)
    {
        if (state.FrontReport is {} report)
        {
            int index=inspected ?? report.Focus;
            var route=report.Sectors[index];
            return new(route.Route.Trail,route.Open,route.Detour,index==report.Focus ? report.Arrival : null);
        }
        if (state.Connection is not {} link || link.Side!=state.Side) return null;
        var normal=SupplyLine.Route(state.Side,state.Map.Zones[1].Cell).ToArray();
        if (link.Detour && SupplyLine.Bypass(state) is { Length:>0 } via)
            return new([normal[0],..via],true,true,link.Arrival);
        return new(normal,link.Open,false,link.Arrival);
    }

    private bool[] tacticalSight=[];
    private void DrawMapLayers(Rect2 rect,Vector2 tile,Func<Cell,Vector2> at)
    {
        var board=view.Board;
        if (showSight)
        {
            int n=board.Width*board.Height;
            if (tacticalSight.Length!=n) tacticalSight=new bool[n];
            view.FillVisibility(tacticalSight);
            for (int y=0;y<board.Height;y++)
            {
                int start=-1;
                for (int x=0;x<=board.Width;x++)
                {
                    if (x<board.Width && !tacticalSight[y*board.Width+x])
                    {
                        if (start<0) start=x;
                    }
                    else if (start>=0)
                    {
                        Fill(new(rect.Position+tile*new Vector2(start,y),tile*new Vector2(x-start,1)),new("10202688"));
                        start=-1;
                    }
                }
            }
        }
        void Route(IEnumerable<Cell> cells,Color color,bool dashed=false)
        {
            Vector2? last=null;
            int k=0;
            foreach (var cell in cells)
            {
                var p=at(cell);
                if (last is {} from && (!dashed || k++%2==0))
                {
                    Line(from,p,Ink,5);
                    Line(from,p,color,2.4f);
                }
                last=p;
            }
        }
        if (HollowDrill)
        {
            if (showPost)
            {
                foreach (var c in board.Cells())
                    if (HollowRoute.InSight(view,c))
                        Line(at(c)+new Vector2(-tile.X,tile.Y)*.49f,at(c)+new Vector2(tile.X,-tile.Y)*.49f,new("843724c9"),2);
                Diamond(at(Location.Post),8,Ink);
                Diamond(at(Location.Post),5,Enemy);
            }
            if (showRoutes && Player==InitialSide)
            {
                foreach (bool via in new[]{false,true})
                    if (HollowRoute.Preview(view,via) is {} plan)
                        Route(plan.Walk.Path.Prepend(Location.RunnerStart),via ? Mine : Brass,via);
                if (marchPlan is {} done && HollowRoute.Preview(view,false)==null)
                    Route(done.Walk.Path.Prepend(Location.RunnerStart),done.Sheltered ? Mine : Brass,done.Sheltered);
                foreach (var (cell,name) in new[]{(Location.RunnerStart,"Start"),(Location.RunnerGoal,"Ziel")})
                {
                    var p=at(cell);
                    Fill(new(p+new Vector2(8,-11),new Vector2(48,22)),Ink);
                    Text(name,p.X+32,p.Y+5,14,Ivory,true);
                }
            }
        }
        if (showRoutes)
        {
            foreach (var unit in view.Own)
                if (session.Selection.Contains(unit.Id) && unit.Target is Cell goal &&
                    Battle.PreviewWalk(view,unit,goal) is {} trip)
                    Route(trip.Path.Prepend(unit.Cell),Mine);
            // Drafts can address different recipients and include non-move
            // orders. Only the numbered goals are known until execution.
            int number=0;
            foreach (var (cell,append) in session.RoutePreview)
            {
                var point=at(cell);
                canvas.DrawCircle(point,10,Ink);
                Text((++number).ToString(),point.X,point.Y+5,14,append ? Brass : Mine,true);
                if (append) Text("+",point.X+12,point.Y+5,14,Brass);
            }
        }
        if (!showSupply) return;
        var comparison=view.FrontReport is {} report ? SupplyComparison(report) : default;
        if (OwnSupply(view,comparison.Current?.Zone) is {} line)
        {
            Route(line.Path,line.Open ? Brass : Enemy,line.Detour || !line.Open);
            if (comparison.Planned is {} change)
            {
                // Leave gaps so the current route remains visible on shared stretches.
                for (int i=0;i<change.Path.Trail.Length;i+=2)
                {
                    var p=at(change.Path.Trail[i]);
                    canvas.DrawCircle(p,4,Ink);
                    canvas.DrawCircle(p,2.7f,PlannedInk);
                }
            }
            if (!line.Open && line.Path.Count>0)
            {
                // A crossed route key at the origin means the whole route is
                // unavailable. No claim is made about the position of a break.
                var p=at(line.Path[0]);
                Fill(new(p+new Vector2(10,-11),new Vector2(82,22)),Ink);
                Text("× Gesperrt",p.X+14,p.Y+5,14,Enemy);
            }
        }
    }
}
