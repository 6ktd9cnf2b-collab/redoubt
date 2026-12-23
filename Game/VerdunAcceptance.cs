using Godot;
using Redoubt;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

public partial class Main
{
    // One world for every simulation tick. Only rendering is sampled during
    // fast forward. Frame measurements at play speed are in FrontCheck.
    private async Task CheckVerdunExport()
    {
        SetProcess(false);
        var trial=new VerdunTrial();
        int slot=(int)Player;
        string path=VerdunFiles.PathFor(slot);
        byte[] Snapshot(Session game) => game.SaveVerdun(Viewpoint,DateTimeOffset.UnixEpoch);
        void Check(Session copy)
        {
            if (!copy.Match.Paused || !Snapshot(copy).SequenceEqual(Snapshot(session)) ||
                !copy.View.Contacts.Select(p=>(p.Id,p.Cell)).SequenceEqual(session.View.Contacts.Select(p=>(p.Id,p.Cell))))
                throw new Exception($"Geladene Lage weicht bei {view.Tick} ab");
        }
        if (Loaded!=null)
        {
            int before=session.Match.Tick;
            _Process(1);
            if (!session.Match.Paused || before!=session.Match.Tick || before!=140*VerdunTrial.Minute ||
                SavedSlot?.Camera!=Viewpoint || SavedSlot.Side!=Player)
                throw new Exception($"Neustart {before} · {SavedSlot} / {Viewpoint}");
            Resume();
            for (int i=0;i<8;i++) trial.Step(session,Difficulty.Normal);
            if (!Snapshot(session).SequenceEqual(File.ReadAllBytes(path+".next")))
                throw new Exception("Abweichende Fortsetzung nach Neustart");
            Restart();
            if (session.Match.Tick!=0 || session.Selection.Count!=0 || session.DraftCount>0)
                throw new Exception("Neustart mit Altbefehlen");
            GD.Print($"VERDUN NEUSTART {Player} OK");
            return;
        }

        Resume();
        camera.Size=10;
        Center(Location.Zones[2].Cell);
        using var process=Process.GetCurrentProcess();
        int saves=0;
        var check=new VerdunTrial();
        Session? parallel=null;
        while (!session.Ended && session.Match.Tick<VerdunTrial.Limit)
        {
            trial.Step(session,Difficulty.Normal);
            int tick=session.Match.Tick;
            if (parallel!=null)
            {
                check.Step(parallel,Difficulty.Normal);
                if (tick%8==0)
                {
                    parallel.Match.Paused=true;
                    Check(parallel);
                    if (tick==140*VerdunTrial.Minute+8) File.WriteAllBytes(path+".next",Snapshot(session));
                    parallel=null;
                }
            }
            if (tick%Session.AutoInterval==0 && !session.Ended)
            {
                AutoSave();
                Check(VerdunFiles.Read(VerdunFiles.Automatic,out _));
                saves++;
            }
            if (tick%24!=0 && !session.Ended) continue;
            var previous=view;
            view=session.View;
            landscape.Update(view,previous);
            troops.Update(view,false,0,camera.Size);
            hud.QueueRedraw();
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if (tick%VerdunTrial.Minute!=0) continue;
            int minute=tick/VerdunTrial.Minute;
            if (minute is not (5 or 75 or 140)) continue;
            session.Match.Paused=minute==75;
            session.Select(view.Members(1).Select(p=>p.Id),false);
            long start=Stopwatch.GetTimestamp();
            SaveGame(slot,true);
            double saved=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            start=Stopwatch.GetTimestamp();
            parallel=VerdunFiles.Read(slot,out var info);
            double loaded=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (info.Camera!=Viewpoint) throw new Exception("Kamera verloren");
            Check(parallel);
            parallel.Match.Paused=session.Match.Paused=false;
            var broken=File.ReadAllBytes(path);
            broken[^1]^=1;
            VerdunFiles.Write(3,broken,true);
            if (VerdunFiles.Description(3,out bool valid)=="Leer" || valid)
                throw new Exception("Defekter Stand als lesbar angeboten");
            process.Refresh();
            GD.Print(FormattableString.Invariant($"VERDUN {Player} min={minute} bytes={broken.Length} save={saved:F2}ms load={loaded:F2}ms rss={process.WorkingSet64/1048576d:F1}MiB"));
        }
        if (!session.Ended || saves!=session.Match.Tick/Session.AutoInterval)
            throw new Exception("Spielende oder automatischer Speicherplatz fehlt");
        GD.Print($"VERDUN ENDE auto={saves} "+trial.Result(session,Difficulty.Normal));
    }
}
