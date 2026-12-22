using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    private int delaySeconds=5;
    private bool reverseFire,slowFire;
    private RollingFire PreviewFire => new(Player,view.Tick+delaySeconds*Battle.TicksPerSecond,reverseFire,slowFire)
        { Target=Location.Zones[1].Cell };
    internal Rect2 FireButton(int index) => new(168+index*137,69,130,31);

    private bool RollingClick()
    {
        if (Player!=InitialSide) return false;
        var match=session.Match;
        for (int i=0;i<4;i++)
        {
            if (!FireButton(i).HasPoint(cursor)) continue;
            if (i==3)
            {
                if (session.Planning) { Notify("Feuerwalze erst nach der Planung ändern"); return true; }
                if (match.Rolling!=null)
                {
                    match.CancelRolling(Player);
                    Notify("Feuer eingestellt. Geschosse im Flug treffen noch ein.");
                }
                else Notify(match.StartRolling(PreviewFire) ?? "Feuer freigegeben. Rauch behindert die Sicht beider Seiten.");
                view=session.View;
            }
            else if (match.Rolling==null)
            {
                if (i==0) delaySeconds=delaySeconds==20 ? 5 : delaySeconds+5;
                if (i==1) reverseFire=!reverseFire;
                if (i==2) slowFire=!slowFire;
            }
            hud.QueueRedraw();
            return true;
        }
        return false;
    }

    private void DrawRollingStrip()
    {
        Plate(MissionPlate);
        Title("Feuerwalze",26,91,20,Brass);
        var match=session.Match;
        if (Player==InitialSide)
        {
            bool live=match.Rolling!=null;
            var plan=match.Rolling ?? PreviewFire;
            int step=plan.Phase(view.Tick);
            string? error=live ? null : match.CheckRolling(plan);
            void Button(int i,string title)
            {
                var rect=FireButton(i);
                bool locked=i==3 ? session.Planning || error!=null : live;
                var color=locked ? Muted : i==3 ? live ? Enemy : Mine : Brass;
                Fill(rect,locked ? Ink : rect.HasPoint(cursor) ? Hover : Slate);
                Frame(rect,color);
                Text(title,rect.GetCenter().X,rect.Position.Y+21,15,color,true);
            }
            Button(0,step>=0 ? $"Linie {step+1} / {RollingFire.Steps}" :
                live ? $"Noch {Seconds(plan.Start-view.Tick)}" : $"Start in {delaySeconds} s");
            Button(1,plan.Reverse ? "Von B zurück" : "Auf B zu");
            Button(2,$"Alle {Seconds(plan.Interval)}");
            Button(3,live ? "Abbrechen" : "Freigeben");
            int risk=view.Own.Count(p=>view.OwnBlastRisk(p) || error==null && plan.AtRisk(p,view.Tick));
            string cost=live ? $"Letzter Einschlag in {Seconds(plan.LastShot+Battle.WarningTicks-view.Tick)}" :
                $"{RollingFire.Cost} Munition für {RollingFire.Steps} Linien";
            Text(error ?? cost,733,90,15,error!=null ? Enemy : Ivory);
            Text(risk==1 ? "Gefahr für einen eigenen Trupp!" :
                risk>1 ? $"Gefahr für {risk} eigene Trupps!" : "Rauch hemmt die Sicht beider Seiten.",
                Size.X-317,90,15,risk>0 ? Enemy : Brass);
        }
        else Text("Verteidigung   ·   Halte B. Mit F3 wechselst du zur Batterie.",171,90,16,Ivory);

        var troops=view.Own.Where(p=>p.Kind.GroundTroop()).ToArray();
        int slowed=troops.Count(p=>p.UnderArtilleryFire(view.Tick) || match.Pressure(p).Slowed);
        var worst=troops.MaxBy(p=>match.Pressure(p).Level);
        var state=worst==null ? default : match.Pressure(worst);
        string info=state.Level==0 ? "Kein Druck" :
            $"{worst!.Name} {worst.Cell}   ·   Druck {state.Level}/20   ·   "+
            (view.Tick-state.LastFire>Battle.TicksPerSecond ? "Erholt sich" :
                state.Hit ? "Treffer" : state.Loss ? "Verlust in der Nähe" : "Ohne Treffer");
        Text(info,26,121,15,state.Slowed ? Enemy : Ivory);
        Text($"Langsameres Feuer   {slowed}/{troops.Length} Trupps   ·   Ab Druck {Suppression.Threshold} doppelte Ladezeit",
            587,121,15,slowed>0 ? Brass : Muted);
    }

    private void DrawRollingMarkers()
    {
        var match=session.Match;
        if (Player==InitialSide)
        {
            var plan=match.Rolling ?? PreviewFire;
            int current=Math.Max(0,plan.Phase(view.Tick));
            for (int i=current;i<RollingFire.Steps;i++)
            {
                Color tint=i==current ? match.Rolling!=null ? Enemy : Brass : Ivory;
                int x=plan.Column(i);
                for (int y=plan.Target.Y-1;y<=plan.Target.Y+2;y++)
                    if (OnMap(Screen(new(x,y)))) Tile(new(x,y),tint,i==current);
                var at=Screen(new(x,plan.Target.Y-2));
                if (!OnMap(at)) continue;
                canvas.DrawCircle(at,10,Ink);
                Text((i+1).ToString(),at.X,at.Y+5,14,tint,true);
            }
        }
        DrawPressure();
    }

    private void DrawPressure()
    {
        var match=session.Match;
        foreach (var troop in view.Own)
        {
            var state=match.Pressure(troop);
            if (state.Level==0 || troop.Underground(view.Tick)) continue;
            var at=Marker(troop)+new Vector2(0,14);
            if (!OnMap(at)) continue;
            Fill(new(at.X-13,at.Y-2,26,7),Ink);
            Fill(new(at.X-12,at.Y,24*state.Level/20f,3),view.Tick-state.LastFire>Battle.TicksPerSecond ? Mine : state.Slowed ? Enemy : Brass);
            if (state.Hit && view.Tick-state.LastFire<=Battle.TicksPerSecond)
                Text("−",at.X+19,at.Y+5,16,Enemy,true);
        }
    }
}
