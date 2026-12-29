using Godot;
using Redoubt;

// Use the same public terrain and observed damage for debris, footfalls and sound.
// A fresh shell hole cannot retroactively turn its own impact into a splash.
internal enum GroundKind { Earth, Chalk, Mud, Boards, Brick, Snow, Water }

internal static class GroundEffects
{
    internal static GroundKind At(BattleView seen,Cell cell,bool walking=false)
    {
        char tile=seen.Map.Terrain(cell);
        if (tile=='W') return GroundKind.Water;
        if (tile=='b') return seen.Board.Open(cell) ? GroundKind.Boards : GroundKind.Water;
        if (tile=='g') return GroundKind.Boards;
        if (tile is '#' or 'r' or 'f' || seen.Ruin(cell) || seen.Houses.ContainsKey(cell)) return GroundKind.Brick;
        if (seen.Board.Trenches.Contains(cell) && (!walking || !seen.Breaches.Contains(cell)))
            return GroundKind.Boards;
        if (seen.Map.IsWinter) return GroundKind.Snow;
        if (tile=='w' || tile=='O' && Landscape.WetBowl(seen.Map,cell)) return GroundKind.Water;
        if (tile is 'v' or 'O' || seen.Weather==Conditions.Rain || walking && seen.Crater(cell))
            return GroundKind.Mud;
        return !walking && seen.Map.Landscape.ChalkExposure>=.8f ? GroundKind.Chalk : GroundKind.Earth;
    }

    private static readonly Color[] Palette=System.Array.ConvertAll(System.Enum.GetValues<GroundKind>(),Tint);
    internal static Color Dust(GroundKind ground) => Palette[(int)ground];
    private static Color Tint(GroundKind ground) => ground switch
    {
        GroundKind.Chalk => new("d1bc99"),
        GroundKind.Brick => new("ae5741"),
        GroundKind.Water => new("9aaab0"),
        GroundKind.Snow => new("d9e7f2"),
        GroundKind.Boards => new("956943"),
        GroundKind.Mud => new("48362a"),
        _ => new("70523a")
    };
}
