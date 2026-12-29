using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;
using Motif = TitleScreen.Motif;

internal partial class TitleScreen
{
    internal bool SommeBriefingFits(CampaignMission mission) =>
        page.History==mission.History && page.Start?.Tip.Contains(mission.HistorySource)==true &&
        roman.GetStringSize(page.History,fontSize:16).X<=430 &&
        roman.GetMultilineStringSize(page.Order,HorizontalAlignment.Left,430,21).Y<=
            roman.GetMultilineStringSize(page.Order,HorizontalAlignment.Left,430,21,2).Y;
}

public partial class Main
{
    internal string? DialogImage => dialogArt.Texture?.ResourcePath;
}

public partial class Lobby
{
    // Sample the focused label on the rendered surface, including the paper
    // rotation. Godot can cull the lettering while still receiving clicks.
    private async Task CheckTitlePrint(Motif motif,string name)
    {
        Require(title.Visible && title.Picture==motif && title.Texture!=null && !panel.Visible,name);
        // Occluded macOS windows may not send FramePostDraw. Flush the new
        // controls before reading the same surface for the check and the PNG.
        await Frame();
        if (DisplayServer.GetName()=="headless")
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        else RenderingServer.ForceDraw();
        var window=GetWindow();
        using var frame=window.GetTexture().GetImage();
        var button=window.GuiGetFocusOwner()!;
        var bounds=window.GetFinalTransform()*button.GetGlobalTransformWithCanvas()*new Rect2(Vector2.Zero,button.Size);
        int inkPixels=0, samples=0;
        for (int y=(int)bounds.Position.Y;y<bounds.End.Y;y+=2)
        for (int x=(int)bounds.Position.X;x<bounds.End.X;x+=2)
        {
            float value=frame.GetPixel(x,y).Luminance;
            if (motif==Motif.Meldeblock ? value<.45f : value>.5f) inkPixels++;
            samples++;
        }
        var output=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--aufnahme="))?.Split('=',2)[1];
        if (output!=null) Require(frame.SavePng($"{output}/{name}.png")==Error.Ok,$"Aufnahme {name}");
        Require(inkPixels>samples*.01f,$"Schrift auf {motif} bei {window.Size} fehlt ({inkPixels}/{samples})");
        GD.Print($"MENÜ {name} · {button.AccessibilityName}");
    }

    private async Task CheckDialogArt(string name,string file,Window? window=null)
    {
        await Frame();
        if (DisplayServer.GetName()=="headless")
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        else RenderingServer.ForceDraw();
        string? path=window!=null || soundShade.Visible || reference.Visible || game==null ?
            dialogArt.Texture?.ResourcePath : game.DialogImage;
        Require(path?.EndsWith("/"+file+".webp")==true,$"{name} · erwartet {file}, erhalten {path}");
        var output=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--aufnahme="))?.Split('=',2)[1];
        if (output==null) return;
        using var frame=(window ?? GetWindow()).GetTexture().GetImage();
        Require(frame.SavePng($"{output}/Dialog-{name}.png")==Error.Ok,$"Aufnahme {name}");
    }

    private async Task CheckTitles()
    {
        try
        {
            string? Focus() => GetViewport().GuiGetFocusOwner()?.AccessibilityName;
            TextureButton Button(string name) => title.FindChildren("*","TextureButton",owned:false)
                .Cast<TextureButton>().Single(b=>b.Visible && b.AccessibilityName==name);
            void Pick(string name,float? x=null)
            {
                var button=Button(name);
                var point=button.GetGlobalTransform()*new Vector2(x ?? button.Size.X*.5f,button.Size.Y*.5f);
                Hover(point);
                Require(Focus()==name,$"Zeiger auf {name}");
                Click(point);
            }
            async Task BackFromMatch()
            {
                Require(game!=null && !title.Visible && !panel.Visible,"Spiel ohne verdeckte Menüs");
                await Frame();
                Return();
                await Frame();
                Require(title.Visible && game==null && !panel.Visible,"Zurück zum Kartenmenü");
            }

            Require(Focus()=="Gefecht","Tastaturfokus beim Öffnen");
            if (!OffscreenTest())
            {
                await CheckStartSize();
                if (OS.GetCmdlineUserArgs().Contains("--klein")) await TestWindow();
            }
            // Moving the window underneath the pointer can select another row.
            Button("Gefecht").GrabFocus();
            await CheckTitlePrint(Motif.Meldeblock,"Startbild-Meldeblock");
            Press(Key.Down);
            Require(Focus()=="Kampagnen","Weiter mit den Pfeiltasten");
            Press(Key.Enter);
            Require(page==Page.Campaigns,"Kampagnen per Tastatur");
            Pick("Die Somme");
            Require(page==Page.Missions && Unlocked==0 && !title.FindChildren("*","TextureButton",owned:false)
                .OfType<TextureButton>().Any(b=>b.Visible && b.AccessibilityName=="2. Beaumont-Hamel"),"Folgemission noch gesperrt");
            Pick("1. La Boisselle");
            await CheckTitlePrint(Motif.LaBoisselle,"Startbild-LaBoisselle");
            Press(Key.Enter);
            Require(game?.Stage==CampaignMission.All[0],"Kampagnenstart La Boisselle");
            await BackFromMatch();
            Press(Key.Escape);
            Array.Fill(sommeStars,1);
            ShowPage(Page.Missions);
            foreach (var mission in CampaignMission.All)
            {
                var tip=Button($"{mission.Index+1}. {mission.Name}").TooltipText;
                Require(tip.Contains(mission.Objective) && tip.Contains(mission.History) &&
                    tip.Contains(mission.HistorySource),"Missionsliste · "+mission.Name);
                Pick($"{mission.Index+1}. {mission.Name}");
                Require(Stage==mission && title.Picture==Artwork(mission.Map),"Somme · "+mission.Name);
                Require(title.SommeBriefingFits(mission) && bold.GetStringSize(mission.History,fontSize:16).X<=510 &&
                    ThemeDB.FallbackFont.GetStringSize("Quelle   ·   "+mission.HistorySource,fontSize:15).X<=510,
                    "Platz für Auftrag, Gelände und Quelle · "+mission.Name);
                Press(Key.Escape);
            }
            Array.Clear(sommeStars);
            Press(Key.Escape);
            Pick("Karpatenwinter");
            Require(campaignSet==CampaignSet.Winter && campaign && Stage.Index==0,"Winterkampagne");
            await CheckTitlePrint(Motif.Karpaten,"Startbild-Karpaten");
            Pick("Mission starten");
            Require(game?.Stage?.Id==Chapter.PassAttack,"Kampagnenstart Uschok");
            await CheckDialogArt("Winter","Karpaten");
            await BackFromMatch();
            Array.Fill(winterStars,1);
            ShowPage(Page.Setup);
            Pick("Mission");
            Require(Stage.Id==Chapter.Supply,"Freigeschaltete Wintermission");
            Press(Key.Right);
            Require(Stage.Id==Chapter.Withdrawal,"Rückzug im Februar");
            Array.Clear(winterStars);
            missionIndex=0;
            Pick("Hauptmenü");

            Pick("Kampagnen");
            Pick("Die Brücken von Nimy");
            Require(campaignSet==CampaignSet.Nimy && page==Page.Missions && Unlocked==0 &&
                !title.FindChildren("*","TextureButton",owned:false).OfType<TextureButton>()
                    .Any(b=>b.Visible && b.AccessibilityName=="2. Über den Kanal"),"Erste Mission bei Mons");
            Pick("1. Der erste Kontakt");
            await CheckTitlePrint(Motif.Nimy,"Startbild-Nimy");
            Pick("Seite");
            await CheckTitlePrint(Motif.Nimy,"Startbild-Nimy-Feldgrau");
            Pick("Mission starten");
            Require(game?.Stage?.Id==Chapter.FirstContact && game.Current.Player==Side.Gold,"Nimy · Start am Nordufer");
            await CheckDialogArt("Nimy","Nimy-Feldgrau");
            await BackFromMatch();
            Pick("Seite");
            Press(Key.Escape);
            Array.Fill(nimyProgress.Stars,1);
            ShowPage(Page.Missions);
            foreach (var mission in CampaignMission.NimyChapters)
            {
                Pick($"{mission.Index+1}. {mission.Name}");
                Require(Stage==mission && side==Side.Blue && title.SommeBriefingFits(mission),"Nimy · "+mission.Name);
                Press(Key.Escape);
            }
            Array.Clear(nimyProgress.Stars);
            missionIndex=0;
            Press(Key.Escape);
            Require(page==Page.Campaigns && Focus()=="Die Brücken von Nimy","Nimy · zurück zur Kampagnenwahl");
            Press(Key.Escape);

            Pick("Gefecht");
            await CheckTitlePrint(Motif.Meldeblock,"Startbild-Kartenwahl");
            Pick("Verdun");
            await CheckTitlePrint(Motif.Verdun,"Verdun-Gefecht");
            Pick("Partie starten");
            var verdun=game ?? throw new Exception("Verdun-Start");
            verdun.SetProcess(false);
            Require(verdun.Current.Match.Paused && verdun.Current.View.Control.Length==7,"Einweisung mit sieben Stellungen");
            await Frame();
            await Capture("Verdun-Einweisung");
            Press(Key.Enter);
            verdun._Process(Session.StepSeconds);
            Press(Key.Space);
            await Frame();
            Require(verdun.Current.Match.Paused,"Verdun pausieren");
            await Capture("Verdun-Pause");
            Click(verdun.DialogButton("Speichern"));
            verdun.CheckFileDialog();
            await BackFromMatch();
            Pick("‹ Kartenwahl");
            Pick("Spielstände");
            await CheckTitlePrint(Motif.Meldeblock,"Verdun-Spielstaende");
            Pick("Platz 1");
            Require(game?.Current.Match is { Paused:true,Tick:1 },"Verdun pausiert wiederaufnehmen");
            await BackFromMatch();
            Press(Key.Escape);
            Pick("Beaumont-Hamel");
            await CheckTitlePrint(Motif.Somme,"Startbild-Somme");
            Pick("Spielart");
            Require(trenches && !moving,"Grabenherrschaft");
            Press(Key.Right);
            Require(moving && Focus()=="Spielart","Wechselnde Front");
            Pick("Spielart",150);
            Require(trenches && !moving,"Linker Pfeil per Maus");
            Press(Key.Left);
            Require(!trenches && !moving,"HQ-Gefecht");
            Pick("‹ Kartenwahl");
            Pick("Pozières");
            await CheckTitlePrint(Motif.Pozieres,"Startbild-Pozieres");
            Pick("Seite");
            Pick("Gegner");
            Pick("Autonomie");
            Pick("Partie starten");
            Require(game?.Location==Somme.Pozieres && game.InitialSide==Side.Gold &&
                game.Level==Difficulty.Schwer && game.InitialAutonomy==Autonomy.Independent,"Gefechtsoptionen");
            await CheckDialogArt("Einweisung","Pozieres-Feldgrau");
            Press(Key.Enter);
            Press(Key.F2);
            Require(game!.AutonomyOpen,"Autonomie im Gefecht");
            await CheckDialogArt("Autonomie","Pozieres-Feldgrau");
            Press(Key.Escape);
            Press(Key.Space);
            Require(game.Current.Match.Paused,"Pausenmenü");
            await CheckDialogArt("Pause","Pozieres-Feldgrau");
            Press(Key.F4);
            Require(soundShade.Visible,"Ton in der Pause");
            await CheckDialogArt("Ton-Pause","Pozieres-Feldgrau");
            Press(Key.Escape);
            await BackFromMatch();
            Require(title.Picture==Motif.Pozieres && side==Side.Gold,"Karte und Seite erhalten");
            Pick("Details");
            Require(panel.Visible && !title.Visible && Map==Somme.Pozieres,"Detailansicht");
            await CheckDialogArt("Details","Pozieres-Feldgrau");
            Press(Key.Escape);
            Pick("1 gegen 1");
            await CheckTitlePrint(Motif.Meldeblock,"Duell-Kartenwahl");
            foreach (var site in Practice.Maps)
            {
                Pick(site.Name);
                var motif=Artwork(site);
                string army=site.IsWinter ? "Russland" : "Feldgrau";
                Require(duel && !practice && !campaign && side==Side.Gold && Map==site &&
                    title.Texture.ResourcePath.EndsWith($"{motif}-{army}.webp"),"Seitenbild "+site.Name);
                await CheckTitlePrint(motif,"Duell-"+motif);
                Pick("Seite");
                Require(side==Side.Blue && title.Texture.ResourcePath.EndsWith($"/{motif}.webp"),"Gegenbild "+site.Name);
                if (site.IsWinter) await CheckTitlePrint(motif,"Duell-Oesterreich");
                Pick("Seite");
                var choices=DuelSettings.Modes(location);
                foreach (var mode in choices)
                {
                    Require(SelectedMode==mode && Offer.Map==Map && !start.Disabled,"Spielart "+mode);
                    Pick("Netzwerk");
                    Require(pairing.Visible && link==null && !title.Visible &&
                        connectionDetails.Text.Contains(GameType(mode)) && connectionDetails.Text.Contains(site.Unit(side)),
                        "Netzwerk ohne Einladung "+mode);
                    if (mode==choices[0])
                    {
                        // Only show a documentation address in screenshots.
                        interfaces.Clear();
                        interfaces.AddItem("192.0.2.1");
                        await CheckDialogArt("Netzwerk-"+motif,$"{motif}-{army}");
                    }
                    Press(Key.Escape);
                    Require(!pairing.Visible && title.Visible && page==Page.Setup,"Netzwerk zurück");
                    var terrain=Map;
                    Pick("Üben");
                    Require(practice && !duel && Map==terrain && (!(site.IsWinter || site.IsNimy) ||
                        practiceSetup==(mode==DuelMode.Bridges ? 3 : DuelSettings.MissionFor(mode)!.Index)),"Duell als Übung");
                    Pick("1 gegen 1");
                    Require(duel && Map==terrain && SelectedMode==mode && side==Side.Gold,"Zurück zum Duell");
                    if (choices.Length>1) Pick("Spielart");
                }
                Press(Key.Escape);
                Require(page==Page.Duel && Focus()==site.Name,"Zurück zur Duellkarte");
            }
            Pick("Serre");
            Pick("Details");
            Require(panel.Visible && duel && places.All(b=>b.Visible) && levels.All(b=>!b.Visible),"Duellübersicht");
            Click(practiceSetups[2].GetGlobalRect().GetCenter());
            Require(Offer.Map==Somme.SerreSections && SelectedMode==DuelMode.Front,"Serre mit Front");
            Click(thumbnails[2].GetGlobalRect().GetCenter());
            Require(Map==Somme.LaBoisselle && SelectedMode==DuelMode.Headquarters,"Wechsel zur Grundkarte");
            Click(duelBack.GetGlobalRect().GetCenter());
            Pick("Uschok-Pass");
            Pick("Seite");
            Pick("Hauptmenü");

            Pick("Üben");
            Motif[] pictures=[Motif.Somme,Motif.Pozieres,Motif.LaBoisselle,Motif.Longueval,Motif.Serre,Motif.Karpaten,Motif.Verdun,Motif.Nimy];
            for (int i=0;i<Practice.Maps.Count;i++)
            {
                var map=Practice.Maps[i];
                Pick(map.Name);
                Require(practice && !book && !campaign && Map==map && title.Picture==pictures[i],map.Name);
                if (map==Somme.Longueval || map==Somme.Serre || map.IsVerdun) await CheckTitlePrint(pictures[i],"Startbild-"+map.Name);
                if (map.IsNimy)
                {
                    for (int setup=0;setup<4;setup++)
                    {
                        Require(practiceSetup==setup && Drill<0 && !variantButton.Visible,"Nimy · Aufstellung "+setup);
                        if (setup==3) await CheckTitlePrint(Motif.Nimy,"Übung-Nimy");
                        Pick("Aufstellung");
                    }
                    Require(practiceSetup==0,"Nimy · alle Aufstellungen direkt offen");
                }
                else if (map.IsWinter)
                {
                    Pick("Aufstellung");
                    Require(practiceSetup==1,"Winteraufstellung");
                    Pick("Übung starten");
                    Require(game is { Practice:true,PracticeSetup:1 },"Start mit Nachschub");
                    await BackFromMatch();
                }
                else if (Practice.Variants(map).Count>1)
                {
                    Pick("Variante");
                    Require(Map==Practice.Variants(map)[1] && title.Picture==pictures[i],"Übungsvariante");
                    if (map==Somme.Serre)
                    {
                        Pick("Variante");
                        Require(RollingSetup && Map==Somme.SerreSections,"Feuerwalze in der Kartenwahl");
                        Pick("Übung starten");
                        Require(game?.Current.Match.DrillAttacker==side,"Start der Feuerwalze");
                        await BackFromMatch();
                        foreach (var drill in new[]{Somme.SerreHollow,Somme.SerreConnection})
                        {
                            Pick("Variante");
                            Require(Map==drill,"Serre-Übung in der Kartenwahl");
                            Pick("Übung starten");
                            Require(game?.Current.Match.Map==drill,"Start der Serre-Übung");
                            await BackFromMatch();
                        }
                    }
                }
                Press(Key.Escape);
                Require(page==Page.Practice,"Zurück zur freien Übung");
            }
            Pick("Übungsheft");
            Require(panel.Visible && book && practice,"Übungsheft");
            await CheckDialogArt("Heft","Somme");
            Press(Key.Escape);
            Pick("Tasten  F1");
            Press(Key.Key1);
            Require(reference.Visible && page==Page.Home,"Hilfe vor Startbild");
            await CheckDialogArt("Hilfe","Meldeblock");
            Press(Key.Escape);
            Pick("Ton  F4");
            Require(soundShade.Visible,"Ton vom Startbild aus");
            await CheckDialogArt("Ton","Meldeblock");
            Press(Key.Escape);
            Pick("Optionen");
            await CheckTitlePrint(Motif.Meldeblock,"Startbild-Optionen");
            int currentSize=resolution.Selected;
            Pick("Anzeige");
            Press(Key.Left);
            Require(currentSize==pendingSize && currentSize==resolution.Selected,"Fenstergröße erst nach Bestätigung");
            Pick("Kamerabeben");
            Require(!cameraShake,"Kamerabeben ausschalten");
            Pick("Bildrate");
            Require(activeFps==40,"Bildrate über Optionen");
            Pick("Gelernte KI");
            Require(policy.Enabled,"Zielwahl ein");
            Pick("Gelernte KI");
            Pick("Lizenzen");
            await Frame();
            var licenses=GetChildren().OfType<AcceptDialog>().Single(d=>d.Visible);
            await CheckDialogArt("Lizenzen","Meldeblock",licenses);
            licenses.Hide();
            await Frame();
            Press(Key.Escape);
            Pick("Steuerung lernen");
            Pick("Geführt");
            Require(game is { CameraShake:false },"Anzeigeoption in die Partie übernehmen");
            Require(game!=null && introActive && !title.Visible,"Geführten Einstieg starten");
            await CheckDialogArt("Aufgabe","Somme");
            Press(Key.Key2);
            Require(!title.Visible,"Kein Startbild während der Partie");
            Press(Key.Enter);
            Press(Key.F3);
            var session=game!.Current;
            session.Select([session.View.Own.Single(p=>p.Kind==Kind.Barracks).Id],false);
            Click(game.CheckBuildMenu(Kind.Barracks).Plan.GetCenter());
            Require(game.PlannerOpen && game.Player==Side.Gold,"Zugplanung nach Seitenwechsel");
            await CheckDialogArt("Zugplan","Somme-Feldgrau");
            Press(Key.Escape);
            await BackFromMatch();
            // The planner check starts the music. Let the mixer retire the
            // stopped stream before the test immediately quits from the menu.
            await ToSignal(GetTree().CreateTimer(.15),SceneTreeTimer.SignalName.Timeout);
            Require(page==Page.Intro && repeatIntro,"Einstieg wiederholen");
            Press(Key.Escape);
            Pick("Beenden");
            Require(page==Page.Quit && quitDeadline==0,"Beenden bestätigen");
            Pick("Beenden");
            Require(quitDeadline!=0 || !IsFullscreen(GetWindow()),"Vollbild verlassen");
            GD.Print("STARTBILDER OK");
            await ToSignal(GetTree().CreateTimer(4),SceneTreeTimer.SignalName.Timeout);
            throw new Exception("Startbild nach Beenden noch offen");
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }
}
