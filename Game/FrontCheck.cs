using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public partial class Main
{
    private CanvasProbe? canvasProbe;

    // Darwin sys/resource.h, rusage_info_v6. The system can reduce the
    // CPU clock between frames, so count work alongside process time.
    [StructLayout(LayoutKind.Explicit, Size=464)]
    private struct CpuUsage
    {
        [FieldOffset(248)] public ulong Instructions;
        [FieldOffset(256)] public ulong Cycles;
        [FieldOffset(336)] public ulong EnergyNj;

        [DllImport("libSystem.B.dylib")]
        private static extern int proc_pid_rusage(int pid, int flavor, out CpuUsage usage);

        internal static CpuUsage Read() => OperatingSystem.IsMacOS() &&
            proc_pid_rusage(System.Environment.ProcessId,6,out var result)==0 ? result : default;
    }

    private sealed class CanvasProbe(string mode)
    {
        private static ulong ThreadTime => FrontClock.Now;
        private readonly int thread = System.Environment.CurrentManagedThreadId;
        private readonly ulong start = ThreadTime;
        private ulong drawing;
        private int callbacks, canvasCalls, worldCalls;
        internal bool Frozen => mode is "statisch" or "leer";

        internal void Draw(Action draw)
        {
            ulong before = ThreadTime;
            draw();
            drawing += ThreadTime-before;
            callbacks++;
        }

        internal void Sample(Rid viewport)
        {
            if (thread!=System.Environment.CurrentManagedThreadId)
                throw new Exception("Threadwechsel in der Canvas-Messung");
            int Calls(RenderingServer.ViewportRenderInfoType type) =>
                RenderingServer.ViewportGetRenderInfo(viewport,type,RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            canvasCalls += Calls(RenderingServer.ViewportRenderInfoType.Canvas);
            worldCalls += Calls(RenderingServer.ViewportRenderInfoType.Visible);
        }

        internal object Result(int images)
        {
            double mainCpu = (ThreadTime-start)/(images*1e6);
            if (mainCpu<=0 || worldCalls<=0 || (mode=="leer")!=(canvasCalls==0) || Frozen!=(callbacks==0))
                throw new Exception($"Ungültige Canvas-Messung {mode}, {canvasCalls} Zeichenaufrufe, {callbacks} Rückrufe");
            return new { mode, callbacks, mainCpu, drawCpu=drawing/(images*1e6),
                canvasCalls=canvasCalls/(double)images, worldCalls=worldCalls/(double)images };
        }
    }

    // Sample only the managed draw callbacks in a separate diagnostic run.
    private Dictionary<CanvasItem,(int Count, long Bytes)>? hudSamples;

    private void CheckHud(int frames, int steps, int meshes, int terrainChanges)
    {
        var samples = hudSamples!;
        hudSamples = null;
        (string Name, CanvasItem Layer)[] layers = [
            ("Aufteilung und Sichttextur",hud), ("Stellungen",sites), ("Trupps",markers),
            ("Ziele",objectives), ("Effekte",effects), ("Kopf",header), ("Gruppen",groups),
            ("Befehle",orders), ("Minikartengrund",miniBase), ("Minikartenzeichen",miniMarkers),
            ("Hinweise",deck), ("Baukarten",cards), ("Dialoge",dialogs)
        ];
        foreach (var (name,layer) in layers)
        {
            var (count,bytes) = samples.GetValueOrDefault(layer);
            string calls=count==1 ? "Aufruf" : "Aufrufe";
            GD.Print($"HUD {name} · {count} {calls} · {bytes} B in {frames} Bildern");
        }
        GD.Print($"HUD Sichtnetz · {meshes} Neuzeichnungen");
        GD.Print($"HUD Minikarte · Schritte mit Geländeänderung {terrainChanges}");
        int Count(CanvasItem layer) => samples.GetValueOrDefault(layer).Count;
        if (Count(miniBase)!=terrainChanges || meshes!=0 || Count(header)==0 || Count(header)>steps ||
            Count(groups)==0 || Count(groups)>steps || Count(orders)>steps || Count(cards)>steps ||
            Count(markers)<=steps || Count(effects)<=steps)
            throw new Exception("Unerwartete Neuzeichnungen im Fronttest");
    }

    // Throughput under load. Both sides recruit through the regular economy
    // before leaving their lines, so that contact involves a large force.
    private async Task<string> MeasureFront(string? output, Action checkOutput)
    {
        SetProcess(false);
        var battle = session.Match;
        battle.Paused = false;
        var sides = new[] { Player, Player.Other() };
        var args = OS.GetCmdlineUserArgs();
        bool platoons = args.Contains("--zuege");
        bool trenchC = args.Contains("--graben-c");
        bool late=args.Contains("--spaetlast");
        bool tour=args.Contains("--rundfahrt");
        int repetitions=args.Contains("--dauerlauf") ? 15 : 1;
        if ((late || tour || repetitions>1) && (!Location.IsVerdun || !args.Contains("--vergleich") ||
            late && (tour || SavedSlot==null) || tour && args.Contains("--kamerafahrt")))
            throw new ArgumentException("Verdun-Vergleich mit genau einer Kameraführung erforderlich");
        if (trenchC && (!PozieresTrenchMatch || platoons))
            throw new ArgumentException("Frontmessung an Graben C benötigt --pozieres ohne --zuege");
        int zone,force;
        if (Location.IsVerdun || args.Contains("--grossversuch") || args.Contains("--vergleichsfeld"))
        {
            zone=Location.IsVerdun ? 2 : Location.Zones.Count/2;
            if (Location.IsVerdun && !late)
            {
                troops.CheckForts(view);
                landscape.CheckRimBatches();
                foreach (var side in sides)
                    if (battle.DirectPlatoon(side,3,Mission.Capture,zone:zone) is string failure)
                        throw new Exception(failure);
                for (int step=0;step<18;step++) session.Step();
                if (args.Contains("--verdun-feuer"))
                {
                    foreach (var side in sides)
                    {
                        var guns=battle.Observe(side).Batteries.Single().Guns;
                        battle.Order(side,guns.Select(g=>g.Id),OrderKind.Barrage,point:Location.Zones[zone].Cell);
                        if (!battle.Observe(side).Batteries.Single().Guns.All(g=>g.Assignment is FireOrder))
                            throw new Exception($"Trommelfeuer auf Fleury fehlt · {side}");
                    }
                }
                view=session.View;
            }
            force=sides.Sum(s=>battle.Observe(s).Own.Count(p=>p.Kind.GroundTroop()));
        }
        else if (Exercise?.Start.Id==LessonBook.Mass)
        {
            zone=1;
            platoons=!Exercise.Start.Unbound;
            force=view.Own.Count(p=>p.Kind.GroundTroop());
            if (platoons)
                foreach (var group in view.Platoons)
                    if (battle.DirectPlatoon(Player,group.Number,Mission.Capture,zone:zone) is string failure)
                        throw new Exception(failure);
            view=session.View;
        }
        else
        {
            force=FrontDeployment.Prepare(battle,Player,platoons);
            battle.SetAutonomy(Player,Autonomy.Independent);
            if (trenchC)
                foreach (var side in sides)
                {
                    var orders = battle.Observe(side).Own.Where(p=>p.Kind.GroundTroop() && p.Commandable(battle.Tick));
                    GD.Print($"AUFTRAG {side} · {battle.Order(side,orders.Select(p=>p.Id),OrderKind.Capture,2)}");
                }
            view = session.View;
            troops.Reset();
            troops.Update(view,false,0,camera.Size);
            // The directed comparison follows the first contact around C.
            // The standard run still waits for a contested trench.
            bool NearC(Piece p) => p.Kind.GroundTroop() && p.Cell.Within(Location.Zones[2].Cell,6);
            bool Contact() => trenchC
                ? view.Own.Any(NearC) && view.Contacts.Any(NearC)
                : view.Captures.Any(c=>c.Contested);
            for (int i=0; i<60*Battle.TicksPerSecond && !Contact(); i++)
                _Process(Session.StepSeconds);
            if (!Contact()) throw new Exception("Kein Kontakt in der Frontmessung");
            zone = trenchC ? 2 : Enumerable.Range(0,view.Control.Length)
                .OrderByDescending(i=>view.Captures[i].Contested)
                .ThenByDescending(i=>view.Own.Concat(view.Contacts).Count(p=>p.Cell.Within(Location.Zones[i].Cell,6)))
                .First();
        }
        float span=late ? 2 : tour ? 10 : args.Contains("--uebersicht") ? overview : args.Contains("--nahsicht") ? 2 : 10;
        if (!late) Center(Location.Zones[zone].Cell);
        camera.Size = span;
        Aim();
        briefing = false;
        hud.QueueRedraw();
        if (output!=null && OS.GetCmdlineUserArgs().Contains("--grabenfilm"))
        {
            // Write the same encounter at 30 Hz without counting disk I/O
            // towards the benchmark or advancing the game during a save.
            string folder = $"{output}/Front";
            System.IO.Directory.CreateDirectory(folder);
            hud.Hide();
            for (int frame=0; frame<240; frame++)
            {
                float t = Mathf.SmoothStep(0,239,frame);
                yaw = Mathf.Lerp(-.47f,.09f,t);
                camera.Size = Mathf.Lerp(7.5f,4.5f,t);
                Aim();
                _Process(1d/30);
                await SaveFilmFrame($"{folder}/Front-{frame:D4}.jpg");
            }
            return $"FRONTFILM OK {Location.Name}";
        }
        bool fixedClock = args.Contains("--vergleich");
        bool pan = args.Contains("--kamerafahrt");
        bool checkHud = args.Contains("--hudtest");
        var options = args.Where(a=>a is "--scissor" or "--kompakt-ao" or "--join-outlines").ToArray();
        if ((options.Length>0 || args.Contains("--canvas-profile")) &&
            !ClassDB.ClassHasMethod("RenderSceneBuffersRD",FrameOptions.Request))
            throw new ArgumentException("Renderer-Versuche benötigen den Godot-Fork");
        string? probe = args.FirstOrDefault(a=>a.StartsWith("--canvas="))?.Split('=',2)[1];
        if (probe!=null && (!fixedClock || checkHud || probe is not ("normal" or "neu" or "statisch" or "leer")))
            throw new ArgumentException("--canvas=normal|neu|statisch|leer benötigt --vergleich ohne --hudtest");
        if ((pan || checkHud) && !fixedClock)
            throw new ArgumentException("Kamerafahrt und HUD-Test benötigen --vergleich");
        string omit = args.FirstOrDefault(a=>a.StartsWith("--ohne="))?.Split('=',2)[1] ?? "nichts";
        OmitEffect(omit);
        var viewport = GetViewport().GetViewportRid();
        var field = fieldViewport?.GetViewportRid() ?? default;
        RenderingServer.ViewportSetMeasureRenderTime(viewport,true);
        if (field.IsValid) RenderingServer.ViewportSetMeasureRenderTime(field,true);
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        SetProcessUnhandledInput(false);
        SetProcess(!fixedClock);
        var pose = camera.Transform;
        var startFocus = focus;
        float startYaw=yaw;
        // Keep the 55-frame lead-in identical at 60 Hz. Compare the same
        // eight seconds of play even when the frame budgets differ.
        bool timed = args.Contains("--spielrate");
        int rate = timed ? Engine.MaxFps : 60;
        if (timed && (!fixedClock || rate is not (30 or 40 or 60)))
            throw new ArgumentException("--spielrate benötigt --vergleich und --max-fps 30, 40 oder 60");
        async Task DrawFrame(int hz=60)
        {
            if (fixedClock) _Process(1d/hz);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            checkOutput();
            if (!tour && ((!pan && camera.Transform!=pose) || camera.Size!=span))
                throw new Exception("Kamera während der Frontmessung verschoben");
        }
        var frames = new double[8*rate*repetitions];
        const int lead=55;
        var trace=args.Contains("--bildfolge") ? new FrameSample[lead+frames.Length] : null;
        troops.TraceAnimation=trace!=null;
        bool detailProbe=args.Contains("--detailprobe");
        bool fixedFigures=args.Contains("--feste-figuren");
        if (fixedFigures && !detailProbe || detailProbe && (!OperatingSystem.IsMacOS() || trace==null || !tour || !fixedClock))
            throw new ArgumentException("Detailprobe nur mit Bildfolge und fester Rundfahrt auf macOS");
        var changes=detailProbe ? new (int Squads,ulong Mesh,ulong Scenery,ulong Main)[frames.Length] : null;
        landscape.TraceChanges=troops.TraceChanges=detailProbe;
        troops.FixedFigures=fixedFigures;
        damageTick=view.Tick;
        memoryTick=-1;
        ulong warm=Time.GetTicksUsec();
        for (int i=0;i<lead;i++)
        {
            if (i==45 && output!=null && !args.Contains("--qualitaetstest"))
                await SaveFigures(output,$"{Location.Name}-Front");
            await DrawFrame();
            if (trace==null) continue;
            ulong now=Time.GetTicksUsec();
            trace[i]=Sample((now-warm)/1000d,RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport)+
                (fieldRect.HasArea() ? RenderingServer.ViewportGetMeasuredRenderTimeCpu(field) : 0),
                RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport)+
                (fieldRect.HasArea() ? RenderingServer.ViewportGetMeasuredRenderTimeGpu(field) : 0));
            warm=now;
        }
        var steps = new List<double>();
        int start = view.Tick, tick = start;
        int visible = 0, peakBlasts = 0;
        int calls=Policy.Evaluations, dispatches=Policy.Dispatches;
        double evaluation=Policy.EvaluationMs, metal=Policy.GpuMs;
        int active=sides.Sum(s=>battle.Observe(s).Own.Count(p=>p.Kind.GroundTroop()));
        double gpu = 0, renderCpu = 0;
        double fieldGpu = 0, fieldCpu = 0;
        Rect2I crop = fieldRect;
        int meshes = 0, terrainChanges = 0;
        var previousGround=view;
        if (checkHud)
        {
            hudSamples = new(13);
            fogLayer.Draw += () => meshes++;
        }
        if (probe!=null)
        {
            // Keep the ground material and the 3D scene unchanged even with
            // empty lists. Hide the children, never the HUD root.
            if (probe=="leer")
                foreach (var child in hud.GetChildren().OfType<CanvasItem>()) child.Hide();
            GD.Print($"CANVAS_START {Engine.GetFramesDrawn()}");
            canvasProbe = new(probe);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        var usage = CpuUsage.Read();
        var before = process.TotalProcessorTime;
        int thread=System.Environment.CurrentManagedThreadId;
        ulong cpuStamp=detailProbe ? FrontClock.Now : 0;
        ulong previous = Time.GetTicksUsec();
        for (int i=0; i<frames.Length; i++)
        {
            if (detailProbe)
            {
                troops.ChangedSquads=0;
                landscape.ChangeCpu=troops.ChangeCpu=0;
            }
            if (tour) Tour((i%(8*rate)+1)/(float)rate,startFocus,startYaw);
            else if (pan)
            {
                // Two complete passes, without changing the combat clock.
                focus = startFocus + Vector3.Right * (2*Mathf.Sin(Mathf.Tau*(i+1)/(frames.Length/2)));
                Aim();
            }
            if (probe=="neu")
            {
                hud.QueueRedraw();
                objectives.QueueRedraw();
                orders.QueueRedraw();
                miniBase.QueueRedraw();
                cards.QueueRedraw();
            }
            await DrawFrame(rate);
            ulong now = Time.GetTicksUsec();
            frames[i] = (now-previous)/1000.0;
            previous = now;
            if (changes!=null)
            {
                ulong stamp=FrontClock.Now;
                if (thread!=System.Environment.CurrentManagedThreadId || stamp<=cpuStamp ||
                    troops.ChangeCpu+landscape.ChangeCpu>stamp-cpuStamp)
                    throw new Exception("Ungültige Hauptthreadzeit");
                changes[i]=(troops.ChangedSquads,troops.ChangeCpu,landscape.ChangeCpu,stamp-cpuStamp);
                cpuStamp=stamp;
            }
            double rootGpu=RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
            double rootCpu=RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport);
            if (!tour && fieldRect!=crop) throw new Exception("3D-Ausschnitt während der Messung geändert");
            double childGpu=fieldRect.HasArea() ? RenderingServer.ViewportGetMeasuredRenderTimeGpu(field) : 0;
            double childCpu=fieldRect.HasArea() ? RenderingServer.ViewportGetMeasuredRenderTimeCpu(field) : 0;
            gpu+=rootGpu;
            renderCpu+=rootCpu;
            fieldGpu+=childGpu;
            fieldCpu+=childCpu;
            if (trace!=null) trace[lead+i]=Sample(frames[i],rootCpu+childCpu,rootGpu+childGpu);
            canvasProbe?.Sample(viewport);
            if (tick==view.Tick) continue;
            // In Verdun even a stationary camera can see a new trench exit.
            // Count steps with damage independently of the HUD's redraw requests.
            if (checkHud && Location.IsVerdun)
            {
                if (!previousGround.Breaches.SetEquals(view.Breaches) ||
                    !previousGround.ShellCraters.SetEquals(view.ShellCraters)) terrainChanges++;
                previousGround=view;
            }
            steps.Add(frames[i]);
            tick = view.Tick;
            peakBlasts=Math.Max(peakBlasts,view.Explosions.Count);
            visible = Math.Max(visible,view.Own.Concat(view.Contacts).Count(p=>p.Kind.GroundTroop() && OnMap(Marker(p))));
        }
        troops.TraceAnimation=false;
        landscape.TraceChanges=troops.TraceChanges=troops.FixedFigures=false;
        double cpu = (process.TotalProcessorTime-before).TotalMilliseconds/frames.Length;
        var end = CpuUsage.Read();
        long bytes = (GC.GetAllocatedBytesForCurrentThread()-allocated)/frames.Length;
        double seconds = frames.Sum()/1000;
        double? PerSecond(ulong first, ulong last) =>
            first>0 && last>first ? (last-first)/(seconds*1e6) : null;
        var canvasResult = canvasProbe?.Result(frames.Length);
        canvasProbe = null;
        // Godot measures child viewports separately, before the window.
        fieldGpu /= frames.Length;
        fieldCpu /= frames.Length;
        gpu = gpu/frames.Length + fieldGpu;
        renderCpu = renderCpu/frames.Length + fieldCpu;
        RenderingServer.ViewportSetMeasureRenderTime(viewport,false);
        if (field.IsValid) RenderingServer.ViewportSetMeasureRenderTime(field,false);
        if (crop.HasArea() && (fieldGpu<=0 || fieldCpu<=0 || gpu<=fieldGpu || !GetWindow().Disable3D))
            throw new Exception("Unvollständige Messung von Spielfeld und Fenster");
        if (steps.Count==0 || (late ? peakBlasts==0 : visible==0) || view.Finished)
            throw new Exception("Belastungsprobe ohne laufendes Gefecht");
        if (fixedClock && (tick-start!=repetitions*8*Battle.TicksPerSecond || steps.Count!=tick-start))
            throw new Exception($"Simulationstakt weicht ab. {tick-start} Schritte in {steps.Count} Bildern");
        if (checkHud) CheckHud(frames.Length,steps.Count,meshes,terrainChanges);
        if (gpu<=0 || renderCpu<=0 || cpu<=0)
            throw new Exception($"Unvollständige Zeitmessung CPU {cpu}, Rendering {renderCpu}, GPU {gpu}");
        calls=Policy.Evaluations-calls;
        dispatches=Policy.Dispatches-dispatches;
        evaluation=Policy.EvaluationMs-evaluation;
        metal=Policy.GpuMs-metal;
        if (Policy.Enabled && (Policy.Reason!="" || Policy.Preference==Redoubt.Inference.Device.Gpu &&
            calls>0 && (dispatches!=calls || metal<=0)))
            throw new Exception($"Gerätetest fehlgeschlagen · {Policy.Status} · {metal} ms");
        process.Refresh();
        Array.Sort(frames);
        steps.Sort();
        double median = (frames[frames.Length/2-1]+frames[frames.Length/2])/2;
        double p95 = frames[(int)Math.Ceiling(frames.Length*.95)-1];
        double p99 = frames[(int)Math.Ceiling(frames.Length*.99)-1];
        double step95 = steps[(int)Math.Ceiling(steps.Count*.95)-1];
        string variant = omit=="nichts" ? "vollständig" : $"ohne {omit}";
        if (pan) variant += ", Kamerafahrt";
        if (trenchC) variant += ", Einnahmeauftrag C";
        if (platoons) variant += ", mit Zügen";
        string report = $"FRONT {Location.Name} {GetWindow().Size}, Graben {Letter(zone)}, {force} Trupps zu Beginn, " +
            $"bis {visible} im Bild, {tick-start} Schritte, Median {median:F2} ms, P95 {p95:F2} ms, " +
            $"P99 {p99:F2} ms, P95 bei Simulationsschritt {step95:F2} ms, " +
            $"CPU {cpu:F2} ms, Renderer {renderCpu:F2} ms, GPU {gpu:F2} ms, {variant}";
        string data = System.Text.Json.JsonSerializer.Serialize(new
        {
            map = Location.Name, width = GetWindow().Size.X, height = GetWindow().Size.Y,
            zone = Letter(zone), force, platoons, visible, zoom = camera.Size, start, tick, fixedClock, omit,
            active, calls, dispatches, evaluation, metal, Policy.LoadMs, Policy.ReferenceOnly,
            Policy.Version, Policy.Actual, rssMiB=process.WorkingSet64/1048576d,
            images = frames.Length, fps = 1000 / frames.Average(), pan, bytes, options, canvas = canvasResult,
            median, p95, p99, step95, cpu, renderCpu, gpu,
            longest=frames[^1], over25=frames.Count(t=>t>25), atLeast25=frames.Count(t=>t>=25),
            tour,late,seed=battle.Seed,side=Player.ToString(),lead,peakBlasts,
            mInstructionsPerSec = PerSecond(usage.Instructions,end.Instructions),
            mCyclesPerSec = PerSecond(usage.Cycles,end.Cycles),
            energyMjPerSec = PerSecond(usage.EnergyNj,end.EnergyNj),
            fieldX=crop.Position.X, fieldY=crop.Position.Y, fieldWidth=crop.Size.X, fieldHeight=crop.Size.Y, fieldGpu, fieldCpu
        });
        if (trace!=null) ReportTrace(trace);
        if (changes!=null)
            for (int i=0;i<changes.Length;i++)
            {
                var (count,mesh,scenery,main)=changes[i];
                // Percentiles use the sorted array. The trace preserves frame order.
                double waiting=trace![lead+i].Interval-main/1e6;
                GD.Print(FormattableString.Invariant(
                    $"WECHSEL {i+1},{(fixedFigures ? 1 : 0)},{count},{mesh/1e6:F5},{scenery/1e6:F5},{(main-mesh-scenery)/1e6:F5},{waiting:F5}"));
            }
        if (args.Contains("--qualitaetstest"))
        {
            SetProcess(false);
            await CheckQuality(output);
        }
        else if (args.Contains("--feldtest"))
        {
            SetProcess(false);
            if (late)
            {
                // The saved camera starts at zoom 2, outside the cropped
                // viewport. Keep it throughout timing, then compare the map.
                camera.Size=overview;
                Aim();
                troops.Update(view,false,0,overview);
                hud.QueueRedraw();
                for (int i=0;i<3;i++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            await CheckFieldViewport(output);
        }
        else if (output!=null)
        {
            SetProcess(false);
            if (args.Contains("--bildtest"))
                await CheckFrameOptions(output,args.Contains("--kompakt-ao"));
            hud.Hide();
            camera.Size = 5;
            Aim();
            troops.Update(view,false,0,camera.Size);
            await SaveFigures(output,$"{Location.Name}-Front-Nah");
            if (Location.IsVerdun)
            {
                foreach (var work in Verdun.Forts)
                {
                    Center(work.Center);
                    yaw=.15f;
                    camera.Size=6;
                    Aim();
                    troops.Update(view,false,0,camera.Size);
                    await SaveFigures(output,$"Verdun-{Verdun.Names[work.Zone]}");
                }
                Center(Verdun.Forts.Single(f=>f.Zone==Verdun.Douaumont).Center);
                yaw=-.62f;
                camera.Size=3.65f;
                Aim();
                troops.Update(view,false,0,camera.Size);
                await SaveFigures(output,"Verdun-Kasematten");
                camera.Size=overview;
                yaw=0;
                Aim();
                troops.Update(view,false,0,camera.Size);
                await SaveFigures(output,"Verdun-Karte");
                camera.Size=6;
                Center(Verdun.Forts.Single(f=>f.Zone==Verdun.Douaumont).Center);
                yaw=.52f;
                Aim();
                var front=view.FrontReport!;
                troops.Update(view with {FrontReport=front with {
                    Sectors=[..front.Sectors.Select(s=>s with {Damage=Condition.Ruin})] }},false,0,camera.Size);
                await SaveFigures(output,"Verdun-Ruine");
                hud.Show();
                tabSeconds=.3;
                hud.QueueRedraw();
                await SaveFigures(output,"Verdun-Lage");
                CancelTactical();
            }
        }
        return $"{report}\nFRONTDATEN {data}";
    }

    // Change exactly one pass in a fresh benchmark process. Keep the
    // terrain mesh, depth buffer and shadows for the material comparison.
    private void OmitEffect(string omit)
    {
        switch (omit)
        {
            case "nichts": break;
            case "vegetation": landscape.Vegetation.Hide(); break;
            case "boden":
                var plain = new StandardMaterial3D { CullMode = BaseMaterial3D.CullModeEnum.Disabled };
                foreach (var tile in landscape.Ground.GetChildren().OfType<MeshInstance3D>())
                    tile.MaterialOverride = plain;
                break;
            case "schatten": GetChildren().OfType<DirectionalLight3D>().Single().ShadowEnabled = false; break;
            case "ssao": GetChildren().OfType<WorldEnvironment>().Single().Environment.SsaoEnabled = false; break;
            case "aa":
                GetViewport().Msaa3D = Viewport.Msaa.Disabled;
                GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled;
                break;
            default: throw new ArgumentException($"Unbekannte Messvariante --ohne={omit}");
        }
    }
}
