using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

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
    private readonly int[] sommeStars=new int[CampaignMission.All.Count], winterStars=new int[CampaignMission.Winter.Count];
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

    private void ReadCampaign(bool winter=false)
    {
        var best=winter ? winterStars : sommeStars;
        Array.Clear(best);
        using var config=new ConfigFile();
        if (config.Load(CampaignFile(winter))!=Error.Ok) return;
        foreach (var m in winter ? CampaignMission.Winter : CampaignMission.All)
        {
            var value=config.GetValue("Sterne",m.Id.ToString(),0);
            if (value.VariantType==Variant.Type.Int && value.AsInt64() is >=1 and <=3)
                best[m.Index]=value.AsInt32();
        }
    }

    private string SaveCampaign(CampaignRun run)
    {
        var mission=run.Mission;
        var best=mission.IsWinter ? winterStars : sommeStars;
        int i=mission.Index;
        best[i]=Math.Max(run.Stars,best[i]);
        using var config=new ConfigFile();
        foreach (var m in mission.Chapters)
            config.SetValue("Sterne",m.Id.ToString(),best[m.Index]);
        return config.Save(CampaignFile(mission.IsWinter))==Error.Ok ?
            $"Bestwert {best[i]}/3   ·   Kampagne {best.Sum()}/{best.Length*3} Sterne" : "Fortschritt nur für diese Sitzung gespeichert";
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
