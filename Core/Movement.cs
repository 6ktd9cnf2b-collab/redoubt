namespace Redoubt;

public sealed partial class Battle
{
    // At the edge of sight a detour back to the last ladder can hide
    // the blocker and send the column straight back on the next step.
    // Approach along the trench, stopping short of the first opponent.
    private static Cell[]? TrenchRoute(BattleView view,Piece unit,Cell goal,HashSet<Cell> obstacles,
        IReadOnlySet<Cell> corners,Func<Cell,bool>? limit,bool enteringTrench=false)
    {
        var board=view.Board;
        bool inTrench=board.Trenches.Contains(unit.Cell);
        var sites=obstacles;
        HashSet<Cell>? enemies=null;
        if (limit==null && unit.Kind.Captures() && !unit.Carrier)
        {
            foreach (var other in view.Contacts)
                if (other.Kind.GroundTroop() && !other.Garrisoned)
                    (enemies??=[]).Add(other.Cell);
            if (enemies!=null)
            {
                sites=new HashSet<Cell>(obstacles);
                sites.ExceptWith(enemies);
            }
        }
        Cell[]? Route(HashSet<Cell> blocked) => board.Route(unit.Cell,goal,blocked,view.Breaches,
            leaveHouse:unit.Garrisoned,allowed:limit,firstStep:corners);
        var direct=Route(sites);
        if (direct==null) return null;
        int contact=enemies==null ? -1 : Array.FindIndex(direct,enemies.Contains);
        if (contact>=0)
        {
            // Once in range, prefer a short passage beside the defender.
            // Stepping out of the trench and back in costs two extra steps.
            if (unit.Stats.Reaches(unit.Cell,direct[contact]) && !enemies!.Contains(goal) &&
                Route(obstacles) is { } around && around.Length<=direct.Length+2)
                return around;
            return inTrench || board.Trenches.Contains(goal) || board.Trenches.Contains(direct[contact])
                ? direct[..contact] : null;
        }
        // Keep ordinary spacing in the open. A manned ladder on this
        // route must stay passable even when the guide has left the trench.
        return inTrench || enteringTrench || direct.Any(c=>board.Trenches.Contains(c) && corners.Contains(c))
            ? direct : null;
    }

    private void Move()
    {
        ContinuePassages();
        BattleView? blue=null, gold=null;
        BattleView View(Side side) => side==Side.Blue ? blue ??= Observe(side) : gold ??= Observe(side);
        var occupied = pieces.Values.Where(p => p.Kind != Kind.Biplane).OccupiedCells();
        var hidden = pieces.Values.Where(p=>p.Concealed).ToArray();
        var plans = new List<MovePlan>();
        // Decide who is staying on the same snapshot for the entire column.
        // A shot during a step is not sufficient to predict a stop.
        foreach (var unit in pieces.Values)
        {
            if (!unit.Kind.GroundTroop()) continue;
            bool fighting=false, passing=unit.PassingContact;
            if ((unit.Target ?? unit.Station) is not Cell next || next==unit.Cell || unit.WindowOrder)
                passing=false;
            else if (unit.MoveAt<=Tick && unit.Response==null)
                fighting=FightOnMarch(unit,next,out passing);
            if (unit.FightingOnMarch!=fighting || unit.PassingContact!=passing)
                pieces[unit.Id]=unit with { FightingOnMarch=fighting, PassingContact=passing };
        }
        foreach (int id in pieces.Keys.ToArray())
        {
            var piece = pieces[id];
            if (!piece.Kind.Mobile() || !piece.Ready(Tick) || piece.MoveAt > Tick || piece.FightingOnMarch)
                continue;
            if (piece.Kind.Artillery())
            {
                PlanGun(piece,occupied,plans);
                continue;
            }
            if (piece.Flight != null)
            {
                Fly(piece);
                continue;
            }
            if (piece.Response is { } response)
            {
                PlanCover(piece,response,occupied,plans);
                continue;
            }
            if (piece.Target is not Cell goal)
            {
                if (piece.Station is Cell station && station!=piece.Cell &&
                    (Available(piece) || piece.PatientOrder!=null || piece.Treating!=null && piece.Withdrawing))
                {
                    var view = View(piece.Side);
                    if (FormationRoute(view,piece,station) is {Length:>0} march)
                        plans.Add(new(piece,march,march[0]==station && view.StandingHouse(station)));
                    else
                        pieces[id]=piece with { Waiting=true };
                }
                continue;
            }
            if (piece.Assignment?.Kind==OrderKind.Retreat && RetreatDanger(piece,piece.Cell) &&
                LeaveImpact(piece,goal,occupied,View(piece.Side)) is Cell escape)
            {
                plans.Add(new(piece,[escape]));
                continue;
            }
            if (piece.Waiting && piece.Assignment is RetreatToPost) continue;
            // Reaching weapon range behind a ridge or smoke is not enough.
            if (piece.Assignment is PlatoonAttack attack && piece.Stats.Reaches(piece.Cell,goal))
            {
                var view=View(piece.Side);
                var enemy=view.Contacts.FirstOrDefault(p=>p.Id==attack.Enemy);
                if (enemy==null) continue;
                if (!ClearSight(piece,enemy))
                {
                    if (PlatoonSees(piece,enemy,view) && FiringRoute(piece,enemy,view) is {Length:>0} approach)
                        plans.Add(new(piece,approach));
                    continue;
                }
            }
            // An in-range attack from cover must never become a move order
            // when the opponent leaves the cell or is removed.
            if (piece.WindowOrder)
            {
                if (!pieces.Values.Any(p => p.Side != piece.Side && p.Occupies(goal) && !p.Concealed))
                    pieces[id] = piece with { Target = null, WindowOrder = false };
                continue;
            }
            if (piece.RepairOrder is int order)
            {
                if (!pieces.TryGetValue(order, out var site) || !site.Damaged(Tick))
                {
                    pieces[piece.Id] = piece with { Target = null, RepairOrder = null, Repairing = null };
                    continue;
                }
                if (piece.Cell.Within(goal, PioneerRadius))
                    continue;
            }
            bool houseGoal = houses.GetValueOrDefault(goal) > 0;
            var occupant = occupied.Contains(goal) ? pieces.Values.FirstOrDefault(p=>p.Id!=id &&
                p.Kind!=Kind.Biplane && p.Occupies(goal) && (p.Side==piece.Side || !p.Concealed)) : null;
            if (piece.Entering && !houseGoal || (piece.Entering || piece.Assignment is AmbushOrder) &&
                occupant!=null && (occupant.Side==piece.Side ? !Leaving(occupant) : Spots(piece,occupant)))
            {
                // A race for the site may be lost after the order was accepted.
                pieces[piece.Id] = piece with { Target = null, Entering = false,
                    Assignment = piece.Assignment is AmbushOrder ? new Assignment(OrderKind.Hold) : piece.Assignment };
                continue;
            }
            if (piece.Assignment is TrenchOrder assault)
            {
                if (goal==piece.Cell)
                {
                    pieces[id] = piece with { Target = null, Assignment = null };
                    continue;
                }
                if (occupant!=null && occupant.Side==piece.Side && occupant.Kind.GroundTroop() && !Leaving(occupant))
                {
                    bool inside = assault.Section.Contains(piece.Cell);
                    var nextGoal = inside ? null : AssaultPlace(piece,assault.Section,FixedSites(View(piece.Side)));
                    // A passing squad can displace a guard onto the last
                    // reserved slot. Let the column make room before giving up.
                    if (inside || nextGoal!=null || !CanYield(board,piece,occupant,Tick))
                    {
                        pieces[id] = piece with { Target = nextGoal, Assignment = nextGoal==null ? null : assault };
                        continue;
                    }
                }
            }
            var opponent = occupant?.Side==piece.Side ? null : occupant;
            bool enemyHQ = opponent?.Kind==Kind.HQ;
            bool enemyGoal = piece.Assignment?.Kind==OrderKind.Attack || opponent!=null &&
                (!ClearLineRequired || Spots(piece,opponent));
            bool close = opponent!=null && ApproachForMelee(piece,opponent);
            // A direct move can also approach a stationary ally diagonally.
            // A platoon station or an explicit waiting place still needs its own field.
            bool beside=piece.Cell.Within(goal,1) || !LegacyMovement && occupant?.Side==piece.Side &&
                Walk(piece) && board.Adjacent(piece.Cell,goal);
            if (goal == piece.Cell || piece.Assignment is not MarchOrder and not AmbushOrder && piece.Assignment?.Kind != OrderKind.Retreat &&
                occupied.Contains(goal) && !enemyGoal && beside && piece.WaitFor==null &&
                !(occupant!=null && CanPass(board,piece,occupant,Tick,share:false)))
            {
                pieces[piece.Id] = piece with { Target = null };
                continue;
            }
            if (!piece.Entering && (close ? board.Adjacent(piece.Cell,goal) :
                enemyHQ ? Map.Headquarters(piece.Side.Other()).Within(piece.Cell,piece.Stats.Range) :
                (enemyGoal || houseGoal) && piece.Cell.Within(goal, piece.Stats.Range)))
                continue;
            int reach = (enemyHQ || houseGoal) && !piece.Entering ? piece.Stats.Range : piece.RepairOrder != null ? PioneerRadius : 0;
            var limit = piece.Automatic?.RouteLimit(View(piece.Side),piece);
            // A route must not bend around an unseen ambush. The actual
            // step below still checks physical occupancy and blocked corners.
            bool bySight=ClearLineRequired || Options.Passages;
            var known=bySight ? TravelObstacles(View(piece.Side),piece) :
                TravelObstacles(board,piece,Tick,pieces.Values);
            // Try another approach before giving up a reserved trench seat.
            if (piece.Assignment is RetreatToPost && queue.TryGetValue(id,out var delay) &&
                Tick-delay.Since>=TicksPerSecond && delay.Next!=goal)
                known.Add(delay.Next);
            var corners=Map.GroundSight ? Blocked(piece,View(piece.Side)) :
                hidden.Length==0 ? occupied : new HashSet<Cell>(occupied);
            foreach (var guard in hidden)
                if (guard.Side!=piece.Side) corners.Remove(guard.Cell);
            // In a platoon attack the first rank can already be firing.
            // Find an open firing position before trying to pass through it.
            Cell[]? path = piece.Assignment is PlatoonAttack && !close && !enemyHQ &&
                piece.Cell.Within(goal,Platoon.Radius+piece.Stats.Range)
                ? board.Route(piece.Cell,goal,Blocked(piece,View(piece.Side)),breaches,piece.Stats.Range,piece.Garrisoned)
                : null;
            if (!LegacyTrenches && bySight && piece.Kind.Captures() && !piece.Carrier &&
                (Walk(piece) || piece.Assignment is MarchOrder) && piece.WaitFor==null &&
                !enemyGoal && (board.Trenches.Contains(piece.Cell) || board.Trenches.Contains(goal)))
                path=TrenchRoute(View(piece.Side),piece,goal,known,corners,limit);
            path ??= piece.Assignment is RetreatToPost
                ? RetreatPath(View(piece.Side),piece,goal,known)
                : piece.Assignment is TrenchOrder
                ? AssaultPath(View(piece.Side),piece,goal,known)
                : board.Route(piece.Cell,goal,known,breaches,reach,piece.Garrisoned,piece.Entering,limit,corners);
            // Still approach an enemy blocking the only pass.
            if (path==null && piece.WaitFor==null && piece.Assignment is not RetreatToPost)
                path=board.Route(piece.Cell,goal,null,breaches,reach,piece.Garrisoned,piece.Entering,limit);
            if (path is {Length:>0})
            {
                // A guard may only yield on the last step. Reach that step
                // from the side if a shared passage has no free exit.
                if (path.Length>1 && Stalled(piece,path[0]) && (Walk(piece) || piece.Assignment is MarchOrder) &&
                    occupant!=null && CanYield(board,piece,occupant,Tick))
                    path=board.Route(piece.Cell,goal,Blocked(piece,View(piece.Side)),breaches,
                        leaveHouse:piece.Garrisoned) ?? path;
                if (piece.Assignment?.Kind==OrderKind.Retreat && PauseRetreat(piece,path[0]))
                    pieces[id]=piece with { MoveAt=Tick+1 };
                else plans.Add(CoveredStep(piece,goal,path,corners) ??
                    new(piece,path,piece.Entering && path[0]==goal));
            }
        }
        MoveColumn(plans,occupied);
    }

    // A detour into shelter can also reach the current patrol waypoint.
    private void StepTroop(Piece piece, Cell next, HashSet<Cell>? occupied, bool entered)
    {
        occupied?.Remove(piece.Cell);
        occupied?.Add(next);
        bool arrived = piece.Target==next;
        var (delay,fatigue)=Map.IsWinter
            ? WinterStep(piece,TravelTicks(piece.Cell,next),piece.Fatigue,Tick)
            : (TravelTicks(piece.Cell,next),0);
        if (Map.IsWinter && !entered) Footsteps(piece.Cell,next);
        var moved = piece with
        {
            Cell = next, MoveAt = Tick + delay + piece.ArtilleryDelay(Tick), Fatigue=fatigue, Repairing = null,
            Waiting = piece.Waiting && piece.Assignment is RetreatToPost && !arrived, HoldingCover = false,
            Garrisoned = entered, WindowOrder = false,
            // Seeking cover (D or a reaction) is temporary like a defensive
            // post. Only a specific doorway order or ambush binds a member.
            DefenceHouse = entered && piece.PlatoonNumber!=null &&
                (!piece.Entering || piece.Assignment?.Kind==OrderKind.Cover),
            Entering = piece.Entering && !(entered && arrived),
            Target = arrived && (entered || piece.Automatic != null || piece.Assignment is AmbushOrder) ? null : piece.Target
        };
        if (arrived && piece.WaitFor!=null)
            moved = moved with { Target=null, Waiting=true };
        else if (arrived && piece.PlatoonNumber!=null && Walk(piece))
            moved = moved with { Target=null };
        else if (piece.Assignment is TrenchOrder assault)
            moved = moved with { Assignment=assault with { Previous=piece.Cell } };
        else if (arrived && piece.Assignment is MarchOrder { Via:Cell via } leg && next==via)
            moved = moved with { Target=leg.First, Assignment=leg with { Via=null } };
        else if (arrived && piece.Assignment is MarchOrder march)
            moved = march.Second is Cell turn
                ? moved with { Target = next == march.First ? turn : march.First }
                : moved with { Target = null, Assignment = null };
        pieces[piece.Id] = moved;
        // A simultaneous race also ends for a rival that sees the winner.
        if (entered)
            foreach (var other in pieces.Values.Where(p => p.Target==next && p.Assignment?.Kind!=OrderKind.Barrage &&
                (p.Side==piece.Side || p.Entering && Spots(p,moved))).ToArray())
                pieces[other.Id] = other with { Target=null, Entering=false,
                    Assignment=other.Assignment is AmbushOrder ? new Assignment(OrderKind.Hold) :
                        other.Assignment is RetreatToPost or { Kind:OrderKind.Cover } ? other.Assignment : null };
    }
}
