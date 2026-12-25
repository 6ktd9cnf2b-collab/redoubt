using System.Collections.Immutable;

namespace Redoubt;

public readonly record struct Leg(Cell At,bool Slow,bool Cover,bool Threat,bool Unknown,bool Exposed);
public sealed record MarchRoute(Cell Start,ImmutableArray<Leg> Legs,int Ticks)
{
    public int Danger => Legs.Count(l=>l.Threat || l.Exposed);
    public int Shelter => Legs.Count(l=>l.Cover);
    public int Unknown => Legs.Count(l=>l.Unknown);
}
public sealed record MarchRoutes(MarchRoute Direct,MarchRoute? Sheltered);

public sealed partial class Battle
{
    private static HashSet<Cell> KnownSites(BattleView view)
    {
        var sites=FixedSites(view);
        sites.UnionWith(view.Own.Where(p=>p.Kind.Artillery() && !p.InTransit(view.Tick)).OccupiedCells());
        sites.UnionWith(view.Contacts.Where(p=>!p.Kind.Mobile()).OccupiedCells());
        return sites;
    }

    // The post is public terrain in the hollow exercise. It never substitutes
    // for a sighting. A concealed gun cannot increase the cost of a path.
    public static MarchRoutes? Compare(BattleView view,int number,Cell goal)
    {
        var group=view.Platoons.FirstOrDefault(g=>g.Number==number);
        if (group?.Leader is not int id || PointError(view,goal)!=null) return null;
        var guide=view.Own.Single(p=>p.Id==id);
        var start=guide.Cell;
        var sites=KnownSites(view);
        if (sites.Contains(goal) || start==goal ||
            view.Board.Route(start,goal,sites,view.Breaches,leaveHouse:guide.Garrisoned) is not {} direct) return null;
        var threats=Threats(view);
        bool Danger(Cell c) => threats.Any(p=>p.Threatens(c)) || view.Incoming.Any(s=>s.Threatens(c));
        bool Exposed(Cell c) => view.Map.IsHollow && HollowRoute.InSight(view,c);
        int Cost(Cell c) => (Danger(c) ? 30 : 0)+(Exposed(c) ? 18 : 0)+(view.Cover(c) ? 0 : 4);
        MarchRoute Read(Cell[] path)
        {
            var legs=ImmutableArray.CreateBuilder<Leg>(path.Length);
            var from=start;
            foreach (var c in path)
            {
                bool slow=view.TravelTicks(from,c)>(c.X==from.X || c.Y==from.Y ? 3 : 4);
                legs.Add(new(c,slow,view.Cover(c),Danger(c),!view.Visible(c),Exposed(c)));
                from=c;
            }
            return new(start,legs.MoveToImmutable(),ArrivalTicks(view,guide,path));
        }
        var fast=Read(direct);
        Cell[]? path=null;
        if (view.Map.IsHollow && view.Map==AttackGround && goal==view.Map.Zones[1].Cell && start.Y<view.Map.Post.Y-3 &&
            start.X<view.Map.Post.X && view.Board.Route(start,view.Map.RunnerTurn,sites,view.Breaches) is {} first &&
            view.Board.WeightedRoute(view.Map.RunnerTurn,goal,sites,view.Breaches,Cost,
                c=>c.Y>=view.Map.Post.Y) is {} last)
            path=[..first,..last];
        path??=view.Board.WeightedRoute(start,goal,sites,view.Breaches,Cost);
        if (path==null || direct.SequenceEqual(path)) return new(fast,null);
        var safe=Read(path);
        return new(fast,safe.Danger<fast.Danger || safe.Danger==fast.Danger && safe.Shelter>fast.Shelter ? safe : null);
    }

    internal static bool ClearCourse(BattleView view,IReadOnlyList<Cell> course)
    {
        var sites=KnownSites(view);
        if (course.Count<2 || !view.Board.Contains(course[0])) return false;
        for (int i=1;i<course.Count;i++)
        {
            var from=course[i-1];
            var to=course[i];
            if (sites.Contains(to) || !view.Board.Open(to) || !view.Board.Adjacent(from,to) ||
                !view.Board.CornerClear(from,to,sites) ||
                view.Board.Trenches.Contains(from) && !view.Board.Trenches.Contains(to) &&
                !view.Board.Exit(from,view.Breaches)) return false;
        }
        return true;
    }

    // A combat response or a blocked passage can separate the guide from
    // the course. Resume only from a field actually reached by the guide.
    private static Cell[]? OnCourse(BattleView view,Platoon? group,Piece guide,Cell goal)
    {
        if (group?.Leader!=guide.Id || group.Order?.Course is not {} course || group.Order.Goal!=goal) return null;
        int i=course.IndexOf(guide.Cell);
        if (i<0 || i+1>=course.Length) return null;
        // Check the whole passage up to its first free exit. A squad beside
        // the course can block a diagonal even when the next field is empty.
        var occupied=Blocked(guide,view);
        bool detour=false;
        for (int j=i+1;j<course.Length;j++)
        {
            var from=course[j-1];
            var next=course[j];
            if (!view.Board.Adjacent(from,next)) return null;
            if (!view.Board.CornerClear(from,next,occupied)) detour=true;
            if (!occupied.Contains(next))
            {
                if (!detour) break;
                // Rejoin at the exit. A long detour around friendly guards
                // could send the guide back onto the previous course field.
                var path=view.Board.Route(guide.Cell,next,TravelObstacles(view,guide),view.Breaches,
                    leaveHouse:guide.Garrisoned,firstStep:occupied);
                return path==null ? null : [..path,..course.AsSpan()[(j+1)..]];
            }
            if (view.Contacts.Any(p=>p.Occupies(next)) ||
                view.Own.Any(p=>p.Occupies(next) && !p.Kind.GroundTroop())) return null;
        }
        return detour ? null : course.AsSpan()[(i+1)..].ToArray();
    }

    internal string? Follow(BattleView view,Platoon group,ImmutableArray<Cell> course)
    {
        int zone=Array.FindIndex(view.Map.Zones.ToArray(),z=>z.Cell==course[^1]);
        var error=DirectPlatoon(view.Side,group.Number,zone<0 ? Mission.Position : Mission.Capture,course[^1],zone:zone);
        if (error!=null) return error;
        var groups=platoons[(int)view.Side];
        var now=groups[group.Number];
        groups[group.Number]=now with { Order=now.Order! with { Course=course } };
        return null;
    }
}
