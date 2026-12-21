namespace Redoubt;

public static partial class BattlePlanner
{
    // Use only the same snapshot as the human player. Never divert a zone
    // defender or a personal work detail to take an optional house.
    private static BattleView PlanVillage(Battle game,BattleView view,HashSet<int> engaged)
    {
        foreach (var unit in view.Own)
            if (unit.Assignment is PassageWork || (unit.Entering || unit.Garrisoned) &&
                view.Facilities.Any(p=>p.Cell==(unit.Entering ? unit.Target : unit.Cell)))
                engaged.Add(unit.Id);
        int decision=view.Map.TrenchVictory ? view.Tick : view.Tick+1;
        if (decision%(4*Battle.TicksPerSecond)!=0) return view;
        var available=view.Own.Where(p=>p.Kind.Captures() && !p.Kind.SupportRole() && !p.Carrier && p.Ready(view.Tick) &&
            !p.Directed && !p.Garrisoned && p.Response==null && !engaged.Contains(p.Id) &&
            !view.Map.Zones.Any(z=>z.Contains(p.Cell)) && p.Repairing==null).ToArray();
        var threats=view.Contacts.Where(p=>p.Ready(view.Tick) && (p.Kind==Kind.Nest || p.Kind.Captures())).ToArray();
        bool Unsafe(Cell at) => threats.Any(t=>t.Threatens(at));

        if (view.Options.Passages)
        {
            var crews=available.Where(p=>p.Kind==Kind.Pioneer).Select(p=>p.Id).ToHashSet();
            // Count the crossing once per nearby squad. Avoid an exposed workplace.
            if (crews.Count>0)
                foreach (var site in PassageWork.Known(view))
                {
                    if (Battle.PreviewPassage(view,crews,site) is not { } job || Unsafe(job.Workplace)) continue;
                    int column=available.Count(p=>p.Cell.Within(site,6));
                    int saving=Math.Min(120,job.Saving)*column;
                    if (saving<=job.Approach+job.Duration || game.OpenPassage(view.Side,crews,site)!=null) continue;
                    engaged.Add(job.Crew);
                    view=game.Observe(view.Side);
                    break;
                }
        }
        if (!view.Options.Facilities || available.Length<3) return view;
        int best=0;
        Piece? guard=null;
        Cell siteToTake=default;
        foreach (var post in view.Facilities)
        {
            if (!view.StandingHouse(post.Cell) || view.Occupant(post.Cell)!=null ||
                view.Own.Any(p=>p.Entering && p.Target==post.Cell)) continue;
            int value=post.Function switch
            {
                Facility.Lookout=>40+12*threats.Count(t=>t.Cell.Within(post.Cell,8)),
                Facility.Depot when view.Own.Any(p=>p.Kind.Artillery())=>4*(Battle.MaxAmmunition-view.Ammunition),
                Facility.Hospital when view.Own.Any(p=>p.Kind==Kind.Medic && p.Cell.Within(post.Cell,6))=>
                    40*view.Own.Count(p=>p.Kind.GroundTroop() && p.Health<p.Stats.Health && p.Cell.Within(post.Cell,5)),
                _=>0
            };
            foreach (var unit in available)
            {
                if (value<=best || engaged.Contains(unit.Id) || !unit.Cell.Within(post.Cell,12) ||
                    Battle.PreviewWalk(view,unit,post.Cell) is not { } walk || walk.Waiting) continue;
                int score=value-walk.Ticks-6*walk.Path.Count(Unsafe);
                if (score<=best) continue;
                (best,guard,siteToTake)=(score,unit,post.Cell);
            }
        }
        if (guard!=null && game.Command(view.Side,[guard.Id],siteToTake,occupy:true)==null)
        {
            engaged.Add(guard.Id);
            return game.Observe(view.Side);
        }
        return view;
    }
}
