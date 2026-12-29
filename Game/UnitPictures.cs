using Godot;
using Redoubt;
using System;
using System.Linq;

// The atlas also distinguishes the Australian divisional crews at Pozières.
// The heavy battery represents British support on all five maps.
internal static class UnitPictures
{
    internal const int Tile = 128, Columns = 6, Padding = 8;
    private static readonly Kind[] Units =
        [Kind.Infantry,Kind.Sniper,Kind.Flame,Kind.Pioneer,Kind.Medic,
         Kind.Light,Kind.Field,Kind.Heavy,Kind.Nest,Kind.Biplane,Kind.Balloon];
    internal static readonly (Kind Kind, Flag Flag)[] Tiles =
    [
        ..Units.Select(k=>(k,Flag.UnionJack)),
        ..Units.Select(k=>(k,Flag.BlackWhiteRed)),
        ..Enum.GetValues<Flag>().Where(f=>f!=Flag.France).SelectMany(f=>new[] { (Kind.Barracks,f), (Kind.Factory,f), (Kind.Airfield,f) }),
        (Kind.Wire,Flag.UnionJack), (Kind.Sandbags,Flag.UnionJack),
        ..Enum.GetValues<Flag>().Where(f=>f!=Flag.France).Select(f=>(Kind.HQ,f)),
        (Kind.Nest,Flag.AustralianBlueEnsign),(Kind.Light,Flag.AustralianBlueEnsign),
        (Kind.Field,Flag.AustralianBlueEnsign),
        (Kind.Infantry,Flag.AustriaHungary),(Kind.Infantry,Flag.Russia),(Kind.Light,Flag.AustriaHungary),
        (Kind.Infantry,Flag.France),(Kind.Field,Flag.France),(Kind.HQ,Flag.France)
    ];
    // Both armies kept their flags, but changed their headgear after 1914.
    internal static readonly (Kind Kind, Flag Flag)[] NimyTiles =
    [
        (Kind.Infantry,Flag.UnionJack),(Kind.Pioneer,Flag.UnionJack),(Kind.Nest,Flag.UnionJack),
        (Kind.Infantry,Flag.BlackWhiteRed),(Kind.Pioneer,Flag.BlackWhiteRed),(Kind.Nest,Flag.BlackWhiteRed)
    ];

    internal static Vector2I Origin(int index) => new(index%Columns*Tile,index/Columns*Tile);
    internal static Rect2 Region(Kind kind,Flag flag,bool nimy=false)
    {
        if (flag==Flag.France && kind is not (Kind.HQ or Kind.Infantry or Kind.Field))
            flag=Flag.UnionJack;
        if (flag is Flag.AustriaHungary or Flag.Russia &&
            kind is not (Kind.HQ or Kind.Barracks or Kind.Factory or Kind.Airfield or Kind.Infantry) &&
            (kind!=Kind.Light || flag==Flag.Russia))
            flag=flag==Flag.Russia ? Flag.BlackWhiteRed : Flag.UnionJack;
        if (kind.Barrier() || flag==Flag.AustralianBlueEnsign && kind is not
            (Kind.HQ or Kind.Barracks or Kind.Factory or Kind.Airfield or Kind.Nest or Kind.Light or Kind.Field))
            flag=Flag.UnionJack;
        int index=Array.IndexOf(nimy ? NimyTiles : Tiles,(kind,flag));
        if (index<0) throw new ArgumentOutOfRangeException(nameof(kind),kind,"Einheitenbild fehlt");
        return new Rect2(Origin(index),Vector2.One*Tile).Grow(-Padding);
    }
}
