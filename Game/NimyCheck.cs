using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private string? nimyTestFile;

    private async Task FinishNimyBattle(Main active,CampaignMission mission,Difficulty commander)
    {
        var session=active.Current;
        for (int i=0;!session.Ended && i<mission.Limit*Battle.TicksPerSecond;i++)
        {
            BattlePlanner.Play(session.Match,session.Player,commander);
            active._Process(Session.StepSeconds);
            if (i%64==0) await Frame();
        }
        await Frame();
        var result=session.Match.Campaign!;
        Require(session.Ended && result.DecisionTick==session.Match.Tick && session.View.Outcome is "Sieg" or "Niederlage" &&
            (result.Stars>0)==(session.View.Outcome=="Sieg"),mission.Name+" · Gefechtsende");
        if (result.Stars>0)
        {
            ReadCampaign(CampaignSet.Nimy);
            Require(nimyProgress.Stars[mission.Index]>=result.Stars,mission.Name+" · Sternestand");
        }
        GD.Print($"NIMY {mission.Name} · {session.Player} · {session.View.Outcome} · {result.Stars} Sterne · {result.Result}");
    }

    private async Task CheckNimyProgress()
    {
        campaignSet=CampaignSet.Nimy;
        SetMode(4);
        missionIndex=0;
        side=Side.Blue;
        difficulty=Difficulty.Leicht;
        defaultAutonomy=Autonomy.Support;
        Refresh();
        Require(Unlocked==0 && stars.All(n=>n==0),"Nimy · erste Freischaltung");
        ShowPage(Page.Setup);
        Start();
        foreach (var mission in Missions)
        {
            await Frame();
            var active=game!;
            active.SetProcess(false);
            Require(active.Stage==mission && active.Current.Match.Paused && active.Current.Player==Side.Blue &&
                active.Current.Difficulty==Difficulty.Leicht,"Weiter zu "+mission.Name);
            Press(Key.Enter);
            await FinishNimyBattle(active,mission,Difficulty.Schwer);
            Require(stars[mission.Index]>0 && Unlocked==Math.Min(mission.Index+1,Missions.Count-1),
                "Nimy · Sternestand und Freigabe nach "+mission.Name);
            if (mission.Last) break;
            Click(active.DialogButton("Weiter   →"));
        }
        Return();
        await Frame();
        GD.Print("NIMY FORTSCHRITT OK");
    }

    private void PickNimyPlatoon(Main active)
    {
        var session=active.Current;
        var start=session.View;
        Require(start.Platoons.Length==3 && start.Platoons.All(g=>g.Tactic==MarchTactic.Flexible),
            "Nimy · drei Züge mit flexibler Marschtaktik");
        PickByNumber(Key.Key1);
        Require(session.Selection.SetEquals(start.Members(1).Select(p=>p.Id)),"Nimy · Z + 1");
        PickByNumber(Key.Key2,shift:true);
        Require(session.Selection.SetEquals(start.Members(1).Concat(start.Members(2)).Select(p=>p.Id)),
            "Nimy · Umschalt + Z + 2");
        Click(active.SidebarRow(2).GetCenter());
        Require(session.Selection.SetEquals(start.Members(3).Select(p=>p.Id)) &&
            session.View.Platoons.All(g=>g.Order==null),"Nimy · Zugzeile und kein versehentlicher Z-Auftrag");
        active.CheckSection(Main.OrderMenu.General,"Vorrücken","Angreifen","Deckung","Halten","Rückzug");
        Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
        Require(active.MenuFits(Main.OrderMenu.Platoon) && !active.OffersRecruits,"Nimy · Zugmenü ohne Nachbestellung");
    }

    private async Task CheckNimyTactics(Main active,bool capture=false)
    {
        PickNimyPlatoon(active);
        var session=active.Current;
        foreach (var tactic in new[]{MarchTactic.Objective,MarchTactic.Bounding,MarchTactic.Closed,MarchTactic.Flexible})
        {
            Click(active.ManagementEntry(Main.Management.Tactic).GetCenter());
            Require(session.View.Platoons[2].Tactic==tactic &&
                session.View.Platoons.Take(2).All(g=>g.Tactic==MarchTactic.Flexible),"Nimy · "+tactic);
            if (capture && tactic==MarchTactic.Bounding) await Capture("Nimy-Übung-Zugmenü");
        }
        Press(Key.Escape);
        Press(Key.Escape);
    }

    private async Task CheckNimyOpenPlay()
    {
        int site=Practice.Maps.ToList().IndexOf(Nimy.Map);
        var progress=nimyProgress.Stars.ToArray();
        // Neither the campaign lock nor trial rules left over from another
        // theatre may affect starting a match at the canal.
        variants=new(Trial:true);
        SetMode(0);
        Choose(site);
        foreach (var army in Enum.GetValues<Side>())
        {
            SetSide(army);
            ShowPage(Page.Setup);
            string key=$"Nimy-Gefecht-{army}";
            Require(!variantButton.Visible && SelectedMode==DuelMode.Bridges && MatchRules==default,key+" · Regeln");
            await Capture(key+"-Menü");
            Start();
            var active=game!;
            active.SetProcess(false);
            await Frame();
            var session=active.Current;
            var match=session.Match;
            Require(active.Stage==null && match.Campaign==null && match.Rules.Computer && active.CanRepeatBattle &&
                session.View.BridgeBattle && !session.Ended && match.Paused && session.Player==army,key);
            await Capture(key+"-Einweisung");
            Press(Key.Enter);
            Press(Key.F3);
            Require(session.Player==army,key+" · kein Seitenwechsel");
            active.CheckInstruments();
            active.CheckNimyField();
            await CheckNimyTactics(active);
            Press(Key.F2);
            Require(active.AutonomyOpen,key+" · Autonomie am Kanal");
            await Capture(key+"-Autonomie");
            Press(Key.Escape);
            for (int i=0;i<3;i++)
            {
                PickByNumber((Key)((int)Key.Key1+i));
                Click(active.ZoneBadge(i),MouseButton.Right);
                Require(session.View.Platoons[i].Order is { Task:Mission.Capture } order && order.Zone==i,
                    key+" · Zugauftrag");
            }
            Press(Key.Escape);
            for (int i=0;!session.Ended && i<600*Battle.TicksPerSecond;i++)
            {
                active._Process(Session.StepSeconds);
                if (i%64==0) await Frame();
                if (i==12*Battle.TicksPerSecond) await Capture(key+"-Wertung");
            }
            await Frame();
            Require(session.Ended && (session.View.BridgeElimination ||
                Math.Max(session.View.Score,session.View.RivalScore)>=Battle.VictoryScore),key+" · Spielende");
            await Capture(key+"-Ergebnis");
            Click(active.DialogButton("Gleiche Lage"));
            Require(!session.Ended && session.Match!=match && match.Seed==session.Match.Seed &&
                session.View.BridgeBattle && session.View.Score==0 && !session.View.Bridges[2].Open,key+" · Gleiche Lage");
            Return();
            await Frame();
        }
        SetMode(2);
        Require(practice && practiceSetup==3,"Brückenherrschaft als Übung");
        for (int setup=0;setup<PracticeCount;setup++)
        {
            practiceSetup=setup;
            SetSide(setup%2==0 ? Side.Blue : Side.Gold);
            ShowPage(Page.Setup);
            ToggleDuel();
            Require(Offer.Map==Nimy.Map && (setup==3 ? duelMode==DuelMode.Bridges : Offer.Mission?.Index==setup) &&
                Offer.Options==default,"Nimy · Übung als Duell");
            await Capture($"Nimy-Duell-{duelMode}");
            ToggleDuel();
            Require(practice && practiceSetup==setup,"Nimy · Duell als Übung");
            Start();
            var active=game!;
            active.SetProcess(false);
            await Frame();
            CheckPracticeStart(active,Nimy.Map,setup,side);
            await Capture($"Nimy-Übung-{setup}-Einweisung");
            if (setup==3)
            {
                Press(Key.F1);
                Press(Key.Tab);
                Require(reference.Visible && allKeys,"Nimy · Tasten in der Übung");
                await Capture("Nimy-Übung-Tasten");
                Press(Key.Tab);
                Press(Key.Escape);
            }
            Press(Key.Enter);
            active.CheckInstruments();
            active.CheckNimyField();
            await CheckNimyTactics(active,setup==3);
            Press(Key.F8);
            Require(active.NimyButtons,"Nimy · F8 in der Übung");
            Click(active.NimyPick);
            Click(active.NimyOrder);
            var session=active.Current;
            Require(session.View.Own.Any(p=>p.Assignment is BridgeWork { Index:2 }),"Übung · Auftrag an C");
            Press(Key.F3);
            Require(session.Player==side.Other() && session.Selection.Count==0 &&
                session.Match.Observe(side).Own.Any(p=>p.Assignment is BridgeWork { Index:2 }),"Übung · F3 behält Auftrag");
            active._Process(Session.StepSeconds);
            await Capture($"Nimy-Übung-{setup}-Gegenseite");
            await CheckNimyTactics(active);
            PickByNumber(Key.Key2);
            if (setup==3)
            {
                Press(Key.Z);
                Require(session.View.Platoons[1].Order?.Task==Mission.Capture,"Nimy · Z allein nimmt ein Ziel ein");
            }
            Click(active.ZoneBadge(1),MouseButton.Right);
            Press(Key.S);
            Require(active.ActiveOrder(Key.S),"Nimy · Zughalt");
            Press(Key.J);
            Require(active.ActiveOrder(Key.Z) && session.View.Platoons[1].Order is { Task:Mission.Capture,Zone:1 },
                "Nimy · Zugauftrag fortsetzen");
            Click(active.NimyCrew);
            Click(active.SidebarRow(1).GetCenter(),MouseButton.Right,shift:true);
            Require(session.View.Own.Where(p=>p.Kind==Kind.Pioneer).All(p=>p.PlatoonNumber==2),
                "Nimy · Pioniere per Umschalt und Rechtsklick unterstellen");
            RestartGame();
            CheckPracticeStart(active,Nimy.Map,setup,side);
            Return();
            await Frame();
        }
        Require(progress.SequenceEqual(nimyProgress.Stars) && !FileAccess.FileExists(nimyTestFile!),
            "Freies Spiel verändert die Kampagne");
        variants=default;
        GD.Print("NIMY FREIES SPIEL OK · beide Seiten, Wiederholung, vier Aufstellungen, Duell und F3");
    }

    private async Task CheckNimy()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool canal=args.Contains("--kanaltest");
            bool capture=args.Any(s=>s.StartsWith("--aufnahme=",StringComparison.Ordinal));
            Require(sounds.IsTest && DisplayServer.GetName()=="headless","Nimy-Test braucht Headless-Modus");
            if (!canal)
            {
                nimyTestFile=$"user://nimy-test-{Guid.NewGuid():N}.cfg";
                await CheckNimyOpenPlay();
                await CheckNimyProgress();
            }
            foreach (var mission in CampaignMission.NimyChapters)
            foreach (var army in Enum.GetValues<Side>())
            {
                if (canal && (mission.Index!=1 || army!=Side.Gold)) continue;
                campaignSet=CampaignSet.Nimy;
                SetMode(4);
                missionIndex=mission.Index;
                side=army;
                defaultAutonomy=Autonomy.Support;
                difficulty=Difficulty.Normal;
                Refresh();
                ShowPage(Page.Setup);
                string key=$"Nimy-{mission.Index+1}-{side}";
                if (capture) await Capture(key+"-Menü");
                Start();
                var active=game ?? throw new Exception($"Start fehlgeschlagen · {key}");
                active.SetProcess(false);
                await Frame();
                var session=active.Current;
                Require(active.Location==Nimy.Map && session.Player==army && session.Match.Paused &&
                    session.Match.Campaign?.Mission.Id==mission.Id && session.Match.Map.FixedRoster,key+" · Einweisung");
                if (canal) await active.CheckNimyCanal();
                else
                {
                    if (capture) await Capture(key+"-Einweisung");
                    Press(Key.Enter);
                    active._Process(0);
                    if (capture) await Capture(key+"-Start");
                    active.CheckNimyField();
                    await CheckNimyTactics(active);
                    if (mission.Index==0 && army==Side.Blue)
                    {
                        Press(Key.F1);
                        Press(Key.Tab);
                        if (capture) await Capture(key+"-Tasten");
                        Press(Key.Tab);
                        Press(Key.F1);
                        Require(!session.Match.Paused && !reference.Visible,"Tastenhilfe schließen");
                    }
                    if (mission.Index==0)
                    {
                        using var tab=new InputEventKey { Pressed=true, Keycode=Key.Tab };
                        GetViewport().PushInput(tab,true);
                        active._Process(.23);
                        Require(active.Tactical,"Lagekarte am Kanal");
                        if (capture) await Capture(key+"-Lage");
                        tab.Pressed=false;
                        GetViewport().PushInput(tab,true);
                        Require(!active.Tactical,"Lagekarte schließen");
                    }
                    Click(active.NimyCrew);
                    Require(session.Selection.Count==session.View.Own.Count(p=>p.Kind==Kind.Pioneer),"Pioniere über Seitenleiste wählen");
                    Press(Key.F8);
                    Require(active.NimyButtons,"Brückenleiste");
                    Click(active.NimyPick);
                    Require(session.View.Own.Any(p=>p.Kind==Kind.Pioneer && session.Selection.Contains(p.Id)),key+" · Pionierwahl");
                    if (capture) await Capture(key+"-Brücken");
                    Press(Key.Space);
                    active.BeginPlan();
                    Require(session.Planning,key+" · taktische Pause");
                    Press(Key.F6);
                    Require(!active.NimyButtons,"Angriffsplan ersetzt Brückenleiste");
                    Press(Key.F8);
                    Require(active.NimyButtons && session.Planning,"Brückenleiste ersetzt Angriffsplan");
                    Click(active.NimyOrder);
                    Require(session.DraftCount==1 && session.PlannedBridge(2)!=null && session.Waypoints.Count()==1,
                        key+" · Brückenauftrag planen");
                    if (capture && mission.Index==1) await Capture(key+"-Plan");
                    Press(Key.Space);
                    Require(!session.Planning && session.View.Own.Any(p=>p.Assignment is BridgeWork),key+" · Plan starten");
                    Press(Key.Escape);
                    Require(!active.NimyButtons && !session.Match.Paused,key+" · Leiste schließen");
                    if (mission.Id==Chapter.MonsRetreat && army==Side.Blue)
                    {
                        Click(active.ColumnButton(false).GetCenter());
                        Require(session.Selection.Count==4,"Nur die Rückzügler auswählen");
                        Press(Key.T);
                        Require(session.View.Own.Any(p=>p.Withdrawing),"Rückzug befehlen");
                    }
                    if (capture && mission.Index==1)
                    {
                        active.NimyUniform();
                        await Frame();
                        await Capture(key+"-Uniform");
                    }
                    for (int i=0;i<32;i++) active._Process(Session.StepSeconds);
                    Require(session.Match.Tick>=28 && !session.Ended,key+" · Simulation");
                    await FinishNimyBattle(active,mission,Difficulty.Normal);
                    if (capture) await Capture(key+"-Ergebnis");
                    Press(Key.F7);
                    Require(active.NimyHistory,"Rückblick am Kanal");
                    Require(active.HistoryPositionFits,"Vollständiger Bildzähler im Rückblick");
                    if (capture && mission.Index==1) await Capture(key+"-Verlauf");
                    Press(Key.Escape);
                    RestartGame();
                    Require(session.Match.Tick==0 && !session.Planning && session.View.Bridges.All(b=>!b.Prepared && b.Work==null)
                        && session.View.Bridges[2].Open==(mission.Id==Chapter.MonsRetreat),key+" · Neustart");
                    GD.Print($"NIMY {key} · Bedienung OK");
                }
                Return();
                await Frame();
            }
            GD.Print("NIMY TEST OK");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PrintErr(ex);
            GetTree().Quit(1);
        }
        finally
        {
            if (nimyTestFile!=null)
            {
                var path=ProjectSettings.GlobalizePath(nimyTestFile);
                System.IO.File.Delete(path);
                System.IO.File.Delete(CampaignProgress.LockPath(path));
            }
        }
    }
}

public partial class Main
{
    internal bool HistoryPositionFits => interfaceFont.GetStringSize(HistoryPosition,fontSize:HistoryPositionSize).X<=HistoryPositionWidth;
    internal bool NimyHistory => historyOpen && moments.Count>0 && moments.All(m=>m.Bridges.Count==3);
    internal bool NimyButtons => BridgePanelVisible;
    internal Vector2 NimyCrew => RosterButton(1).GetCenter();
    internal Vector2 NimyPick => PickEngineer.GetCenter();
    internal Vector2 NimyOrder => BridgeControl(2,0).GetCenter();

    internal void CheckNimyField()
    {
        if (Stage?.Index==0 && Player==Side.Blue) CheckNimyModels(new Models());
        if (!new Rect2(Vector2.Zero,Size).Encloses(BridgePanel) ||
            ColumnButtons && (ColumnButton(false).HasPoint(ZoneBadge(0)) || ColumnButton(true).HasPoint(ZoneBadge(3))))
            throw new Exception("Brückenleiste oder Rückzug überdeckt");
        for (int i=0;i<Location.Zones.Count;i++)
            if (ZoneAt(ZoneBadge(i))!=i || ZoneAt(MiniBadge(i))!=i)
                throw new Exception($"Ziel {i} nicht anwählbar");
    }

    internal void NimyUniform()
    {
        var unit=view.Own.First(p=>p.Kind==Kind.Infantry);
        SelectPiece(unit);
        camera.Size=2;
        yaw=Player==Side.Gold ? -.52f : 2.67f;
        Center(unit.Cell);
        troops.Update(view,false,0,camera.Size);
        hud.QueueRedraw();
    }
}
