using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private readonly Node2D attackLayer=new();
    private bool attackOpen,slowLine;
    private Cell attackTarget;
    private int startDelay,agendaIndex;
    private string attackHint="";
    private BattleView? routeView;
    private int routeGroup;
    private Cell routeGoal;
    private MarchRoutes? choices;
    private readonly List<Rect2> routeLabels=[];
    private readonly List<Rect2> routeSymbols=[];
    private bool OverRouteLabel => attackOpen && session.Planning && routeLabels.Any(r=>r.HasPoint(cursor));
    internal Rect2 AttackBox => new(Size.X-366,Header+8,356,468);
    private Rect2 AttackOverlay => attackOpen && session.Planning ? AttackBox : default;
    private Rect2 PostLabel => new(Screen(Location.Post)-new Vector2(32,46),new(64,20));
    private string AttackBattery => BatteryRows is [var b] ? $"{b.Key} · {b.Strength}   ›" : "Batterie ›";
    private Rect2 AttackButton(int x,int y,int width,int height=29) =>
        new(AttackBox.Position+new Vector2(x,y),new(width,height));

    private void ResetAttack()
    {
        routeLabels.Clear();
        startDelay=agendaIndex=0;
        slowLine=false;
        attackTarget=Location.Zones.Count==0 ? Location.Base(Player) : Location.Zones[Math.Min(1,Location.Zones.Count-1)].Cell;
    }

    private void OpenAttack()
    {
        routeLabels.Clear();
        if (session.Planning && attackOpen) { attackOpen=false; UpdateCursor(); return; }
        if (!session.Planning) BeginPlan();
        if (!session.Planning) return;
        bridgesOpen=false;
        attackOpen=true;
        attackHint="";
        if (session.Selection.Count==0 && view.Platoons.Length>0) SelectColumn(0);
        else Choose(null);
    }

    private void SelectColumn(int index)
    {
        var group=view.Platoons[index];
        session.Select(view.Members(group.Number).Select(p=>p.Id),false);
        Choose(null);
    }

    private int SelectedColumn() => Battle.CompletePlatoons(view,session.Selection) is [var chosen] ?
        Array.IndexOf(view.Platoons,chosen) : -1;

    private void Chip(Rect2 box,string label,Color tint,bool lit=false)
    {
        Fill(box,box.HasPoint(cursor) ? Hover : lit ? Active : new Color("223032"));
        Frame(box,lit ? tint : Hairline);
        int size=14;
        while (size>11 && interfaceFont.GetStringSize(label,fontSize:size).X>box.Size.X-8) size--;
        Text(label,box.GetCenter().X,box.GetCenter().Y+5,size,tint,true);
    }

    private static string Span(int ticks) => $"{ticks/(double)Battle.TicksPerSecond:0.##} s";
    private string GoalName(Cell c)
    {
        for (int i=0;i<Location.Zones.Count;i++) if (Location.Zones[i].Cell==c) return Letter(i);
        return c.ToString();
    }

    private void DrawCourse(MarchRoute path,Color tint,int offset)
    {
        Vector2 At(Cell c) => Screen(c)+Vector2.Down*offset;
        var prev=At(path.Start);
        foreach (var leg in path.Legs)
        {
            var next=At(leg.At);
            if (OnMap(prev) && OnMap(next))
            {
                var shade=leg.Threat || leg.Exposed ? Enemy : tint;
                var stop=leg.Unknown ? prev.Lerp(next,.65f) : next;
                Line(prev,stop,Ink,6);
                Line(prev,stop,shade,leg.Slow ? 4 : 2);
            }
            prev=next;
        }
    }

    private void DrawLegs(MarchRoute path,Color tint,int offset)
    {
        foreach (var leg in path.Legs)
        {
            var next=Screen(leg.At)+Vector2.Down*offset;
            if (!OnMap(next)) continue;
            routeSymbols.Add(new Rect2(next,Vector2.Zero).Grow(9));
            bool danger=leg.Threat || leg.Exposed;
            if (leg.Cover)
            {
                Fill(new(next-Vector2.One*6,Vector2.One*12),Ink);
                Frame(new(next-Vector2.One*5,Vector2.One*10),Mine,2);
            }
            if (!leg.Slow && !danger) continue;
            if (leg.Cover)
            {
                next.Y+=offset*3;
                routeSymbols.Add(new Rect2(next,Vector2.Zero).Grow(9));
            }
            canvas.DrawCircle(next,8,Ink);
            if (leg.Slow) Line(next+new Vector2(-4,5),next+new Vector2(4,5),tint,1.5f);
            Text(leg.Threat ? "!" : leg.Exposed ? "P" : "≋",next.X,next.Y+3,12,danger ? Enemy : tint,true);
        }
    }

    private Rect2? RouteSpace(Vector2 anchor,bool below)
    {
        if (!OnMap(anchor)) return null;
        // Keep the caption on its side of the path. The panel retains both
        // estimates even if the remaining field is too crowded for a copy.
        foreach (int rise in new[]{59,93,127,161})
        foreach (int shift in new[]{0,-62,62,-114,114})
        {
            var box=new Rect2(anchor+new Vector2(shift-117,(below ? rise : -rise)-28),new Vector2(234,56));
            var safe=box.Grow(4);
            if (!FieldArea.Encloses(safe) || occupiedLabels.Any(r=>safe.Intersects(r)) ||
                Markers.Any(m=>safe.Intersects(m.Label)) || routeLabels.Any(r=>safe.Intersects(r)) ||
                routeSymbols.Any(r=>safe.Intersects(r))) continue;
            return box;
        }
        return null;
    }

    private void RouteLabel(MarchRoute path,string name,bool below,bool riskier)
    {
        if (path.Legs.Length<4) return;
        var anchor=Screen(path.Legs[path.Legs.Length/2].At);
        if (RouteSpace(anchor,below) is not {} box) return;
        routeLabels.Add(box);
        var center=box.GetCenter();
        var edge=riskier ? Enemy : below ? Mine : Brass;
        string time=Span(path.Ticks+startDelay*Battle.TicksPerSecond);
        string danger=path.Danger switch
        {
            0=>"Keine bekannte Gefahr",
            1=>"1 gefährdetes Feld",
            _=>$"{path.Danger} gefährdete Felder"
        };
        Line(anchor,center,edge,1.5f);
        Plate(box,5);
        Fill(new(box.Position+new Vector2(4,6),new(3,44)),edge);
        Text($"{name}   ·   +{time}",center.X,center.Y-5,16,Ivory,true);
        Text(danger,center.X,center.Y+16,15,edge,true);
    }

    internal static string FireNotice(FireDanger danger,FireConflict? conflict=null)
    {
        if (conflict is {} hit && danger is FireDanger.Preview or FireDanger.Planned)
        {
            string unit=hit.Platoon is int number ? $"Zug {number}" : "Eigene";
            string location=hit.OnRoute ? "Weg" : "Standort";
            string stage=danger==FireDanger.Preview ? "Vorschau" : "Geplant";
            return $"{unit} · Linie {hit.Line} · {location} gefährdet · {stage}";
        }
        return danger switch
        {
            FireDanger.Incoming => "Geschoss im Flug · Eigene gefährdet",
            FireDanger.Rolling => "Walze läuft · Eigene im Feuerbereich",
            FireDanger.Planned => "Vorgemerkt · Eigene im Feuerbereich",
            FireDanger.Preview => "Vorschau · Eigene im Feuerbereich",
            _ => "Kein bekannter Eigenbeschuss · Streuung möglich"
        };
    }

    private void DrawFireLines(Dispatch order,bool preview,int? firstRisk)
    {
        var barrage=new RollingFire(Player,order.Due+1,false,order.Slow) { Target=order.Goal };
        for (int step=0;step<RollingFire.Steps;step++)
        {
            int x=barrage.Column(step);
            var start=Screen(new(x,order.Goal.Y-1));
            var end=Screen(new(x,order.Goal.Y+2));
            if (!OnMap(start) || !OnMap(end)) continue;
            bool hot=step+1==firstRisk;
            routeSymbols.Add(new Rect2(start,Vector2.Zero).Expand(end).Grow(11));
            var color=new Color(Enemy,hot ? .96f : .45f);
            if (preview) canvas.DrawDashedLine(start,end,color,hot ? 6 : 4,7);
            else Line(start,end,color,hot ? 7 : 5);
            canvas.DrawCircle(start,hot ? 10 : 9,hot ? Enemy : Ink);
            if (hot) canvas.DrawCircle(start,10,Ivory,false,1.5f,true);
            Text((step+1).ToString(),start.X,start.Y+4,12,hot ? Ink : Enemy,true);
        }
    }

    private void DrawFireRisk(FireWarning warning)
    {
        foreach (var unit in view.Own)
        {
            if (!warning.Troops.Contains(unit.Id)) continue;
            var at=Marker(unit);
            if (!OnMap(at)) continue;
            routeSymbols.Add(new Rect2(at,Vector2.Zero).Grow(17));
            canvas.DrawCircle(at,14,Ink,false,5,true);
            canvas.DrawCircle(at,14,Enemy,false,3,true);
        }
    }

    private void DrawAttack()
    {
        routeLabels.Clear();
        routeSymbols.Clear();
        if (!attackOpen || !session.Planning)
        {
            if (session.Opportunity(view) is {} message)
            {
                var r=new Rect2(Size.X*.5f-295,Header+5,590,27);
                Plate(r,4);
                Text(message,r.Position.X+12,r.Position.Y+18,13,Brass,maxWidth:r.Size.X-24);
            }
            return;
        }
        int index=SelectedColumn();
        int number=index<0 ? 0 : view.Platoons[index].Number;
        if (!ReferenceEquals(routeView,view) || routeGroup!=number || attackTarget!=routeGoal)
        {
            (routeView,routeGroup,routeGoal)=(view,number,attackTarget);
            choices=number==0 ? null : Battle.Compare(view,number,attackTarget);
        }
        var queue=session.ScheduleFor(view);
        bool rolling=session.Match.DrillAttacker==Player;
        bool firing=session.Match.ActiveBarrage(Player)!=null;
        var fire=session.FirePreview(view,attackTarget,startDelay,rolling,slowLine);
        var warning=session.FireWarning(view,queue,fire);
        var planned=queue.FirstOrDefault(d=>d.Rolling);
        routeSymbols.Add(new Rect2(Screen(attackTarget),Vector2.Zero).Grow(17));
        foreach (var shell in queue.Where(d=>d.Fire && !d.Rolling))
            if (OnMap(Screen(shell.Goal))) canvas.DrawCircle(Screen(shell.Goal),20,Enemy,false,3,true);
        if (planned!=null && warning.Stage!=FireDanger.Preview)
            DrawFireLines(planned,false,warning.Conflict?.Line);
        else if (fire is { Rolling:true } && session.BarrageError(fire)==null)
            DrawFireLines(fire,true,warning.Conflict?.Line);
        if (choices?.Sheltered is {} safe) DrawCourse(safe,Mine,4);
        if (choices!=null) DrawCourse(choices.Direct,Brass,-4);
        if (choices?.Sheltered is {} sheltered) DrawLegs(sheltered,Mine,4);
        if (choices!=null) DrawLegs(choices.Direct,Brass,-4);
        DrawFireRisk(warning);
        if (OnMap(Screen(attackTarget))) canvas.DrawCircle(Screen(attackTarget),15,Ivory,false,2,true);
        if (Coordinated && OnMap(Screen(Location.Post)))
        {
            var post=Screen(Location.Post)+Vector2.Up*32;
            Fill(PostLabel,Ink);
            Text("P  Posten",post.X,post.Y,12,Brass,true);
        }
        bool compareSlope=Coordinated && number==1 && attackTarget==Location.Zones[1].Cell &&
            choices!=null && choices.Direct.Start.Y<Location.Post.Y-3 && choices.Direct.Start.X<Location.Post.X;
        if (choices?.Sheltered is {} alternate)
        {
            RouteLabel(choices.Direct,compareSlope ? "Hang" : "Direkt",false,choices.Direct.Danger>alternate.Danger);
            RouteLabel(alternate,compareSlope ? "Mulde" : "Deckung",true,false);
        }
        var box=AttackBox;
        Plate(box);
        var a=box.Position;
        void Row(string s,int y,Color color,int size=13) => Text(s,a.X+14,a.Y+y,size,color,maxWidth:329);
        Title("Angriffsplan",a.X+14,a.Y+27,21,Brass);
        Chip(AttackButton(272,8,70,25),"F6   ×",Muted);
        Chip(AttackButton(14,42,110),number>0 ? $"Zug {number}   ›" : "Zug wählen",Mine,number>0);
        Chip(AttackButton(131,42,97),$"Ziel {GoalName(attackTarget)} ›",Ivory);
        Chip(AttackButton(235,42,107),AttackBattery,Ivory);
        Row("⇧ + Klick setzt das Ziel auch auf freies Gelände.",89,Muted);
        Chip(AttackButton(14,99,47),"−5",Ivory);
        Chip(AttackButton(67,99,38),"−",Ivory);
        Text($"Start +{startDelay} s",a.X+177,a.Y+119,15,Brass,true);
        Chip(AttackButton(250,99,38),"+",Ivory);
        Chip(AttackButton(295,99,47),"+5",Ivory);
        void RouteRow(MarchRoute? path,bool sheltered,int y,Color tone)
        {
            string label=compareSlope ?
                sheltered ? "Mulde" : "Hang" : sheltered ? "Deckung" : "Direkt";
            Chip(AttackButton(14,y,85),label,path!=null ? tone : Muted,path!=null);
            string info=path==null ? sheltered ? "Kein sichererer Weg bekannt" :
                number==0 ? "Einen ganzen Zug wählen" : "Kein Marschweg" :
                $"+{Span(path.Ticks+startDelay*Battle.TicksPerSecond)}  Weggefahr {path.Danger}  {path.Shelter} □  {path.Unknown} ?";
            Text(info,a.X+108,a.Y+y+20,13,path==null ? Muted : tone,maxWidth:235);
        }
        RouteRow(choices?.Direct,false,140,Brass);
        RouteRow(choices?.Sheltered,true,175,Mine);
        Row("! Kontakt   P Posten   ≋ langsam   □ Deckung",223,Ivory);
        Row("? gestrichelt · unbekannt      Ankunft der Spitze",241,Muted);
        Chip(AttackButton(14,253,116),firing ? "Walze stoppen" : rolling ? "Walze auf B" : "Feuerstoß",firing ? Enemy : fire==null ? Muted : Brass);
        if (rolling) Chip(AttackButton(137,253,84),slowLine ? "Langsam" : "Normal",Ivory);
        if (firing) Row("Fliegende Geschosse bleiben wirksam.",300,Brass);
        else if (session.Match.Rolling?.Side==Player) Row("Walze gestoppt.",300,Brass);
        else if (fire is { Rolling:true } && session.BarrageError(fire) is string reason) Row(reason,300,Muted);
        else if (fire!=null)
        {
            Text($"{fire.Strength} Rohre · {fire.Cost} Mun.",a.X+227,a.Y+273,13,Brass);
            Row($"Flug {Span(Battle.WarningTicks)}   ·   Einschlag ab +{Span(fire.Impact-view.Tick)}",300,Ivory);
        }
        else Row(!rolling ? "Geschütze auswählen und Ziel setzen." : startDelay==60 ?
            "Feuerwalze höchstens 59 Sekunden verzögern." : "Keine freie Batterie",300,Muted);
        Row(FireNotice(warning.Stage,warning.Conflict),320,warning.Stage==FireDanger.None ? Muted : Enemy);
        Line(a+new Vector2(14,332),a+new Vector2(342,332),Hairline);
        agendaIndex=Math.Clamp(agendaIndex,0,Math.Max(0,queue.Length-1));
        if (queue.Length>0)
        {
            var entry=queue[agendaIndex];
            string effect=entry.Fire ? $" · ab +{Span(entry.Impact-view.Tick)}" : entry.Sheltered ? " · gedeckt" : " · direkt";
            string label=session.DispatchLabel(view,entry);
            Chip(AttackButton(14,341,328),$"{agendaIndex+1}/{queue.Length}  {label} → {GoalName(entry.Goal)}  +{Span(entry.Due-view.Tick)}{effect}  ›",Mine);
            Chip(AttackButton(14,378,153),"Auf Start verschieben",Ivory);
            Chip(AttackButton(174,378,88),"Streichen",Enemy);
        }
        else Row("Noch keine Zeitaufträge.",362,Muted);
        Chip(AttackButton(269,378,73),"Weiter",Mine,true);
        string hint=compareSlope && choices!.Sheltered is {} route && choices.Direct.Danger>route.Danger && route.Ticks>choices.Direct.Ticks ?
            $"Hang riskanter · Mulde kostet {Span(route.Ticks-choices.Direct.Ticks)} mehr" :
            "Zurück oben widerruft die letzte Änderung.";
        Row(attackHint.Length==0 ? hint : attackHint,429,Brass);
        Row("Leertaste bestätigt   ·   F7 öffnet den Rückblick",451,Muted);
    }

    private bool AttackClick(bool shift)
    {
        if (!AttackBox.HasPoint(cursor))
        {
            if (!shift || !OnMap(cursor)) return false;
            var target=Pick(cursor);
            if (!view.Board.Contains(target)) return true;
            attackTarget=target;
            attackHint="";
            hud.QueueRedraw();
            return true;
        }
        bool Hit(int x,int y,int w,int h=29) => AttackButton(x,y,w,h).HasPoint(cursor);
        void Result(string action,string? message)
        {
            attackHint=message ?? action;
            playtest?.Plan(view.Tick,action,session.Selection,message,attackTarget);
        }
        attackHint="";
        if (Hit(272,8,70,25)) OpenAttack();
        else if (Hit(14,42,110) && view.Platoons.Length>0) SelectColumn((SelectedColumn()+1)%view.Platoons.Length);
        else if (Hit(131,42,97) && Location.Zones.Count>0)
        {
            int k=Array.FindIndex(Location.Zones.ToArray(),z=>z.Cell==attackTarget);
            attackTarget=Location.Zones[(k+1)%Location.Zones.Count].Cell;
        }
        else if (Hit(235,42,107))
        {
            var guns=view.Batteries;
            if (guns.Length==0) attackHint="Keine Batterie einsatzbereit";
            else
            {
                int k=Array.FindIndex(guns,g=>g.Guns.Any(p=>session.Selection.Contains(p.Id)));
                session.Select(guns[(k+1)%guns.Length].Guns.Select(p=>p.Id),false);
                Choose(null);
            }
        }
        else if (Hit(14,99,47)) startDelay=Math.Max(0,startDelay-5);
        else if (Hit(67,99,38)) startDelay=Math.Max(0,startDelay-1);
        else if (Hit(250,99,38)) startDelay=Math.Min(60,startDelay+1);
        else if (Hit(295,99,47)) startDelay=Math.Min(60,startDelay+5);
        else if (Hit(14,140,85) || Hit(14,175,85))
            Result("Marsch vorgemerkt",session.PlanMarch(attackTarget,Hit(14,175,85),startDelay));
        else if (Hit(14,253,116) && session.Match.ActiveBarrage(Player)!=null)
            attackHint=session.StopBarrage();
        else if (Hit(14,253,116))
            Result("Feuer vorgemerkt",session.PlanFire(attackTarget,startDelay,session.Match.DrillAttacker==Player,slowLine));
        else if (Hit(137,253,84)) slowLine=!slowLine;
        else if (Hit(269,378,73)) EndPlan(true);
        else if (session.ScheduleFor(view) is { Length:>0 } queue)
        {
            agendaIndex=Math.Clamp(agendaIndex,0,queue.Length-1);
            if (Hit(14,341,328)) agendaIndex=(agendaIndex+1)%queue.Length;
            else if (Hit(14,378,153) || Hit(174,378,88))
            {
                bool cancel=Hit(174,378,88);
                var error=session.Edit(queue[agendaIndex],startDelay,cancel,out var replacement);
                Result(cancel ? "Gestrichen" : "Verschoben",error);
                // Sorting by start time can move the edited row past other orders.
                if (replacement!=null)
                    agendaIndex=Array.FindIndex(session.ScheduleFor(view),e=>ReferenceEquals(e,replacement));
            }
        }
        hud.QueueRedraw();
        return true;
    }
}
