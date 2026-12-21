using Godot;
using Redoubt;
using Motif = TitleScreen.Motif;

public partial class Lobby
{
    private PozieresRules variants;
    private Button variantButton=null!;
    private bool OffersVariants => !book && !campaign && Drill<0 && Practice.Maps[location].IsPozieres;
    private PozieresRules MatchRules => !OffersVariants ? default : practice ? variants : variants with { Trial=false };
    private static readonly string[] shellLevels=["Aus","Gering","Mäßig","Heftig","Probe bei C"];
    private static readonly string[] weatherLevels=["Aus","Gering","Normal","Intensiv"];
    private static string Toggle(bool enabled) => enabled ? "Ein" : "Aus";
    private static string Summary(PozieresRules rules) =>
        $"Beschuss {shellLevels[rules.Trial ? 4 : (int)rules.Artillery]} · Wetter {weatherLevels[(int)rules.Weather]} · " +
        $"Häuser {Toggle(rules.Facilities)} · MG {Toggle(rules.Sectors)} · Wege {Toggle(rules.Passages)}";

    private MenuPage VariantMenu()
    {
        void Changed(int row,PozieresRules next)
        {
            variants=next;
            Refresh();
            ShowPage(Page.Variants,row);
        }
        int shell=MatchRules.Trial ? 4 : (int)variants.Artillery;
        return new(Motif.Pozieres,[
            new("Beschuss",Note:shellLevels[shell],Change:d=>
            {
                int level=Step(shell,d,practice ? 5 : 4);
                Changed(0,variants with { Artillery=(Intensity)(level%4),Trial=level==4 });
            },Tip:practice && shell==4 ? "Zwei Trupps vor C. Nach 20 s fällt eine Granate auf (36,27)." :
                "Zufälliger Artilleriebeschuss im Niemandsland. Beide Seiten sind ohne Vorwarnung gefährdet."),
            new("Wetter",Note:weatherLevels[(int)variants.Weather],
                Change:d=>Changed(1,variants with { Weather=(Intensity)Step((int)variants.Weather,d,4) }),
                Tip:"Wetterwechsel mit fünf Sekunden Vorwarnung. Nebel verkürzt die Sicht, Regen bremst im Freien."),
            new("Häuser",Note:Toggle(variants.Facilities),Change:_=>Changed(2,variants with { Facilities=!variants.Facilities }),
                Tip:"Beobachtungsposten, Munitionsdepot und Feldlazarett. Begrenzte Munition auch in der Übung."),
            new("MG-Sektoren",Note:Toggle(variants.Sectors),Change:_=>Changed(3,variants with { Sectors=!variants.Sectors }),
                Tip:"Nester decken 90° ab. Zwei Sekunden zum Schwenken. MG-Feuer hält Bodentrupps nieder."),
            new("Durchgänge",Note:Toggle(variants.Passages),Change:_=>Changed(4,variants with { Passages=!variants.Passages }),
                Tip:"Pioniere öffnen Draht, Gartenmauer und einen verschütteten Verbindungsgang.")
        ],[BackItem,HomeItem],"Pozières",Map.Date,"FREIE REGELN",Map.Unit(side),
            "Die Regeln lassen sich einzeln kombinieren. Die Kampagne bleibt unverändert.",
            new("Übernehmen",BackToMenu));
    }
}
