using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;

internal sealed partial class Landscape
{
    // Measure the actual HDR bake, before filtering, lighting or JPEG encoding.
    internal async Task CheckRelief(string label,Func<int,Task> draw)
    {
        if (baked==null || visibleTiles==0 || visibleTiles==reliefTiles.Count)
            throw new Exception($"Geländeausschnitt fehlt bei {label}");
        using var reduced=relief.GetTexture().GetImage();
        foreach (var (_,item) in reliefTiles) RenderingServer.CanvasItemSetVisible(item,true);
        relief.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        await draw(2);
        using var full=relief.GetTexture().GetImage();
        if (!reduced.GetData().AsSpan().SequenceEqual(full.GetData()))
            throw new Exception($"Geländeausschnitt weicht bei {label} vom vollständigen Relief ab");
        GD.Print($"RELIEF {label} · {visibleTiles}/{reliefTiles.Count} Teile · {full.GetSize()} identisch");
    }

    internal void CheckDistantRims(bool visible)
    {
        if (distantRims==null || distantRims.Visible!=visible || newRims.Visible!=visible ||
            localRims!.Visible || buried!=(visible ? 0 : 1))
            throw new Exception("Falsche Fernstufe der Trichterränder");
    }
}

internal sealed partial class Troops
{
    internal bool OnlyObserved(BattleView state) =>
        figures.Keys.All(id=>state.Own.Concat(state.Contacts).Any(p=>p.Id==id));
}

public partial class Main
{
    private static void CheckFeedback()
    {
        var control=new FieldQuality();
        void Feed(double cost,int frames,bool composite=false)
        {
            for (int i=0;i<frames;i++) control.Measure(cost,60,false,composite);
        }
        Feed(double.NaN,16);
        Feed(38,5);
        control.BeginComposite();
        Feed(38,5);
        Feed(10,8);
        if (control.Reduced) throw new Exception("Einmalige Aufnahme als Dauerlast gewertet");
        Feed(13,24,true);
        if (control.Reduced) throw new Exception("Ruhende Übersicht trotz GPU-Reserve verworfen");
        Feed(16,8,true);
        if (!control.Reduced || control.Scale!=FieldQuality.Native)
            throw new Exception("Ferne Details müssen zuerst weichen");
        Feed(22,48);
        Feed(9,240);
        if (control.Scale!=FieldQuality.Minimum) throw new Exception("Unstete Auflösung");
        Feed(4,720);
        if (control.Reduced || control.Scale!=FieldQuality.Native)
            throw new Exception("Detailstufen kehren nicht zurück");
        control=new FieldQuality();
        Feed(13,8);
        if (!control.Reduced) throw new Exception("Reserve der Übersicht außerhalb der Übersicht");
    }

    internal void CheckProjection()
    {
        if (fieldViewport==null || !fieldRect.HasArea() || !GetWindow().Disable3D)
            throw new Exception("3D-Ausschnitt fehlt");
        var lens=fieldViewport.GetCamera3D();
        var transform=GetWindow().GetFinalTransform()*hud.GetGlobalTransformWithCanvas();
        var stretch=(Vector2)fieldRect.Size/fieldViewport.Size;
        int samples=0;
        foreach (var cell in Location.Board.Cells())
        {
            var point=Screen(cell);
            if (!OnMap(point)) continue;
            Vector3 at=new(cell.X,view.Ground(cell),cell.Y);
            var image=lens.UnprojectPosition(at)*stretch+fieldRect.Position;
            if (image.DistanceTo(transform*point)>1 || Pick(point)!=cell)
                throw new Exception($"Zielversatz bei {cell} · {image} / {transform*point}");
            if (++samples==48) break;
        }
        if (samples==0 || !troops.OnlyObserved(view))
            throw new Exception("Fehlende Ziele oder verdeckte Modelle");
    }

    internal async Task CheckQuality(string? output)
    {
        CheckFeedback();
        double speed=Engine.TimeScale;
        Engine.TimeScale=0;
        var window=GetWindow();
        async Task Draw(int frames)
        {
            for (int i=0;i<frames;i++)
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        }
        Image Capture(string name)
        {
            CheckProjection();
            var frame=window.GetTexture().GetImage();
            if (frame.GetSize()!=window.Size || output!=null &&
                frame.SaveJpg($"{output}/{Player}-{name}.jpg",.96f)!=Error.Ok)
                throw new Exception("Fehler beim Bildvergleich");
            return frame;
        }
        try
        {
            Resume();
            if (Player==Redoubt.Side.Gold && yaw==InitialYaw) RotateMap(Mathf.Pi);
            var sun=GetChildren().OfType<DirectionalLight3D>().Single();
            foreach (float span in new[]{2f,10f,overview})
            {
                Center(Location.Zones[Location.Zones.Count/2].Cell);
                camera.Size=span;
                Aim();
                troops.Update(view,false,0,span);
                hud.QueueRedraw();
                string label=span==overview ? "Karte" : span.ToString();
                testScale=FieldQuality.Native;
                await Draw(16);
                if (!sun.ShadowEnabled || sun.ShadowOpacity!=1)
                    throw new Exception($"Schatten bei {span} nicht wiederhergestellt");
                if (Location.IsVerdun && span==overview) landscape.CheckDistantRims(true);
                using var original=Capture(label+"-nativ");
                var area=window.GetFinalTransform()*hud.GetGlobalTransformWithCanvas()*RenderArea;
                async Task Compare(int level,string suffix)
                {
                    testScale=level;
                    await Draw(44);
                    if (span>=Overview.MinimumSpan && sun.ShadowEnabled || span<=10 && !sun.ShadowEnabled)
                        throw new Exception($"Falsche Schattenstufe bei {span}");
                    if (Location.IsVerdun && span==overview) landscape.CheckDistantRims(false);
                    using var reduced=Capture(label+suffix);
                    int n=0,controls=0;
                    double error=0;
                    for (int y=0;y<window.Size.Y;y+=5)
                    for (int x=0;x<window.Size.X;x+=5)
                    {
                        var diff=original.GetPixel(x,y)-reduced.GetPixel(x,y);
                        float e=(Math.Abs(diff.R)+Math.Abs(diff.G)+Math.Abs(diff.B))*85;
                        if (y>area.End.Y+4)
                        {
                            if (e>0) throw new Exception($"HUD verändert bei {x}/{y}");
                            controls++;
                        }
                        else { error+=e; n++; }
                    }
                    GD.Print($"QUALITÄT {Player} {label} {level}/12 · RGB {error/n:F3}, {controls} HUD-Punkte identisch");
                    if (error/n is <.1 or >12 || controls==0)
                        throw new Exception("Spielfeld fehlt oder Bildabweichung zu groß");
                }
                await Compare(FieldQuality.Minimum,"-adaptiv");
                if ((Location.IsSerre || Location.IsVerdun) && span<=10 && window.Msaa3D==Viewport.Msaa.Disabled)
                    await landscape.CheckRelief($"{Location.Name} {Player} {label}",Draw);
                // Negative control below the shipping range, only for the
                // paired Serre captures used to decide the lower bound.
                if (output!=null) await Compare(FieldQuality.Native/2,"-halb");
            }
            testScale=FieldQuality.Native;
            window.Scaling3DScale=.75f;
            camera.Size=10;
            Aim();
            troops.Update(view,false,0,10);
            await Draw(16);
            if (fieldViewport!.Size.X>=fieldRect.Size.X) throw new Exception("Fensterfaktor ignoriert");
            Pan(new(53,21));
            await Draw(2);
            CheckProjection();
            bool cacheable=!Location.IsWinter && window.Msaa3D==Viewport.Msaa.Disabled;
            if (landscape.PanningRelief!=cacheable)
                throw new Exception("Falsche Wiederverwendung beim Schwenk");
            if (cacheable)
            {
                var climate=view with { Weather=view.Weather==Conditions.Clear ? Conditions.Rain : Conditions.Clear };
                landscape.Update(climate,view);
                if (landscape.PanningRelief) throw new Exception("Veraltetes Relief nach Wetterwechsel");
                landscape.Update(view,climate);
                await Draw(16);
                Pan(new(-53,-21));
                await Draw(2);
                if (!landscape.PanningRelief) throw new Exception("Relief nach Wetterwechsel fehlt");
            }
            RotateMap(.37f);
            await Draw(2);
            if (landscape.PanningRelief) throw new Exception("Veraltete Projektion nach Drehung");
            Pause();
            await Draw(2);
            if (window.Disable3D) throw new Exception("Ausschnitt in der Pause aktiv");
            Resume();
            await Draw(2);
            CheckProjection();
            GD.Print($"QUALITÄT OK {Location.Name} {Player}");
        }
        finally
        {
            window.Scaling3DScale=1;
            testScale=null;
            Engine.TimeScale=speed;
        }
    }
}
