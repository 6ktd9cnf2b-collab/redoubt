using Godot;
using Redoubt;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private void CheckCampaignProtection()
    {
        foreach (var mission in new[]{CampaignMission.All[0],CampaignMission.Winter[0],CampaignMission.NimyChapters[0]})
        {
            var army=mission.IsNimy ? Side.Gold : Side.Blue;
            int seed=mission.IsNimy ? 1914 : mission.IsWinter ? 1915 : 1916;
            var session=new Session(()=>mission.Create(army,seed),army,Difficulty.Leicht);
            if (mission.Id==Chapter.LaBoisselle)
                session.Order(session.View.Own.Where(p=>p.Kind.Captures()).Select(p=>p.Id),OrderKind.Capture,0);
            for (int i=0;!session.Ended && i<mission.Limit*Battle.TicksPerSecond;i++)
            {
                if (mission.Id!=Chapter.LaBoisselle) BattlePlanner.Play(session.Match,army,Difficulty.Normal);
                session.Step();
            }
            var run=session.Match.Campaign!;
            Require(run.Stars>0,"Sieg für Speicherprobe · "+mission.Name);
            var progress=new CampaignProgress(mission.Chapters);
            string path=ProjectSettings.GlobalizePath($"user://sterne-test-{Guid.NewGuid():N}.cfg");
            try
            {
                foreach (var (content,readable) in new[]{("",0), ($"[Sterne]\n{mission.Id}=\"defekt\"\n",0),
                    ("[Sterne]\nUnbekannt=3\n",0), ($"[Sterne]\n{mission.Id}=1\n{mission.Chapters[1].Id}=4\n",1),
                    ($"[Sterne]\n{mission.Id}=1\n[Unbekannt]\nEintrag=1\n",1)})
                {
                    File.WriteAllText(path,content);
                    progress.Read(path);
                    Require(progress.ReadError && progress.Stars[0]==readable,"Lesbare Kapitel übernehmen");
                    var message=progress.Record(path,run);
                    Require(File.ReadAllText(path)==content && message.Contains("Sitzung") &&
                        progress.Stars[0]==run.Stars,"Beschädigten Stand schützen · "+mission.Name);
                }
                File.Delete(path);
                progress.Read(path);
                Require(progress.Record(path,run).Contains("Bestwert"),"Ersten Spielstand anlegen");
                progress.Read(path);
                Require(progress.Stars[0]==run.Stars && !progress.ReadError,"Neuen Sternestand laden");
                byte[] original=File.ReadAllBytes(path);
                using (var locked=new FileStream(CampaignProgress.LockPath(path),FileMode.OpenOrCreate,System.IO.FileAccess.Write,FileShare.None))
                    Require(progress.Record(path,run).Contains("Schreibfehler") && !progress.ReadError &&
                        original.SequenceEqual(File.ReadAllBytes(path)),"Zweite Instanz darf nicht gleichzeitig ersetzen");
                // A second instance could have saved while this battle was in progress.
                File.WriteAllText(path,$"[Sterne]\n{mission.Chapters[1].Id}=3\n");
                Require(progress.Record(path,run).Contains("Bestwert"),"Neue Sterne zusammenführen");
                progress.Read(path);
                Require(progress.Stars[1]==3 && progress.Stars[0]==run.Stars,"Zwischenzeitliche Bestwerte bleiben erhalten");
                byte[] damaged=[0x5B,0xFF,0x5D];
                File.WriteAllBytes(path,damaged);
                Require(progress.Record(path,run).Contains("Sitzung") && progress.ReadError &&
                    damaged.SequenceEqual(File.ReadAllBytes(path)),"Lesefehler während des Gefechts");
                File.WriteAllBytes(path,original);
                Require(progress.Record(path,run).Contains("Lesefehler") && original.SequenceEqual(File.ReadAllBytes(path)),
                    "Sperre bleibt bis zum erneuten Laden bestehen");
                progress.Read(path);
                Require(progress.Record(Path.Combine(path,"test.cfg"),run).Contains("Schreibfehler") &&
                    original.SequenceEqual(File.ReadAllBytes(path)),"Nicht beschreibbarer Pfad ohne Datenverlust");
                try
                {
                    AtomicFile.Write(path,[0],false);
                    throw new Exception("Unerlaubtes Ersetzen der Sternedatei");
                }
                catch (IOException) { }
                Require(original.SequenceEqual(File.ReadAllBytes(path)) &&
                    !Directory.EnumerateFiles(Path.GetDirectoryName(path)!,Path.GetFileName(path)+".*.tmp").Any(),
                    "Fehlgeschlagener Austausch erhält den Stand und räumt auf");
            }
            finally { File.Delete(path); File.Delete(CampaignProgress.LockPath(path)); }
        }
        GD.Print("KAMPAGNENDATEIEN OK · Fehler, erster Sieg und erneutes Laden");
    }

    // Use real viewport input and separate settings files. The check never
    // unlocks a mission or changes audio preferences in a player's profile.
    private async Task CheckSomme()
    {
        try
        {
            await CheckStartSize();
            if (OS.GetCmdlineUserArgs().Contains("--klein")) await TestWindow();
            if (OS.GetCmdlineUserArgs().Contains("--karpaten"))
            {
                await CheckWinterMenu();
                await FinishCampaignCheck();
                return;
            }
            void Hit(Control control) => Click(control.GetGlobalRect().GetCenter());
            void Motion(Vector2 pos)
            {
                using var input=new InputEventMouseMotion { Position=pos,GlobalPosition=pos };
                GetViewport().PushInput(input,true);
            }
            void Tab(bool down)
            {
                using var input=new InputEventKey { Pressed=down,Keycode=Key.Tab };
                GetViewport().PushInput(input,true);
            }
            async Task<Main> Open()
            {
                Hit(start);
                await Frame();
                var active=game!;
                active.SetProcess(false);
                Press(Key.Enter);
                Require(!active.Current.Match.Paused,"Losspielen");
                await Drawn();
                return active;
            }
            await Capture("Start");
            Press(Key.F4);
            await Drawn();
            Require(soundShade.Visible,"F4 im Menü");
            await Capture("Ton");
            foreach (var id in Enum.GetValues<Sound>())
            {
                int i=(int)id;
                Hit(switches[i]);
                Require(!sounds.Enabled[i] && sounds.Gain(id)==0,"Stumm "+id);
                Hit(switches[i]);
                faders[i].Value=50+i;
                if (i==0) continue;
                Require(Math.Abs(sounds.Gain(id)-.5f*(50+i)/100)<.001f,"Mischung "+id);
                Hit(auditions[i]);
                Require(sample.Playing && sample.Stream!=null,"Anhören "+id);
                var firstTake=sample.Stream;
                Hit(auditions[i]);
                Require(sample.Playing && firstTake!=sample.Stream,"Andere Hörprobe "+id);
                Hit(switches[i]);
                Require(!sample.Playing && sounds.Gain(Sound.Master)>0,"Stopp "+id);
                if (id!=Sound.Loss) Hit(switches[i]);
            }
            Hit(switches[0]);
            Require(Enum.GetValues<Sound>().All(id=>sounds.Gain(id)==0),"Gesamt aus");
            Hit(switches[0]);
            Press(Key.Escape);
            var saved=new SoundBank();
            saved.Load();
            // Start the shuffle check on a fresh cycle, independent of auditions.
            saved.Prepare();
            Require(saved.Levels.SequenceEqual(sounds.Levels) && saved.Enabled.SequenceEqual(sounds.Enabled),"Ton gespeichert");
            // Older profiles shared one setting for each pair of effects.
            using (var old=new ConfigFile())
            {
                old.SetValue("Wind","pegel",97);
                old.SetValue("Rain","aktiv",false);
                old.SetValue("Distance","aktiv",false);
                old.SetValue("Distance","pegel",23);
                old.SetValue("Order","aktiv",false);
                old.SetValue("Order","pegel",37);
                Require(old.Save("user://ton-test.cfg")==Error.Ok,"Alte Einstellungen");
                var imported=new SoundBank();
                imported.Load();
                Require(imported.Gain(Sound.Blast)==0 && imported.Levels[(int)Sound.Blast]==23 &&
                    imported.Gain(Sound.Steps)>0,"Stumm beim Umstieg");
                Require(!imported.Enabled[(int)Sound.Move] && imported.Levels[(int)Sound.Move]==37,
                    "Bewegungsrufe übernehmen die bisherige Stimmeinstellung");
                Require(sounds.Save(),"Testmischung wiederherstellen");
            }
            Require(SoundBank.Count(Sound.Order)==5 && SoundBank.Count(Sound.Move)==6,"Anzahl der Stimmen");
            foreach (var id in Enum.GetValues<Sound>().Where(id=>id!=Sound.Master))
            foreach (char ground in id==Sound.Steps ? ".=~" : ".")
            {
                AudioStream? last=null;
                for (int cycle=0;cycle<4;cycle++)
                {
                    var cycleFiles=new System.Collections.Generic.HashSet<AudioStream>();
                    for (int n=0;n<SoundBank.Count(id);n++)
                    {
                        var clip=saved.Next(id,ground);
                        Require(last!=clip && cycleFiles.Add(clip),"Wiederholung "+clip.ResourcePath);
                        if (id==Sound.Steps)
                            Require(clip.ResourcePath.Contains(SoundBank.Surface(ground)),"Untergrund "+ground);
                        if (id is Sound.Order or Sound.Move)
                            Require(clip is AudioStreamWav { MixRate:44100, Format:AudioStreamWav.FormatEnum.Format16Bits }
                                && clip.GetLength() is >.5 and <1.3,"Sprachaufnahme "+clip.ResourcePath);
                        last=clip;
                    }
                }
            }
            GD.Print("TON OK · Lautstärke, Schalter und wechselnde Aufnahmen");
            Hit(modes[3]);
            Hit(levels[0]);
            Hit(autonomy[0]);
            await Capture("Front-Menü");
            var front=await Open();
            await front.CheckSpatialAudio();
            var own=front.Current.View.Own.First(p=>p.Kind==Kind.Infantry);
            Click(front.Marker(own));
            Motion(front.MapBadge(1));
            await Drawn();
            Require(front.Walk is { Ticks:>0 } && front.Current.View.Own.Contains(own),"Weg ohne Auftrag");
            await Capture("Weg");
            front.CheckOrderVoices(own);
            Click(front.ZoneBadge(1),MouseButton.Right);
            Require(front.Current.View.Own.Single(p=>p.Id==own.Id).Assignment!=null,"Bestätigung");
            Press(Key.F4);
            Require(front.Current.Match.Paused && soundShade.Visible,"Ton hält Spiel an");
            Press(Key.Escape);
            Require(!front.Current.Match.Paused,"Ton setzt Spiel fort");
            front._Process(60);
            Require(front.Current.View.Front is { Next:0,Round:1 },"Vorankündigung");
            await Capture("Wechsel");
            front._Process(15);
            Require(front.Current.View.Front is { Round:2,Active:0 },"Zielwechsel");
            for (int i=0;i<5 && !front.Current.Ended;i++) front._Process(75);
            Require(front.Current.Ended,"zwei Rundensiege");
            // The new result buttons need their layout even without a screenshot.
            await Frame();
            await Capture("Rundenende");
            var finished=front.Current.Match;
            Click(front.DialogButton("Gleiche Lage"));
            Require(!front.Current.Ended && front.Current.Match.Seed==finished.Seed &&
                front.Current.View.Front is { Round:1,Elapsed:0 },"Gleiche Lage nach Rundenende");
            own=front.Current.View.Own.Single(p=>p.Id==own.Id);
            Click(front.Marker(own));
            front.CheckOrderVoices(own);
            Click(front.ZoneBadge(1),MouseButton.Right);
            Require(front.Current.View.Own.Single(p=>p.Id==own.Id).Assignment!=null,"Auftrag wiederholt");
            for (int i=0;i<6 && !front.Current.Ended;i++) front._Process(75);
            Require(front.Current.Ended && front.Current.Match.Tick==finished.Tick &&
                front.Current.View.Outcome==finished.Observe(front.Current.Player).Outcome,"Gleiches Rundenende");
            Press(Key.F7);
            Require(front.HistoryComparison?.Contains("Gleiche Lage")==true,"Rundenvergleich in F7");
            await Capture("Rundenvergleich");
            Click(front.RepeatMomentButton.GetCenter());
            Require(!front.Current.Ended && front.Current.Match.Tick==0 && front.Current.Match.Seed==finished.Seed,
                "Aus F7 mit derselben Lage beginnen");
            await LeaveMatch(front);

            Require(sounds.IsTest,"Getrennter Teststand");
            File.Delete(ProjectSettings.GlobalizePath(CampaignFile(CampaignSet.Somme)));
            ReadCampaign();
            Hit(modes[4]);
            Require(!chapters[0].Disabled && chapters.Skip(1).All(b=>b.Disabled),"Freischaltung");
            await Capture("Somme");
            var first=await Open();
            Press(Key.Q);
            Click(first.ZoneBadge(0),MouseButton.Right);
            first._Process(90);
            Require(first.Current.Ended && stars[0]>0 && stars[1]==0,"Erste Mission");
            await Frame();
            await Capture("Sterne");
            int best=stars[0];
            Array.Clear(stars);
            ReadCampaign();
            Require(stars[0]==best,"Fortschritt nach Laden");
            Click(first.DialogButton("Weiter   →"));
            await Frame();
            Require(game?.Stage?.Id==Chapter.Beaumont,"Zweite Mission");
            await LeaveMatch(game!);
            Hit(autonomy[3]);
            for (int chapter=1;chapter<chapters.Length;chapter++)
            {
                Require(!chapters[chapter].Disabled,"Mission freigeschaltet "+chapter);
                Hit(chapters[chapter]);
                var mission=await Open();
                await Capture("Mission-"+chapter);
                bool reinforcements=false;
                switch (mission.Stage!.Id)
                {
                    case Chapter.Beaumont:
                    case Chapter.Pozieres:
                        OrderReinforcements(mission);
                        reinforcements=true;
                        break;
                    case Chapter.Longueval:
                        Press(Key.Q);
                        Click(mission.ZoneBadge(0),MouseButton.Right);
                        for (int t=0;t<65 && !mission.Current.Match.Campaign!.Bonus;t++) mission._Process(1);
                        Click(mission.ZoneBadge(1),MouseButton.Right);
                        break;
                    case Chapter.Serre:
                        foreach (var mark in mission.Markers.ToArray())
                        {
                            Click(mark.Label.GetCenter());
                            Click(mission.ZoneBadge(1),MouseButton.Right);
                        }
                        break;
                }
                for (int i=0;i<350 && !mission.Current.Ended;i++)
                {
                    mission._Process(1);
                    if (reinforcements) ReleaseTrainedPlatoons(mission.Current,mission.Current.View);
                }
                await Frame();
                await Capture("Ergebnis-"+chapter);
                Require(stars[chapter]>0,"Kampagnensieg "+mission.Stage.Id);
                await LeaveMatch(mission);
            }
            GD.Print($"KAMPAGNE OK · {stars.Sum()}/15 Sterne");
            Hit(modes[2]);
            Hit(places[4]);
            var map=await Open();
            var markers=map.Markers.ToArray();
            Require(markers.Length==3 && markers.All(m=>m.Caption.EndsWith("100 %")) &&
                Main.PlatoonCount(12,3,12)=="3/12" &&
                Main.PlatoonCount(12,12,12)=="12/12" && Main.PlatoonCount(9,0,10)=="9/10","Serre und Teilwahl");
            var box=markers[0].Label.GetCenter()+Vector2.Down*11;
            Motion(box);
            await Capture("Zug");
            Click(box);
            Require(map.Current.Selection.Count==12,"Statuszeile wählt Zug");
            Click(markers[1].Label.GetCenter(),shift:true);
            Require(map.Current.Selection.Count==24,"Zug hinzufügen");
            Click(markers[1].Label.GetCenter(),shift:true);
            Require(map.Current.Selection.Count==12,"Zug abwählen");
            Click(box,twice:true);
            Require(map.Current.Selection.Count==12 && map.CameraState.Item2<20,"Zug zentrieren");
            var camera=map.CameraState;
            var chosen=map.Current.Selection.ToArray();
            Tab(true);
            map._Process(.23);
            Require(map.Tactical,"Tab halten");
            Click(map.TacticalRect.GetCenter());
            await Capture("Karte");
            Tab(false);
            Require(!map.Tactical && map.CameraState.Item2==camera.Item2 && camera.Item1!=map.CameraState.Item1 &&
                map.Current.Selection.SetEquals(chosen),"Sprung mit Zoom und Auswahl");
            camera=map.CameraState;
            Tab(true);
            map._Process(.25);
            Tab(false);
            Require(map.CameraState==camera,"Zurück ohne Sprung");
            Press(Key.Space);
            await Frame();
            await Capture("Pause");
            Click(map.DialogButton("Ton   F4"));
            Require(soundShade.Visible,"Tonknopf in der Pause");
            Press(Key.Escape);
            Require(map.Current.Match.Paused,"Pausenzustand bleibt");
            await LeaveMatch(map);
            GD.Print("SOMMETEST OK");
            await FinishCampaignCheck();
        }
        catch (Exception ex)
        {
            GD.PrintErr(ex.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task FinishCampaignCheck()
    {
        // Stopping the last streams queues a fade-out on the audio thread.
        // Give the mixer time to retire them before quitting either campaign.
        await ToSignal(GetTree().CreateTimer(.15),SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit();
    }

    private async Task CheckWinterMenu()
    {
        void Hit(Control control) => Click(control.GetGlobalRect().GetCenter());
        Require(sounds.IsTest && CampaignFile(CampaignSet.Winter)!=CampaignFile(CampaignSet.Somme),"Getrennte Testdateien");
        using var sample=new ConfigFile();
        sample.SetValue("Sterne",nameof(Chapter.LaBoisselle),2);
        Require(sample.Save(CampaignFile(CampaignSet.Somme))==Error.Ok,"Somme-Teststand");
        ReadCampaign();
        sample.Clear();
        sample.SetValue("Sterne",nameof(Chapter.PassAttack),"beschädigt");
        sample.SetValue("Sterne",nameof(Chapter.Withdrawal),999);
        Require(sample.Save(CampaignFile(CampaignSet.Winter))==Error.Ok,"Winter-Teststand");
        ReadCampaign(CampaignSet.Winter);
        Hit(modes[4]);
        Require(Stage.Id==Chapter.Beaumont && stars[0]==2,"Somme öffnen");
        Hit(campaigns[1]);
        Require(Stage.Id==Chapter.PassAttack && stars.Sum()==0 && chapters[1].Disabled &&
            chapters[2].Disabled && chapters.Skip(3).All(b=>!b.Visible),"Fehlende und beschädigte Einträge");
        sample.Clear();
        sample.SetValue("Sterne",nameof(Chapter.PassAttack),3);
        sample.SetValue("Sterne",nameof(Chapter.Supply),1);
        Require(sample.Save(CampaignFile(CampaignSet.Winter))==Error.Ok,"Testfreigaben");
        ReadCampaign(CampaignSet.Winter);
        Refresh();
        foreach (var mission in CampaignMission.Winter)
        {
            Hit(chapters[mission.Index]);
            foreach (var army in Enum.GetValues<Side>())
            {
                Hit(sides[(int)army]);
                foreach (var d in Enum.GetValues<Difficulty>())
                {
                    Hit(levels[(int)d]);
                    Require(difficulty==d && side==army && Stage==mission && !start.Disabled,
                        $"Menü {mission.Name} {army} {d}");
                }
                await Capture($"Uschok-{mission.Name}-{army}-Menü");
                Hit(start);
                await Frame();
                var active=game!;
                active.SetProcess(false);
                Require(active.Current.Match.Paused && active.Current.Match.Campaign?.Player==army,"Einweisung");
                await Capture($"Uschok-{mission.Name}-{army}-Einweisung");
                Press(Key.Enter);
                if (mission.Exit!=null && army==Side.Blue)
                {
                    var ids=active.Current.Match.Campaign!.ConvoyIds;
                    Click(active.ColumnButton(false).GetCenter());
                    Require(active.Current.Selection.SetEquals(ids),"Kolonne auswählen");
                    if (mission.Id==Chapter.Supply)
                    {
                        void CheckTags(int full)
                        {
                            var tags=active.ColumnTags();
                            Require(tags.Count==3 && ids.SetEquals(tags.Select(t=>t.Id)) &&
                                tags.Count(t=>t.Full)==full && tags.All(t=>t.Label.Contains("A") &&
                                    !tags.Any(other=>other.Id!=t.Id && other.Box.Intersects(t.Box))),
                                "Alle drei Lieferziele in der Übersicht getrennt lesbar");
                        }
                        CheckTags(0);
                        active.Current.Select([ids.First()],false);
                        CheckTags(1);
                    }
                    Click(active.ColumnButton(true).GetCenter());
                    Require(active.Current.Selection.Count>0 && !active.Current.Selection.Overlaps(ids),
                        "Sicherung getrennt auswählen");
                }
                active._Process(1);
                await Capture($"Uschok-{mission.Name}-{army}-Aufstellung");
                if (mission.Id==Chapter.PassAttack && army==Side.Blue)
                    await CheckGunAttack(active);
                await LeaveMatch(active);
            }
        }
        ReadCampaign(CampaignSet.Winter);
        Require(stars.SequenceEqual([3,1,0]),"Abbruch erhält Bestwerte");

        // Start from zero again. Use the same planner as the matrix to issue
        // player orders and drive the ordinary result, save and menu callbacks.
        File.Delete(ProjectSettings.GlobalizePath(CampaignFile(CampaignSet.Winter)));
        ReadCampaign(CampaignSet.Winter);
        Hit(campaigns[1]);
        Hit(sides[(int)Side.Blue]);
        Hit(levels[(int)Difficulty.Leicht]);
        Require(Unlocked==0 && stars.Sum()==0,"Keine vorab freigeschalteten Missionen");
        Hit(start);
        foreach (var mission in CampaignMission.Winter)
        {
            await Frame();
            var active=game!;
            active.SetProcess(false);
            Require(active.Stage==mission && active.Current.Match.Paused,"Weiter zu "+mission.Name);
            Press(Key.Enter);
            var session=active.Current;
            for (int tick=0;!session.Ended && tick<mission.Limit*Battle.TicksPerSecond;tick++)
            {
                BattlePlanner.Play(session.Match,session.Player,Difficulty.Normal);
                active._Process(Session.StepSeconds);
            }
            await Frame();
            await Drawn();
            var run=session.Match.Campaign!;
            Require(session.Ended && run.Stars>0 && stars[mission.Index]==run.Stars,
                "Sieg "+mission.Name+" · "+run.Result);
            await Capture($"Uschok-{mission.Name}-Sieg");
            ReadCampaign(CampaignSet.Winter);
            Require(stars[mission.Index]==run.Stars && Unlocked==Math.Min(mission.Index+1,Missions.Count-1),
                "Freischaltung nach Laden "+mission.Name);
            if (!mission.Last)
            {
                Click(active.DialogButton("Weiter   →"));
                continue;
            }
            int best=run.Stars;
            Click(active.DialogButton("Neu starten"));
            Require(!session.Ended && session.Match.Campaign is { Stars:0, Arrivals:0 },"Neuer Versuch");
            active._Process(mission.Limit);
            await Frame();
            await Drawn();
            Require(session.Ended && session.View.Outcome=="Niederlage","Rückzug verpasst");
            await Capture("Uschok-Verlust");
            await LeaveMatch(active);
            ReadCampaign(CampaignSet.Winter);
            Require(stars.All(n=>n>0) && stars[mission.Index]==best,"Abschluss bleibt nach Niederlage erhalten");
        }
        Hit(campaigns[0]);
        ReadCampaign();
        Require(Stage.Id==Chapter.Beaumont && stars.Sum()==2,"Somme separat erhalten");
        GD.Print("KARPATENMENÜ OK · Seiten, Abbruch, Siege, Weiter, Abschluss, Niederlage, Speicherstände");
    }
}
