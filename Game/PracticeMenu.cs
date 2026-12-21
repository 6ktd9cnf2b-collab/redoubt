using Godot;
using Redoubt;
using System;

public partial class Lobby
{
    private int practiceSetup;
    private bool RollingSetup => practice && !book && Practice.Maps[location]==Somme.Serre && practiceSetup==2;
    private static readonly string[] SerreChoices=["Grundkarte","Gräben","Feuerwalze","Mulde","Verbindung"];
    private int PracticeCount => Map.IsWinter ? CampaignMission.Winter.Count :
        Practice.Maps[location]==Somme.Serre ? SerreChoices.Length : Practice.Variants(Map).Count;
    private Button duelBack=null!;
    private readonly Button[] practiceSetups = new Button[Math.Max(SerreChoices.Length,CampaignMission.Winter.Count)];
    private readonly TextureButton[] thumbnails = new TextureButton[Practice.Maps.Count];
    private Scenario PracticeMap
    {
        get
        {
            var site=Practice.Maps[location];
            if (site==Somme.Serre && practiceSetup>=2) return practiceSetup switch
            {
                2=>Somme.SerreSections, 3=>Somme.SerreHollow, _=>Somme.SerreConnection
            };
            return site.IsWinter || practiceSetup==0 ? site : Practice.Variants(site)[practiceSetup];
        }
    }

    // Entering from a campaign or a trench battle keeps the selected terrain.
    private static (int Site,int Layout) PracticeSelection(Scenario map)
    {
        for (int i=0;i<Practice.Maps.Count;i++)
        {
            var layouts=Practice.Variants(Practice.Maps[i]);
            for (int j=0;j<layouts.Count;j++)
                if (layouts[j]==map)
                    return (i,j);
        }
        throw new InvalidOperationException($"Übungskarte fehlt für {map.Name}");
    }

    private void SelectPractice(Scenario map)
    {
        (location,practiceSetup)=PracticeSelection(map);
        if (map.IsWinter) practiceSetup=duel ? Offer.Mission!.Index : Stage.Index;
    }

    private void SetupPractice()
    {
        duelBack=Choice("‹ Kartenwahl",46,646,356,()=>ShowPage(Page.Duel,location));
        for (int i=0;i<places.Length;i++)
        {
            int index=i;
            places[i]=Choice(Practice.Maps[i].Name,0,0,255,()=>Choose(index));
            var image=new TextureButton
            {
                TextureNormal=previews[i], IgnoreTextureSize=true, StretchMode=TextureButton.StretchModeEnum.Scale,
                Position=new(46+266*(i%2),180+150*(i/2)), Size=new(255,75),
                MouseDefaultCursorShape=CursorShape.PointingHand, FocusMode=FocusModeEnum.None
            };
            image.Pressed+=()=>{ Choose(index); places[index].GrabFocus(); };
            thumbnails[i]=image;
            panel.AddChild(image);
        }
        for (int i=0;i<practiceSetups.Length;i++)
        {
            int index=i;
            practiceSetups[i]=Choice("",682+172*i,502,164,()=>
            {
                if (duel) duelMode=DuelSettings.Modes(location)[index];
                else practiceSetup=index;
                Refresh();
            });
        }
    }

    private void RefreshPractice()
    {
        bool tiles=duel || practice && !book;
        duelBack.Visible=duel;
        foreach (var b in modes) b.Visible=!duel || b==exercise;
        policyMenu.Root.Visible=!duel && (book || !Map.IsWinter);
        for (int i=0;i<places.Length;i++)
        {
            var place=places[i];
            thumbnails[i].Visible=tiles;
            place.Visible=tiles || !book && !campaign && i<Somme.Maps.Count;
            if (!place.Visible) continue;
            // Practice and duels span both fronts. Solo games use the Somme pins.
            if (tiles)
            {
                place.Position=thumbnails[i].Position+new Vector2(0,77);
                place.Size=new(255,45);
            }
            else
            {
                place.Position=i==0 ? new(138,269) : new(383,437);
                place.Size=new(i==0 ? 213 : 146,45);
            }
        }
        var choices=DuelSettings.Modes(location);
        int count=duel ? choices.Length : !tiles ? 0 : PracticeCount;
        for (int i=0;i<practiceSetups.Length;i++)
        {
            var button=practiceSetups[i];
            button.Visible=count>1 && i<count;
            if (!button.Visible) continue;
            button.Text=duel ? GameType(choices[i]) : Map.IsWinter ? CampaignMission.Winter[i].Name :
                count==SerreChoices.Length ? SerreChoices[i] : i==0 ? "Grundkarte" : "Grabenabschnitte";
            button.AddThemeFontSizeOverride("font_size",count>3 ? 14 : duel ? 15 : 17);
            int pitch=count==2 ? 259 : count==3 ? 172 : 103;
            button.Position=new(682+pitch*i,502);
            button.Size=new(pitch-(count==2 ? 10 : count==3 ? 8 : 5),45);
        }
        Highlight(practiceSetups,duel ? choices.IndexOf(duelMode) : practiceSetup);
    }

    private void PaintPractice()
    {
        panel.DrawRect(new Rect2(0,0,610,638),paper);
        panel.DrawRect(thumbnails[location].GetRect().Grow(1),accent,false,3);
        Label(duel ? "Direkte Verbindung   ·   Einladen oder beitreten" :
            "Beide Seiten führen   ·   Ohne Gegner, Zeitlimit und Wertung",46,625,16,ink);
    }

    private string PracticeDescription => Map==Somme.SerreHollow ?
        "Schicke einen Sanitäter über den offenen Hang oder durch die Mulde. Vergleiche Marschzeit und Sicht vom markierten Posten." :
        Map==Somme.SerreConnection ?
        "Verstärke B sofort oder lass den Pionier einen Graben ausheben. Unterbrich die Verbindung und prüfe Lieferung und Meldungen." :
        RollingSetup ?
        "Freier Versuch bei Railway Hollow. Die Startseite greift B an. Plane die Feuerlinie und entscheide, wann der Zug die Deckung verlässt." :
        Map.IsWinter ? CampaignMission.Winter[practiceSetup].Id switch
    {
        Chapter.PassAttack => "Übe den Aufstieg über die Kehre oder den Waldkamm. Die Gebirgskanone folgt Straßen und Pfaden.",
        Chapter.Supply => "Führe drei Lasttrupps durch den Schnee. Wechsle die Seite, um die Sicht der russischen Sicherung zu prüfen.",
        Chapter.Withdrawal => "Bringe zwei erschöpfte Trupps ins Ungtal. Vergleiche die Erholung im Freien und im Schutz einer Hütte.",
        _ => throw new InvalidOperationException()
    } : Map.Introduction;

    private void PaintSetup()
    {
        Label(duel ? "Spielart" : Map.IsWinter ? "Startaufstellung" : "Kartenvariante",682,491,18,light,true);
        if (!practiceSetups[0].Visible)
            Label(duel ? GameType(duelMode) : "Grundkarte   ·   Drei Züge je Seite",682,532,18,accent);
    }
}
