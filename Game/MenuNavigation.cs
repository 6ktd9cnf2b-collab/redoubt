using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using Device = Redoubt.Inference.Device;
using Motif = TitleScreen.Motif;
using Side = Redoubt.Side;

public partial class Lobby
{
    // The full overview also hosts the exercise book. Both views use the
    // same scenario, progress, options and Launch path.
    private enum Page { Overview, Home, Battle, Duel, Campaigns, Missions, Practice, Setup, Options, Intro, Quit, JournalSites, Journal, Variants, VerdunLoads }
    private Page page, optionsFrom;
    private bool duel;
    private int pendingSize;
    private MenuItem BackItem => new("‹ Zurück",BackToMenu);
    private MenuItem HomeItem => new("Hauptmenü",()=>ShowPage(Page.Home));
    private MenuItem[] Tools => [new("Tasten  F1",ToggleKeys),new("Ton  F4",ToggleSound),new("Optionen",()=>ShowPage(Page.Options))];

    private void RemoveTitle()
    {
        title.Hide();
        title.Texture=null;
        QueueRedraw();
    }

    private void Overview()
    {
        RemoveTitle();
        page=Page.Overview;
        panel.Show();
        start.GrabFocus();
    }

    private void BackToMenu()
    {
        switch (page)
        {
            case Page.Home: break;
            case Page.VerdunLoads: ShowPage(Page.Battle); break;
            case Page.Variants:
                if (variantsFrom==Page.Overview) Overview();
                else ShowPage(variantsFrom);
                break;
            case Page.Setup when campaign:
                if (campaignSet==CampaignSet.Winter) ShowPage(Page.Campaigns,1);
                else ShowPage(Page.Missions,missionIndex);
                break;
            case Page.Setup:
                ShowPage(practice ? Page.Practice : duel ? Page.Duel : Page.Battle,location);
                break;
            case Page.Missions: ShowPage(Page.Campaigns,(int)campaignSet); break;
            case Page.Journal: ShowPage(Page.JournalSites,journalSite); break;
            case Page.JournalSites: ShowPage(Page.Campaigns,3); break;
            case Page.Campaigns: ShowPage(Page.Home,1); break;
            case Page.Duel: ShowPage(Page.Home,2); break;
            case Page.Practice: ShowPage(Page.Home,3); break;
            case Page.Intro: ShowPage(Page.Home,4); break;
            case Page.Quit: ShowPage(Page.Home,5); break;
            case Page.Options: ShowPage(optionsFrom); break;
            default: ShowPage(Page.Home); break;
        }
    }

    private void ShowPage(Page next,int focus=-1)
    {
        if (next==Page.Options && page!=Page.Options) optionsFrom=page;
        if (next==Page.Variants && page!=Page.Variants) variantsFrom=page;
        page=next;
        if (next==Page.Options && focus<0) pendingSize=resolution.Selected;
        MenuPage model=next switch
        {
            Page.Home=>new(Motif.Meldeblock,[
                new("Gefecht",()=>ShowPage(Page.Battle)),
                new("Kampagnen",()=>ShowPage(Page.Campaigns)),
                new("1 gegen 1",()=>ShowPage(Page.Duel)),
                new("Üben",()=>ShowPage(Page.Practice)),
                new("Steuerung lernen",()=>ShowPage(Page.Intro)),
                new("Beenden",()=>ShowPage(Page.Quit))
            ],Tools),
            Page.Battle or Page.Duel or Page.Practice=>MapList(next),
            Page.VerdunLoads=>VerdunMenu(),
            Page.Campaigns=>CampaignList(),
            Page.JournalSites=>JournalSites(),
            Page.Journal=>JournalList(),
            Page.Missions=>MissionList(),
            Page.Setup=>MapMenu(),
            Page.Variants=>VariantMenu(),
            Page.Options=>OptionsMenu(),
            Page.Intro=>new(Motif.Meldeblock,[
                new(repeatIntro ? "Wiederholen" : "Geführt",()=>BeginIntro(LessonMode.Guided),"Zwei Trupps mit Hinweisen führen"),
                new("Selbstständig",()=>BeginIntro(LessonMode.Independent),"Dieselbe Aufgabe ohne Hinweise"),
                RulesItem(StandardRules)
            ],[BackItem,new("Übungsheft",OpenBook)],"Steuerung lernen","Zwei Abschnitte · Ohne Gegner"),
            Page.Quit=>new(Motif.Meldeblock,[
                new("Im Menü bleiben",BackToMenu),new("Beenden",RequestQuit)
            ],[BackItem],"Spiel beenden?","Zum Schreibtisch zurückkehren"),
            _=>throw new InvalidOperationException()
        };
        if (next is Page.Battle or Page.Duel or Page.Campaigns or Page.JournalSites or Page.Journal or Page.Missions or Page.Practice or Page.Intro)
            model=model with { Navigation=model.Footer, Footer=Tools };
        panel.Hide();
        QueueRedraw();
        if (focus<0) focus=next switch
        {
            Page.Setup=>model.Rows.Length,
            Page.Missions=>missionIndex,
            Page.Journal when journal.Attack!=null=>1,
            Page.Practice or Page.Duel=>practice ? location : PracticeSelection(Map).Site,
            Page.Battle when !practice && !campaign && !duel=>location,
            _=>0
        };
        title.Setup(model,focus);
        title.Fit(Size);
    }

    private void OpenBook()
    {
        SetMode(2);
        book=true;
        Refresh();
        Overview();
    }

    private MenuPage MapList(Page list)
    {
        bool free=list==Page.Practice;
        var maps=Practice.Maps;
        void Select(int index)
        {
            if (list==Page.Duel) ChooseDuel(index);
            else if (free)
            {
                if (!practice || book) SetMode(2);
            }
            else if (practice || campaign || duel) SetMode(0);
            if (location!=index) Choose(index);
            ShowPage(Page.Setup);
        }
        var rows=maps.Select((map,i)=>new MenuItem(map.Name,()=>Select(i),
            list!=Page.Battle || i>=Somme.Maps.Count ? map.IsWinter ? "Winter 1915" : map.Date :
                map.Date+(i==0 ? " · Vor der Y-Schlucht" : " · Kampf im Dorf"),
            Photo:previews[i],Caption:map.Name+" · "+(map.IsWinter ? "Winter 1915" : map.Date),
            Tip:map.Introduction)).ToArray();
        return new(Motif.Meldeblock,rows,free ? [BackItem,new("Übungsheft",OpenBook)] :
            list==Page.Battle ? [BackItem,new("Spielstände",()=>ShowPage(Page.VerdunLoads)),new("Kampagnen",()=>ShowPage(Page.Campaigns))] :
            [BackItem,new("Kampagnen",()=>ShowPage(Page.Campaigns))],
            free ? "Freie Übung" : list==Page.Duel ? "1 gegen 1" : "Gefecht",
            free ? "Beide Seiten führen oder B gegen die KI halten" : list==Page.Duel ? "Karte für die Einladung wählen" : "Mons, Karpaten, Somme und Verdun");
    }

    private MenuPage CampaignList()
    {
        void Open(CampaignSet site)
        {
            campaignSet=site;
            SetMode(4);
            ShowPage(site==CampaignSet.Winter ? Page.Setup : Page.Missions);
        }
        return new(Motif.Meldeblock,[
            new("Die Somme",()=>Open(CampaignSet.Somme),sommeProgress.ReadError ? "Lesefehler · Sterne nur für diese Sitzung" :
                $"Frankreich · 1916 · {sommeStars.Sum()}/{sommeStars.Length*3} Sterne",
                Photo:previews[2],Caption:"La Boisselle · 1. Juli 1916"),
            new("Karpatenwinter",()=>Open(CampaignSet.Winter),winterProgress.ReadError ? "Lesefehler · Sterne nur für diese Sitzung" :
                $"Uschok-Pass · 1915 · {winterStars.Sum()}/{winterStars.Length*3} Sterne",
                Photo:previews[5],Caption:"Uschok-Pass · Winter 1915"),
            new("Die Brücken von Nimy",()=>Open(CampaignSet.Nimy),nimyProgress.ReadError ? "Lesefehler · Sterne nur für diese Sitzung" :
                $"Belgien · 1914 · {nimyProgress.Stars.Sum()}/9 Sterne",
                Photo:nimyPreview,Caption:"Nimy · 23. August 1914"),
            new("Zugbuch",()=>ShowPage(Page.JournalSites,journalSite),"Zwei verbundene Einsätze pro Karte",
                Photo:previews[4],Caption:"Railway Hollow · 1. Juli 1916")
        ],[BackItem,new("Zum Gefecht",()=>ShowPage(Page.Battle))],"Kampagnen","Schauplatz wählen");
    }

    private static string MissionTip(CampaignMission mission,string order) =>
        $"{order}\n{mission.History}\nQuelle · {mission.HistorySource}";

    private MenuPage MissionList()
    {
        void Select(int i)
        {
            missionIndex=i;
            Refresh();
            ShowPage(Page.Setup);
        }
        var rows=Missions.Select((m,i)=>new MenuItem($"{i+1}. {m.Name}",i>Unlocked ? null : ()=>Select(i),
            i>Unlocked ? "Gesperrt" : stars[i]>0 ? $"{stars[i]}/3 Sterne" : "Offen",
            Photo:MissionPreview(m),Caption:m.Name+" · "+m.Map.Date,Tip:MissionTip(m,m.Task(side)))).ToArray();
        return new(Motif.Meldeblock,rows,[BackItem,HomeItem],Stage.CampaignName,"Ein Sieg öffnet die nächste Mission");
    }

    internal static Motif Artwork(Scenario site)
    {
        // Exercises and the journal derive new scenarios from the same terrain.
        if (site.IsVerdun) return Motif.Verdun;
        if (site.IsNimy) return Motif.Nimy;
        if (site.IsWinter) return Motif.Karpaten;
        if (site.IsSerre) return Motif.Serre;
        if (site.IsPozieres) return Motif.Pozieres;
        if (site.Sites==Somme.Beaumont.Sites) return Motif.Somme;
        if (site.Sites==Somme.LaBoisselle.Sites) return Motif.LaBoisselle;
        if (site.Sites==Somme.Longueval.Sites) return Motif.Longueval;
        throw new InvalidOperationException($"Menübild fehlt für {site.Name}");
    }

    private static int Step(int current,int delta,int count) => (current+delta+count)%count;

    private static string BridgeOrderText => $"Sichere offene Übergänge bei A, B und C. Sammle {Battle.VictoryScore} Punkte. Ohne Zeitlimit.";

    private string MatchOrder => SelectedMode==DuelMode.Bridges ? BridgeOrderText : Map.IsVerdun ?
        "Sieben Orte halten oder Gegner erschöpfen.\n2–3 Stunden ohne Zeitlimit.\n"+
            (duel ? "1 gegen 1 ohne Spielstände." : "Sichern mit F5 und alle 15 Min. automatisch.") :
        Offer.Mission is { } m ? $"{m.Task(side)} Zeitlimit {m.Limit} s." :
        SelectedMode==DuelMode.Front ? "Halte den markierten Graben länger als der Gegner. Gewinne zwei Runden." :
        SelectedMode==DuelMode.Trenches ? $"Besetze die Gräben und sammle als Erster {Battle.VictoryScore} Punkte." :
        "Zerstöre das gegnerische Hauptquartier und schütze dein eigenes.";

    private void ToggleDuel()
    {
        if (duel) SetMode(2);
        else ChooseDuel(location);
        ShowPage(Page.Setup);
    }

    private MenuPage MapMenu()
    {
        var settings=new List<MenuItem>();
        void Add(string name,string value,Action<int>? change,string tip="")
        {
            int index=settings.Count;
            void Update(int delta)
            {
                change!(delta);
                Refresh();
                ShowPage(Page.Setup,index);
            }
            settings.Add(new(name,Note:value,Change:change==null ? null : Update,Tip:tip));
        }
        if (practice)
        {
            int count=PracticeCount;
            if (count>1)
                Add(Map.IsWinter || Map.IsNimy ? "Aufstellung" : "Variante",practiceSetups[practiceSetup].Text,
                    d=>practiceSetup=Step(practiceSetup,d,count));
        }
        else if (duel)
        {
            var choices=DuelSettings.Modes(location);
            Add("Spielart",GameType(duelMode),choices.Length==1 ? null :
                d=>duelMode=choices[Step(choices.IndexOf(duelMode),d,choices.Length)]);
        }
        else if (campaign && Map.IsWinter)
        {
            Add("Mission",Stage.Name,Unlocked==0 ? null : d=>missionIndex=Step(missionIndex,d,Unlocked+1),
                Unlocked==0 ? "Ein Sieg öffnet die nächste Mission." : "Freigeschaltete Mission wählen");
        }
        else if (!campaign && (Map.IsVerdun || Map.IsNimy)) Add("Spielart",GameType(SelectedMode),null);
        else if (!campaign)
        {
            int[] modes=Map.IsWinter ? [1,3] : [0,1,3];
            int selected=Array.IndexOf(modes,moving ? 3 : trenches ? 1 : 0);
            Add("Spielart",GameType(SelectedMode),d=>SetMode(modes[Step(selected,d,modes.Length)]));
        }
        Add(practice ? "Startseite" : "Seite",sides[(int)side].Text,_=>side=side==Side.Blue ? Side.Gold : Side.Blue);
        if (ContestSetup || !practice && !duel)
        {
            bool optional=campaign && Stage.OptionalOpponent;
            int selected=optional && unopposed ? levels.Length : (int)difficulty;
            Add("Gegner",selected==levels.Length ? "Ohne Gegner" : difficulty.ToString(),d=>
            {
                int next=Step(selected,d,levels.Length+(optional ? 1 : 0));
                if (optional) unopposed=next==levels.Length;
                if (next<levels.Length) difficulty=(Difficulty)next;
            },ContestSetup ? PracticeDescription : optional ? "Ein Trupp bewacht den Weg. Zum Üben kannst du ohne Gegner spielen." :
                "Der Gegner reagiert auf sichtbare Vorstöße und umkämpfte Ziele.");
        }
        Add("Autonomie",defaultAutonomy.Title(),d=>defaultAutonomy=(Autonomy)Step((int)defaultAutonomy,d,autonomy.Length),
            autonomy[(int)defaultAutonomy].TooltipText);

        // The winter artwork has room for the rules button in the footer.
        var shortcuts=new List<MenuItem>();
        if (!Map.IsNimy) (Map.IsWinter ? shortcuts : settings).Add(RulesItem(MatchRules));
        if (practice || duel) shortcuts.Add(new(duel ? "Üben" : "1 gegen 1",ToggleDuel));
        string launch=duel ? "Netzwerk" : campaign ? "Mission starten" : practice ? "Übung starten" : "Partie starten";
        string order=Drill>=0 || practice && Map.IsNimy ? PracticeDescription :
            practice ? "Du führst beide Seiten. F3 wechselt die Seite, R startet die Übung neu." :
            campaign ? Stage.Task(side)+(Stage.Limit>0 && Stage.Id!=Chapter.LaBoisselle ? $" Zeitlimit {Stage.Limit} s." : "") :
            MatchOrder;
        string tip=campaign && !Map.IsWinter ? MissionTip(Stage,order) : order;
        MenuItem startItem=new(launch,Start,Tip:tip);
        var back=new MenuItem(campaign ? campaignSet==CampaignSet.Winter ? "‹ Kampagnen" : "‹ Missionen" : "‹ Kartenwahl",BackToMenu);
        MenuItem[] Footer(string details) => [back,new(details,Overview,Tip:tip),..shortcuts,HomeItem];
        if (Map.IsWinter && !duel && !campaign && !practice)
            return new(Motif.Karpaten,settings.ToArray(),Footer("Gefechtsvariante   ·   Details"),
                "1915",Start:startItem,Army:side);
        if (Map.IsWinter && Drill>=0)
            return new(Motif.Karpaten,settings.ToArray(),Footer("Fiktive Übung   ·   Details"),
                "1915",Start:startItem,Army:side);
        if (Map.IsWinter)
        {
            var mission=duel ? Offer.Mission! : practice ? CampaignMission.Winter[practiceSetup] : Stage;
            string date=mission.WinterDate;
            string status=duel ? "1 gegen 1" : practice ? "Freie Übung" : $"Mission {missionIndex+1} von {Missions.Count} · {stars[missionIndex]}/3 Sterne";
            return new(Motif.Karpaten,settings.ToArray(),Footer($"{date}  ·  {status}  ·  Details"),
                mission.Id==Chapter.Withdrawal ? "FEB." : "JAN.",Start:startItem,Army:side);
        }
        if (Map.IsNimy)
        {
            string label=campaign ? $"MONS · {missionIndex+1}/{Missions.Count}" :
                practice ? "FREIE ÜBUNG" : duel ? "1 GEGEN 1" : "GEFECHT";
            return new(Motif.Nimy,settings.ToArray(),Footer("Details"),campaign ? Stage.Name : Map.Name,Map.Date,
                label,Map.Unit(side),order,startItem,Army:side,History:campaign ? Stage.History : "");
        }
        string series=practice ? "FREIE ÜBUNG" : campaign ? $"DIE SOMME · {missionIndex+1}/{Missions.Count}" :
            duel ? "1 GEGEN 1" : Map.IsVerdun ? "DIE MAAS" : "AN DER SOMME";
        return new(Artwork(campaign ? Map : Practice.Maps[location]),settings.ToArray(),Footer("Details"),
            Map.Name,Map.Date,series,Map.Unit(side),order,startItem,Army:side,History:campaign ? Stage.History : "");
    }

    private MenuPage OptionsMenu()
    {
        MenuItem Option(int index,string name,string value,Action<int> change,string tip="")
        {
            return new(name,Note:value,Change:d=>{ change(d); ShowPage(Page.Options,index); },Tip:tip);
        }
        void ApplySize()
        {
            resolution.Select(pendingSize);
            resolution.EmitSignal(OptionButton.SignalName.ItemSelected,pendingSize);
        }
        void Rate(int d)
        {
            frameRate.Select(Step(frameRate.Selected,d,frameRate.ItemCount));
            frameRate.EmitSignal(OptionButton.SignalName.ItemSelected,frameRate.Selected);
        }
        var device=policyMenu.DeviceMenu;
        return new(Motif.Meldeblock,[
            Option(0,"Anzeige",resolution.GetItemText(pendingSize),d=>pendingSize=Step(pendingSize,d,resolution.ItemCount)),
            Option(1,"Bildrate",frameRate.Text,Rate,frameRate.TooltipText),
            Option(2,"Kamerabeben",cameraShake ? "Ein" : "Aus",_=>{ cameraShake=!cameraShake; SaveDisplay(); },
                "Ein kurzer Stoß bei nahen Einschlägen von Feld- und schwerer Artillerie."),
            Option(3,"Gelernte KI",policy.Enabled ? "Ein" : "Aus",_=>policyMenu.Set(!policy.Enabled,policy.Preference),PolicyControls.Hint),
            Option(4,"Gerät",device.Text,d=>policyMenu.Set(policy.Enabled,(Device)Step(device.Selected,d,device.ItemCount)),device.TooltipText)
        ],[BackItem,new("Lizenzen",ShowLicenses)],"Optionen",policyMenu.Status.Text,
            Start:new("Fenstergröße übernehmen",ApplySize));
    }
}
