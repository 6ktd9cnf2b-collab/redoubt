using Godot;
using Side = Redoubt.Side;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class Lobby
{
    private async Task CheckBattles()
    {
        try
        {
            await Frame();
            Require(sounds.IsTest && DisplayServer.GetName()=="headless","Fensterloser Gefechtstest");
            CheckCampaignProtection();
            void Pick(string name)
            {
                var button=title.FindChildren("*","TextureButton",owned:false).Cast<TextureButton>()
                    .Single(b=>b.Visible && b.AccessibilityName==name);
                Click(button.GetGlobalTransform()*(button.Size*.5f));
            }

            async Task Play(Scenario map,bool front,CampaignMission? mission=null)
            {
                Pick(mission==null ? "Partie starten" : "Mission starten");
                var active=game ?? throw new Exception(map.Name+" · Start");
                active.SetProcess(false);
                await Frame();
                var session=active.Current;
                var battle=session.Match;
                Require(battle.Paused && session.Player==side && active.Location==map && !active.Practice && active.Stage==mission &&
                    battle.Campaign?.Mission==mission && (session.View.Front!=null)==front &&
                    battle.Rules.Computer==(mission?.Opponent ?? true),map.Name+" · Spielart");
                Press(Key.Enter);
                await CheckPlatoonControls(active);
                CheckPlatoonHalt(active);
                for (int i=0;i<20;i++) active._Process(Session.StepSeconds);
                Require(battle.Tick>=16 && !session.SwitchSide(),map.Name+" · Spiel läuft");
                Require(active.CanRepeatBattle==(mission==null),"Gleiche Lage nur im freien Einzelgefecht");
                active.CheckOrderLayout();
                GD.Print($"GEFECHT {map.Name} {session.Player} {mission?.Name ?? GameType(SelectedMode)} KI={battle.Rules.Computer}");
                Return();
                await Frame();
            }

            foreach (var player in Enum.GetValues<Side>())
            foreach (var e in FieldExercises.All)
            {
                SetMode(0);
                SetSide(player);
                ShowPage(Page.Battle);
                Pick(e.Site.Name);
                if (!e.Site.IsWinter)
                {
                    await Play(e.Site,false);
                    Pick("Spielart");
                }
                await Play(e.Sections,false);
                Pick("Spielart");
                await Play(e.Sections,true);
                Pick("Spielart");
                Require(Map==(e.Site.IsWinter ? e.Sections : e.Site),"Spielarten durchschalten");
            }
            foreach (var player in Enum.GetValues<Side>())
            {
                ShowPage(Page.Battle);
                Pick(Nimy.Map.Name);
                if (side!=player) Pick("Seite");
                Require(SelectedMode==DuelMode.Bridges && !variantButton.Visible && network.Visible &&
                    MatchRules==default && !trenches && !moving,"Brückenherrschaft · freie Auswahl");
                await Play(Nimy.Map,false);
            }
            foreach (var player in Enum.GetValues<Side>())
            foreach (var m in CampaignMission.All.Concat(CampaignMission.Winter).Concat(CampaignMission.NimyChapters))
            {
                SetSide(player);
                campaignSet=SetOf(m);
                SetMode(4);
                missionIndex=m.Index;
                difficulty=Difficulty.Schwer;
                Refresh();
                ShowPage(Page.Setup);
                await Play(m.Map,false,m);
                if (!m.OptionalOpponent) continue;
                Pick("Gegner");
                await Play(m.Map,false,m with { Unopposed=true });
                Pick("Gegner");
                Require(Stage.Opponent && difficulty==Difficulty.Leicht,"Gegner wieder aktiv");
            }
            var rules=new MatchOptions(Intensity.Low,Intensity.Low,true,true,true);
            foreach (var side in Enum.GetValues<Side>())
            {
                ShowPage(Page.Battle);
                Pick("Verdun");
                if (this.side!=side) Pick("Seite");
                Pick("Regeln");
                foreach (var name in new[]{"Beschuss","Wetter","Häuser","MG-Sektoren","Durchgänge"}) Pick(name);
                Pick("Übernehmen");
                Pick("Details");
                Click(variantButton.GetGlobalRect().GetCenter());
                Require(page==Page.Variants && MatchRules==rules && variantButton.TooltipText==Summary(rules),
                    "Verdun · Regeln in der Detailansicht");
                Pick("Übernehmen");
                Require(page==Page.Overview,"Verdun · Zurück zur Detailansicht");
                ShowPage(Page.Battle);
                Pick(Somme.Beaumont.Name);
                Require(MatchRules==rules,"Regeln beim Kartenwechsel");
                ShowPage(Page.Battle);
                Pick("Verdun");
                Pick("Partie starten");
                var active=game ?? throw new Exception("Verdun fehlt");
                active.SetProcess(false);
                await Frame();
                Require(active.Location.IsVerdun && active.Current.Player==side && active.Current.View.Control.Length==7 &&
                    active.Current.View.Options==rules,"Verdun mit freien Regeln");
                Press(Key.Enter);
                await CheckPlatoonControls(active);
                CheckPlatoonHalt(active);
                Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
                Click(active.ManagementEntry(Main.Management.Tactic).GetCenter());
                Press(Key.Escape);
                for (int i=0;i<8;i++) active._Process(Session.StepSeconds);
                Require(active.Current.View.Tick>0 && active.Current.View.VerdunStatus?.Reserves==Battle.InitialReserves,"Verdun läuft");
                GetWindow().Size=new(1024,640);
                await Frame();
                active.CheckVerdunPanel();
                var recorded=active.Current.View;
                var ids=active.Current.Selection.ToArray();
                Press(Key.F5);
                active.CheckFileDialog();
                await Frame();
                Return();
                await Frame();
                variants=default;
                ShowPage(Page.Battle);
                Pick("Spielstände");
                Pick("Platz 1");
                var loaded=game ?? throw new Exception("Spielstand nicht gestartet");
                loaded.SetProcess(false);
                await Frame();
                loaded._Process(1);
                Require(loaded.Current.Match.Paused && loaded.Current.Match.Tick==recorded.Tick &&
                    loaded.Current.Player==side && loaded.Current.Selection.SetEquals(ids) && loaded.Current.View.Options==rules,
                    "Geladene Schlacht bleibt pausiert");
                Require(recorded.Platoons[0].Tactic==MarchTactic.Objective &&
                    loaded.Current.View.Platoons.Select(g=>g.Tactic).SequenceEqual(recorded.Platoons.Select(g=>g.Tactic)),
                    "Verdun · Marschtaktiken nach dem Laden");
                Press(Key.Enter);
                loaded._Process(Session.StepSeconds);
                Require(loaded.Current.Match.Tick==recorded.Tick+1,"Genau ein Schritt nach Freigabe");
                bool left=false;
                loaded.ConfirmLeave(()=>left=true);
                Require(!left,"Rückfrage bei ungesicherten Änderungen");
                Return();
                await Frame();
            }
            GD.Print("GEFECHTE OK");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}

public partial class Main
{
    internal void CheckFileDialog()
    {
        if (fileDialog==null) throw new Exception("Speicherdialog fehlt");
        fileDialog.EmitSignal(AcceptDialog.SignalName.CustomAction,new StringName("0"));
        if (fileDialog is ConfirmationDialog replace)
        {
            replace.Hide();
            replace.EmitSignal(AcceptDialog.SignalName.Confirmed);
        }
        if (fileDialog!=null || lastSave==null) throw new Exception("Speichern fehlgeschlagen");
    }

    internal void CheckVerdunPanel()
    {
        void Require(bool ok,string reason)
        {
            if (!ok) throw new Exception("Lagekarte · "+reason);
        }
        landscape.CheckVerdunZoom(camera.Size);
        yaw=.42f;
        Aim();
        tabSeconds=.3;
        for (int i=0;i<7;i++)
        {
            Require(SectorRow(i).End.X<=Size.X && !SectorRow(i).Intersects(TacticalRect) &&
                FrontClick(SectorRow(i).GetCenter()) && tripTarget==Location.Zones[i].Cell,"Sprung "+i);
            Require(Enumerable.Range(0,i).All(j=>MiniBadge(j).DistanceTo(MiniBadge(i))>=16),"Mini "+i);
        }
        Require(FrontButton(3).End.Y<Size.Y-32 && session.BeginPlan(),"Pause");
        var closed=view.FrontReport!.Sectors.First(s=>!s.Alternative);
        FrontClick(SectorRow(closed.Zone).GetCenter());
        FrontClick(FrontButton(3).GetCenter());
        var front=view.FrontReport!;
        Require(session.DraftCount==0 && supplyNote=="Kein freier Alternativweg" &&
            SupplyComparison(front).Planned==null,"Gesperrte Umleitung");
        FrontClick(SectorRow(3).GetCenter());
        FrontClick(FrontButton(2).GetCenter());
        var depot=front.Sectors[3];
        Require(SupplyComparison(front)==(front.Line,new SupplyRoute(depot.Route,depot.Delay)) &&
            view.FrontReport!.Focus==2,"Depot D mit laufendem Weg nach C");
        foreach (int zone in new[]{2,4})
        {
            FrontClick(SectorRow(zone).GetCenter());
            Require(SupplyComparison(front)==(front.Sectors[zone],new SupplyRoute(depot.Route,depot.Delay)),
                "Depotplan bleibt beim Wechsel des markierten Abschnitts auf der Karte");
        }
        FrontClick(SectorRow(3).GetCenter());
        session.UndoDraft();
        Require(SupplyComparison(front)==(depot,null),"Depotwechsel widerrufen");
        if (front.Line.Alternative)
        {
            FrontClick(SectorRow(front.Focus).GetCenter());
            FrontClick(FrontButton(3).GetCenter());
            Require(SupplyComparison(front).Planned is { Zone:2,Delay:10*Battle.TicksPerSecond } path &&
                path.Path!=front.Line.Route,"Vorschau der Umleitung nach C");
            session.UndoDraft();
            Require(SupplyComparison(front).Planned==null,"Umleitung widerrufen");
        }
        foreach (int i in new[]{0,3})
        {
            FrontClick(SectorRow(i).GetCenter());
            FrontClick(FrontButton(0).GetCenter());
            var selected=Battle.SelectedPlatoon(view,session.Selection);
            Require(selected?.Number==i+1,"Zug "+i);
            session.Order(session.Selection,OrderKind.Capture,i);
            session.Order(session.Selection,OrderKind.Capture,2,append:true);
            Require(session.Waypoints.SequenceEqual([Location.Zones[i].Cell,Location.Zones[2].Cell]),"Wegpunkte");
        }
        session.Order(view.Batteries.Single().Guns.Select(p=>p.Id),OrderKind.Barrage,point:Location.Zones[2].Cell);
        FrontClick(FrontButton(1).GetCenter());
        Require(session.DraftCount==6 && !session.Waypoints.Any(),"Ablösung");
        session.FinishPlan(true);
        view=session.View;
        Require(view.FrontReport?.Dispatch==3 && view.Platoons.Single(g=>g.Number==4).Order?.Task==Mission.Position &&
            view.Platoons.Single(g=>g.Number==1).Order?.Zone==0 && view.Batteries.Single().Fire!=null,"Auftrag");
        PickPlatoon(1,false,false);
        Require(session.Waypoints.Count()==1,"Folgeauftrag am anderen Flügel");
        session.RetreatAll();
        Require(!session.Waypoints.Any(),"Rückzug");
        CancelTactical();
        GD.Print($"VERDUN LAGE {Player} {GetWindow().Size} · Canvas {Size}");
    }
}

internal sealed partial class Landscape
{
    internal void CheckVerdunZoom(float initial)
    {
        var batches=scenery.Where(s=>!Landmark(s.Prefix)).SelectMany(s=>s.Batches).ToArray();
        Detail(10);
        var far=batches.Select(b=>b.Mesh).ToArray();
        Detail(9.98f);
        int switched=batches.Where((b,i)=>b.Mesh!=far[i]).Count();
        if (switched==0 || switched>=batches.Length/2)
            throw new Exception($"Geländewechsel bei 10 · {switched}/{batches.Length}");
        // Rapid reversals and direct jumps must still reach the original
        // meshes at all regular inspection distances.
        foreach (float span in new[]{10f,9f,9.5f,2f,6f,12f,19f,10f})
        {
            Detail(span);
            foreach (var (prefix,meshes,blocks) in scenery)
                for (int i=0;i<blocks.Count;i++)
                {
                    float at=span==9.5f ? FigureMesh.GroupSpan(span,i%FigureMesh.ZoomGroups) : span;
                    var expected=Landmark(prefix) ? FigureMesh.LandmarkDetail(at) : FigureMesh.Detail(at);
                    if (blocks[i].Mesh!=meshes[(int)expected])
                        throw new Exception($"Verdun · {prefix} bei Zoom {span}");
                }
        }
        Detail(initial);
        GD.Print($"VERDUN ZOOM OK · {switched}/{batches.Length} Geländepakete im ersten Schritt");
    }
}
