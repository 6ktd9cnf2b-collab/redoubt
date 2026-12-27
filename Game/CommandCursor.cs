using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private bool shiftDown,altDown;
    private bool DirectBarrage => altDown && Commands.Units.Any(p=>p.Kind.Artillery());
    private Piece? SingleMedic => Commands.Units.FirstOrDefault(p=>p.Kind==Kind.Medic) is Piece medic &&
        Commands.Units.Count(p=>p.Kind==Kind.Medic)==1 ? medic : null;

    private IEnumerable<Piece> SupportTargets(Kind role)
    {
        if (role==Kind.Pioneer) return view.Own.Where(p=>p.Damaged(view.Tick));
        var medic=Commands.Units.FirstOrDefault(p=>p.Kind==Kind.Medic);
        return medic==null ? [] : view.Own.Where(p=>view.CanTreat(medic,p));
    }

    private Cell SupportPoint(Kind role) => AtCursor(SupportTargets(role))?.Cell ?? hover;

    // Model, garrison badge and terrain can project to different cells. Use
    // the same hit test for the pointer as for a right click or Ctrl-click.
    private Cell RightPoint()
    {
        if (DirectBarrage) return AtCursor(view.Contacts)?.Nearest(hover) ?? HouseAtCursor() ?? hover;
        Piece? friendly=null;
        if (SingleMedic is Piece medic) friendly=AtCursor(view.Own.Where(p=>p.PatientOf(medic,view.Tick)));
        if (friendly==null && Commands.Units.Any(p=>p.Kind==Kind.Pioneer)) friendly=AtCursor(SupportTargets(Kind.Pioneer));
        if (friendly==null && Commands.Units.Any(p=>p.Flight!=null))
            friendly=AtCursor(view.Own.Where(p=>p.Kind==Kind.Airfield && p.Ready(view.Tick)));
        return friendly?.Cell ?? AtCursor(view.Contacts)?.Nearest(hover) ??
            (CanAttackHouses || Commands.HasGround ? HouseAtCursor() : null) ?? hover;
    }

    private (string Text,TargetAction? Action,OrderKind? Icon) CursorCommand(out CommandTarget? plan)
    {
        plan=null;
        if (Stopped || Inspecting || Tactical || AutonomyOpen || drag!=null || blueprint!=null ||
            Commands.Units.Length==0 || !OnMap(cursor) || OverRouteLabel) return default;
        if (assisting is Kind role)
        {
            var at=SupportPoint(role);
            if (!SupportTargets(role).Any(p=>p.Cell==at)) return ("Ziel wählen",TargetAction.Invalid,null);
            return role==Kind.Medic ? ("Versorgen",TargetAction.Treat,null) : ("Reparieren",TargetAction.Repair,null);
        }
        // Target modes have their own validity overlays. Right-click cancels.
        if (plotting!=null || special!=null) return default;
        if (DirectBarrage)
        {
            var field=RightPoint();
            return BarrageError(field) is string why ? (why,TargetAction.Invalid,null) :
                (view.Visible(field) ? "Trommelfeuer" : "Trommelfeuer · verdeckt",TargetAction.Attack,null);
        }
        if (ZoneAt(cursor) is int z)
            return Commands.Units.Any(p=>p.Kind.Captures()) ? ($"{Letter(z)} einnehmen",null,OrderKind.Capture)
                : ("Kein Einnahmetrupp",TargetAction.Invalid,null);
        var point=RightPoint();
        if (!view.Board.Contains(point)) return default;
        if (!altDown && session.Attempt?.Lesson.Start.Id==LessonBook.Route)
            return ("Vorrücken",null,OrderKind.Advance);
        if (AimRequired(point)) return ("Ausrichten",TargetAction.Attack,null);
        plan=view.PlanCommand(session.Selection,point,altDown);
        bool relocate=plan.Guns.Length>0 && Battle.GunDestinationError(view,session.Selection,point)==null;
        if (plan.Action==TargetAction.Relocate && !relocate)
            return ("Kein Stellplatz",TargetAction.Invalid,null);
        if (plan.Action==TargetAction.Invalid && relocate)
            return ("Verlegen",TargetAction.Relocate,null);
        if (plan.Action==TargetAction.Occupied)
            return ("Besetzt",TargetAction.Invalid,null);
        string label=plan.Action switch
        {
            TargetAction.Repair=>"Reparieren", TargetAction.Treat=>"Versorgen", TargetAction.Recall=>"Rückflug",
            TargetAction.Shelter=>"In Deckung", TargetAction.Entrench=>"Stellung beziehen", TargetAction.Storm=>"Erstürmen",
            TargetAction.Position=>PositionLabel, TargetAction.Occupy=>"Besetzen", TargetAction.Attack=>"Angreifen",
            TargetAction.Relocate=>"Verlegen", TargetAction.Move=>"Vorrücken", TargetAction.Wait=>"Daneben warten",
            _=>"Kein Ziel"
        };
        if (relocate && plan.Participants.Length>0) label+=" + Verlegen";
        return (label,plan.Action,null);
    }

    private void SupportIcon(Kind role,Vector2 center,Color tint)
    {
        if (role==Kind.Medic)
        {
            Line(center+Vector2.Up*8,center+Vector2.Down*8,tint,5);
            Line(center+Vector2.Left*8,center+Vector2.Right*8,tint,5);
        }
        else
        {
            Line(center+new Vector2(-8,8),center+new Vector2(3,-3),tint,4);
            canvas.DrawArc(center+new Vector2(4,-4),5,0,Mathf.Pi*1.5f,18,tint,3,true);
        }
    }

    private int CursorRecipients(TargetAction? action,OrderKind? icon,CommandTarget? plan)
    {
        if (action==TargetAction.Invalid) return 0;
        if (icon==OrderKind.Capture) return Recipients(ButtonFor(OrderKind.Capture) with {Scope=UnitScope.Ground});
        if (action==TargetAction.Storm) return Commands.Assault.Count;
        if (DirectBarrage) return SelectedGuns().Count(p=>Battle.CanBombard(p,Location,RightPoint()));
        if (action==TargetAction.Repair) return Recipients(repair);
        if (action is TargetAction.Treat or TargetAction.Occupy || special!=null) return 1;
        if (action==TargetAction.Relocate) return SelectedGuns().Length;
        if (plan==null) return Commands.Units.Length;
        int n=plan.Participants.Length;
        if (action==TargetAction.Position) n=Recipients(ButtonFor(OrderKind.Advance));
        else if (plan.Group!=null && Commands.Platoon is { Direct:true } group)
            n=group.Following;
        else if (action==TargetAction.Attack)
            n=Commands.Units.Count(p=>plan.Participants.Contains(p.Id) && p.Stats.Power>0);
        if (plan.Guns.Length>0 && Battle.GunDestinationError(view,session.Selection,RightPoint())==null)
            n+=plan.Guns.Length;
        return n;
    }

    private string? CursorOrder(out TargetAction? action,out OrderKind? icon,out int count)
    {
        var command=CursorCommand(out var plan);
        var label=command.Text;
        action=command.Action;
        icon=command.Icon;
        count=0;
        if (string.IsNullOrEmpty(label)) return null;
        count=CursorRecipients(action,icon,plan);
        if (count>0) label+=$" · {count}";
        if (count>0 && !Targeting)
        {
            if (AppendOrder) label="+ "+label;
            else if (session.Planning) label+=" · Ersetzt";
            else if (DirectBarrage) label+=" · Sofort";
        }
        return label;
    }

    private void DrawCommandCursor()
    {
        var label=CursorOrder(out var action,out var icon,out int count);
        if (label==null) return;
        if (arrivalHint!=null && count>0) label+="  ·  "+arrivalHint;
        var tint=action switch
        {
            TargetAction.Attack or TargetAction.Invalid or TargetAction.Storm=>Enemy,
            TargetAction.Treat or TargetAction.Repair or TargetAction.Shelter=>ShelterTint,
            TargetAction.Relocate or TargetAction.Position=>Brass, _=>Mine
        };
        var detail=count>0 ? terrainHint : null;
        float width=34+Mathf.Max(interfaceFont.GetStringSize(label,fontSize:13).X,
            detail==null ? 0 : interfaceFont.GetStringSize(detail,fontSize:12).X);
        float height=detail==null ? 24 : 40;
        float x=cursor.X+width+22<Size.X ? cursor.X+16 : cursor.X-width-16;
        float y=cursor.Y+height+20<BottomEdge ? cursor.Y+16 : cursor.Y-height-12;
        Fill(new(x,y,width,height),new Color(Ink,.83f));
        var center=new Vector2(x+14,y+12);
        void Stroke(float a,float b,float c,float d,float w=2) =>
            Line(center+new Vector2(a,b),center+new Vector2(c,d),tint,w);
        switch (action)
        {
            case TargetAction.Treat or TargetAction.Repair:
                SupportIcon(action==TargetAction.Treat ? Kind.Medic : Kind.Pioneer,center,tint);
                break;
            case TargetAction.Occupy:
                Stroke(-10,0,0,-9); Stroke(0,-9,10,0); Stroke(-7,-2,-7,8);
                Stroke(-7,8,7,8); Stroke(7,8,7,-2); Stroke(0,8,0,1,4);
                break;
            case TargetAction.Relocate:
                Stroke(-9,2,5,2,3); Stroke(0,1,10,-7,3);
                canvas.DrawCircle(center+new Vector2(-3,4),5,tint,false,2,true);
                break;
            case TargetAction.Invalid:
                canvas.DrawCircle(center,9,tint,false,2,true); Stroke(-6,6,6,-6);
                break;
            default:
                OrderIcon(icon ?? action switch
                {
                    TargetAction.Storm=>OrderKind.Assault, TargetAction.Shelter=>OrderKind.Cover, TargetAction.Entrench=>OrderKind.Hold,
                    TargetAction.Attack=>OrderKind.Attack, TargetAction.Recall=>OrderKind.Retreat,
                    TargetAction.Position=>OrderKind.Hold, _=>OrderKind.Advance
                },center,tint);
                break;
        }
        Text(label,x+27,y+17,13,Ivory);
        if (detail!=null) Text(detail,x+27,y+33,12,Brass);
    }
}
