using static Redoubt.Motif;
using static Redoubt.GroundCover;

namespace Redoubt;

// See docs/Landkarten.md for evidence and intentional reconstructions.
// Properties avoid dependencies on the initialization order of the map catalogue.
internal static class Landscapes
{
    // The railway and the canal are kept clear all the way to the map edges.
    // Fields and gardens mark the different approaches. See docs/Mons-1914.md.
    internal static Scenery Nimy => new(MapLight.Village,
    [
        Area("Weide am Feldweg",Pasture,0,0,12,3),
        Area("Gepflügtes Stück",Plough,9,4,14,7) with { Angle=-.29f },
        Area("Westgehölz",Grove,0,4,8,14) with { Crown=Canopy.Spreading, Density=.83f },
        Area("Hain am Abhang",Grove,15,0,23,6) with { Crown=Canopy.Tall },
        Area("Oberfeld",RipeGrain,24,0,32,5) with { Angle=-.1f, Density=.91f },
        Area("Wiese am Nordweg",Pasture,19,10,23,15),
        Area("Vor der Schleuse",Grove,14,10,18,16) with { Crown=Canopy.Coppiced, Density=.69f },
        Area("Sandgrube",Chalk,24,10,30,15),
        Area("Gleishang",GreenGrain,31,9,35,16) with { Angle=1.48f },
        Area("Sommeracker",RipeGrain,40,0,53,4) with { Angle=.21f, Density=.88f },
        Area("Halt Nimy-Maisières",Plough,40,10,45,15) with { Angle=.15f },
        Area("Viehweide",Pasture,46,9,50,16),
        Area("Nordgärten",Orchard,51,9,58,14) with { Density=.73f },
        Area("Hinter der Chaussee",GreenGrain,67,0,75,7) with { Angle=-.12f, Density=.81f },
        Area("Gärten an der Fabrik",Orchard,63,8,67,13),
        Area("Obstwiese",Orchard,0,26,10,35),
        Area("Wiesen am Treidelpfad",Pasture,15,26,25,32),
        Area("Schlag am Südufer",Plough,16,35,22,39) with { Angle=-.22f },
        Area("Südgehölz",Grove,26,28,33,32) with { Crown=Canopy.Split, Density=.68f },
        Area("Stoppelacker",RipeGrain,0,38,14,45) with { Angle=-.16f, Density=.93f },
        Area("Baumreihe",Grove,23,36,32,41) with { Crown=Canopy.Tall, Density=.59f },
        Area("Schmaler Acker",GreenGrain,20,42,35,45) with { Angle=.19f },
        Area("Kleine Scholle",Plough,33,36,35,41) with { Angle=1.53f },
        Area("Bahnäcker",RipeGrain,40,39,45,45) with { Angle=1.35f },
        Area("Gasse",Orchard,49,26,56,32),
        Area("Hinterhöfe",Orchard,51,36,58,44) with { Density=.78f },
        Area("Ostgärten",Pasture,68,31,75,45),
        Line("Rain im Norden",Margin,new(41,5),new(53,5)) with { Density=.63f },
        Line("Grenze der Weide",Fence,new(6,3),new(13,3)),
        Line("Hinter der Grube",Hedge,new(25,9),new(30,9),new(30,16)) with { Scale=1.76f },
        Line("Am Dreieck",Hedge,new(32,0),new(32,6),new(35,6)) with { Scale=1.7f },
        Line("Schleusenwiese",Fence,new(8,10),new(8,15)),
        Line("Chausseehecke",Hedge,new(63,6),new(63,14)) with { Scale=1.57f },
        Line("Ackergrenze",Hedge,new(0,39),new(12,37)) with { Scale=1.81f },
        Line("Weide",Fence,new(15,27),new(15,31),new(21,31)),
        Line("Obsthecke",Hedge,new(27,42),new(34,42)) with { Scale=1.68f },
        Line("Gartenzaun",Fence,new(49,31),new(55,31)),
        Line("Weg am Ortsrand",Hedge,new(70,35),new(75,35)) with { Scale=1.68f },
        Group("Allee",Tree,new(58,1),new(58,4),new(58,9),new(58,14),new(62,2),new(62,5),new(62,11),
            new(58,27),new(58,29),new(58,36),new(58,40),new(58,44),new(62,27),new(62,30),new(62,36),
            new(62,40),new(62,44)) with { Scale=1.64f },
        Group("Dorfanger",Tree,new(44,27),new(45,28),new(46,27),new(50,32),new(53,32),new(56,32),
            new(70,35),new(73,35),new(49,40),new(48,39),new(54,41),new(53,40),new(65,35),new(65,36))
            with { Scale=1.63f },
        Group("Obstbäume",OrchardTree,new(4,27),new(6,34),new(72,26),new(69,30)),
        Label("Schleuse 6",9,18,3), Label("Nimy-Maisières",40,6),
        Label("Kanal",26,21,2), Label("Eisenbahnbrücke",38,19,3),
        Label("Drehbrücke",60,19,3), Label("Werkstätten",67,15),
        Label("Nimy",52,31,3), Label("Nach Mons",60,43,2)
    ]) { ChalkExposure=.17f };

    internal static Scenery Serre => new(MapLight.Dawn,
    [
        Area("Gehölz John",Grove,13,1,18,5) with { Crown=Canopy.Tall, Gaps=[new(18,1),new(17,5)] },
        Area("Gehölz Luke",Grove,13,10,18,14) with { Crown=Canopy.Spreading, Gaps=[new(16,10),new(16,11),new(14,14)] },
        Area("Gehölz Mark",Grove,14,20,20,24) with { Crown=Canopy.Split, Density=.56f, Gaps=[new(17,20),new(17,21),new(17,22)] },
        Area("Gehölz Matthew",Grove,15,29,21,33) with { Crown=Canopy.Coppiced, Gaps=[new(15,29),new(18,32),new(18,33)] },
        Area("Wiese",Pasture,0,9,7,23),
        Area("Hinterland",GreenGrain,0,24,6,34) with { Angle=.27f,Density=.68f },
        Area("Kreide",Chalk,52,4,60,29) with { Density=.49f },
        Area("Vorfeld",Scar,29,6,51,28) with { Density=.52f },
        Area("Acker",Plough,68,1,83,10) with { Angle=-.29f,Scale=1.28f },
        Area("Ostrand",RipeGrain,67,25,83,33) with { Angle=-.19f,Density=.57f },
        Line("Muldenweg",Lane,new(12,0),new(8,19),new(8,26),new(11,39)),
        Line("Rain",Margin,new(1,23),new(7,23)) with { Gaps=[new(4,23)] },
        Line("Südweg",Margin,new(27,38),new(53,36),new(81,35)) with { Density=.69f },
        Group("Randbäume",Tree,new(13,5),new(14,11),new(14,22),new(15,31)),
        Label("Railway Hollow",14,17,3), Label("John",16,3), Label("Luke",15,12),
        Label("Mark",17,22),Label("Matthew",17,31), Label("Nach Serre",74,15,2),
        Group("Fernsprecher",Telephone,new Cell(17,10)),
        Group("Beobachtung",Scope,new Cell(18,11)),
        Group("Munition",Niche,new(20,15),new(19,21),new(18,6))
    ])
    {
        ChalkExposure=.88f,
        Sections=[
            Line("Verbau B",Revetment,new(41,16),new(42,17),new(42,18),new(41,19),new(41,20),new(40,21),new(40,22)),
            Group("Vorrat B",Cases,new Cell(42,18)),
            Group("Nische B",Niche,new Cell(42,17))
        ],
        Connections=[
            Group("Verbindung B",Telephone,new Cell(36,19)),
            Group("Nischen",Niche,new(45,19),new(38,19))
        ]
    };

    internal static Scenery Beaumont => new(MapLight.Default,
    [
        Area("Weide West",Pasture,2,2,14,24) with { Density=.52f },
        Area("Schussfeld",Scar,19,7,48,23) with { Density=.51f },
        Area("Nordschulter",Chalk,57,1,65,13) with { Density=.52f },
        Area("Südschulter",Chalk,58,18,65,29) with { Density=.47f },
        Line("Nordsaum",Margin,new(73,2),new(68,8),new(69,13)) with { Density=.43f },
        Line("Südsaum",Margin,new(68,19),new(70,23),new(76,29)) with { Density=.36f },
        Group("Baumreste",Snag,new(23,17),new(30,3),new(37,9),new(48,27),new(32,29)),
        Label("Danger Tree",23,17,3), Label("St. John’s Road",11,12,2), Label("Y-Schlucht",68,16,3)
    ]) { ChalkExposure=.68f };

    internal static Scenery Pozieres => new(MapLight.Ridge,
    [
        Area("Gärten Nord",Orchard,14,3,27,10) with { Density=.65f },
        Area("Dorfanger",Pasture,17,19,25,26),
        Area("Höhenrücken",Chalk,55,9,65,24) with { Density=.56f },
        Area("Feld Nord",GreenGrain,45,0,57,4) with { Angle=-.44f,Density=.7f },
        Area("Feld Ost",Plough,54,25,68,31) with { Angle=-.45f },
        Line("Seitenweg Nord",Lane,new(37,4),new(37,13)),
        Line("Seitenweg Süd",Lane,new(45,10),new(45,31)),
        Line("Einfriedung",Fence,new(16,8),new(22,8)) with { Gaps=[new(19,8)] },
        Group("Rauch",Smoke,new(34,5),new(27,14),new(41,21)),
        Label("Pozières",37,17,3),Label("Nach Albert",15,19),Label("Nach Bapaume",60,5)
    ])
    {
        ChalkExposure=.94f,
        Sections=[
            Group("Gartenhöfe",Wall,new(34,20),new(15,4)),
            Group("Gartenbäume",OrchardTree,Somme.PozieresGardenTrees.ToArray()),
            Group("Vorfeld C",GroundCover.Impact,Somme.PozieresForefield.ToArray()),
            Line("Karrenweg",Cartway,new(45,15),new(45,31)),
            Line("Verbau C",Revetment,new(42,24),new(42,25),new(41,26),new(41,27),new(42,28),new(43,29),new(43,30)),
            Group("Einzelkiste",Cases,new Cell(41,26)),
            Group("Doppelkiste",Cases,new Cell(42,28)) with { Scale=2 },
            Group("Feldbeobachter",Scope,new Cell(43,29))
        ]
    };

    internal static Scenery Longueval => new(MapLight.Village,
    [
        Area("Dorfwiese",Pasture,3,3,13,17),
        Area("Gärten",Orchard,24,2,34,8) with { Density=.8f },
        Area("Waldrand",Grove,43,1,49,16) with { Density=.74f, Crown=Canopy.Spreading },
        Area("Unterholz",Grove,51,1,68,16),
        Area("Südsaum",Grove,45,21,67,34) with { Density=.78f, Crown=Canopy.Tall },
        Area("Dorfäcker",Plough,2,26,12,34) with { Angle=.32f },
        Line("Hauptschneise",Clearing,new(23,18),new(65,18)) with { Width=1.7f },
        Line("Nordschneise",Clearing,new(50,0),new(50,18)) with { Width=1.5f },
        Line("Ostschneise",Clearing,new(61,0),new(61,34)) with { Width=1.3f },
        Line("Grasstreifen",Margin,new(44,17),new(60,17)) with { Gaps=[new(50,17)] },
        Line("Gartenhecke",Hedge,new(25,6),new(32,6)) with { Gaps=[new(28,6),new(29,6)] },
        Line("Zaunreste",Fence,new(25,26),new(31,26)) with { Gaps=[new(27,26),new(30,26)] },
        Group("Randbäume",Tree,new(41,8),new(43,15),new(44,21),new(43,25)),
        Label("Longueval",25,14,3), Label("Delville Wood",56,9,3),
        Label("Princes Street",50,18,2), Label("Rotten Row",50,29)
    ]) { ChalkExposure=.60f };

    internal static Scenery Lochnagar => new(MapLight.Village,
    [
        Area("Ortsrand",Scar,18,1,57,11) with { Density=.74f },
        Area("Kreidewurf",Chalk,34,12,50,27) with { Density=.71f },
        Area("Sporn",Pasture,19,28,44,35) with { Density=.52f },
        Group("Bruchholz",Rubble,new(29,9),new(38,10),new(45,10),new(37,13),new(31,8),new(51,11)),
        Label("La Boisselle",34,6,3),Label("Lochnagar",42,20,3),Label("Sausage Valley",52,31,2)
    ]) { ChalkExposure=.94f };

    internal static Scenery Verdun => new(MapLight.Overcast,
    [
        Area("Feuergürtel",Scar,34,36,90,52) with { Density=.64f },
        Area("Waldreste",Grove,103,39,133,61) with { Density=.19f, Crown=Canopy.Shattered },
        Area("Kuppen",Chalk,56,25,77,34) with { Density=.46f },
        Area("Rückhang",Pasture,44,64,70,78) with { Density=.57f },
        Area("Fortvorfeld",Scar,135,40,162,55) with { Density=.58f },
        Group("Hochstümpfe",Snag,new(97,46),new(104,50),new(121,64),new(66,58),new(83,55)),
        Group("Dorftrümmer",Rubble,new(72,59),new(73,54),new(79,60),new(81,56)),
        Label("Froideterre",30,58,3),Label("Thiaumont",59,33,3),Label("Fleury",76,57,3),
        Label("Vaux-Chapitre",119,54,3),Label("Douaumont",95,5,3),
        Label("Vaux",151,51,3), Label("Souville",95,85,3)
    ]);

    internal static Scenery Uschok => new(MapLight.Winter,
    [
        Area("Kammwald",Grove,13,0,37,8) with { Density=.53f },
        Area("Leehang",Drift,26,12,40,21) with { Density=.95f },
        Area("Sattelschnee",Drift,41,9,54,15) with { Density=.76f },
        Area("Ostwald",Grove,53,19,71,32) with { Density=.61f },
        Line("Waldgrenze",Margin,new(9,11),new(21,9),new(29,10)) with { Density=.54f },
        Label("Ungtal",6,26,2),Label("Nach Sianki",65,16,2),Label("Kehre",22,24,3),
        Label("Sattel",44,16,3), Label("Waldkamm",27,7,3)
    ]);
}
