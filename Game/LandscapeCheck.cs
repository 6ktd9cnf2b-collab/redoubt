using Godot;
using Redoubt;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckSampleField()
    {
        Hide();
        var world=new Node3D();
        GetParent().AddChild(world);
        var camera=new Camera3D { Projection=Camera3D.ProjectionType.Orthogonal,Size=7 };
        world.AddChild(camera);
        camera.MakeCurrent();
        var point=new Vector3(12.5f,0,3.5f);
        camera.Position=point+new Vector3(-2,17,10);
        camera.LookAt(point);
        world.AddChild(new DirectionalLight3D { RotationDegrees=new(-41,-46,0),LightEnergy=2.2f,ShadowEnabled=true });
        foreach (var profile in new[]{Scenery.Empty,LandscapeSample.Showcase,Scenery.Empty})
        {
            var map=LandscapeSample.Example(profile);
            var root=new Node3D();
            world.AddChild(root);
            var sample=new Landscape(map);
            sample.Build(root);
            var view=map.Create().Observe(side);
            sample.Update(view);
            foreach (float span in new[]{17f,7f,2f})
            {
                camera.Size=span;
                sample.Detail(span);
                await Frame();
                await Capture($"Hof-{profile.Light}-{span}");
            }
            var impact=view with { Tick=1, ShellCraters=[new(6,1)] };
            sample.Update(impact,view);
            sample.Update(view,impact);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var picture=GetViewport().GetTexture().GetImage();
            var colours=new System.Collections.Generic.HashSet<Color>();
            for (int y=0;y<picture.GetHeight();y+=16)
            for (int x=0;x<picture.GetWidth();x+=16)
                colours.Add(picture.GetPixel(x,y));
            if (colours.Count<20) throw new Exception("Leere Aufnahme der Musterkarte");
            root.QueueFree();
            await Frame();
        }
        world.QueueFree();
        await Frame();
    }

    private async Task CheckLandscapes()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool all=args.Contains("--alle-orte");
            bool views=args.Contains("--blickpunkte");
            bool edges=args.Contains("--randprobe");
            bool damage=args.Contains("--beschussfolge");
            if (args.Contains("--klein"))
            {
                GetWindow().Mode=Window.ModeEnum.Windowed;
                GetWindow().Size=new(1024,640);
                await Frame();
            }
            Require(sounds.IsTest && RenderingServer.GetRenderingDevice()!=null,"Metal für Kartenvergleich erforderlich");
            Engine.MaxFps=views ? 30 : 0;
            if (args.Contains("--muster"))
            {
                await CheckSampleField();
                GD.Print("MUSTERKARTE OK");
                GetTree().Quit();
                return;
            }
            SetMode(2);
            foreach (var (map,setup,key,centre) in new (Scenario,int,string,Cell)[]
            {
                (Somme.Serre,4,"Verbindung",new(41,19)),
                (Somme.Serre,3,"Mulde",new(23,16)),
                (Somme.Serre,1,"Serre",new(41,19)),
                (Somme.Longueval,0,"Longueval",new(50,18)),
                (Somme.Beaumont,0,"Beaumont",new(55,16)),
                (Somme.Pozieres,1,"Pozieres",new(40,22)),
                (Somme.LaBoisselle,0,"Lochnagar",Somme.LaBoisselle.Landmark!.Center),
                (Uschok.Map,1,"Uschok",new(41,16)),
                (Verdun.Map,0,"Verdun",new(76,57))
            })
            {
                if (damage && key is not ("Verbindung" or "Uschok" or "Pozieres" or "Verdun")) continue;
                if (setup==4 && !damage && !args.Contains("--ebenen")) continue;
                if ((views || edges) && (setup==3 || !all && map!=Somme.Serre)) continue;
                if (args.Contains("--nachschub") && setup!=4 && !map.IsVerdun) continue;
                if (!all && map!=Somme.Serre && map!=Somme.Longueval) continue;
                Choose(Practice.Maps.ToList().IndexOf(map));
                practiceSetup=setup;
                defaultAutonomy=Autonomy.Support;
                foreach (var army in Enum.GetValues<Side>())
                {
                    side=army;
                    Refresh();
                    long start=Stopwatch.GetTimestamp();
                    Launch(null);
                    var active=game!;
                    active.SetProcess(false);
                    await Frame();
                    GD.Print(FormattableString.Invariant($"START {key}-{army},{Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1}"));
                    string label=key+"-"+army;
                    if (damage) await active.CheckDamageSites(args.First(a=>a.StartsWith("--aufnahme=")).Split('=',2)[1]);
                    else if (edges) await active.CheckBorders(key,centre);
                    else if (views) await active.LandscapeViews(key,centre);
                    else if (args.Contains("--qualitaetstest")) await active.CheckQuality(null);
                    else if (args.Contains("--ebenen")) await active.CheckMapLayers(label,centre,name=>Capture(name,true));
                    else await active.CompareLandscape(label,centre,name=>Capture(name));
                    // Finish any pending drawing before changing the canvas
                    // scale from the match back to the lobby.
                    await Frame();
                    Return();
                    await Frame();
                }
            }
            GD.Print("LANDKARTEN OK");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}

public partial class Main
{
    // Keep the orders and light identical for all angles, including the
    // unlabelled views. The overview always fits the board about its centre.
    internal async Task LandscapeViews(string key,Cell centre)
    {
        var path=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--aufnahme="))?.Split('=',2)[1];
        byte[]? previous=null;
        async Task Draw() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        async Task Frame(string name,bool labels)
        {
            hud.Visible=labels;
            hud.QueueRedraw();
            for (int i=0;i<12;i++) await Draw();
            using var frame=GetViewport().GetTexture().GetImage();
            var pixels=frame.GetData();
            if (previous!=null && previous.AsSpan().SequenceEqual(pixels))
                throw new Exception($"Unverändertes Bild nach HUD-Wechsel bei {name}");
            previous=pixels;
            if (path!=null && frame.SaveWebp($"{path}/{name}-{(labels ? "Spiel" : "Feld")}.webp",true,.93f)!=Error.Ok)
                throw new Exception($"Aufnahme fehlt für {name}");
        }
        async Task Site(string name,Cell target,float angle,params int[] zooms)
        {
            RotateMap(angle+(Player==Side.Gold ? Mathf.Pi : 0)-yaw);
            foreach (int zoom in zooms)
            {
                camera.Size=zoom==0 ? overview : zoom;
                focus=new(target.X,0,target.Y);
                Aim();
                _Process(0);
                var label=$"{name}-{Player}-{zoom}";
                await Frame(label,true);
                await Frame(label,false);
                hud.Show();
                GD.Print(FormattableString.Invariant($"BLICK {label},{view.Tick},{focus.X:F2},{focus.Z:F2},{yaw:F4},{camera.Size:F2},{Location.Landscape.Light},{view.Own.Length},{view.Contacts.Length}"));
            }
        }
        double speed=Engine.TimeScale;
        try
        {
            Resume();
            Engine.TimeScale=0;
            if (key=="Serre")
            {
                await Site("Westweg",new(13,17),-1.32f,2,9,10,0);
                await Site("Gehoelze",new(17,17),-1.49f,2,9,10,0);
                await Site("GrabenB",centre,InitialYaw,2,9,10,0);
                await Site("John",new(15,3),InitialYaw,10);
                await Site("Matthew",new(18,31),InitialYaw,10);
                await Site("Grenze",new(0,19),-.6f,10);
                var order=new Random(1916+(int)Player);
                Cell[] sites=[new(18,16),new(28,18),centre];
                order.Shuffle(sites);
                for (int i=0;i<sites.Length;i++)
                    await Site($"Probe{i+1}",sites[i],-.49f,10);
            }
            else
            {
                await Site(key,centre,InitialYaw,10,0);
                if (Location.IsVerdun) await Site("Waldreste",new(104,50),InitialYaw,9);
                if (key=="Pozieres") await Site("Hof",new(18,6),InitialYaw,9);
            }
        }
        finally { Engine.TimeScale=speed; hud.Show(); }
    }

    internal async Task CompareLandscape(string key,Cell centre,Func<string,Task> capture)
    {
        Resume();
        if (Player==Side.Gold) RotateMap(Mathf.Pi);
        var targets=new[]{GetViewport().GetViewportRid(),fieldViewport?.GetViewportRid() ?? default}
            .Where(r=>r.IsValid).ToArray();
        foreach (var target in targets) RenderingServer.ViewportSetMeasureRenderTime(target,true);
        async Task Draw() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        if (!HollowDrill && !Location.IsWinter && !Location.IsVerdun)
        {
            var goal=Location.Board.Cells().Where(Location.Board.Open).MinBy(c=>c.Distance(centre));
            foreach (var side in Enum.GetValues<Side>())
            {
                var seen=session.Match.Observe(side);
                foreach (var group in seen.Platoons)
                {
                    var ids=seen.Members(group.Number).Select(p=>p.Id).ToArray();
                    if (session.Match.Command(side,ids,goal) is string error)
                        throw new Exception(key+" · "+error);
                }
            }
            for (int i=0;i<60;i++) _Process(Session.StepSeconds);
        }
        using var process=Process.GetCurrentProcess();
        foreach (var span in new[]{2,10,0})
        {
            camera.Size=span==0 ? overview : span;
            focus=new(centre.X,0,centre.Y);
            Aim();
            _Process(0);
            hud.QueueRedraw();
            for (int i=0;i<12;i++) await Draw();
            await capture($"{key}-{span}");
            hud.Hide();
            await Draw();
            await capture($"{key}-{span}-Feld");
            hud.Show();
            for (int i=0;i<8;i++) await Draw();
            var frames=new double[48];
            double cpu=0,gpu=0;
            for (int i=0;i<frames.Length;i++)
            {
                long start=Stopwatch.GetTimestamp();
                _Process(0);
                await Draw();
                frames[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                cpu+=targets.Sum(RenderingServer.ViewportGetMeasuredRenderTimeCpu);
                gpu+=targets.Sum(RenderingServer.ViewportGetMeasuredRenderTimeGpu);
            }
            Array.Sort(frames);
            process.Refresh();
            GD.Print(FormattableString.Invariant($"KARTE {key},{span},{view.Tick},{cpu/frames.Length:F3},{gpu/frames.Length:F3},{frames[24]:F3},{frames[45]:F3},{process.WorkingSet64/1048576}"));
        }
        tabSeconds=.3;
        hud.QueueRedraw();
        await Draw();
        await capture(key+"-Tab");
        CancelTactical();
    }
}
