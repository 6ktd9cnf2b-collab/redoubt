namespace Redoubt;

// A ground observer looks over the parapet. Sample the same relief as the
// mesh, without the cut for the trench floor. Keep the board of this snapshot.
internal readonly record struct HollowSight(Scenario Map,Board Board)
{
    internal bool Clear(Cell from,Cell to)
    {
        if (!Board.Contains(from) || !Board.Contains(to)) return false;
        int dx=to.X-from.X,dy=to.Y-from.Y;
        int n=Math.Max(Math.Abs(dx),Math.Abs(dy));
        int start=HollowRoute.Height(Map,from)+12, end=HollowRoute.Height(Map,to)+12;
        for (int i=1;i<n;i++)
        {
            var c=new Cell((int)Math.Round((from.X*n+dx*i)/(double)n),
                (int)Math.Round((from.Y*n+dy*i)/(double)n));
            int obstacle=Map.Terrain(c) switch
            {
                'T'=>75, 'f'=>Board.RuinedWorks.Contains(c) ? 6 : 65, '#' when !Board.Open(c)=>100,
                '.' when Map.IsHollow && !Board.Open(c) && (c==Map.Sites.Lookout || c==Map.Sites.Depot || c==Map.Sites.Hospital)=>100,
                _=>0
            };
            if ((HollowRoute.Height(Map,c)+obstacle)*n>start*(n-i)+end*i) return false;
        }
        return true;
    }
}

public sealed record HollowRoute(bool Sheltered,TravelPreview Walk,int Exposed)
{
    public static readonly Cell Start=new(26,10), Turn=new(19,16), Goal=new(26,21), Lookout=new(25,16);

    // Illustrative fold in this drill only. Both slopes taper to the original surface.
    internal static float Rim(float x,float y)
    {
        float t=Math.Max(0,1-MathF.Pow((x-22)/2.5f,2)-MathF.Pow((y-16)/8,2));
        return .36f*t*t;
    }

    internal static int Height(Scenario map,Cell c) => (int)MathF.Round(100*map.Grade(c.X,c.Y));

    internal static int Climb(Scenario map,Cell from,Cell to) =>
        (Height(map,to)-Height(map,from)) switch { >=12=>3, >=5=>2, <=-5=>1, _=>0 };

    // The marker is a public reference point, even when nobody stands
    // there. No unit, range or order from the opponent is consulted.
    public static bool InSight(BattleView view,Cell c) =>
        view.Map.IsHollow && (view.Weather!=Conditions.Fog || view.Map.Post.Within(c,3)) &&
        (view.Map.IsWinter ?
            WinterWeather.Sees(view.Map.Post,c,Kind.Medic.Info().Sight,view.Whiteout) : view.Map.Post.Within(c,Kind.Medic.Info().Sight)) &&
        new HollowSight(view.Map,view.Board).Clear(view.Map.Post,c) &&
        (view.SightSmoke==null || Battle.SmokeClear(view.SightSmoke,view.Map.Post,c));

    public static HollowRoute? Preview(BattleView view,bool sheltered)
    {
        if (!view.Map.IsHollow || view.Own.FirstOrDefault(p=>p.Cell==view.Map.RunnerStart && p.Kind==Kind.Medic) is not {} runner)
            return null;
        var walk=Battle.PreviewWalk(view,runner,sheltered ? view.Map.RunnerTurn : view.Map.RunnerGoal);
        if (walk==null || walk.Waiting) return null;
        if (sheltered)
        {
            var last=Battle.PreviewWalk(view,runner with { Cell=view.Map.RunnerTurn },view.Map.RunnerGoal);
            if (last==null || last.Waiting) return null;
            Cell[] path=[..walk.Path,..last.Path];
            walk=new(path,Battle.ArrivalTicks(view,runner,path),false);
        }
        return new(sheltered,walk,walk.Path.Count(c=>InSight(view,c)));
    }

    // One exposed field is worth a three-second detour to the drill planner.
    public static HollowRoute? Choose(BattleView view) =>
        new[]{Preview(view,false),Preview(view,true)}.OfType<HollowRoute>()
            .MinBy(r=>r.Walk.Ticks+3*Battle.TicksPerSecond*r.Exposed);
}

public sealed partial class Battle
{
    public static Battle HollowDrill(Side runner,int seed=1916,Scenario? terrain=null)
    {
        var map=terrain ?? Somme.SerreHollow;
        var match=new Battle(map,seed,BattleRules.FreePractice,map.Starts.Where(s=>s.Kind is Kind.HQ or Kind.Infantry));
        match.Add(runner,Kind.Medic,map.RunnerStart,0);
        match.Add(runner.Other(),Kind.Medic,map.Post,0);
        return match;
    }

    public string? SendRunner(Side side,bool? sheltered)
    {
        var view=Observe(side);
        var plan=sheltered is bool via ? HollowRoute.Preview(view,via) : HollowRoute.Choose(view);
        if (plan==null) return "Sanitäter am Start und freie Strecke erforderlich";
        var unit=view.Own.First(p=>p.Cell==Map.RunnerStart && p.Kind==Kind.Medic);
        var error=Command(side,[unit.Id],plan.Sheltered ? Map.RunnerTurn : Map.RunnerGoal);
        if (error!=null) return error;
        pieces[unit.Id]=pieces[unit.Id] with
        {
            Assignment=new MarchOrder(Map.RunnerGoal,null) { Via=plan.Sheltered ? Map.RunnerTurn : null }
        };
        return null;
    }
}
