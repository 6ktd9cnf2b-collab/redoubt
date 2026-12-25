using System.Collections.Immutable;

namespace Redoubt;

public enum Obstacle { Wire, Wall, Rubble }

public sealed record PassageWork(Cell Site,Obstacle Obstacle,Cell Workplace,int Crew,int? WireId,
    int Approach,int Saving,int? Started=null) : Assignment(OrderKind.Advance)
{
    public int Duration => Battle.TicksPerSecond*(Obstacle switch
    {
        Obstacle.Wire=>4, Obstacle.Wall=>8, _=>6
    });

    public static IEnumerable<Cell> Known(BattleView view)
    {
        if (!view.Options.Passages) yield break;
        foreach (var site in view.Obstacles.Keys.OrderBy(c=>c.Y).ThenBy(c=>c.X)) yield return site;
        foreach (var wire in view.Contacts.Where(p=>p.Kind==Redoubt.Kind.Wire)) yield return wire.Cell;
    }
}

public partial record BattleView
{
    internal Cell? OpenLink => Options.Passages ? Map.Sites.OpenLink(Obstacles) : null;
    public ImmutableDictionary<Cell,Obstacle> Obstacles { get; init; }=ImmutableDictionary<Cell,Obstacle>.Empty;
}

public sealed partial class Battle
{
    internal const string NoPassage="Kein freier Zugang für einen eigenen Pionier";
    private ImmutableDictionary<Cell,Obstacle> obstacles=ImmutableDictionary<Cell,Obstacle>.Empty;
    private void CreateObstacles()
    {
        var sites=Map.Sites;
        obstacles=obstacles.Add(sites.Wire,Obstacle.Wire).Add(sites.Wall,Obstacle.Wall)
            .Add(sites.Link,Obstacle.Rubble);
    }

    private void DestroyObstacle(Cell at)
    {
        if (!obstacles.TryGetValue(at,out var obstacle) || obstacle==Obstacle.Rubble) return;
        obstacles=obstacles.Remove(at);
        ReplaceBoard(board.WithoutWalls([at]));
    }

    // Estimate the local crossing from the working side to the opposite
    // bank. Both routes use known fixed obstacles, never rival orders.
    public static PassageWork? PreviewPassage(BattleView view,IReadOnlySet<int> selection,Cell site)
    {
        if (!view.Options.Passages || !view.Board.Contains(site) ||
            view.Own.Any(p=>p.Assignment is PassageWork work && work.Site==site)) return null;
        int? wire=null;
        if (!view.Obstacles.TryGetValue(site,out var obstacle))
        {
            wire=view.Contacts.FirstOrDefault(p=>p.Kind==Kind.Wire && p.Cell==site)?.Id;
            if (wire==null) return null;
            obstacle=Obstacle.Wire;
        }
        var taken=view.Own.Concat(view.Contacts).Where(p=>p.Kind!=Kind.Biplane).OccupiedCells();
        var fixedSites=FixedSites(view);
        fixedSites.UnionWith(view.Contacts.Where(p=>!p.Kind.Mobile()).OccupiedCells());
        Piece? crew=null;
        Cell workplace=default;
        int best=int.MaxValue;
        foreach (var p in view.Own.Where(p=>selection.Contains(p.Id) && p.Kind==Kind.Pioneer &&
            p.Ready(view.Tick) && !p.Underground(view.Tick)).OrderBy(p=>p.Id))
        {
            var reserved=Reservations(view.Own,p);
            foreach (var at in Board.Cardinal(site))
            {
                if (!view.Board.Open(at) || at!=p.Cell && (taken.Contains(at) || reserved.Contains(at))) continue;
                var path=view.Board.Route(p.Cell,at,TravelObstacles(view,p),view.Breaches,leaveHouse:p.Garrisoned);
                if (path==null) continue;
                int arrival=ArrivalTicks(view,p,path);
                if (arrival>=best) continue;
                (crew,workplace,best)=(p,at,arrival);
            }
        }
        if (crew==null) return null;
        var across=new Cell(2*site.X-workplace.X,2*site.Y-workplace.Y);
        int saving=0;
        if (view.Board.Open(across) && !fixedSites.Contains(across))
        {
            var old=view.Board.Route(workplace,across,fixedSites,view.Breaches);
            int duration=0;
            var step=workplace;
            if (old!=null)
                foreach (var next in old)
                {
                    duration+=view.TravelTicks(step,next);
                    step=next;
                }
            int Step(Cell from,Cell to) => view.Map.TravelTicks(from,to,view.ShellCraters,
                view.Weather==Conditions.Rain,obstacle==Obstacle.Rubble ? site : view.OpenLink);
            int straight=Step(workplace,site)+Step(site,across);
            saving=old==null ? int.MaxValue : Math.Max(0,duration-straight);
        }
        return new(site,obstacle,workplace,crew.Id,wire,best,saving);
    }

    public string? OpenPassage(Side side,IEnumerable<int> ids,Cell site)
    {
        if (Paused || Finished) return "Partie angehalten";
        var selection=ids.ToHashSet();
        if (selection.Any(id=>!pieces.TryGetValue(id,out var p) || p.Side!=side) ||
            PreviewPassage(Observe(side),selection,site) is not { } work)
            return NoPassage;
        ApplyCommand(side,[work.Crew],null);
        var crew=pieces[work.Crew];
        bool here=crew.Cell==work.Workplace;
        pieces[crew.Id]=crew with { Target=here ? null : work.Workplace,
            Assignment=here ? work with { Started=Tick } : work };
        return null;
    }

    private void UpdatePassages()
    {
        var before=obstacles;
        foreach (var crew in pieces.Values.Where(p=>p.Assignment is PassageWork).ToArray())
        {
            var work=(PassageWork)crew.Assignment!;
            bool present=work.WireId is int id ? pieces.TryGetValue(id,out var wire) && wire.Cell==work.Site :
                obstacles.ContainsKey(work.Site);
            if (present && crew.Cell!=work.Workplace && crew.Target==work.Workplace) continue;
            if (present && crew.Cell==work.Workplace)
            {
                // A race from opposite sides is settled at the workplace.
                // Never expose a hidden rival's reservation in the preview.
                var first=pieces.Values.Where(p=>p.Assignment is PassageWork job && job.Site==work.Site &&
                    p.Cell==job.Workplace).MinBy(p=>(((PassageWork)p.Assignment!).Started ?? Tick,p.Id));
                if (first==crew)
                {
                    if (work.Started==null)
                    {
                        pieces[crew.Id]=crew with { Target=null, Assignment=work with { Started=Tick } };
                        continue;
                    }
                    if (Tick-work.Started<work.Duration) continue;
                    if (work.WireId is int section) pieces.Remove(section);
                    else obstacles=obstacles.Remove(work.Site);
                }
            }
            queue.Remove(crew.Id);
            pieces[crew.Id]=crew with { Assignment=null, Target=null, Waiting=false };
        }
        // A new board replaces every crew's sight data. Finish the whole
        // snapshot before replacing any of the crews still being compared.
        if (obstacles!=before) RefreshBoard();
    }
}
