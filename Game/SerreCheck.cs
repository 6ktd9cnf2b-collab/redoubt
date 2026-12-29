using Godot;
using Redoubt;
using Redoubt.Inference;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private void StartComparison(char variant,Side army)
    {
        side=army;
        difficulty=Difficulty.Schwer;
        defaultAutonomy=Autonomy.Support;
        Launch(null,comparison:variant);
    }

    private async Task CheckComparison()
    {
        try
        {
            await Frame();
            var before=sommeStars.ToArray();
            foreach (var army in Enum.GetValues<Side>())
            foreach (char variant in "AB")
            {
                StartComparison(variant,army);
                var active=game ?? throw new Exception("Spieltest nicht gestartet");
                active.SetProcess(false);
                await Frame();
                Press(Key.Enter);
                var session=active.Current;
                Require(!policy.Enabled && !active.PausePolicy.Root.Visible && session.Player==army &&
                    session.View.DefaultAutonomy==Autonomy.Support,"gleiche Ausgangslage");
                string Play() => SerreTrial.Play(session,true,()=>active._Process(Session.StepSeconds),
                    zone=>Click(active.ZoneBadge(zone),MouseButton.Right));
                string first=Play();
                GD.Print($"SERRE-PAAR {variant} {first}");
                await Frame();
                Click(active.DialogButton("Neu starten"));
                Require(first==Play() && before.SequenceEqual(sommeStars),"Wiederholung und Kampagnenstand");
                Return();
                await Frame();
            }
            GD.Print("SERRE-PAAR OK");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }

    private async Task CheckSerre(bool pictures)
    {
        try
        {
            await Frame();
            if (pictures)
            {
                Require(RenderingServer.GetRenderingDevice()!=null,"Bildtest braucht einen Renderer");
                bool small=OS.GetCmdlineUserArgs().Contains("--klein");
                var mode=small ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
                GetWindow().Mode=mode;
                if (small) GetWindow().Size=new(1024,640);
                await Frame();
                Require(GetWindow().Mode==mode && (!small || GetWindow().Size==new Vector2I(1024,640)),
                    "Bildgröße und Fenstermodus");
            }
            else GetWindow().Size=new(1280,800);
            await Frame();
            SetMode(4);
            missionIndex=SerreTrial.Stage.Index;
            // Keep a previous campaign intact even when replaying a loss.
            for (int i=0;i<missionIndex;i++) sommeStars[i]=i+1;
            foreach (var army in Enum.GetValues<Side>())
            {
                if (!pictures)
                {
                    SerreTrial.Boundaries(army,CheckSerreClock);
                    CheckSerrePolicy(army);
                }
                foreach (var level in pictures ? new[]{Difficulty.Schwer} : Enum.GetValues<Difficulty>())
                {
                    side=army;
                    difficulty=level;
                    defaultAutonomy=Autonomy.Support;
                    Refresh();
                    Start();
                    var active=game ?? throw new Exception("Serre nicht gestartet");
                    active.SetProcess(false);
                    await Frame();
                    Require(active.Current.Match.Paused && active.Current.Match.Campaign?.Serre!=null,"Einweisung");
                    if (pictures)
                    {
                        await Drawn();
                        await Capture($"Serre-{side}-Einweisung");
                    }
                    Press(Key.Enter);
                    Require(!active.Current.Match.Paused && active.Current.Selection.Count==0 &&
                        active.Current.View.Platoons.All(p=>p.Order==null),"Losspielen ohne Vorgabe");
                    if (pictures) await CheckSerrePictures(active);
                    else
                    {
                        var session=active.Current;
                        if (level==Difficulty.Leicht)
                        {
                            active.CheckWidePlatoons();
                            foreach (var value in new[]{Autonomy.Manual,Autonomy.Protection,Autonomy.Independent,Autonomy.Support})
                            {
                                Press(Key.F2);
                                Click(active.LevelButton(value).GetCenter());
                                Require(!active.AutonomyOpen && session.View.DefaultAutonomy==value &&
                                    session.View.Tick==0,"F2-Vorgabe");
                            }
                        }
                        void Play(bool attack) => GD.Print(SerreTrial.Play(session,attack,
                            ()=>active._Process(Session.StepSeconds),zone=>Click(active.ZoneBadge(zone),MouseButton.Right)));
                        Play(true);
                        await Frame();
                        int best=stars[missionIndex];
                        if (session.Match.Campaign!.Stars>0)
                        {
                            Require(best>=session.Match.Campaign.Stars,"Sterne nach Sieg");
                            ReadCampaign();
                            Require(stars[missionIndex]==best && Unlocked==missionIndex+1,"Freischaltung");
                        }
                        Click(active.DialogButton("Neu starten"));
                        Play(false);
                        Require(session.View.Outcome=="Niederlage","Zeit abgelaufen");
                        ReadCampaign();
                        Require(stars[missionIndex]==best && stars.Take(3).SequenceEqual(new[]{1,2,3}),
                            "Bestwert und bisherige Missionen");
                    }
                    Return();
                    await Frame();
                }
            }
            GD.Print($"SERRETEST OK · {GetWindow().Size} · {GetWindow().Mode} · {DisplayServer.GetName()}");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
        finally
        {
            string path=ProjectSettings.GlobalizePath(serreTestFile);
            System.IO.File.Delete(path);
            System.IO.File.Delete(CampaignProgress.LockPath(path));
        }
    }

    private static void CheckSerreClock(BattleView state,CampaignRun run)
    {
        var label=Main.SerreSituation(state);
        Require(label==Main.SerreSituation(state with { Contacts=[] }),"verdeckte Kontakte");
        if (state.Captures[1].Contested) Require(label.Contains("Umkämpft"),"Gegenwehr");
        if (run.Held>0 && state.Captures[1].Claimant==state.Side.Other())
            Require(label.Contains("zurück") && (state.Tick!=675 || label.Contains("0,25 s")),"Rückeroberung");
        if (state.Tick==637 && state.Captures[1]==default)
            Require(label.Contains("Ohne eigenen Trupp"),"leerer Graben");
    }

    private void CheckSerrePolicy(Side army)
    {
        foreach (var level in Enum.GetValues<Autonomy>())
        {
            string? classic=null;
            foreach (bool enabled in new[]{false,true})
            {
                var session=new Session(()=>SerreTrial.Stage.Create(army,1916),army,Difficulty.Schwer);
                session.Match.SetAutonomy(army,level);
                policy.Configure(enabled,Device.Cpu);
                policy.Bind(session.Match);
                int previous=policy.Evaluations;
                // Give the optional target evaluator a free enemy squad even
                // when the opponent keeps all three platoons intact in play.
                var enemy=session.Match.Observe(session.Computer);
                var scout=enemy.Own.First(p=>p.Kind==Kind.Infantry);
                Require(session.Match.Detach(session.Computer,scout.PlatoonNumber!.Value,[scout.Id])==null,
                    "freier Gegner");
                SerreTrial.Individual(session);
                session.Restart();
                policy.Bind(session.Match);
                string trace=SerreTrial.Play(session,true,session.Step);
                int count=policy.Evaluations-previous;
                Require(policy.Enabled==enabled,"Modelloption");
                if (!enabled)
                {
                    Require(!policy.Active && count==0,"Modell ausgeschaltet");
                    classic=trace;
                }
                else if (!policy.Active)
                    Require(count==0 && policy.Reason=="Kein Modell enthalten" && trace==classic,"klassischer Rückfall");
                GD.Print($"SERRE-F2 {army} · {level} · {policy.Status} · {count} · {trace}");
                policy.Bind(null);
            }
        }
        policy.Configure(false,Device.Auto);
    }

    private async Task CheckSerrePictures(Main active)
    {
        var session=active.Current;
        foreach (bool wide in new[]{true,false})
        {
            active.SerreCamera(wide);
            await Drawn();
            foreach (var point in active.SerreTargets())
            {
                session.Select(session.View.Members(session.View.Platoons[0].Number).Select(p=>p.Id),false);
                Click(point,MouseButton.Right);
                Require(session.View.Platoons[0].Order?.Zone==1,"Zielklick B");
                active.ResetSerreTest();
                active.SerreCamera(wide);
            }
            active.SerreCamera(wide);
            // Blue's third platoon leaves at 7 s so the countercapture is visible.
            // Gold needs the early reinforcement to take B at all.
            for (int i=1;i<=3;i++)
            {
                active._Process(side==Side.Blue && i==3 ? 5 : 1);
                session.Select(session.View.Members(session.View.Platoons[i-1].Number).Select(p=>p.Id),false);
                Click(active.ZoneBadge(1),MouseButton.Right);
                Require(session.View.Platoons[i-1].Order?.Zone==1,"Zielklick in der Kopfzeile");
            }
            bool saved=false;
            while (!session.Ended)
            {
                int before=session.View.Tick;
                active._Process(Session.StepSeconds);
                var state=session.View;
                Require(state.Tick==before+1,"Bildtest angehalten");
                if (saved || state.Control[1]!=side || state.Tick<100) continue;
                if (side==Side.Blue && state.Captures[1].Claimant!=side.Other()) continue;
                await Drawn();
                await Capture($"Serre-{side}-{(wide ? "Karte" : "Zoom10")}");
                saved=true;
            }
            Require(saved,$"Bildtest {side} · Übersicht {wide} · Besitz von B"+
                (side==Side.Blue ? " mit laufender Rückeroberung" : ""));
            await Frame();
            await Drawn();
            if (!wide) await Capture($"Serre-{side}-Ergebnis");
            GD.Print($"SERRE-BILD {side} · Übersicht {wide} · {GetWindow().Size} · {session.View.Outcome}");
            active.ResetSerreTest();
        }
    }
}

public partial class Main
{
    internal void ResetSerreTest() => Restart();

    internal void CheckWidePlatoons()
    {
        var start=view;
        try
        {
            // Same deployment at different stages of a march. Exercise the
            // actual label layout without changing the scripted battle.
            int waiting=start.Members(2).First(p=>p.Id!=start.Platoons[1].Leader).Id;
            view=start with {
                Platoons=start.Platoons.Select(g=>g with { Order=new PlatoonOrder(
                    g.Number==1 ? Mission.Attack : Mission.Position,Location.Zones[1].Cell) }).ToArray(),
                Own=start.Own.Select(p=>p with {
                    MoveAt=p.PlatoonNumber==2 ? start.Tick+1 : start.Tick,
                    Waiting=p.Id==waiting || p.PlatoonNumber==3,
                    WarningUntil=p.Id==waiting ? start.Tick+1 : 0
                }).ToArray()
            };
            GroupMarkers();
            var badge=Marker(view.Own.Single(p=>p.Id==waiting))+new Vector2(17,-22);
            SerreTrial.Require(Markers.Count==3 && Markers[0].Progress.Text=="Angriff" &&
                Markers[1].Progress==new PlatoonProgress("Rückt vor · 1 wartet",ReportedWaiting:1) &&
                Markers[2].Progress==new PlatoonProgress("Weg blockiert",Blocked:true),
                $"Zugmeldungen {Player} · {string.Join(", ",Markers.Select(m=>m.Progress.Text))}");
            foreach (var m in Markers)
                SerreTrial.Require(FieldBounds.Encloses(m.Label) &&
                    !m.Label.Intersects(new Rect2(badge,Vector2.Zero).Grow(11)) &&
                    !Markers.Any(n=>n.Number!=m.Number && n.Label.Intersects(m.Label)) &&
                    !view.Own.Any(p=>p.Kind.GroundTroop() && m.Label.HasPoint(Marker(p))) &&
                    m.Label.Size.X>=platoonFont.GetStringSize(m.Progress.Text,fontSize:11).X,
                    $"Zugschild {Player} · {m.Caption}");
        }
        finally
        {
            view=start;
            GroupMarkers();
        }
    }

    internal void SerreCamera(bool wide,Cell? at=null)
    {
        var centre=at ?? Location.Zones[1].Cell;
        camera.Size=wide ? overview : 10;
        focus=new(centre.X,0,centre.Y);
        Aim();
        troops.Update(view,false,0,camera.Size);
        hud.QueueRedraw();
    }

    internal Vector2[] SerreTargets()
    {
        Vector2[] targets=[ZoneBadge(1),MapBadge(1),MiniBadge(1)];
        foreach (var point in targets)
            SerreTrial.Require(ZoneAt(point)==1,"Trefferbereich B");
        return targets;
    }
}
