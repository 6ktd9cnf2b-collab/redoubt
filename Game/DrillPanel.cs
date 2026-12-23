using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    private TrenchWork? proposedWork;
    private HollowRoute? marchPlan;
    private int departed;
    private static readonly Color Sheltered=new("6effcf"), Direct=new("ffdb67");

    private void DrawDrillBriefing(Vector2 c)
    {
        void Row(string s,int y,Color color,int size=16) => Text(s,c.X,c.Y+y,size,color,true);
        if (HollowDrill)
        {
            Row("Zwei Sanitäter erproben Weg und Sicht im Übungsgelände.",-27,Brass,17);
            Row("Wähle den kurzen Hang oder den längeren Weg durch die Mulde.",-3,Ivory);
            Row("Die rote Grenze zeigt, was vom festen Übungsposten aus zu sehen ist.",21,Ivory);
            Row("Die KI wägt die Marschzeit gegen die Zahl der einsehbaren Felder ab.",44,Ivory);
        }
        else
        {
            Row("Schicke den Pionier nach B oder schließe die Lücke im Graben.",-27,Brass,17);
            Row("Prüfe Zeit, Kosten und Anschlüsse. Ein neuer Befehl beendet die Arbeit.",-3,Ivory);
            Row("Unterbrich den Weg. Die Lieferung wartet oder nimmt die Umleitung.",21,Ivory);
            Row("Meldungen von B brauchen dann 8 s. Befehle gelten weiterhin sofort.",44,Ivory);
        }
        Row("Freie Übung   ·   F3   Seite wechseln   ·   R   Neustart",69,Muted,14);
    }

    internal Rect2 DrillButton(int i) => new(174+i*144,69,137,31);

    private bool DrillClick()
    {
        var match=session.Match;
        for (int i=0;i<(HollowDrill ? 3 : 4);i++)
        {
            if (!DrillButton(i).HasPoint(cursor)) continue;
            if (HollowDrill)
            {
                if (Player!=InitialSide) return false;
                bool? via=i==2 ? null : i==1;
                var plan=via==null ? HollowRoute.Choose(view) : HollowRoute.Preview(view,via.Value);
                if (match.SendRunner(Player,via) is string error) Notify(error);
                else
                {
                    marchPlan=plan;
                    departed=view.Tick;
                    Notify(plan!.Sheltered ? "Marsch durch die Mulde bestätigt" : "Marsch über den Hang bestätigt");
                }
            }
            else
            {
                var confirm=proposedWork;
                proposedWork=null;
                switch (i)
                {
                    case 0 when view.Connection is { Open:true } or { Work:not null }:
                        return true;
                    case 0 when confirm==null:
                        proposedWork=SupplyLine.Preview(view);
                        if (proposedWork==null) Notify("Freier Pionier in drei Feldern Abstand zur Lücke nötig");
                        break;
                    case 0:
                        Notify(match.Dig(Player,confirm!) ?? "Arbeit begonnen. Ein neuer Befehl bricht sie ab.");
                        break;
                    case 1:
                        Notify(match.Reroute(Player) ?? "Lieferung umgeleitet · 10 s länger");
                        break;
                    case 2:
                        Notify(match.InterruptLine(Player) ?? "Treffer im Graben · Weg und Leitung unterbrochen");
                        break;
                    case 3:
                        if (view.Own.FirstOrDefault(p=>p.Kind==Kind.Pioneer) is not {} pioneer)
                        {
                            Notify("Kein Pionier verfügbar");
                            break;
                        }
                        session.Select([pioneer.Id],false);
                        Notify(session.Command(Location.Zones[1].Cell));
                        break;
                }
            }
            view=session.View;
            hud.QueueRedraw();
            return true;
        }
        return false;
    }

    private void DrawDrillStrip()
    {
        Plate(MissionPlate);
        void Button(int i,string title,Color color,bool active=true)
        {
            var rect=DrillButton(i);
            Fill(rect,!active ? Ink : rect.HasPoint(cursor) ? Hover : Slate);
            Frame(rect,active ? color : Muted);
            Text(title,rect.GetCenter().X,90,15,active ? color : Muted,true);
        }
        if (HollowDrill)
        {
            Title(Location.IsSerre ? "Railway Hollow" : "Sicht am Hang",25,91,18,Brass);
            if (Player!=InitialSide)
            {
                Text("Beobachtung   ·   Prüfe, wann du den Sanitäter siehst. F3 führt zurück.",180,91,16,Ivory);
                Text("Die rote Linie gilt für den festen Übungsposten, auch wenn du ihn verlässt.",25,121,15,Enemy);
                return;
            }
            var direct=HollowRoute.Preview(view,false);
            var dip=HollowRoute.Preview(view,true);
            Button(0,"Hang",Direct,direct!=null);
            Button(1,"Mulde",Sheltered,dip!=null);
            Button(2,"KI wählt",Brass,direct!=null || dip!=null);
            Text("Rot   ·   Sichtgrenze vom Übungsposten",635,90,16,Enemy);
            Text("F3   ·   Gegenseite",Size.X-192,90,15,Muted);
            string Summary(HollowRoute? plan) => plan==null ? "Weg belegt" :
                $"{Seconds(plan.Walk.Ticks)}   ·   {plan.Exposed} Felder einsehbar";
            if (marchPlan is {} order && direct==null && dip==null)
            {
                string state=view.Own.Any(p=>p.Kind==Kind.Medic && p.Cell==Location.RunnerGoal) ? "Ziel erreicht" :
                    view.Own.Any(p=>p.Kind==Kind.Medic && p.Assignment is MarchOrder) ?
                    $"Unterwegs seit {Seconds(view.Tick-departed)}" : "Marsch beendet";
                Text($"{(order.Sheltered ? "Mulde" : "Hang")}   ·   Plan {Summary(order)}   ·   {state}",25,121,15,Ivory);
            }
            else
            {
                Text("Hang   ·   "+Summary(direct),25,121,15,Direct);
                Text("Mulde   ·   "+Summary(dip),445,121,15,Sheltered);
            }
            Text("R   ·   Wege erneut vergleichen",Size.X-283,121,15,Muted);
            return;
        }

        var line=view.Connection!;
        var plan=proposedWork ?? SupplyLine.Preview(view);
        Title("Verbindung B",25,91,18,Brass);
        Button(0,proposedWork!=null ? "Bestätigen" : line.Built ? "Reparieren" : "Ausheben",Mine,plan!=null);
        Button(1,"Umleiten +10 s",Brass,!line.Open && !line.Detour);
        Button(2,"Unterbrechen",Enemy,line.Open);
        Button(3,"Pionier zu B",Ivory);
        string shipment=line.Arrival==null ? "Lieferung wartet" : $"Lieferung in {view.DeliverySeconds} s";
        if (line.Work is {} pending && SupplyLine.Route(Player,Location.Zones[1].Cell).Where(view.Breaches.Contains).All(pending.Sites.Contains))
        {
            int afterWork=Math.Max(line.Finish,line.Due);
            if (line.Arrival==null || afterWork<line.Arrival)
                shipment=$"Lieferung voraussichtlich in {Seconds(afterWork-view.Tick)}";
        }
        Text($"Weg   ·   {line.State}   ·   {shipment}",770,90,15,line.Open ? Mine : Brass);
        string job=line.Work is {} work ? $"{work.Action}   ·   noch {Seconds(line.Finish-view.Tick)}" :
            plan!=null ? $"{plan.Action}   ·   {plan.Seconds} s   ·   {plan.Cost} Nachschub   ·   "+
                (SupplyLine.Route(Player,Location.Zones[1].Cell).Where(view.Breaches.Contains).All(plan.Sites.Contains) ?
                    $"von {SupplyLine.Rear(Player,Location.Zones[1].Cell)} bis B" : "nur Teilstück in Reichweite") :
            line.Open ? "Graben und Leitung offen   ·   Nachschub alle 30 s" : "Pionier bis auf 3 Felder an die Lücke führen";
        Text(job,25,121,15,proposedWork!=null ? Mine : Ivory);
        string news=line.Report is {} report ?
            $"B   ·   Eigene Trupps {report.Troops}   ·   gesehen {Seconds(report.Observed)}   ·   Eingang {Seconds(report.Received)}" :
            "B   ·   Noch keine Meldung";
        if (line.MessageOnWay) news+="   ·   Läufer unterwegs";
        Text(news,682,121,15,Brass);
    }

    private void DrawDrillMarkers()
    {
        void Segment(Vector2 a,Vector2 b,Color color,float width)
        {
            // A line crossing the outer screen edge is clipped by the viewport.
            if (a.X<Size.X && !OnMap(a) || b.X<Size.X && !OnMap(b)) return;
            Line(a,b,Ink,width+2);
            Line(a,b,color,width);
        }
        void Path(Cell start,Cell[] cells,Color color)
        {
            var prev=Screen(start);
            foreach (var cell in cells)
            {
                var at=Screen(cell);
                Segment(prev,at,color,3);
                if (OnMap(at)) canvas.DrawCircle(at,3,color);
                prev=at;
            }
        }
        void Pin(Cell cell,string text,Color color)
        {
            var at=Screen(cell);
            if (!OnMap(at)) return;
            canvas.DrawCircle(at,8,Ink);
            canvas.DrawCircle(at,5,color);
            float w=interfaceFont.GetStringSize(text,fontSize:14).X+14;
            var delta=cell==Location.RunnerTurn ? new Vector2(-w/2-13,0) :
                cell==Location.RunnerGoal ? new Vector2(0,25) :
                cell==Location.Post ? new Vector2(Pixels<25 ? w/2+74 : -w/2-15,0) :
                new Vector2(0,-25);
            if (at.Y+delta.Y<Header+13 || at.Y+delta.Y>BottomEdge-13) delta=new(w/2+15,0);
            var label=at+delta;
            if (!OnMap(label-new Vector2(w/2,0)) || !OnMap(label+new Vector2(w/2,0))) return;
            if (delta.Length()>55)
                Line(at+new Vector2(8,0),label-new Vector2(w/2,0),color,1);
            Fill(new(label.X-w/2,label.Y-12,w,22),Ink);
            Text(text,label.X,label.Y+4,14,color,true);
        }
        if (HollowDrill)
        {
            var post=Location.Post;
            int r=Kind.Medic.Info().Sight;
            for (int x=post.X-r;x<=post.X+r;x++)
            for (int y=post.Y-r;y<=post.Y+r;y++)
            {
                var cell=new Cell(x,y);
                if (!HollowRoute.InSight(view,cell)) continue;
                foreach (var next in Board.Cardinal(cell))
                {
                    if (HollowRoute.InSight(view,next)) continue;
                    float dx=(next.X-x)*.5f,dy=(next.Y-y)*.5f;
                    Vector2 Edge(float u,float v) => camera.UnprojectPosition(new(u,Location.SurfaceHeight(u,v),v));
                    Segment(Edge(x+dx-dy,y+dy+dx),Edge(x+dx+dy,y+dy-dx),Enemy,2);
                }
            }
            if (Player==InitialSide)
            {
                var direct=HollowRoute.Preview(view,false);
                var dip=HollowRoute.Preview(view,true);
                if (direct!=null) Path(Location.RunnerStart,direct.Walk.Path,Direct);
                if (dip!=null) Path(Location.RunnerStart,dip.Walk.Path,Sheltered);
                if (direct==null && dip==null && marchPlan is {} plan)
                    Path(Location.RunnerStart,plan.Walk.Path,plan.Sheltered ? Sheltered : Direct);
                Pin(Location.RunnerStart,"Start",Ivory);
                Pin(Location.RunnerGoal,"Ziel",Ivory);
                Pin(Location.RunnerTurn,"Mulde",Sheltered);
            }
            Pin(post,"Posten",Enemy);
        }
        else
        {
            var rear=SupplyLine.Rear(Player,Location.Zones[1].Cell);
            if (view.Connection!.Detour && SupplyLine.Bypass(view) is {} bypass) Path(rear,bypass,Brass);
            foreach (var c in SupplyLine.Route(Player,Location.Zones[1].Cell).SkipLast(1))
                if (OnMap(Screen(c))) Tile(c,view.Breaches.Contains(c) ? Enemy : Mine,proposedWork?.Sites.Contains(c)==true);
            Pin(rear,"Rückraum",Mine);
        }
    }
}
