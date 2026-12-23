using Redoubt;
using static Redoubt.Motif;
using static Redoubt.GroundCover;

// A rendering fixture only. Kept out of Practice.Maps and all duel IDs.
internal static class LandscapeSample
{
    internal static Scenario Example(Scenery profile) => new("Hof","1916","Testfeld","Blau","Gold",
        ".A......................D.",
        ".A......................D.",
        ".............#............",
        "..H........L##.........Q..",
        "............p.............",
        "..........................",
        "........*.......*.........",
        ".A......................D.") { Landscape=profile };

    internal static readonly Scenery Sample=new(MapLight.Dawn,
    [
        Area("Weide",Pasture,4,0,9,4),
        Line("Rain",Margin,new(5,1),new(5,4)) with { Gaps=[new(5,2)] },
        Group("Obst",Tree,new(6,1),new(8,3))
    ]) { Sections=[Group("Ast",Snag,new Cell(18,3))] };

    internal static Scenery Showcase => Sample with
    {
        Items=[..Sample.Items,
            Area("Saat",GreenGrain,13,0,16,2), Area("Ernte",RipeGrain,17,0,21,2),
            Area("Furchen",Plough,18,4,22,6) with { Angle=.44f },
            Area("Obsthof",Orchard,2,5,6,7), Area("Hain",Grove,19,7,23,7),
            Line("Graben",Ditch,new(2,5),new(5,5)), Line("Weg",Lane,new(9,4),new(20,4)),
            Line("Hecke",Hedge,new(14,3),new(18,3)) with { Gaps=[new(17,3)] },
            Line("Zaun",Fence,new(6,5),new(11,5)) with { Gaps=[new(8,5)] }]
    };
}
