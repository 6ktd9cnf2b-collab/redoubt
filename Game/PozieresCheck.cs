using Godot;
using Redoubt;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Side=Redoubt.Side;

public partial class Lobby
{
    private async Task CheckVillage()
    {
        try
        {
            await Frame();
            Engine.MaxFps=DefaultFps;
            SetMode(2);
            Choose(1);
            practiceSetup=1;
            defaultAutonomy=Autonomy.Protection;
            variants=new(Weather:Intensity.High,Facilities:true,Sectors:true,Passages:true,Trial:true);
            Refresh();
            ShowPage(Page.Variants);
            await Drawn();
            await Capture("Pozières-Regeln");
            BackToMenu();
            Start();
            var active=game!;
            active.SetProcess(false);
            await Frame();
            await active.VillageTrial(name=>Capture("Pozières-"+name));
            Return();
            await Frame();
            GD.Print("POZIÈRES METAL OK");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PrintErr(ex); GetTree().Quit(1); }
    }
}

public partial class Main
{
    internal async Task VillageTrial(Func<string,Task> capture)
    {
        SetProcessInput(false);
        SetProcessUnhandledInput(false);
        Resume();
        var game=session.Match;
        void Require(bool good,string what) { if (!good) throw new Exception(what); }
        Piece At(Side side,Cell cell) => game.Observe(side).Own.Single(p=>p.Cell==cell);
        async Task Draw() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        void Until(Func<bool> done)
        {
            int end=view.Tick+500;
            while (!done() && view.Tick<end) _Process(Session.StepSeconds);
            Require(done(),"Zeitlimit");
        }
        async Task Look(Cell point,int zoom,string name)
        {
            focus=new(point.X,0,point.Y);
            camera.Size=zoom==0 ? overview : zoom;
            Aim();
            _Process(0);
            hud.QueueRedraw();
            await Draw();
            await capture($"{name}-{zoom}");
        }
        void Select(Piece unit)
        {
            session.Select([unit.Id],false);
            Require(session.Selection.Contains(unit.Id),$"Auswahl {unit.Id}");
            view=session.View;
            hud.QueueRedraw();
        }

        Require(RenderingServer.GetRenderingDevice()!=null && view.Options==Variants && view.Options.Trial,"Regeln / Renderer");
        var red=At(Side.Gold,new(39,26));
        var blue=At(Side.Blue,new(26,12));
        var crew=At(Side.Blue,new(39,21));
        // A free squad can leave the impact field during its protected reaction time.
        var watch=At(Side.Blue,new(36,27));
        game.AimNest(Side.Gold,red.Id,new(43,26));
        foreach (var (side,from,to) in new[]{(Side.Blue,new Cell(32,6),new Cell(33,6)),(Side.Gold,new Cell(40,16),new Cell(39,16))})
            Require(game.Command(side,[At(side,from).Id],to,true)==null,"Besetzen");
        await Look(new(39,16),10,"Neutral");
        Select(crew);
        Issue(openWay);
        Require(JobPreview().ContainsKey(PassageWork.Wire),"Vorschau Draht");
        foreach (var zoom in new[]{2,10,0}) await Look(PassageWork.Wire,zoom,"Garten");
        PlotPoint(PassageWork.Wire);
        Until(()=>view.Tick==8);
        foreach (var zoom in new[]{2,10,0}) await Look(PassageWork.Wire,zoom,"Pionier");
        Until(()=>view.Tick==22);
        Require(view.Board.Open(PassageWork.Wire) && view.Facilities[0].Active,"Durchgang und Beobachter");
        foreach (var zoom in new[]{2,10,0}) await Look(PassageWork.Wire,zoom,"Lücke");
        Select(blue);
        Issue(aimNest);
        Require(special==PlayerAction.AimNest,"MG auswählen");
        DiscardPlot();
        Require(At(Player,blue.Cell).Mount is { Fixed:false },"Vorschau abbrechen");
        Issue(aimNest);
        PlotPoint(new(26,8));
        Until(()=>view.Tick==26);
        await Look(blue.Cell,2,"Schwenk");
        Until(()=>view.Tick==31);
        foreach (var zoom in new[]{2,10,0}) await Look(blue.Cell,zoom,"Vickers");
        SwitchSide();
        Select(red);
        foreach (var zoom in new[]{2,10,0})
        {
            await Look(new(39,16),zoom,"Depot");
            RotateMap(.4f);
            await Look(red.Cell,zoom,"MG");
        }
        Until(()=>view.Tick==75);
        Require(!view.Shots(0).Any() && view.Own.All(p=>p.WarningUntil==0) &&
            !PlayingAt(Sound.Warning,new(36,27)),"Vorwarnung Gegenseite");
        session.Selection.Clear();
        await Look(new(36,27),10,"Gegenseite");
        SwitchSide();
        Select(watch);
        Require(!view.Shots(0).Any() && view.Own.All(p=>p.WarningUntil==0) &&
            !PlayingAt(Sound.Warning,new(36,27)),"Vorwarnung");
        foreach (var zoom in new[]{2,10,0}) await Look(new(36,27),zoom,"Davor");
        Until(()=>view.Tick==80);
        Require(view.Crater(new(36,27)) && view.Explosions.Any(e=>e.Origin!=null),"Einschlag");
        Require(PlayingAt(Sound.Blast,new(36,27)),"Einschlag ohne Ton");
        foreach (var zoom in new[]{2,10,0}) await Look(new(36,27),zoom,"Treffer");
        Until(()=>view.Forecast==Conditions.Fog);
        await Look(new(33,6),10,"Warnung");
        Until(()=>view.Weather==Conditions.Fog);
        foreach (var zoom in new[]{2,10,0}) await Look(new(33,6),zoom,"Posten");
        var gun=At(Player,new(25,27));
        Select(gun);
        Require(!view.Visible(new(46,27)),"Blindziel");
        Issue(bombard);
        PlotPoint(new(46,27));
        Require(At(Player,gun.Cell).Assignment is FireOrder,"Dauerfeuer");
        game.StopBarrage(Player);
        GiveOrder(new(45,28),true);
        Require(At(Player,gun.Cell).Assignment is FireOrder { Mode:OrderKind.Barrage } &&
            At(Player,gun.Cell).Target==new Cell(45,28),"Direktes Dauerfeuer");
        game.StopBarrage(Player);
        Until(()=>view.Weather==Conditions.Rain);
        var walker=At(Player,new(30,12));
        Select(walker);
        GD.Print($"TRUPPS {view.Own.Length+game.Observe(Player.Other()).Own.Length}");
        foreach (var zoom in new[]{2,10,0})
        {
            await Look(new(31,12),zoom,"Regen");
            var end=new Cell(zoom==2 ? 32 : 34,12);
            cursor=Screen(end);
            UpdateCursor();
            hud.QueueRedraw();
            await Draw();
            Require(session.Selection.Contains(walker.Id) && Walk?.Path.LastOrDefault()==end,
                $"Regenweg bei Zoom {zoom} · {session.Selection.Count} gewählt · Ziel {hover} · Weg {Walk?.Path.LastOrDefault()}");
            await capture("Regen-Weg-"+zoom);
            for (int i=0;i<16;i++) { _Process(Session.StepSeconds/16); await Draw(); }
            var times=new double[64];
            for (int i=0;i<times.Length;i++)
            {
                long before=Stopwatch.GetTimestamp();
                _Process(Session.StepSeconds/16);
                await Draw();
                times[i]=Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            }
            Array.Sort(times);
            GD.Print($"BILDZEIT {GetWindow().Size} · Zoom {zoom} · Median {times[32]:F2} ms · P95 {times[60]:F2} ms");
        }
        var target=new Cell(39,16);
        game.Order(Player,[gun.Id],OrderKind.Barrage,point:target);
        SwitchSide();
        while (view.StandingHouse(target))
        {
            int hp=view.Houses[target];
            Until(()=>view.Houses[target]!=hp);
            foreach (var zoom in new[]{2,10,0})
                await Look(target,zoom,view.StandingHouse(target) ? "Schaden-"+view.Houses[target] : "Ruine");
        }
        Require(!view.Facilities[1].Active,"Einsturz");
    }
}
