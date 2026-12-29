using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class Main
{
    internal async Task CheckMapLayers(string key,Cell centre,Func<string,Task> capture)
    {
        Resume();
        landscape.CheckEquipment(view);
        if (Player==Redoubt.Side.Gold) RotateMap(Mathf.Pi);
        camera.Size=10;
        focus=new(centre.X,0,centre.Y);
        Aim();
        async Task Draw()
        {
            hud.QueueRedraw();
            for (int i=0;i<3;i++)
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        void KeyEvent(Key key,bool down=true)
        {
            using var k=new InputEventKey { Keycode=key,Pressed=down };
            if (!TacticalInput(k)) throw new Exception($"Kartentaste {key} abgelehnt");
        }
        void Click(Vector2 p)
        {
            using var button=new InputEventMouseButton { ButtonIndex=MouseButton.Left,Position=p,Pressed=true };
            if (!TacticalInput(button)) throw new Exception("Kartenklick abgelehnt");
        }
        int tick=view.Tick;
        bool start=overhead;
        KeyEvent(Key.Tab);
        KeyEvent(Key.Tab,false);
        if (Tactical || overhead==start) throw new Exception("Kurzes Tab");
        KeyEvent(Key.Tab);
        KeyEvent(Key.Tab,false);
        KeyEvent(Key.Tab);
        AdvanceTab(.3);
        if (!Tactical || overhead!=start) throw new Exception("Langes Tab");
        var target=new Cell(view.Board.Width/2,view.Board.Height/2);
        var xy=TacticalRect.Position+new Vector2(target.X+.5f,target.Y+.5f)/
            new Vector2(view.Board.Width,view.Board.Height)*TacticalRect.Size;
        Click(xy);
        var before=focus;
        foreach (var (layer,_,active,rect) in MapButtons().ToArray())
        {
            Click(rect.GetCenter());
            if (MapButtons().Single(m=>m.Layer==layer).Active==active || tripTarget!=target || view.Tick!=tick)
                throw new Exception("Ebenenwahl änderte das Sprungziel oder die Spielzeit");
            await Draw();
            if (layer==Overlay.Sight) await capture(key+"-Sicht");
            Click(rect.GetCenter());
        }
        KeyEvent(Key.Escape);
        if (Tactical || focus!=before || tripTarget!=null) throw new Exception("Kartenabbruch");
        KeyEvent(Key.Tab);
        AdvanceTab(.3);
        Click(xy);
        KeyEvent(Key.Tab,false);
        if (Tactical || focus.X!=target.X || focus.Z!=target.Y) throw new Exception("Kartenrücksprung");
        if (Location.IsConnection)
        {
            if (Transfer(view)!=null || session.Match.Reroute(Player)!=null) throw new Exception("Gesperrter Weg");
            _Process(Session.StepSeconds);
            if (OwnSupply(view) is not { Detour:true,Open:true }) throw new Exception("Umleitung fehlt");
        }
        if (view.FrontReport is {} front)
        {
            if (VerdunPractice)
            {
                if (ObjectivePlate.Intersects(AutonomyButton) || ObjectivePlate.Intersects(SupplyPlate) ||
                    !ObjectivePlate.Encloses(SideButton) || !ObjectivePlate.Encloses(VerdunCounts))
                    throw new Exception($"Verdun · Kopfleiste bei {Size}");
                for (int i=0;i<Location.Zones.Count;i++)
                {
                    var badge=ZoneBadge(i);
                    if (badge.X-24<=VerdunCounts.End.X || badge.X+24>=SideButton.Position.X ||
                        ZoneAt(badge)!=i || ZoneAt(new(badge.X,52))!=i)
                        throw new Exception($"Verdun · Ziel {Letter(i)} überlappt oder ist nicht erreichbar");
                }
            }
            if (!session.BeginPlan()) throw new Exception("Nachschubplanung fehlt");
            KeyEvent(Key.Tab);
            AdvanceTab(.3);
            int zone=front.Line.Alternative ? front.Focus : 3;
            Click(SectorRow(zone).GetCenter());
            Click(FrontButton(front.Line.Alternative ? 3 : 2).GetCenter());
            var comparison=SupplyComparison(front);
            if (comparison.Current!=front.Line || comparison.Planned?.Zone!=zone ||
                OwnSupply(view)?.Path.SequenceEqual(front.Line.Route.Trail)!=true)
                throw new Exception("Geplanter und laufender Nachschub");
            await Draw();
            await capture(key+"-Nachschubplan");
            Click(SectorRow(4).GetCenter());
            await Draw();
            if (sectorIndex!=4 || SupplyComparison(front).Planned!=comparison.Planned)
                throw new Exception("Depotplan bei Wechsel nach E");
            await capture(key+"-Depotansicht");
            sectorIndex=front.Focus;
            session.FinishPlan(false);
            KeyEvent(Key.Escape);
            if (SupplyComparison(front).Planned!=null) throw new Exception("Nachschubplan verworfen");
            // Two groups outside the current view, one with adjacent warnings.
            var initial=session.View;
            var first=initial.Members(1).First();
            var adjacent=initial.Members(1).Where(p=>p.Id!=first.Id).MinBy(p=>p.Cell.Distance(first.Cell))!;
            var last=initial.Members(4).First();
            view=initial with { Own=[..initial.Own.Select(p=>p==first || p==adjacent || p==last ?
                p with { WarningUntil=tick+Battle.WarningTicks } : p)] };
            foreach (bool large in new[]{false,true})
            {
                if (large) { KeyEvent(Key.Tab); AdvanceTab(.3); }
                await Draw();
                var area=large ? TacticalRect : MiniMap;
                float radius=WarningRadius(large);
                if (mapWarnings.Count!=2 || mapWarnings.Any(w=>!area.Grow(-radius).HasPoint(w.Badge)) ||
                    mapWarnings[0].Badge.DistanceTo(mapWarnings[1].Badge)<2*radius)
                    throw new Exception($"Warnungen auf der Karte · {key} · Tab {large} · {mapWarnings.Count}");
                if (large ? warnedMiniBadges.Count!=0 : !warnedMiniBadges.SetEquals([0,3]))
                    throw new Exception($"Warnringe für A und D · {key} · Tab {large}");
                await capture(key+(large ? "-Warnung-Tab" : "-Warnung-Mini"));
            }
            view=initial;
            await Draw();
            if (mapWarnings.Count!=0 || view.Tick!=tick) throw new Exception("Veraltete Warnung auf der Lagekarte");
            KeyEvent(Key.Escape);
        }
        if (OwnSupply(view) is {} supply)
        {
            if (supply.Arrival!=(view.FrontReport?.Arrival ?? view.Connection?.Arrival)) throw new Exception("Lieferzeit");
            if (Transfer(view with { Own=[] })!=null) throw new Exception("Transport außerhalb der Sicht");
            var actual=view;
            if (Location.IsVerdun && Player==Redoubt.Side.Gold)
            {
                // In the German setup the first road is out of sight. Supply
                // a controlled observer at its public origin for the mesh test.
                var scout=view.Own.First(p=>p.Kind==Kind.Infantry);
                view=view with { Own=[..view.Own.Select(p=>p.Id==scout.Id ? p with { Cell=supply.Path[3] } : p)] };
            }
            if (Transfer(view) is {} spot)
            {
                if (Location.IsVerdun && Player==Redoubt.Side.Gold && !spot.Wagon)
                    throw new Exception("Gespann auf der Straße fehlt");
                focus=new(spot.From.X,0,spot.From.Y);
                camera.Size=3;
                Aim();
                UpdateDelivery();
                await Draw();
                if (transport?.Visible!=true) throw new Exception($"Umschlagpunkt {spot} bei {focus} · {key}");
                GD.Print($"UMSCHLAG {key} {spot} {transport.Position} {camera.UnprojectPosition(transport.Position)}");
                await capture(key+"-Umschlag");
                showSupply=false;
                UpdateDelivery();
                if (transport.Visible) throw new Exception("Nachschub nicht ausgeblendet");
                showSupply=true;
            }
            else throw new Exception("Kein sichtbarer Umschlagpunkt · "+key);
            view=actual;
        }
        if (Location.IsHollow || Location.IsConnection || Location.IsVerdun || Location.IsWinter)
        {
            GD.Print($"EBENEN OK · {key}");
            return;
        }
        // Inject observed snapshots only. No mutations to Battle, RNG or saves.
        var startView=view;
        var field=Location.Board.Cells().Where(c=>Scenery.Free(Location,c) &&
            Scenery.Free(Location,new(c.X+1,c.Y))).MinBy(c=>c.Distance(centre));
        var end=field with { X=field.X+1 };
        var soldier=view.Own.First(p=>p.Kind.GroundTroop());
        camera.Size=3;
        focus=new(field.X+.5f,0,field.Y);
        Aim();
        hud.Hide();
        await Draw();
        await capture(key+"-Unberührt");
        var masked=startView with { Tick=1, Own=[], Contacts=[] };
        var spotted=masked with { Tick=2, Contacts=[soldier with { Side=Player.Other(),Cell=end }] };
        landscape.Update(masked,startView);
        landscape.Update(spotted,masked);
        if (landscape.HasTracks) throw new Exception("Marschspur vor dem ersten Sichtkontakt");
        landscape.Update(startView,spotted);
        var frame=startView with { Tick=1, Own=[soldier with { Cell=field }],Contacts=[] };
        landscape.Update(frame,startView);
        for (int i=2;i<=7;i++)
        {
            var next=frame with { Tick=i,Own=[soldier with { Cell=i%2==0 ? end : field }] };
            landscape.Update(next,frame);
            frame=next;
        }
        if (!landscape.HasTracks) throw new Exception("Marschspur fehlt");
        await Draw();
        await capture(key+"-Marsch");
        var struck=frame with { Tick=8,Explosions=[Explosion.Create(end,field,Kind.Field,8,1)],ShellCraters=[end] };
        landscape.Update(struck,frame);
        if (!landscape.Scarred(end)) throw new Exception("Sichtbarer Treffer fehlt");
        await Draw();
        await capture(key+"-Treffer");
        var repeated=struck with { Tick=12,Explosions=[Explosion.Create(field,end,Kind.Heavy,12,2)],ShellCraters=[end,field] };
        landscape.Update(repeated,struck);
        foreach (var weather in new[]{Conditions.Rain,Conditions.Fog,Conditions.Clear})
        {
            view=repeated with { Tick=weatherTick+120, Weather=weather,Explosions=[] };
            SetClimate();
            landscape.Update(view);
            await Draw();
            await capture(key+"-"+weather);
        }
        var opponent=view with { Side=view.Side.Other(),Own=[],Contacts=[] };
        landscape.Update(opponent,view);
        if (landscape.HasTracks || landscape.Scarred(end) || landscape.Scarred(field))
            throw new Exception("Persönliche Spuren nach Seitenwechsel");
        view=startView;
        SetClimate();
        landscape.Update(view);
        hud.Show();
        GD.Print($"EBENEN OK · {key}");
    }
}
