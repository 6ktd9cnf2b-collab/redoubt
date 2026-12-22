namespace Redoubt;

// Both batteries use the actual landing cell. The gun's original footprint
// still determines structural damage, smoke and hits against protected troops.
internal readonly record struct ArtilleryEffect(int Damage,bool Suppresses)
{
    internal const int Radius=2;
    internal const int Duration=2*Battle.TicksPerSecond;

    private static int Ring(Cell at,Cell cell) =>
        Math.Max(Math.Abs(at.X-cell.X),Math.Abs(at.Y-cell.Y));

    internal static bool InRange(Cell at,Cell cell) => Ring(at,cell)<=Radius;

    internal static ArtilleryEffect Resolve(Explosion blast,Piece troop,bool covered,int baseDamage)
    {
        // Round up each fraction of maximum strength, including the corners.
        int hp=troop.Stats.Health;
        int exposed=Ring(blast.At,troop.Cell) switch
        {
            0 => (2*hp+2)/3,
            1 => (hp+2)/3,
            Radius => (hp+19)/20,
            _ => 0
        };
        if (!covered) return new(exposed,exposed>0);
        // Heavy guns can reach the outer ring even in cover. Never make
        // shelter more dangerous than standing in the open on that tile.
        return new(blast.Contains(troop.Cell) ? Math.Min(baseDamage,exposed) : 0,false);
    }
}

public sealed partial record Piece
{
    // Movement and fire resolve before impact. The following eight ticks
    // are affected, even if the player issues another order.
    internal int ArtilleryUntil { get; init; }
    public bool UnderArtilleryFire(int tick) => ArtilleryUntil>0 && tick<=ArtilleryUntil;
    internal int ArtilleryDelay(int tick) => UnderArtilleryFire(tick) ? 1 : 0;
}
