using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    // A native double-click includes a complete single click first. That
    // click can clear the selection or centre the camera on a zone badge.
    private sealed record FieldClick(Vector2 At,int[] Units,int? Zone=null);
    private FieldClick? firstClick;

    private bool DoubleTarget(InputEventMouseButton button,FieldClick? first)
    {
        if (!button.DoubleClick || button.ButtonIndex!=MouseButton.Left || button.CtrlPressed ||
            Targeting || blueprint!=null) return false;
        if (first!=null)
        {
            if (session.Selection.Count==0)
                session.Select(first.Units.Where(id=>view.Own.Any(p=>p.Id==id && p.Commandable(view.Tick))),false);
            if (first.Zone!=null) return Commands.Units.Length>0;
        }
        if (Commands.Units.Length==0) return false;
        return MiniMap.HasPoint(cursor) || ZoneAt(cursor)!=null ||
            OnMap(cursor) && HoveredBattery==null && HoveredPlatoon==null && AtCursor(view.Own)==null;
    }

    private sealed record HeldOrder(Vector2 At,Cell Target,MouseButton Button,bool Append,bool Alt,int[] Selection);
    private HeldOrder? heldOrder;
    private double heldSeconds;
    private const double WheelDelay=.32;
    private bool WheelOpen => heldOrder!=null && heldSeconds>=WheelDelay;
    private bool appendDraft;
    private bool AppendOrder => session.Planning && appendDraft || duel==null && shiftDown;

    private void StartFieldOrder(InputEventMouseButton button)
    {
        if (Commands.Units.Length==0) { GiveOrder(RightPoint(),button.AltPressed); return; }
        heldSeconds=0;
        heldOrder=new(cursor,RightPoint(),button.ButtonIndex,AppendOrder,button.AltPressed,[..session.Selection]);
        StopEdge();
    }

    private Vector2 WheelCenter => heldOrder!.At.Clamp(new Vector2(LeftEdge+114,Header+114),
        new Vector2(Size.X-114,BottomEdge-114));

    private int WheelIndex()
    {
        var offset=cursor-WheelCenter;
        if (offset.Length()<29 || cursor.DistanceTo(heldOrder!.At)<9) return -1;
        return (Mathf.RoundToInt(offset.Angle()*4/Mathf.Pi)+8)%8;
    }

    private int? WheelZone(Cell at)
    {
        for (int i=0;i<Location.Zones.Count;i++)
            if (Location.Zones[i].Contains(at)) return i;
        return null;
    }

    // Clockwise from the right. Keep the same directions for a whole
    // platoon and one squad. The first patrol point is the pressed field.
    private OrderButton?[] WheelChoices(Cell at)
    {
        OrderButton? Find(Key key) => Commands.All.FirstOrDefault(b=>b.Key==key);
        var stop=Find(Key.S) ?? release;
        if (!Commands.HasGround)
            return [SelectedGuns().Length>0 ? new(null,"Verlegen",Key.None,"") : null,
                Find(Key.I),Commands.All.FirstOrDefault(b=>b==cease),Find(Key.T),stop,
                Commands.All.FirstOrDefault(b=>b==salvo),Find(Key.F),Commands.All.FirstOrDefault(b=>b==bombard)];
        var context=view.PlanCommand(session.Selection,at).Action switch
        {
            TargetAction.Repair => repair,
            TargetAction.Treat => aid,
            TargetAction.Occupy => new OrderButton(null,"Besetzen",Key.None,""),
            TargetAction.Storm => Find(Key.G),
            _ when WheelZone(at)!=null && Find(Key.Z) is { } capture => capture,
            _ => Commands.All.FirstOrDefault(b=>b==rejoin) ?? Find(Key.Z)
        };
        var defend=Commands.Platoon is { Direct:true } ?
            Commands.All.FirstOrDefault(b=>b.Action==Management.Defend) : null;
        return [Find(Key.M),Find(Key.U),defend ?? Find(Key.V),Find(Key.T),stop,Find(Key.D),Find(Key.F),context];
    }

    private void EndFieldOrder()
    {
        var press=heldOrder!;
        int index=WheelOpen ? WheelIndex() : -1;
        bool shortClick=!WheelOpen;
        heldOrder=null;
        hud.QueueRedraw();
        if (!session.Selection.SetEquals(press.Selection) || Stopped) return;
        if (shortClick) { GiveOrder(press.Target,press.Alt,press.Append); return; }
        if (index<0 || WheelChoices(press.Target)[index] is not { } choice || Disabled(choice)!=null) return;
        var point=press.Target;
        if (choice.Kind==null && choice.Action==null && choice!=release && choice!=rejoin && choice.Helper==null)
            GiveOrder(point,false,press.Append);
        else if (choice.Kind==OrderKind.Attack && Commands.HasGround && view.Contacts.Any(p=>p.Occupies(point)))
            GiveOrder(point,false,press.Append);
        else if (choice.Kind==OrderKind.Attack && Commands.HasGround && view.StandingHouse(point) && SelectedGuns().Length==0)
            GiveOrder(point,true,press.Append);
        else if (choice.Kind is OrderKind.Advance or OrderKind.Assault or OrderKind.Barrage or OrderKind.Salvo or
            OrderKind.Patrol or OrderKind.FireLine || choice.Helper!=null)
        {
            Issue(choice);
            if (Targeting) PlotPoint(point);
            lineDrag=null;
        }
        else Issue(choice,choice.Kind==OrderKind.Capture ? WheelZone(point) : null,press.Append);
    }

    private static readonly Vector2[][] Sectors=Enumerable.Range(0,8).Select(i=>
    {
        var arc=Enumerable.Range(0,13).Select(j=>Vector2.FromAngle((i-.5f+j/12f)*Mathf.Pi/4)).ToArray();
        return arc.Select(v=>v*108).Concat(arc.Reverse().Select(v=>v*29)).ToArray();
    }).ToArray();

    private string WheelLabel(OrderButton order,Cell at) =>
        order==assault ? "Sturm" : order==cease ? "Stopp" :
        order==rejoin ? "Zum Zug" : order.Action==Management.Defend ? "Hier sichern" :
        order==salvo ? "Feuerstoß" : order==bombard ? "Trommel" : order==fireLine ? "Sperre" :
        order==repair ? "Reparatur" : order==aid ? "Hilfe" : order.Kind switch
        {
            OrderKind.Attack => "Angriff",
            OrderKind.Capture => WheelZone(at) is int z ? $"Ziel {Letter(z)}" : "Nächstes",
            OrderKind.Advance => "Vorrücken", _ => Caption(order)
        };

    private void DrawWheel()
    {
        var center=WheelCenter;
        var choices=WheelChoices(heldOrder!.Target);
        var active=WheelIndex();
        if (heldOrder.At.DistanceTo(center)>108)
            Line(heldOrder.At,center+center.DirectionTo(heldOrder.At)*108,Brass);
        canvas.DrawSetTransform(center);
        for (int i=0;i<8;i++)
        {
            var order=choices[i];
            bool available=order!=null && Disabled(order)==null;
            bool hot=i==active && available;
            canvas.DrawColoredPolygon(Sectors[i],hot ? Mine : new Color(Ink,available ? .84f : .45f));
            Line(Sectors[i][0],Sectors[i][^1],new Color(Bronze,.6f));
            if (order==null) continue;
            var at=Vector2.FromAngle(i*Mathf.Pi/4)*new Vector2(70,78);
            if (i%2==1) at=new(Mathf.Sign(at.X)*54,Mathf.Sign(at.Y)*47);
            var tint=!available ? Muted : hot ? Ink : Ivory;
            CommandIcon(order,at-Vector2.Down*7,hot || !available ? tint : Brass);
            string label=WheelLabel(order,heldOrder.Target);
            int size=interfaceFont.GetStringSize(label,fontSize:12).X>(i%2==1 ? 51 : 63) ? 11 : 12;
            Text(label,at.X,at.Y+14,size,tint,true);
        }
        canvas.DrawCircle(Vector2.Zero,108,Bronze,false,1,true);
        canvas.DrawCircle(Vector2.Zero,29,Bronze,false,1,true);
        canvas.DrawSetTransform(Vector2.Zero);
    }

    private Rect2 PlanBar => new(9,6,Mathf.Min(460,ObjectivePlate.Position.X-20),51);
    private Rect2 PlanButtonAt(int i)
    {
        float width=(PlanBar.Size.X-108)/4;
        return new(PlanBar.Position+new Vector2(102+width*i,7),new(width,37));
    }

    private void PlanClick()
    {
        if (cursor.X<PlanButtonAt(0).Position.X) { OpenAttack(); return; }
        for (int i=0;i<4;i++)
            if (PlanButtonAt(i).HasPoint(cursor))
            {
                if (i==0) appendDraft=!appendDraft;
                else if (i==1) session.UndoDraft();
                else if (i==2) RequestDiscard();
                else EndPlan(true);
                hud.QueueRedraw();
                return;
            }
    }

    internal void BeginPlan()
    {
        if (!session.BeginPlan()) return;
        appendDraft=false;
        ResetAttack();
        ShowActions();
        Notify("Zeit angehalten · Rechtsklick plant, Umschalt hängt an");
    }

    private void EndPlan(bool apply)
    {
        appendDraft=false;
        attackOpen=false;
        session.FinishPlan(apply);
        CancelPlot();
        view=session.View;
        Notify(apply ? session.PlanFeedback ?? "Plan übernommen" : "Plan verworfen");
        ShowActions();
    }

    private void DrawPlanning()
    {
        Plate(PlanBar,6);
        Text("Plan   F6",PlanBar.Position.X+14,28,13,Brass);
        Text($"{session.DraftCount} geplant",PlanBar.Position.X+14,45,12,Ivory);
        string[] labels=["Anhängen","Zurück","Verwerfen","Weiter"];
        for (int i=0;i<4;i++)
        {
            var r=PlanButtonAt(i);
            bool lit=i==0 && appendDraft || i==3;
            if (r.HasPoint(cursor) || i==0 && appendDraft) Fill(r,r.HasPoint(cursor) ? Hover : Active);
            Line(r.Position+Vector2.Down*5,r.Position+Vector2.Down*32,Burnish);
            Text(labels[i],r.GetCenter().X,r.GetCenter().Y+5,13,lit ? Mine : Ivory,true);
        }
    }

    // The strip also reaches orders without a waypoint and overlapping goals.
    internal string? FollowHint(Vector2 pointer,Func<Cell,Vector2> at,Rect2 strip,bool fallback)
    {
        var steps=session.FollowupPreview.ToArray();
        if (steps.Length==0) return null;
        int index=-1;
        if (strip.HasPoint(pointer))
            index=Math.Min(steps.Length-1,(int)(steps.Length*(pointer.X-strip.Position.X)/strip.Size.X));
        else
        {
            float radius=16;
            for (int i=0;i<steps.Length;i++)
            {
                float distance=steps[i].Point is Cell p ? pointer.DistanceTo(at(p)) : float.PositiveInfinity;
                if (steps[i].End is Cell end) distance=Math.Min(distance,pointer.DistanceTo(at(end)));
                if (distance>radius) continue;
                radius=distance;
                index=i;
            }
        }
        if (index<0 && !fallback) return null;
        index=Math.Max(0,index);
        var step=steps[index];
        string target=step.Point==null ? step.Name : step.End==null ? $"Ziel {step.Number}+" :
            $"Ziele {step.Number}+ / {step.Number+1}+";
        string count=steps.Length>1 ? $" {index+1}/{steps.Length} ↔" : "";
        string full=$"Folge{count}   ·   {target}   ·   {step.Reason}";
        if (strip.Size.X<=0 || interfaceFont.GetStringSize(full,fontSize:13).X<=strip.Size.X) return full;
        // A mixed selection shares this line with the ammunition reserve.
        string marker=step.Point==null ? step.Name : $"{step.Number}+";
        string compact=$"{marker} · {step.Reason}";
        string numbered=$"{index+1}/{steps.Length} · {compact}";
        return steps.Length>1 && interfaceFont.GetStringSize(numbered,fontSize:11).X<=strip.Size.X ? numbered : compact;
    }

    private void DrawRouteNumbers()
    {
        int n=0;
        foreach (var (cell,append) in session.RoutePreview)
        {
            n++;
            var at=Screen(cell);
            if (!OnMap(at)) continue;
            canvas.DrawCircle(at,10,new Color(Ink,.76f));
            var color=append ? Brass : Mine;
            canvas.DrawCircle(at,10,color,false,1,true);
            Text(n.ToString(),at.X,at.Y+4,12,color,true);
            if (append) Text("+",at.X+12,at.Y+4,14,color);
        }
    }
}
