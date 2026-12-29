using Godot;
using Redoubt;
using Motif = TitleScreen.Motif;

public partial class Lobby
{
    private MatchOptions variants;
    private Button variantButton=null!;
    private Page variantsFrom=Page.Setup;
    private MatchOptions StandardRules => variants with { Trial=false };
    private bool AllowsTrial => practice && !book && Drill<0;
    private MatchOptions MatchRules => campaign && Stage.IsNimy ? default : AllowsTrial ? variants : StandardRules;
    private MenuItem RulesItem(MatchOptions rules) => new("Regeln",()=>ShowPage(Page.Variants),
        rules==default ? "Auswählen  →" : "Anpassen  →",Tip:Summary(rules));
    private static readonly string[] shellLevels=["Aus","Gering","Mäßig","Heftig","Extrem","Trommelfeuer"];
    private static readonly string[] weatherLevels=["Aus","Gering","Normal","Intensiv"];
    private static string ShellLabel(MatchOptions rules) => rules.Trial ? "Probeschuss" : shellLevels[(int)rules.Artillery];
    private static string Toggle(bool enabled) => enabled ? "Ein" : "Aus";
    private static string Summary(MatchOptions rules) =>
        $"Beschuss {ShellLabel(rules)} · Wetter {weatherLevels[(int)rules.Weather]} · " +
        $"Häuser {Toggle(rules.Facilities)} · MG {Toggle(rules.Sectors)} · Wege {Toggle(rules.Passages)}";

    private MenuPage VariantMenu()
    {
        void Changed(int row,MatchOptions next)
        {
            variants=next;
            Refresh();
            ShowPage(Page.Variants,row);
        }
        var map=variantsFrom switch
        {
            Page.Journal=>JournalExercises.Attack,
            Page.Intro=>Somme.Beaumont,
            _ when book=>SelectedLesson.Map,
            _ when campaign=>Stage.Map,
            _=>Practice.Maps[location]
        };
        bool trial=AllowsTrial && variantsFrom is Page.Setup or Page.Overview;
        var sites=map.Sites;
        string support=map.FixedRoster ?
            "\nFehlende Sanitäter, MG-Nester oder Pioniere kommen je nach Regel am HQ dazu." : "";
        var rules=trial ? variants : StandardRules;
        int shell=rules.Trial ? shellLevels.Length : (int)rules.Artillery;
        string interval=rules.FixedShellIntervalSeconds switch
        {
            0=>"", null=>" · alle 0,5–1 s", int seconds=>$" · alle {seconds} s"
        };
        return new(map.IsWinter ? Motif.Meldeblock : Artwork(map),[
            new("Beschuss",Note:ShellLabel(rules)+interval,Change:d=>
            {
                int level=Step(shell,d,shellLevels.Length+(trial ? 1 : 0));
                bool probe=level==shellLevels.Length;
                Changed(0,variants with { Artillery=probe ? Intensity.Off : (Intensity)level,Trial=probe });
            },Tip:rules.Trial ? $"Zwei Trupps bei {sites.Trial}. Nach 20 s fällt dort eine Granate." :
                map.IsWinter ? "Zufälliger Beschuss im mittleren Drittel des Passes. Beide Seiten sind gefährdet." :
                "Zufälliger Artilleriebeschuss im Niemandsland. Beide Seiten sind ohne Vorwarnung gefährdet."),
            new("Wetter",Note:weatherLevels[(int)variants.Weather],
                Change:d=>Changed(1,variants with { Weather=(Intensity)Step((int)variants.Weather,d,weatherLevels.Length) }),
                Tip:"Wetterwechsel mit fünf Sekunden Vorwarnung. Nebel verkürzt die Sicht, Regen bremst im Freien."),
            new("Häuser",Note:Toggle(variants.Facilities),Change:_=>Changed(2,variants with { Facilities=!variants.Facilities }),
                Tip:$"Beobachtungsposten {sites.Lookout}, Munitionsdepot {sites.Depot} und Feldlazarett {sites.Hospital}.\nBegrenzte Munition auch in der Übung."+support),
            new("MG-Sektoren",Note:Toggle(variants.Sectors),Change:_=>Changed(3,variants with { Sectors=!variants.Sectors }),
                Tip:"Nester decken 90° ab. Zwei Sekunden zum Schwenken. MG-Feuer hält Bodentrupps nieder."+support),
            new("Durchgänge",Note:Toggle(variants.Passages),Change:_=>Changed(4,variants with { Passages=!variants.Passages }),
                Tip:$"Pioniere öffnen Draht {sites.Wire}, Gartenmauer {sites.Wall} und Verbindungsgang {sites.Link}."+support)
        ],[BackItem,HomeItem],map.IsWinter ? "Regeln · Uschok-Pass" : map.Name,map.Date,"FREIE REGELN",map.Unit(side),
            "Die Auswahl gilt bis zur nächsten Änderung für alle Karten und Spielweisen.",
            new("Übernehmen",BackToMenu),Army:map.IsWinter ? Redoubt.Side.Blue : side);
    }
}
