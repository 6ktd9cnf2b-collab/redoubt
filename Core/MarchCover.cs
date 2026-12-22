namespace Redoubt;

public sealed partial class Battle
{
    // Do not change the order or reserve a second destination. A sheltered
    // step must lead straight back to the first or second route cell.
    private MovePlan? CoveredStep(Piece unit,Cell goal,Cell[] path,HashSet<Cell> occupied)
    {
        if (path.Length<2 || unit.Garrisoned || unit.WaitFor!=null || unit.Entering ||
            !(Walk(unit) || unit.Assignment is MarchOrder or { Kind:OrderKind.Capture or OrderKind.Attack }) ||
            unit.Kind.SupportRole() || unit.Carrier || Shelter(path[0]) || Shelter(unit.Cell)) return null;

        var threat=pieces.Values.Where(p=>p.Side!=unit.Side && (p.Kind.Captures() || p.Kind==Kind.Nest) &&
            p.Ready(Tick) && (p.Threatens(unit.Cell) || p.Threatens(path[0])) && Spots(unit,p))
            .MinBy(p=>DistanceSquared(unit.Cell,p.Cell));
        if (threat==null) return null;
        bool Protected(Cell c) => board.Trenches.Contains(c) ? !breaches.Contains(c) && !c.Within(threat.Cell,2) :
            Shelter(c) || BehindTree(c,threat.Cell) ||
            pieces.Values.Any(p=>p.Side==unit.Side && p.Kind==Kind.Sandbags && p.Ready(Tick) && c.Within(p.Cell,2));
        if (Protected(path[0]) || Protected(unit.Cell)) return null;
        var reserved=Reserved(unit);
        // A badly depleted squad can break sight to reach safety.
        bool keepFire=unit.Health*2>unit.Stats.Health && CanEngage(unit,threat);
        int direct=TravelTicks(unit.Cell,path[0])+TravelTicks(path[0],path[1]);
        Cell? choice=null;
        int best=direct+2*TicksPerSecond;
        foreach (var c in board.PassingPlaces(unit.Cell,occupied,breaches)
            .Concat(Board.Cardinal(unit.Cell).Where(c=>houses.GetValueOrDefault(c)>0 && !occupied.Contains(c))))
        {
            if (c==goal || reserved.Contains(c) || DistanceSquared(c,goal)>=DistanceSquared(unit.Cell,goal) ||
                !Protected(c) || incoming.Any(s=>s.Impact.Contains(c)) ||
                keepFire && !CanEngage(unit with { Cell=c },threat)) continue;
            bool Joins(Cell at) => board.Adjacent(c,at) && board.CornerClear(c,at,occupied);
            int cost=TravelTicks(unit.Cell,c);
            if (Joins(path[1])) cost+=TravelTicks(c,path[1]);
            else if (Joins(path[0])) cost+=TravelTicks(c,path[0])+TravelTicks(path[0],path[1]);
            else continue;
            if (cost>=best) continue;
            best=cost;
            choice=c;
        }
        return choice is Cell step ? new(unit,[step],houses.GetValueOrDefault(step)>0) : null;
    }

    private bool DefendingCover(Piece unit) => unit.HoldingCover && unit.Stats.Power>0 &&
        pieces.Values.Any(p=>p.Side!=unit.Side && p.Stats.Power>0 && CanEngage(unit,p) && Spots(unit,p));
}
