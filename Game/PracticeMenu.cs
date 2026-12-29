using Godot;
using Redoubt;
using System;

public partial class Lobby
{
    private int practiceSetup;
    private static readonly string[] Drills=["Feuerwalze","Mulde","Verbindung","B · adaptiv","B · fester Plan"];
    private FieldExercises Exercises => FieldExercises.For(Practice.Maps[location]);
    private int Layouts => Practice.Maps[location].IsWinter ? CampaignMission.Winter.Count :
        Practice.Variants(Practice.Maps[location]).Count;
    private int Drill => practice && !book ? practiceSetup-Layouts : -1;
    private bool RollingSetup => Drill==0;
    private bool AttackSetup => Drill==5 && Practice.Maps[location].IsSerre;
    private bool ContestSetup => Drill is 3 or 4 || AttackSetup;
    private int PracticeCount => Practice.Maps[location].IsVerdun ? 1 : Layouts+Drills.Length+(Practice.Maps[location].IsSerre ? 1 : 0);
    private Button duelBack=null!;
    private readonly Button[] practiceSetups = new Button[Math.Max(2,CampaignMission.Winter.Count)+Drills.Length];
    private readonly TextureButton[] thumbnails = new TextureButton[Practice.Maps.Count];
    private Scenario PracticeMap
    {
        get
        {
            var site=Practice.Maps[location];
            return Drill switch
            {
                5=>Battle.AttackGround, 1=>Exercises.Hollow, 2=>Exercises.Connection, >=0=>Exercises.Sections,
                _=>book || site.IsWinter || practiceSetup==0 ? site : Practice.Variants(site)[practiceSetup]
            };
        }
    }

    private string SetupName(int i) => i==Layouts+5 ? "Angriffsplan" : i>=Layouts ? Drills[i-Layouts] :
        Map.IsWinter ? CampaignMission.Winter[i].Name : i==0 ? "Grundkarte" : "Gräben";

    // Entering from a campaign or a trench battle keeps the selected terrain.
    private static (int Site,int Layout) PracticeSelection(Scenario map)
    {
        for (int i=0;i<Practice.Maps.Count;i++)
        {
            var layouts=Practice.Variants(Practice.Maps[i]);
            for (int j=0;j<layouts.Count;j++)
                if (layouts[j]==map)
                    return (i,j);
            if (!Practice.Maps[i].IsVerdun && FieldExercises.For(Practice.Maps[i]).Sections==map) return (i,0);
        }
        throw new InvalidOperationException($"Übungskarte fehlt für {map.Name}");
    }

    private void SelectPractice(Scenario map)
    {
        (location,practiceSetup)=PracticeSelection(map);
        if (map.IsWinter) practiceSetup=duel ? Offer.Mission!.Index : campaign ? Stage.Index : 0;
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
                Position=new(46+266*(i%2),174+108*(i/2)), Size=new(255,60),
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

    private bool UseTiles => !book && !campaign && (duel || practice || location>=Somme.Maps.Count);

    private void RefreshPractice()
    {
        bool tiles=UseTiles;
        duelBack.Visible=duel;
        foreach (var b in modes) b.Visible=!duel || b==exercise;
        modes[0].Text=!book && Map.IsVerdun ? "Zermürbung" : "HQ-Gefecht";
        policyMenu.Root.Visible=!duel && (book || !Map.IsWinter && !Map.IsVerdun && !Map.IsNimy);
        for (int i=0;i<places.Length;i++)
        {
            var place=places[i];
            thumbnails[i].Visible=tiles;
            place.Visible=tiles || !book && !campaign && i<Somme.Maps.Count;
            if (!place.Visible) continue;
            // The original Somme overview has pins for just the first two sites.
            if (tiles)
            {
                place.Position=thumbnails[i].Position+new Vector2(0,62);
                place.Size=new(255,40);
            }
            else
            {
                place.Position=i==0 ? new(138,269) : new(383,437);
                place.Size=new(i==0 ? 213 : 146,45);
            }
        }
        var choices=DuelSettings.Modes(location);
        int count=duel ? choices.Length : practice && !book ? PracticeCount : 0;
        for (int i=0;i<practiceSetups.Length;i++)
        {
            var button=practiceSetups[i];
            button.Visible=count>1 && i<count;
            if (!button.Visible) continue;
            button.Text=duel ? GameType(choices[i]) : SetupName(i);
            button.AddThemeFontSizeOverride("font_size",count>4 ? 14 : duel ? 15 : 17);
            int columns=count>4 ? 4 : count;
            int pitch=518/columns;
            button.Position=new(682+pitch*(i%columns),count>4 ? 480+34*(i/columns) : 502);
            button.Size=new(pitch-7,count>4 ? 31 : 45);
        }
        Highlight(practiceSetups,duel ? choices.IndexOf(duelMode) : practiceSetup);
    }

    private void PaintPractice()
    {
        panel.DrawRect(thumbnails[location].GetRect().Grow(1),accent,false,3);
        Label(duel ? "Direkte Verbindung   ·   Einladen oder beitreten" :
            !practice ? GameType(SelectedMode)+"   ·   Gegen den Computer" :
            ContestSetup ? "Gegen den Computer   ·   Ohne Kampagnenfortschritt" :
            "Beide Seiten führen   ·   Ohne Gegner, Zeitlimit und Wertung",46,625,16,ink);
    }

    private string PracticeDescription => Map.IsVerdun ?
        "Erkunde die sieben Stellungen. Wähle mit Tab die Wege für den Nachschub und wechsle mit F3 die Seite. Ohne Wertung und ohne Spielstände." :
        AttackSetup ?
        $"Zwei Züge und eine Batterie gegen den Computer ({difficulty}). Vergleiche Hang und Mulde, nimm B und halte den Graben 30 Sekunden." :
        ContestSetup ?
        $"Halte B 30 Sekunden gegen den Computer ({difficulty}). Drei Züge je Seite. Diese Übung verändert keine Kampagnensterne." :
        Map.IsHollow ?
        "Schicke einen Sanitäter über den offenen Hang oder durch die Mulde. Vergleiche Marschzeit und Sicht vom markierten Posten." :
        Map.IsConnection ?
        "Verstärke B sofort oder lass den Pionier einen Graben ausheben. Unterbrich die Verbindung und prüfe Lieferung und Meldungen." :
        RollingSetup ?
        "Fiktive Übung. Die Startseite greift B an. Plane die Feuerlinie und entscheide, wann der Zug die Deckung verlässt." :
        Map.IsWinter ? CampaignMission.Winter[practiceSetup].Id switch
    {
        Chapter.PassAttack => "Übe den Aufstieg über die Kehre oder den Waldkamm. Die Gebirgskanone folgt Straßen und Pfaden.",
        Chapter.Supply => "Führe drei Lasttrupps durch den Schnee. Wechsle die Seite, um die Sicht der russischen Sicherung zu prüfen.",
        Chapter.Withdrawal => "Bringe zwei erschöpfte Trupps ins Ungtal. Vergleiche die Erholung im Freien und im Schutz einer Hütte.",
        _ => throw new InvalidOperationException()
    } : Map.Introduction;

    private void PaintSetup()
    {
        if (practice) return;
        Label(duel ? "Spielart" : Map.IsWinter ? "Startaufstellung" : "Kartenvariante",682,491,18,light,true);
        if (!practiceSetups[0].Visible)
            Label(duel ? GameType(duelMode) : "Grundkarte   ·   Drei Züge je Seite",682,532,18,accent);
    }
}
