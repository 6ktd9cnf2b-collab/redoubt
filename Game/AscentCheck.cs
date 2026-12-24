using Godot;
using Redoubt;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckAscent()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool pictures=args.Contains("--bildtest"), small=args.Contains("--klein");
            bool audio=args.Contains("--klangprobe");
            Require(DisplayServer.GetName()=="headless" && (!pictures && !audio || RenderingServer.GetRenderingDevice()!=null),
                "Hangtest benötigt für Aufnahmen die fensterlose Metal-Vorlage");
            GetWindow().Mode=small || !pictures ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
            if (small || !pictures)
                GetWindow().Size=pictures && args.Contains("--truppfolge") ? new(1536,960) : new(1024,640);
            await Frame();
            SetMode(2);
            Choose(Practice.Maps.ToList().IndexOf(Somme.Serre));
            practiceSetup=1;
            defaultAutonomy=Autonomy.Support;
            side=Side.Blue;
            Refresh();
            Launch(null);
            var active=game!;
            active.SetProcess(false);
            Engine.MaxFps=0;
            await Frame();
            if (args.Contains("--beschussfolge"))
                await active.CheckDamage(pictures ? args.First(a=>a.StartsWith("--aufnahme=")).Split('=',2)[1] : null,()=>Press(Key.F3));
            else if (args.Contains("--truppfolge"))
                await active.CheckSquads(pictures ? args.First(a=>a.StartsWith("--aufnahme=")).Split('=',2)[1] : null,()=>Press(Key.F3));
            else if (audio) await active.CheckAscentAudio();
            else await active.Ascent(pictures,name=>Capture($"Hang-{(small ? "klein" : "gross")}-{name}"));
            // Let the dummy mixer release pending streams before the test exits.
            Return();
            await Frame();
            if (pictures || audio)
                await ToSignal(GetTree().CreateTimer(.15),SceneTreeTimer.SignalName.Timeout);
            GD.Print($"HANGTEST OK · {GetWindow().Size} · {GetWindow().Mode}");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PrintErr(ex); GetTree().Quit(1); }
    }
}

public partial class Main
{
    internal async Task CheckAscentAudio()
    {
        Resume();
        var enemy=session.Match.Observe(Player.Other()).Own.Single(p=>p.Kind==Kind.Field);
        var bank=Location.Zones[1].Cell;
        if (session.Match.Command(Player.Other(),[enemy.Id],bank) is string error) throw new Exception(error);
        _Process(Session.StepSeconds);
        if (view.Visible(enemy.Cell) || !session.Match.Observe(Player.Other()).FiringGuns().Contains(enemy.Cell) ||
            PlayingAt(Sound.Distance,enemy.Cell)) throw new Exception("Verdeckter Abschuss");
        GD.Print("VERDECKTER ABSCHUSS OK");
        Restart();
        await CheckSpatialAudio();
    }

    internal async Task Ascent(bool pictures,Func<string,Task> capture)
    {
        var sides=Enum.GetValues<Side>();
        var bank=Location.Zones[1].Cell;
        var field=bank with { X=bank.X-1 };
        var targets=new[]{GetViewport().GetViewportRid(),fieldViewport?.GetViewportRid() ?? default}
            .Where(r=>r.IsValid).ToArray();
        if (pictures)
            foreach (var target in targets) RenderingServer.ViewportSetMeasureRenderTime(target,true);
        void Orders(OrderKind kind)
        {
            foreach (var army in sides)
            {
                var seen=session.Match.Observe(army);
                foreach (var unit in seen.Platoons.Where(p=>p.Leader!=null))
                {
                    string result=session.Match.Order(army,seen.Members(unit.Number).Select(p=>p.Id),kind,unit.Number-1);
                    if (session.Match.Observe(army).Platoons.Single(p=>p.Number==unit.Number).Order?.Task!=
                        PlatoonOrder.MissionFor(kind)) throw new Exception(result);
                }
            }
        }
        void Fire(bool start)
        {
            foreach (var army in sides)
            {
                int id=session.Match.Observe(army).Own.Single(p=>p.Kind==Kind.Field).Id;
                if (session.Match.Command(army,[id],start ? army==Side.Blue ? bank : field : null) is string error)
                    throw new Exception(error);
            }
        }
        var observed=new System.Collections.Generic.HashSet<Cell>();
        void Step(double dt)
        {
            if (elapsed==0)
            {
                switch (view.Tick)
                {
                    case 0 or 76: Orders(OrderKind.Capture); break;
                    case 60: Orders(OrderKind.Cover); break;
                    case 96: Fire(true); break;
                    case 97: Fire(false); break;
                    case 124: Orders(OrderKind.Retreat); break;
                }
            }
            _Process(dt);
            observed.UnionWith(view.Explosions.Select(e=>e.At));
        }
        async Task Draw() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        foreach (var army in sides)
        foreach (int zoom in pictures ? new[]{10,2,0} : new[]{10})
        foreach (bool selected in pictures ? new[]{false,true} : new[]{true})
        {
            Restart();
            if (Player!=army) SwitchSide();
            if (Player!=army || Location!=Somme.SerreSections || sides.Any(s=>
                session.Match.Observe(s).Own.Count(p=>p.Kind.GroundTroop())!=36))
                throw new Exception("Aufstellung am Hang");
            if (selected) PickPlatoon(2,false,false);
            if (session.Selection.Count!=(selected ? 12 : 0)) throw new Exception("Auswahl des ganzen Zugs");
            string label=$"{army}-{zoom}-{(selected ? "Zug" : "frei")}";
            void Look(Cell at)
            {
                focus=new(at.X,0,at.Y);
                camera.Size=zoom==0 ? overview : zoom;
                Aim();
                _Process(0);
                hud.QueueRedraw();
            }
            async Task Photo(string name)
            {
                if (selected) CheckOrderLayout();
                if (!pictures) return;
                await Draw();
                await capture($"{label}-{name}");
            }
            void Until(int tick)
            {
                for (int i=view.Tick;i<tick;i++) Step(Session.StepSeconds);
                if (view.Tick!=tick) throw new Exception("Uhr am Hang");
            }
            Cell Leader() => view.Members(2).First(p=>p.Id==view.Platoons.Single(u=>u.Number==2).Leader).Cell;
            if (zoom==2 && !selected)
            {
                var squad=view.Members(2).First(p=>p.Kind==Kind.Infantry);
                Look(squad.Cell);
                foreach (var posture in new[]{Posture.Kneel,Posture.Prone,Posture.Auto})
                {
                    if (session.Match.SetPosture(army,[squad.Id],posture) is string error) throw new Exception(error);
                    for (int i=0;i<24;i++)
                    {
                        _Process(Session.StepSeconds/8);
                        if (i is 12 or 23) await Photo($"{posture}-{i}");
                    }
                }
                Restart();
                if (Player!=army) SwitchSide();
            }
            observed.Clear();
            Until(32);
            Look(Leader());
            await Photo("Marsch");
            Until(68);
            Look(Leader());
            await Photo("Deckung");
            Until(94);
            if (selected && !session.Selection.SetEquals(view.Members(2).Select(p=>p.Id)))
                throw new Exception("Unvollständige Auswahl vor dem Einschlag");
            GD.Print($"HANG {label} · {Leader()} · {view.Tick} · {Size} · {camera.Size}");
            Look(bank);
            if (zoom==10 && selected) await Photo("Vorher");
            if (pictures)
            {
                for (int i=0;i<32;i++) { _Process(0); await Draw(); }
                var rows=new string[96];
                long last=Stopwatch.GetTimestamp();
                for (int i=0;i<rows.Length;i++)
                {
                    long start=Stopwatch.GetTimestamp();
                    Step(Session.StepSeconds/8);
                    double cpu=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    await Draw();
                    long now=Stopwatch.GetTimestamp();
                    double frame=Stopwatch.GetElapsedTime(last,now).TotalMilliseconds;
                    last=now;
                    double render=targets.Sum(RenderingServer.ViewportGetMeasuredRenderTimeCpu);
                    double gpu=targets.Sum(RenderingServer.ViewportGetMeasuredRenderTimeGpu);
                    rows[i]=FormattableString.Invariant($"HANGZEIT {label},{i},{view.Tick},{cpu:F5},{render:F5},{gpu:F5},{frame:F5}");
                }
                foreach (var row in rows) GD.Print(row);
            }
            else Until(106);
            GD.Print($"TREFFER {army} · {Leader()} · {view.Tick} · {view.Breaches.Count}/{view.ShellCraters.Count}/{view.Explosions.Count}");
            if (view.Tick!=106 || !view.Breaches.Contains(bank) || !view.ShellCraters.Contains(field) ||
                !new[]{bank,field}.All(site=>sides.Any(side=>session.Match.Observe(side).Explosions.Any(e=>e.At==site))))
                throw new Exception("Graben und Trichter am Hang");
            // The opposing shell can land beyond our sight. Only the blasts
            // reported to this side may leave a cosmetic mark.
            foreach (var site in new[]{bank,field})
                if (landscape.Scarred(site)!=observed.Contains(site)) throw new Exception("Sichtbare Einschlagspuren");
            await Photo("Einschlag");
            Until(121);
            if (zoom==10 && selected) await Photo("Rauch");
            RotateMap(Mathf.Pi);
            Until(132);
            Look(Leader());
            await Photo("Rueckzug");
            Until(152);
            if (view.Explosions.Any(e=>e.Kind==Kind.Field) || observed.Any(site=>!landscape.Scarred(site)))
                throw new Exception("Rauchende oder fehlende Einschlagspur");
            RotateMap(Mathf.Pi);
            Look(bank);
            await Photo("Erde");
        }
    }
}
