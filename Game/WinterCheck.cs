using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckWinter()
    {
        try
        {
            var args=OS.GetCmdlineUserArgs();
            bool preview=args.Contains("--vorschau");
            if (!preview)
                foreach(var line in WinterMatrix.Run()) GD.Print(line);
            if (DisplayServer.GetName()!="headless")
            {
                string output=args.FirstOrDefault(a=>a.StartsWith("--aufnahme="))?.Split('=',2)[1] ?? "user://";
                if (args.Contains("--klein"))
                {
                    await CheckStartSize();
                    await TestWindow();
                }
                GD.Print($"WINTERBILDER {ProjectSettings.GlobalizePath(output)}");
                await Frame();
                campaignSet=CampaignSet.Winter;
                campaign=true;
                book=practice=moving=false;
                foreach(var chapter in CampaignMission.Winter)
                foreach(var player in Enum.GetValues<Side>())
                {
                    if (preview && (chapter.Index!=0 || player!=Side.Blue)) continue;
                    side=player;
                    difficulty=Difficulty.Normal;
                    missionIndex=chapter.Index;
                    if (preview) start.Disabled=false;
                    else Refresh();
                    Start();
                    var active=game ?? throw new Exception("Wintermission nicht gestartet");
                    active.SetProcess(false);
                    await Frame();
                    await active.WinterPictures(output,preview,args.Contains("--messen"));
                    Return();
                    await Frame();
                }
            }
            GD.Print("KARPATENWINTER OK");
            GetTree().Quit();
        }
        catch(Exception ex)
        {
            GD.PrintErr(ex);
            GetTree().Quit(1);
        }
    }
}

public partial class Main
{
    internal async Task WinterPictures(string output,bool preview,bool measure)
    {
        if (Stage!.Index==0 && Player==Side.Blue) CheckWinterModels(new Models());
        if (Stage.Index==0 && Player==Side.Blue) CheckWorkshop();
        var battle=session.Match;
        Resume();
        void Look(Cell at,float size,float bearing)
        {
            camera.Size=size;
            yaw=bearing;
            focus=new(at.X,0,at.Y);
            Aim();
            landscape.Snowfall(view,focus,camera.Size,0);
            troops.Update(view,false,0,camera.Size);
            hud.QueueRedraw();
        }
        if (preview)
        {
            hud.Hide();
            Look(new(20,23),13,-.31f);
            await SavePreview(output,"Uschok");
            return;
        }
        string label=$"{Stage!.Id}-{Player}";
        var selected=Stage.Id==Chapter.Supply && Player==Side.Blue
            ? view.Own.First(p=>p.Carrier) : view.Own.First(p=>p.Kind.GroundTroop());
        if (selected.Carrier && ColumnMark(selected.Id,false)!="L→A")
            throw new Exception("Erstes Ziel des Lasttrupps fehlt");
        session.Selection.Add(selected.Id);
        async Task Shot(string name,Cell site,float size,float angle=0)
        {
            Look(site,size,angle);
            if (OS.GetCmdlineUserArgs().Contains("--klein"))
            {
                // A window can be occluded during a macOS Spaces transition.
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                RenderingServer.ForceDraw();
                using var frame=GetViewport().GetTexture().GetImage();
                if (frame.SaveJpg($"{output}/{label}-{name}.jpg",.96f)!=Error.Ok)
                    throw new Exception("Fensteraufnahme fehlgeschlagen");
            }
            else
            {
                for(int i=0;i<3;i++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                await SaveFilmFrame($"{output}/{label}-{name}.jpg");
            }
        }
        if (Stage.Id==Chapter.PassAttack)
        {
            var hq=view.Own.Single(p=>p.Kind==Kind.HQ);
            foreach(var (span,angle) in new[] { (2f,-1.68f), (10f,.83f), (overview,InitialYaw) })
            {
                Look(selected.Cell,span,angle);
                foreach(var c in view.Board.Cells())
                    if (Pick(Screen(c))!=c)
                        throw new Exception($"Geländewahl bei {c}, Zoom {span}");
                foreach(int hp in new[]{100,80,50,20})
                {
                    var damaged=hq with { Health=hq.Health*hp/100 };
                    troops.Update(view with { Own=[damaged] },true,.016f,span);
                    var model=troops.InspectionModel(hq.Id);
                    if (model.GetInstanceShaderParameter("ensign").AsInt32()!=(int)Location.Ensign(Player))
                        throw new Exception("Falsches HQ-Kennzeichen");
                }
            }
            GD.Print($"WINTERKARTE OK · {Player} · Klickflächen, Drehung und HQ");
        }
        await Shot("Nah",selected.Cell,2,-.55f);
        await Shot("Start",selected.Cell,10);
        await Shot("Uebersicht",new(36,17),overview);
        if (Stage.Id==Chapter.PassAttack)
        {
            await Shot("Stand",Player==Side.Blue ? new(14,25) : new(44,16),2,.35f);
            await Shot("Kamm",new(27,7),10,-.45f);
            await Shot("Quartier",new(20,22),4,.45f);
            await Shot("HQ",Location.Base(Player),4,-.54f);
            if (Player==Side.Blue)
            {
                var gun=view.Own.Single(p=>p.Kind.Artillery());
                BattlePlanner.Play(battle,Player,Difficulty.Normal);
                _Process(Session.StepSeconds);
                await Shot("Rodel",gun.Cell,2,.35f);
            }
            if (measure) await WinterTiming();
        }
        int count=0;
        while(!view.Whiteout && !battle.Finished && count++<160)
        {
            BattlePlanner.Play(battle,Player,Difficulty.Normal);
            _Process(Session.StepSeconds);
        }
        for(int i=0;i<14 && !battle.Finished;i++) _Process(Session.StepSeconds);
        if (!view.Whiteout) throw new Exception("Schneeschauer fehlt");
        var squad=view.Own.First(p=>p.Kind.GroundTroop());
        await Shot("Schnee",squad.Cell,10,.45f);
        await Shot("Schnee-Nah",squad.Cell,2,-.32f);
        await Shot("Schnee-Uebersicht",new(36,17),overview);
        if (measure && Stage.Id==Chapter.PassAttack) await WinterTiming();
        while(view.Whiteout && !battle.Finished) _Process(Session.StepSeconds);
        for(int i=0;i<5 && !battle.Finished;i++) _Process(Session.StepSeconds);
        await Shot("Aufklaren",new(22,24),10,-.18f);
        Restart();
        if (session.Match.Tick!=0 || session.View.Tracks.Count!=0 || session.View.Whiteout)
            throw new Exception("Wetter oder Spuren nach Neustart");
    }

    private async Task WinterTiming()
    {
        var original=view;
        await TimeWinterView(false);
        if (Player==Side.Blue)
        {
            // Fixed stress fixture, independent of the campaign rosters.
            // Twelve squads on either side of the bend, already in contact.
            var soldier=original.Own.First(p=>p.Kind==Kind.Infantry);
            Piece[] Line(Side army,int start) => Enumerable.Range(0,12)
                .Select(i=>soldier with { Id=start+i, Side=army,
                    Cell=new(18+i%6, (army==Side.Blue ? 23 : 25)+i/6), Target=null }).ToArray();
            view=original with { Own=Line(Side.Blue,500), Contacts=Line(Side.Gold,600) };
            landscape.Update(view);
            await TimeWinterView(true);
            view=original;
            landscape.Update(view);
            troops.Update(view,false,0,camera.Size);
        }
    }

    private async Task TimeWinterView(bool dense)
    {
        var root=GetViewport().GetViewportRid();
        var field=fieldViewport?.GetViewportRid() ?? default;
        RenderingServer.ViewportSetMeasureRenderTime(root,true);
        if (field.IsValid) RenderingServer.ViewportSetMeasureRenderTime(field,true);
        using var process=System.Diagnostics.Process.GetCurrentProcess();
        double[] frames=new double[120];
        double gpu=0;
        var cpu=process.TotalProcessorTime;
        ulong last=0;
        var centre=dense ? new Cell(22,24) : view.Own.First(p=>p.Kind.GroundTroop()).Cell;
        camera.Size=10;
        focus=new(centre.X,0,centre.Y);
        for(int i=-24;i<frames.Length;i++)
        {
            yaw=i*.002f;
            Aim();
            landscape.Snowfall(view,focus,camera.Size,.016f);
            troops.Update(view,true,.016f,camera.Size);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            ulong now=Time.GetTicksUsec();
            if (i==-1) cpu=process.TotalProcessorTime;
            if (i>=0)
            {
                frames[i]=(now-last)/1000d;
                gpu+=RenderingServer.ViewportGetMeasuredRenderTimeGpu(root);
                if (field.IsValid) gpu+=RenderingServer.ViewportGetMeasuredRenderTimeGpu(field);
            }
            last=now;
        }
        double cost=(process.TotalProcessorTime-cpu).TotalMilliseconds/frames.Length;
        Array.Sort(frames);
        process.Refresh();
        GD.Print($"WINTERZEIT {GetWindow().Size} {Player} Dicht={dense} Schnee={view.Whiteout} n={view.Own.Length+view.Contacts.Length} "+
            $"Median={(frames[59]+frames[60])*.5:F2} P95={frames[113]:F2} P99={frames[118]:F2} "+
            $"CPU={cost:F2} GPU={gpu/frames.Length:F2} RSS={process.WorkingSet64/1048576}");
        RenderingServer.ViewportSetMeasureRenderTime(root,false);
        if (field.IsValid) RenderingServer.ViewportSetMeasureRenderTime(field,false);
    }
}
