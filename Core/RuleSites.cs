namespace Redoubt;

// The public layout belongs to the terrain, including its exercise and
// campaign derivatives. Never choose a different site based on hidden units.
public sealed record RuleSites(Cell Lookout,Cell Depot,Cell Hospital,Cell Wire,Cell Wall,Cell Link,Cell Trial)
{
    internal static readonly RuleSites Beaumont=new(new(34,5),new(41,13),new(44,24),
        new(42,24),new(43,24),new(39,7),new(33,24));
    internal static readonly RuleSites Pozieres=new(new(33,6),new(39,16),new(41,22),
        new(39,22),new(40,22),new(29,9),new(36,27));
    internal static readonly RuleSites LaBoisselle=new(new(44,4),new(35,18),new(41,27),
        new(39,27),new(40,27),new(35,7),new(33,26));
    internal static readonly RuleSites Longueval=new(new(33,5),new(34,15),new(34,25),
        new(35,25),new(36,25),new(35,8),new(35,27));
    internal static readonly RuleSites Serre=new(new(41,6),new(46,11),new(40,29),
        new(38,29),new(39,29),new(39,10),new(43,26));
    internal static readonly RuleSites Uschok=new(new(41,12),new(55,18),new(20,22),
        new(34,23),new(35,23),new(39,6),new(35,26));
    internal static readonly RuleSites Verdun=new(new(69,52),new(82,54),new(70,61),
        new(80,59),new(81,59),new(68,43),new(65,54));

    public Cell Companion => Trial with { X=Trial.X+1 };
    internal Cell? OpenLink(IReadOnlyDictionary<Cell,Obstacle> obstacles) =>
        obstacles.ContainsKey(Link) ? null : Link;
}
