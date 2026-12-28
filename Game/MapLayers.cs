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
        string info="■  Eigene    ◆  Gegner    ○  Trichter    ×  Ruine";
        if (showSight) info+="    Dunkel außerhalb der Sicht";
        if (showRoutes) info+="    ─  Marsch";
        if (showSupply && (view.Connection!=null || view.FrontReport!=null))
            info+="    ━  Frei    ┄  Umweg    ×  Gesperrt";
        if (HollowDrill && Player==InitialSide && showRoutes)
        {
            string Route(bool via) => HollowRoute.Preview(view,via) is {} p ?
                $"{Seconds(p.Walk.Ticks)} · {p.Exposed}/{p.Walk.Path.Length}" : "–";
            info=$"─  Hang  {Route(false)}     ┄  Mulde  {Route(true)}"+
                (showPost ? "      Schraffur im Blick des Postens" : "");
        }
        var rect=TacticalRect;
        var tile=rect.Size/new Vector2(view.Board.Width,view.Board.Height);
        Vector2 At(Cell c) => rect.Position+new Vector2(c.X+.5f,c.Y+.5f)*tile;
        var strip=new Rect2(32,Size.Y-70,width-44,24);
        string? hint=showRoutes ? FollowHint(GetViewport().GetMousePosition(),At,strip,false) : null;
        Text(hint ?? info,32,Size.Y-52,width<940 ? 13 : 15,hint==null ? Ivory : Brass,false,width-44);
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
        if (showSupply && OwnSupply(view,sectorIndex) is {} line)
        {
            Route(line.Path,line.Open ? Brass : Enemy,line.Detour || !line.Open);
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
