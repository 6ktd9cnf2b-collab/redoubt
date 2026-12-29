using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    private const float FrontWidth=382;
    private int sectorIndex=2;
    private string supplyNote="";
    private static readonly Color PlannedInk=new("93efaa");
    private float PanelTop => (Size.Y-629)*.5f;
    private Rect2 SectorRow(int i) => new(Size.X-FrontWidth,PanelTop+i*59,360,56);
    private Rect2 FrontButton(int i) => new(Size.X-FrontWidth+i%2*182,PanelTop+550+i/2*40,178,36);
    private Vector2 SectorMarker(int zone,Vector2 at) =>
        Location.IsVerdun ? at+Vector2.Right*(zone is 0 or 1 or 4 ? -42 : 42) : at-Vector2.Down*34;

    private Platoon? NearbyPlatoon() => view.Platoons.Where(g=>g.Leader!=null)
        .OrderByDescending(g=>g.Order?.Zone==sectorIndex)
        .ThenBy(g=>g.Rally.Distance(Location.Zones[sectorIndex].Cell)).FirstOrDefault();

    private bool FrontClick(Vector2 at)
    {
        if (view.FrontReport==null) return false;
        Vector2 Point(Cell c) => TacticalRect.Position + new Vector2(c.X+.5f,c.Y+.5f)*TacticalRect.Size /
            new Vector2(view.Board.Width,view.Board.Height);
        for (int i=0;i<7;i++)
        {
            var target=Location.Zones[i].Cell;
            if (!SectorRow(i).HasPoint(at) && SectorMarker(i,Point(target)).DistanceTo(at)>18) continue;
            sectorIndex=i;
            tripTarget=target;
            supplyNote="";
            return true;
        }
        void Pick(Platoon group)
        {
            PickPlatoon(group.Number,false,false);
            tripTarget=view.Own.First(p=>p.Id==group.Leader).Cell;
            supplyNote="";
        }
        if (FrontButton(0).HasPoint(at))
        {
            if (NearbyPlatoon() is Platoon nearest) Pick(nearest);
            return true;
        }
        for (int i=1;i<4;i++)
        {
            if (!FrontButton(i).HasPoint(at)) continue;
            if (Inspecting) return true;
            var group=Battle.SelectedPlatoon(view,session.Selection);
            bool cancel=i==1 && (view.FrontReport.Dispatch!=null || view.FrontReport.Relief!=null);
            if (i==1 && Practice) supplyNote="Freie Übung ohne Ersatzwellen";
            else if (i==1 && !cancel && view.VerdunStatus?.Reserves==0) supplyNote="Reserve erschöpft";
            else if (i==1 && !cancel && group==null) supplyNote="Zuerst einen Zug auswählen";
            else if (i==2 && !view.FrontReport.Sectors[sectorIndex].CanSupplyBattery)
                supplyNote=session.SupplyError(view.FrontReport.Sectors[sectorIndex],PlayerAction.SupportSector)!;
            else
            {
                var command=i switch
                {
                    1 when cancel=>new PlayerCommand(PlayerAction.CancelRelief),
                    1=>new PlayerCommand(PlayerAction.Relieve,group!.Number,sectorIndex),
                    2=>new PlayerCommand(PlayerAction.SupportSector,sectorIndex),
                    _=>new PlayerCommand(PlayerAction.Divert,sectorIndex)
                };
                supplyNote=session.Submit(command) ?? (session.Planning ? "Auftrag geplant" :
                    cancel ? "Ablösung beendet" : i==1 ? "Ablösung angefordert" : "Nachschubweg gesetzt");
                view=session.View;
            }
            return true;
        }
        if (TacticalRect.HasPoint(at) && view.Own.Where(p=>p.PlatoonNumber!=null)
            .MinBy(p=>Point(p.Cell).DistanceTo(at)) is Piece unit && Point(unit.Cell).DistanceTo(at)<=8 &&
            view.Platoons.FirstOrDefault(g=>g.Number==unit.PlatoonNumber && g.Leader!=null) is Platoon selected)
        {
            Pick(selected);
            if (selected.Order is {Zone:>=0} order) sectorIndex=order.Zone;
            return true;
        }
        return false;
    }

    private (Sector Current,SupplyRoute? Planned) SupplyComparison(FrontReport report)
    {
        var sector=report.Sectors[sectorIndex];
        var depot=session.PlannedDepot(report);
        if (depot?.Zone==sectorIndex) return (report.Line,depot);
        return (sector,session.PlannedRoute(sector) ?? depot);
    }

    private void DrawFrontPanel(FrontReport report)
    {
        var status=view.VerdunStatus!;
        string Seconds(int tick) => $"{Math.Max(0,(tick-view.Tick+Battle.TicksPerSecond-1)/Battle.TicksPerSecond)} s";
        static string PathOf(Approach route) => string.Join(" → ",route.Via.Select(Letter));
        static string WithDelay(Approach route,int delay) => $"{PathOf(route)}   ·   +{delay/Battle.TicksPerSecond} s";
        foreach (var s in report.Sectors)
        {
            int i=s.Zone;
            var r=SectorRow(i);
            float x=r.Position.X,y=r.Position.Y;
            Fill(r,new Color(ZoneColor(i),i==sectorIndex ? .23f : .07f));
            if (i==sectorIndex) Frame(r,Brass);
            Text($"{Letter(i)}   {Verdun.Names[i]}",x+10,y+23,17,Ivory);
            var capture=view.Captures[i];
            string state=capture.Contested ? "Umkämpft" : capture.Claimant!=null ?
                (capture.Claimant==Player ? "Einnahme " : "Verlust ")+Countdown(i) :
                view.Control[i]==Player ? "Eigener Ort" : "Gegner";
            Text(state,x+218,y+23,16,ZoneColor(i));
            string damage=s.Damage switch
            {
                Condition.Damaged=>"Beschädigt",Condition.Broken=>"Schwer beschädigt",
                Condition.Gutted=>"Ausgebrannt",Condition.Ruin=>"Ruine",_=>"Gelände"
            };
            string link=s.Open ? s.Detour ? "Umweg" : "Frei" :
                s.Closure(view.Tick);
            bool recent=s.Open && s.Changed>0 && view.Tick-s.Changed<45*Battle.TicksPerSecond;
            string note=recent && s.Message is not ("Weg frei" or "Weg gesperrt") ? "  ·  "+s.Message : "";
            string statusText=$"{damage}  ·  {link}{note}";
            Text(statusText,x+10,y+45,FitTextSize(statusText,340,15),!s.Open ? Brass : Muted,maxWidth:340);
        }
        var line=report.Sectors[sectorIndex];
        float left=SectorRow(0).Position.X,top=PanelTop+433;
        void Row(string message,int index,Color ink) =>
            Text(message,left,top+index*21,FitTextSize(message,360,16),ink,maxWidth:360);
        Row(Practice ? "Freie Übung" : $"Reserve {status.Reserves}    ·    Verluste {status.Losses}",0,Ivory);
        string wave=status.Reserves==0 ? "erschöpft" : !status.Access ? "abgeschnitten" :
            report.Dispatch is int z && !report.Sectors[z].Open ? "wartet" :
            view.Own.Count(p=>p.Kind.Captures())>=48 ? "Linie voll" : Seconds(status.NextWave);
        Row(Practice ? "Keine Ersatzwellen" : $"Ersatz {wave}"+(report.Dispatch is int d ? $"   ·   Ablösung {Letter(d)}" : ""),1,Ivory);
        string due=report.Arrival is int tick ? Seconds(tick) : "wartet";
        var (current,planned)=SupplyComparison(report);
        var depot=session.PlannedDepot(report);
        string destination=planned!=depot && depot is {} next ? $"   ·   Plan {Letter(next.Zone)}" : "";
        Row($"Munition {view.Ammunition}/{Battle.MaxAmmunition}   ·   {PathOf(report.Line.Route)}   ·   {due}{destination}",2,Brass);
        if (planned is {} change && (current==report.Line || change.Zone==sectorIndex))
        {
            string blocked=current.Open ? "" : "   ·   gesperrt";
            Row($"Jetzt   {WithDelay(current.Route,current.Delay)}{blocked}",3,current.Open ? Brass : Enemy);
            Row($"{(depot==change ? "Depot geplant" : "Weg geplant")}   {WithDelay(change.Path,change.Delay)}",4,PlannedInk);
        }
        else
        {
            string route=line.Alternative ? "Umleitung frei" : "kein Umweg";
            Row($"Weg {WithDelay(line.Route,line.Delay)}   ·   {route}",3,Ivory);
            if (depot is {} pending) Row($"Depot geplant   {WithDelay(pending.Path,pending.Delay)}",4,PlannedInk);
        }
        Row(supplyNote!="" ? supplyNote : line.Damage!=null ?
            $"Besatzung {line.Guard}   ·   Werksschutz +{line.Protection} %" : "Depot in A–D wählbar",5,Muted);
        var selected=Battle.SelectedPlatoon(view,session.Selection);
        string[] labels=[NearbyPlatoon() is Platoon g ? $"Zug {g.Number} wählen" : "Kein Zug",
            report.Dispatch!=null || report.Relief!=null ? "Ablösung stoppen" :
                selected==null ? "Ablösen" : $"Zug {selected.Number} ablösen",
            "Depot wählen","Umleiten"];
        for (int i=0;i<4;i++)
        {
            var rect=FrontButton(i);
            bool enabled=i switch
            {
                1=>!Practice && (report.Dispatch!=null || report.Relief!=null || selected!=null &&
                    status.Reserves>0 && session.SupplyError(line,PlayerAction.Relieve)==null),
                2=>session.SupplyError(line,PlayerAction.SupportSector)==null,
                0=>NearbyPlatoon()!=null,
                _=>session.SupplyError(line,PlayerAction.Divert)==null
            };
            var color=(i==0 || !Inspecting) && enabled ? Ivory : Muted;
            Frame(rect,color);
            Text(labels[i],rect.GetCenter().X,rect.GetCenter().Y+6,16,color,true);
        }
    }
}
