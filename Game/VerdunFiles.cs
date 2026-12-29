using Godot;
using Redoubt;
using System;
using System.IO;
using System.Linq;
using Side = Redoubt.Side;

internal static class VerdunFiles
{
    internal const int Automatic=2;
    internal static string Name(int index)=>index==Automatic ? "Automatisch" : $"Platz {index+1}";
    internal static string PathFor(int index)
    {
        bool test=OS.GetCmdlineUserArgs().Any(a=>a is "--benchmark" or "--gefechtstest" or "--startbildtest");
        return ProjectSettings.GlobalizePath($"user://{(test ? "Verdun-Test" : "Verdun")}/{index}.save");
    }

    internal static string Describe(VerdunSlot slot)
    {
        var time=TimeSpan.FromSeconds(slot.Tick*Session.StepSeconds);
        return $"{(slot.Side==Side.Blue ? "FR" : "DE")} · {time:hh\\:mm\\:ss} · {slot.Saved.LocalDateTime:dd.MM.yy HH:mm}";
    }

    internal static Session Read(int index,out VerdunSlot slot) => ReadFile(PathFor(index),out slot);

    internal static Session ReadLate(Side side,out VerdunSlot slot) =>
        ReadFile(ProjectSettings.GlobalizePath($"user://Verdun-Test/Front-{side}.save"),out slot);

    private static Session ReadFile(string path,out VerdunSlot slot)
    {
        using var file=File.OpenRead(path);
        if (file.Length>16_777_216) throw new InvalidDataException("Datei zu groß");
        byte[] data=new byte[file.Length];
        file.ReadExactly(data);
        return Session.LoadVerdun(data,out slot);
    }

    internal static string Description(int index,out bool available)
    {
        available=false;
        try
        {
            Read(index,out var slot);
            available=true;
            return Describe(slot);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return "Leer"; }
        catch (InvalidDataException e)
        {
            return e.Message=="Andere Spielstandversion" ? e.Message : "Spielstand beschädigt";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "Datei nicht lesbar"; }
    }

    internal static void Write(int index,byte[] content,bool overwrite) =>
        AtomicFile.Write(PathFor(index),content,overwrite);
}

internal static class AtomicFile
{
    internal static void Write(string path,byte[] content,bool overwrite)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp=path+"."+Guid.NewGuid()+".tmp";
        try
        {
            using (var stream=new FileStream(temp,FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.None))
            {
                stream.Write(content);
                stream.Flush(true);
            }
            File.Move(temp,path,overwrite);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}

public partial class Lobby
{
    private MenuPage VerdunMenu()
    {
        MenuItem Entry(int index)
        {
            string note=VerdunFiles.Description(index,out bool valid);
            void Continue()
            {
                try
                {
                    var saved=VerdunFiles.Read(index,out var slot);
                    SetMode(0);
                    Choose(Practice.Maps.ToList().IndexOf(Verdun.Map));
                    SetSide(slot.Side);
                    difficulty=slot.Level;
                    Refresh();
                    Launch(null,saved:saved,slot:slot);
                }
                catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
                {
                    ShowPage(Page.VerdunLoads);
                }
            }
            return new(VerdunFiles.Name(index),valid ? Continue : null,note,Photo:previews[^1],Caption:"Verdun · 23. Juni 1916");
        }
        return new(TitleScreen.Motif.Meldeblock,[Entry(0),Entry(1),Entry(2)],[BackItem],
            "Verdun","Seite · Spielzeit · Gespeichert am");
    }
}

public partial class Main
{
    internal Session? Loaded { get; init; }
    internal VerdunSlot? SavedSlot { get; init; }
    private AcceptDialog? fileDialog;
    private byte[]? lastSave;
    private DateTimeOffset lastSavedAt;
    private bool CanSave => Location.IsVerdun && Connection==null && !Practice && !session.Ended;
    private VerdunCamera Viewpoint => new(focus.X,focus.Z,camera.Size,yaw,overhead,freeFocus,sectorIndex,Tactical,slow);

    private void RestoreView(VerdunCamera saved)
    {
        briefing=false;
        yaw=saved.Yaw;
        overhead=saved.Overhead;
        ResizeCamera();
        freeFocus=saved.Free;
        focus=new(saved.X,0,saved.Z);
        camera.Size=Mathf.Min(saved.Zoom,overview);
        sectorIndex=saved.Sector;
        slow=saved.Slow;
        Aim();
    }

    private void SaveGame(int index,bool overwrite)
    {
        try
        {
            var now=DateTimeOffset.Now;
            var bytes=session.SaveVerdun(Viewpoint,now);
            VerdunFiles.Write(index,bytes,overwrite);
            lastSave=bytes;
            lastSavedAt=now;
            Notify("Verdun gespeichert · "+VerdunFiles.Name(index));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            var error=new AcceptDialog { Title="Verdun",DialogText="Speichern fehlgeschlagen. Prüfe freien Speicherplatz und Schreibrechte.\nDer bisherige Spielstand bleibt erhalten." };
            OpenFileDialog(error);
        }
    }

    private void AutoSave()
    {
        if (CanSave && session.Match.Tick>0 && session.Match.Tick%Session.AutoInterval==0)
            SaveGame(VerdunFiles.Automatic,true);
    }

    private void OpenFileDialog(AcceptDialog popup)
    {
        fileDialog=popup;
        popup.Exclusive=true;
        popup.Transient=true;
        AddChild(popup);
        popup.VisibilityChanged+=()=>
        {
            if (popup.Visible) return;
            if (fileDialog==popup) fileDialog=null;
            popup.QueueFree();
        };
        popup.PopupCentered();
    }

    private void SaveChoices()
    {
        if (!CanSave || fileDialog!=null || ConfirmationOpen || SoundOpen || PlannerOpen || AutonomyOpen) return;
        var dialog=new AcceptDialog { Title="Verdun speichern",OkButtonText="Abbrechen" };
        string[] labels=[VerdunFiles.Description(0,out _),VerdunFiles.Description(1,out _)];
        dialog.DialogText=$"Platz 1     {labels[0]}\nPlatz 2     {labels[1]}\n\nAutomatisch alle 15 Spielminuten auf einem eigenen Platz.";
        for (int i=0;i<2;i++) dialog.AddButton(VerdunFiles.Name(i),true,i.ToString());
        dialog.CustomAction+=action=>
        {
            int index=action.ToString()=="0" ? 0 : 1;
            dialog.Hide();
            if (labels[index]=="Leer") { SaveGame(index,false); return; }
            var confirm=new ConfirmationDialog { Title="Verdun",OkButtonText="Ersetzen",CancelButtonText="Abbrechen",
                DialogText=$"{VerdunFiles.Name(index)} ersetzen?\n{labels[index]}" };
            confirm.Confirmed+=()=>SaveGame(index,true);
            OpenFileDialog(confirm);
            confirm.GetCancelButton().GrabFocus();
        };
        OpenFileDialog(dialog);
        dialog.GetOkButton().GrabFocus();
    }

    internal void ConfirmLeave(Action leave)
    {
        if (fileDialog!=null) return;
        bool warn=CanSave ? !briefing && (lastSave==null ||
            !lastSave.AsSpan().SequenceEqual(session.SaveVerdun(Viewpoint,lastSavedAt))) : session.DraftCount>0;
        if (!warn)
        {
            leave();
            return;
        }
        var dialog=new ConfirmationDialog { Title=CanSave ? "Verdun verlassen?" : "Gefecht verlassen?",
            OkButtonText="Verlassen",CancelButtonText="Zurück",DialogText=CanSave ?
                "Ungesicherte Änderungen gehen verloren. Mit F5 kannst du vorher speichern." :
                "Dein Plan wird verworfen und das Gefecht endet." };
        dialog.Confirmed+=leave;
        OpenFileDialog(dialog);
        dialog.GetCancelButton().GrabFocus();
    }
}
