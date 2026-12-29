using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

internal sealed class CampaignProgress(IReadOnlyList<CampaignMission> missions)
{
    internal int[] Stars { get; }=new int[missions.Count];
    internal bool ReadError { get; private set; }
    internal static string LockPath(string path) => path+".lock";

    internal void Read(string path)
    {
        Array.Clear(Stars);
        ReadError=false;
        MergeFromDisk(path);
    }

    // Merge again just before saving. Another game may have finished while
    // this battle was in progress. Never replace a file we haven't read.
    private bool MergeFromDisk(string path)
    {
        using var config=new ConfigFile();
        try
        {
            string text=File.ReadAllText(path,new UTF8Encoding(false,true));
            if (config.Parse(text)!=Error.Ok || !config.HasSection("Sterne"))
            {
                ReadError=true;
                return false;
            }
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return false; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            ReadError=true;
            return false;
        }
        // Older files can omit chapters. Keep readable scores from a damaged
        // file for this session without replacing the original at the next win.
        var keys=config.GetSectionKeys("Sterne");
        if (keys.Length==0 || config.GetSections().Length!=1) ReadError=true;
        foreach (var key in keys)
        {
            var mission=missions.FirstOrDefault(m=>m.Id.ToString()==key);
            var value=config.GetValue("Sterne",key);
            if (mission==null || value.VariantType!=Variant.Type.Int || value.AsInt64() is <0 or >3)
                ReadError=true;
            else Stars[mission.Index]=Math.Max(Stars[mission.Index],value.AsInt32());
        }
        return !ReadError;
    }

    internal string Record(string path,CampaignRun run)
    {
        int i=run.Mission.Index;
        Stars[i]=Math.Max(run.Stars,Stars[i]);
        const string unreadable="Lesefehler · Neue Sterne nur für diese Sitzung";
        if (ReadError) return unreadable;
        try
        {
            // Lock a stable companion file. Replacing the score file would
            // otherwise leave a second instance reading the previous inode.
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var guard=new FileStream(LockPath(path),FileMode.OpenOrCreate,System.IO.FileAccess.Write,FileShare.None);
            bool overwrite=MergeFromDisk(path);
            if (ReadError) return unreadable;
            using var config=new ConfigFile();
            foreach (var m in missions)
                config.SetValue("Sterne",m.Id.ToString(),Stars[m.Index]);
            AtomicFile.Write(path,Encoding.UTF8.GetBytes(config.EncodeToText()),overwrite);
            return $"Bestwert {Stars[i]}/3   ·   Kampagne {Stars.Sum()}/{Stars.Length*3} Sterne";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "Schreibfehler · Neue Sterne nur für diese Sitzung";
        }
    }
}

public partial class Lobby
{
    private bool campaign, moving, winterCampaign;
    private int missionIndex;
    private IReadOnlyList<CampaignMission> Missions => winterCampaign ? CampaignMission.Winter : CampaignMission.All;
    private bool unopposed;
    private CampaignMission Stage => unopposed && Missions[missionIndex].OptionalOpponent
        ? Missions[missionIndex] with { Unopposed=true } : Missions[missionIndex];
    private readonly Button[] campaigns=new Button[2];
    private readonly Button[] chapters=new Button[Math.Max(CampaignMission.All.Count,CampaignMission.Winter.Count)];
    private readonly CampaignProgress sommeProgress=new(CampaignMission.All), winterProgress=new(CampaignMission.Winter);
    private int[] sommeStars => sommeProgress.Stars;
    private int[] winterStars => winterProgress.Stars;
    private int[] stars => winterCampaign ? winterStars : sommeStars;
    private int Unlocked => Math.Min(stars.TakeWhile(n=>n>0).Count(),stars.Length-1);
    private readonly string serreTestFile=$"user://serre-test-{Guid.NewGuid():N}.cfg";
    private string CampaignFile(bool winter) =>
        !winter && OS.GetCmdlineUserArgs().Contains("--serretest") ? serreTestFile :
        $"user://{(winter ? "karpatenwinter-1915" : "somme")}{(sounds.IsTest ? "-test" : "")}.cfg";

    private Texture2D ChapterPreview => MissionPreview(Stage);
    private Texture2D MissionPreview(CampaignMission mission) => mission.Id switch
    {
        Chapter.Beaumont => trenchPreviews[0], Chapter.Pozieres => trenchPreviews[1],
        Chapter.LaBoisselle => previews[2], Chapter.Longueval => previews[3],
        Chapter.Serre => previews[4], _ => previews[5]
    };

    private void SetupCampaign()
    {
        if (!sounds.IsTest)
        {
            ReadCampaign();
            ReadCampaign(true);
        }
        void SelectCampaign(bool winter)
        {
            winterCampaign=winter;
            missionIndex=Unlocked;
            Refresh();
        }
        campaigns[0]=Choice("Die Somme",46,145,255,()=>SelectCampaign(false));
        campaigns[1]=Choice("Karpatenwinter 1915",312,145,261,()=>SelectCampaign(true));
        for (int i=0;i<chapters.Length;i++)
        {
            int index=i;
            var button=Choice("",46,229+51*i,526,()=>{missionIndex=index; Refresh();});
            button.AddThemeColorOverride("font_disabled_color",new Color("606966"));
            button.AddThemeStyleboxOverride("disabled",Box(new Color("ccc2a8")));
            chapters[i]=button;
        }
    }

    private void ReadCampaign(bool winter=false) =>
        (winter ? winterProgress : sommeProgress).Read(ProjectSettings.GlobalizePath(CampaignFile(winter)));

    private string SaveCampaign(CampaignRun run)
    {
        bool winter=run.Mission.IsWinter;
        return (winter ? winterProgress : sommeProgress).Record(ProjectSettings.GlobalizePath(CampaignFile(winter)),run);
    }

    private void RefreshCampaign()
    {
        foreach (var b in levels) b.Disabled=campaign && !Stage.Opponent;
        foreach (var b in campaigns) b.Visible=campaign;
        sides[0].Text=!book && Map.IsWinter ? "Österreich-Ungarn" : !book && Map.IsVerdun ? "Frankreich" : "Alliierte";
        sides[1].Text=!book && Map.IsWinter ? "Russisches Kaiserreich" : "Deutsches Reich";
        for (int i=0;i<chapters.Length;i++)
        {
            var b=chapters[i];
            b.Visible=campaign && i<Missions.Count;
            if (!b.Visible) continue;
            b.Disabled=i>Unlocked;
            string state=b.Disabled ? "Gesperrt" : stars[i]>0 ? $"{stars[i]}/3 Sterne" : "Offen";
            b.Text=$"{i+1:00}      {Missions[i].Name}      ·      {state}";
        }
        if (!campaign) return;
        Highlight(campaigns,winterCampaign ? 1 : 0);
        Highlight(chapters,missionIndex);
    }

    private void PaintCampaign()
    {
        Label(winterCampaign ? "DREI MISSIONEN AM USCHOK-PASS" : "FÜNF SCHAUPLÄTZE",46,217,16,ink,true);
        Label($"{stars.Sum()} / {stars.Length*3} Sterne",435,217,17,ink,true);
        if (winterCampaign)
        {
            Label(Stage.HistorySource,46,412,16,ink,true);
            Paragraph(Stage.History,46,437,16,ink);
        }
        else
        {
            Label(Stage.History,682,278,16,light,true);
            Label("Quelle   ·   "+Stage.HistorySource,682,301,15,paper);
        }
        Label("Zusatzsterne bei einem Sieg",46,511,20,ink,true);
        Label("01     "+Stage.FirstGoal(side),46,540,17,ink);
        Label("02     "+Stage.SecondGoal(side),46,568,17,ink);
        Label(winterCampaign ? "Wege, Truppzahlen und Zeitgrenzen sind für das Spiel entworfen." :
            "Die Reihenfolge folgt dem Spielverlauf. Jede Mission startet neu.",46,614,15,ink);
    }
}
