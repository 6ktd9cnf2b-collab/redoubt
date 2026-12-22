using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    private (BattleView View,int Id,Cell Destination,int? Zone)? walkKey;
    private string? arrivalHint,terrainHint;
    internal TravelPreview? Walk { get; private set; }

    private void DrawTravelPreview()
    {
        arrivalHint=terrainHint=null;
        if (Stopped || heldOrder!=null || drag!=null || blueprint!=null || Targeting || DirectBarrage || expanded!=null ||
            session.Selection.Count==0 || HoveredPlatoon!=null) return;
        int? zone=ZoneAt(cursor);
        var target=zone is int i ? Location.Zones[i].Cell : MiniMap.HasPoint(cursor) ? MiniCell() : hover;
        if (!view.Board.Contains(target)) return;
        var selected=view.Own.Where(p=>session.Selection.Contains(p.Id) && p.Commandable(view.Tick) &&
            (zone!=null ? p.Kind.Captures() : p.Kind.GroundTroop() || Location.IsWinter && p.Kind.Artillery())).ToArray();
        if (selected.Length==0) return;
        if (zone==null && OnMap(cursor))
        {
            if (AtCursor(view.Contacts)!=null) return;
            if (AtCursor(view.Own)!=null)
            {
                target=RightPoint();
                if (view.PlanCommand(session.Selection,target,altDown).Action!=TargetAction.Wait) return;
            }
        }
        // Bound pathfinding to one representative even for a mass attack.
        int? leader=null;
        if (Commands.Platoon is { Direct:true } group)
            leader=zone!=null ? group.Officer.Id : view.PlanCommand(session.Selection,target,altDown).Group?.Leader;
        var unit=selected.FirstOrDefault(p=>p.Id==leader) ?? selected.MinBy(p=>p.Cell.Distance(target))!;
        if (walkKey is not { } last || !ReferenceEquals(last.View,view) || last.Id!=unit.Id ||
            last.Destination!=target || last.Zone!=zone)
        {
            Walk=Battle.PreviewWalk(view,unit,target,zone);
            walkKey=(view,unit.Id,target,zone);
        }
        var anchor=InField(cursor) ? cursor : Screen(target);
        var text="Kein Weg";
        bool rough=false, climb=false, deep=false;
        if (Walk is { } walk)
        {
            var from=unit.Cell;
            foreach (var cell in walk.Path)
            {
                bool slowStep=view.TravelTicks(from,cell)>=(from.X!=cell.X && from.Y!=cell.Y ? 5 : 4)
                    || view.Board.Trenches.Contains(cell) || view.Crater(from);
                if (Location.IsWinter)
                {
                    bool uphill=Uschok.Rise(from,cell)>=9;
                    bool snow=Location.Terrain(cell) is not ('p' or '=');
                    climb|=uphill;
                    deep|=snow;
                    slowStep=uphill || snow;
                }
                rough|=slowStep;
                var a=Screen(from);
                var b=Screen(cell);
                Line(a,b,new Color(Ink,.68f),3);
                canvas.DrawDashedLine(a,b,slowStep ? Brass : Mine,1.6f,Math.Min(6,a.DistanceTo(b)*.6f));
                from=cell;
            }
            string who=selected.Length==1 ? "" : unit.Id==leader ? "Offizier   ·   " : "Vorderer Trupp   ·   ";
            string goal=walk.Waiting ? "Warteplatz" : zone is int z ? Letter(z) : "Ankunft";
            text=$"{who}{goal} in ca. {Math.Ceiling(walk.Ticks*Session.StepSeconds)} s";
        }
        string conditions=(climb,deep) switch
        {
            (true,true)=> "Anstieg und Tiefschnee", (true,false)=>"Anstieg",
            (false,true)=>"Tiefschnee", _=>"Gebahnter Weg"
        };
        string terrain=!Location.IsWinter ? "Gold   ·   langsamer" : unit.Kind.Artillery()
            ? "Zerlegen · Transport · Aufbau" : $"{conditions}   ·   Erschöpfung {unit.Fatigue} %";
        if (view.Weather==Conditions.Rain && unit.Kind.GroundTroop())
            terrain=(Location.IsWinter ? terrain+" · " : "")+"Regen · +0,25 s pro offenem Feld";
        rough|=(Location.IsWinter || view.Weather==Conditions.Rain) && Walk!=null;
        if (OnMap(cursor))
        {
            arrivalHint=Walk==null ? "Kein Weg" : $"≈ {Math.Ceiling(Walk.Ticks*Session.StepSeconds)} s";
            terrainHint=rough ? terrain : null;
            return;
        }
        float w=18+Math.Max(interfaceFont.GetStringSize(text,fontSize:13).X,
            rough ? interfaceFont.GetStringSize(terrain,fontSize:12).X : 0);
        float h=rough ? 40 : 24;
        float margin=zone!=null ? 46 : 20;
        float x=Mathf.Clamp(anchor.X+margin+w<Size.X-8 ? anchor.X+margin : anchor.X-margin-w,
            LeftEdge+6,Size.X-w-8);
        float y=Mathf.Clamp(anchor.Y-h*.5f,Header+8,BottomEdge-h-8);
        Fill(new(x,y,w,h),new Color(Ink,.83f));
        Text(text,x+9,y+17,13,Walk==null ? Enemy : Ivory);
        if (rough) Text(terrain,x+9,y+33,12,Brass);
    }
}
