namespace Redoubt;

// Fictional exercises on the original terrain. Keep the historical missions,
// duel identifiers and campaign save keys separate from these layouts.
public sealed class FieldExercises
{
    public Scenario Site { get; }
    public string Key { get; }
    public Scenario Sections { get; }
    public Scenario Hollow { get; }
    public Scenario Connection { get; }
    public Scenario Attack { get; }
    public Scenario Defence { get; }
    public CampaignMission Contest { get; }

    private FieldExercises(Scenario site,string key,Scenario sections,Cell post,Cell link)
    {
        Site=site;
        Key=key;
        Sections=sections;
        Hollow=site.IsSerre ? Somme.SerreHollow : sections.WithHollow(post);
        Connection=site.IsSerre ? Somme.SerreConnection : sections.WithConnection(link);
        Attack=site.IsSerre ? SerreJournal.Approach : sections.JournalMap(false);
        Defence=site.IsSerre ? SerreJournal.Front : sections.JournalMap(true);
        Contest=CampaignMission.All.Single(m=>m.Id==Chapter.Serre) with { Map=sections, Training=true };
    }

    private static (int,int[]) Line(int x,int y) => (y-3,Enumerable.Repeat(x,7).ToArray());

    public static IReadOnlyList<FieldExercises> All { get; } =
    [
        new(Somme.Beaumont,"beaumont",Somme.TrenchMaps[0],new(25,16),new(43,18)),
        new(Somme.Pozieres,"pozieres",Somme.TrenchMaps[1],new(22,10),new(32,11)),
        new(Somme.LaBoisselle,"la-boisselle",Somme.LaBoisselle.WithObjectives(
            Line(38,9),Line(30,18),Line(38,30)),new(27,19),new(32,13)),
        new(Somme.Longueval,"longueval",Somme.Longueval.WithObjectives(
            Line(38,6),(11,[40,40,41,40,40,40,40]),Line(38,32)),new(19,19),new(31,7)),
        new(Somme.Serre,"serre",Somme.SerreSections,HollowRoute.Lookout,SupplyLine.Front),
        new(Uschok.Map,"uschok",Uschok.Map.WithObjectives(
            Line(37,6),Line(32,14),Line(38,28)),new(41,8),new(42,10))
    ];

    public static FieldExercises For(Scenario site) => All.Single(e=>e.Site==site);
}
