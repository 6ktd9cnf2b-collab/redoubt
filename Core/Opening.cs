namespace Redoubt;

// One choice per computer side, independent of the combat random stream.
internal sealed record OpeningPlan(int? Zone,int Infantry,int Snipers=0,int Flames=0,bool ImmediateAttack=false)
{
    private const int A=0, B=1, C=2;
    private static readonly MatchOptions sectors=new(Sectors:true);
    private static readonly MatchOptions weather=new(Sectors:true,Weather:Intensity.Low);
    private static readonly MatchOptions passages=new(Sectors:true,Passages:true);

    internal static OpeningPlan? Choose(Scenario map,Side side,Difficulty level,MatchOptions rules)
    {
        bool trenches=map.TrenchVictory;
        if (map!=(trenches ? Somme.TrenchMaps[0] : Somme.Beaumont) &&
            map!=(trenches ? Somme.TrenchMaps[1] : Somme.Pozieres)) return null;
        if (rules!=default && rules!=sectors && rules!=weather && rules!=passages) return null;

        if (trenches)
        {
            if (!map.IsPozieres)
                return (side,level) switch
                {
                    (Side.Blue,Difficulty.Leicht)=>new(B,4,Snipers:2),
                    (Side.Blue,Difficulty.Normal)=>new(B,12),
                    _=>new(B,8,Snipers:4)
                };
            return (side,level) switch
            {
                (Side.Blue,Difficulty.Schwer)=>new(C,12),
                (Side.Gold,Difficulty.Schwer)=>new(B,12),
                (Side.Gold,Difficulty.Normal) when rules==weather || rules==passages=>new(A,12),
                _=>new(B,8,Snipers:4)
            };
        }

        if (!map.IsPozieres)
            return (side,level) switch
            {
                (Side.Blue,Difficulty.Leicht)=>new(B,0,Flames:6),
                (Side.Blue,Difficulty.Normal) when rules==weather=>new(null,0,Flames:6),
                (Side.Blue,Difficulty.Normal)=>new(rules==sectors ? null : B,3,Flames:3),
                (Side.Blue,Difficulty.Schwer) when rules==sectors || rules==weather=>new(null,0,Flames:6),
                (Side.Blue,Difficulty.Schwer)=>new(null,12),
                (Side.Gold,Difficulty.Normal) when rules==sectors || rules==passages=>new(B,0,Flames:6),
                (Side.Gold,Difficulty.Schwer)=>new(null,0,Flames:6),
                _=>new(A,4,Flames:2)
            };

        return (side,level) switch
        {
            (Side.Blue,Difficulty.Schwer) when rules!=default=>new(B,12,ImmediateAttack:true),
            (Side.Blue,Difficulty.Schwer)=>new(A,12),
            (Side.Blue,_)=>new(A,0,Flames:6),
            (Side.Gold,Difficulty.Leicht)=>new(null,0,Flames:6),
            (Side.Gold,Difficulty.Normal) when rules==sectors=>new(null,12),
            (Side.Gold,Difficulty.Normal) when rules==weather=>new(B,12,ImmediateAttack:true),
            (Side.Gold,Difficulty.Schwer)=>new(A,12,ImmediateAttack:true),
            _=>null
        };
    }

    internal PlatoonPlan FirstPlatoon() => new([
        ..Enumerable.Repeat(Kind.Infantry,Infantry),
        ..Enumerable.Repeat(Kind.Sniper,Snipers),
        ..Enumerable.Repeat(Kind.Flame,Flames)]);
}

internal sealed class OpponentOpening(OpeningPlan plan)
{
    internal bool ImmediateAttack => plan.ImmediateAttack;
    private Cell? barracks;
    private bool complete;

    // Called only at a normal purchase opportunity. Losing the school or
    // finding another order in its queue returns control to regular planning.
    internal bool Purchase(Battle game,BattleView view)
    {
        if (complete) return false;
        if (barracks==null)
        {
            var focus=plan.Zone is int zone ? view.Map.Zones[zone].Cell : view.Map.Base(view.Side);
            if (!view.Own.Any(p=>p.Kind==Kind.Barracks) &&
                BattlePlanner.BuildingSite(view,Kind.Barracks,focus) is Cell site &&
                game.Build(view.Side,Kind.Barracks,site)==null)
            {
                barracks=site;
                return true;
            }
            complete=true;
            return false;
        }
        var school=view.Own.FirstOrDefault(p=>p.Kind==Kind.Barracks && p.Cell==barracks);
        if (school!=null && !school.Ready(view.Tick)) return true;
        complete=true;
        return school!=null && !view.Training.ContainsKey(school.Id) && view.CanFormPlatoon &&
            game.PlanPlatoon(view.Side,school.Id,plan.FirstPlatoon())==null;
    }
}

public sealed partial class Battle
{
    internal bool UseOpenings { get; init; }
    private readonly OpponentOpening?[] openings=new OpponentOpening?[2];

    internal OpponentOpening? OpeningFor(BattleView view,Difficulty level,bool firstDecision)
    {
        ref var opening=ref openings[(int)view.Side];
        if (firstDecision && opening==null && Campaign==null && !IsLesson && view.Front==null &&
            view.Platoons.Length==0 && !view.Own.Any(p=>p.Kind==Kind.Barracks) &&
            OpeningPlan.Choose(view.Map,view.Side,level,view.Options) is { } plan)
            opening=new(plan);
        return opening;
    }
}
