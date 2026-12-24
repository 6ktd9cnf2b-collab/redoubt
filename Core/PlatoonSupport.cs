namespace Redoubt;

public sealed partial class Battle
{
    // A detached patrol must not draw the formation away from its route.
    // A personal guard post or a returning squad can still report a fight.
    private Piece? SupportContact(IEnumerable<Piece> enemies,Piece[] members)
    {
        bool Participates(Piece p) => !p.Carrier && (p.CanFollowPlatoon || p.Assignment?.Kind==OrderKind.Hold);
        if (members.Count(Participates)<2) return null;
        var contacts=from enemy in enemies
                     from ally in members
                     where Participates(ally) && Spots(ally,enemy)
                     let threatened=CanEngage(enemy,ally)
                     let firing=ally.Stats.Power>0 && CanEngage(ally,enemy)
                     where threatened || firing || ally.CanFollowPlatoon && !ally.Joining
                     orderby threatened descending,firing descending,DistanceSquared(ally.Cell,enemy.Cell),enemy.Id
                     select enemy;
        return contacts.FirstOrDefault();
    }

    // Temporary stations leave the platoon's mission and individual orders
    // intact. Re-evaluate the contact before assigning them again next tick.
    private bool SupportFromPost(Piece unit,Piece enemy,BattleView view,HashSet<Cell> reserved)
    {
        if (unit.Stats.Power==0 || unit.Carrier || !Available(unit)) return false;
        var path=FiringRoute(unit,enemy,view,reserved);
        if (path==null) return false;
        var post=path.Length==0 ? unit.Cell : path[^1];
        reserved.Add(post);
        SetStation(unit,post,false);
        return true;
    }

    private Cell[]? FiringRoute(Piece unit,Piece enemy,BattleView view,HashSet<Cell>? reserved=null)
    {
        if (CanEngage(unit,enemy)) return [];
        var blocked=Blocked(unit,view);
        var goals=Nearby(enemy.AimFrom(unit),unit.Stats.Range).Where(c=>board.Open(c) &&
            !blocked.Contains(c) && reserved?.Contains(c)!=true && !view.Incoming.Any(s=>s.Threatens(c)) &&
            CanEngage(unit with { Cell=c },enemy)).ToHashSet();
        return board.NearestRoute(unit.Cell,goals,blocked,breaches,unit.Garrisoned) ??
            board.NearestRoute(unit.Cell,goals,TravelObstacles(view,unit),breaches,unit.Garrisoned);
    }
}
