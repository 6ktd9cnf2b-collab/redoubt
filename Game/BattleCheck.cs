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
                Require(battle.Paused && active.Location==map && !active.Practice && active.Stage==mission &&
                    battle.Campaign?.Mission==mission && (session.View.Front!=null)==front &&
                    battle.Rules.Computer==(mission?.Opponent ?? true),map.Name+" · Spielart");
                Press(Key.Enter);
                for (int i=0;i<20;i++) active._Process(Session.StepSeconds);
                Require(battle.Tick>=16 && !session.SwitchSide(),map.Name+" · Spiel läuft");
                active.CheckOrderLayout();
                GD.Print($"GEFECHT {map.Name} {mission?.Name ?? GameType(SelectedMode)} KI={battle.Rules.Computer}");
                Return();
                await Frame();
            }

            SetMode(0);
            foreach (var e in FieldExercises.All)
            {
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
            foreach (var m in CampaignMission.All.Concat(CampaignMission.Winter))
            {
                winterCampaign=m.IsWinter;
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
            foreach (var side in Enum.GetValues<Side>())
            {
                ShowPage(Page.Battle);
                Pick("Verdun 1916");
                Pick(side==Side.Blue ? "Frankreich" : "Deutsches Reich");
                var active=game ?? throw new Exception("Verdun fehlt");
                active.SetProcess(false);
                await Frame();
                Require(active.Location.IsVerdun && active.Current.Player==side && active.Current.View.Control.Length==7,"Verdun");
                Press(Key.Enter);
                for (int i=0;i<8;i++) active._Process(Session.StepSeconds);
                Require(active.Current.View.Tick>0 && active.Current.View.VerdunStatus?.Reserves==Battle.InitialReserves,"Verdun läuft");
                Return();
                await Frame();
            }
            GD.Print("GEFECHTE OK");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}
