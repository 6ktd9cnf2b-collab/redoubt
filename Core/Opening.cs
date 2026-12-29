namespace Redoubt;

internal enum OpeningSet { Varied, Fixed, Original }

// The field planner starts with a fresh assessment every time. Keep all
// pressure from sightings and add the opening's temporary emphasis to it.
internal readonly record struct OpeningPriority(int Seconds,int A=0,int B=0,int C=0,bool WhenBThreatened=false)
{
    internal void Apply(FieldPlan field,BattleView view)
    {
        if (view.Tick>=Seconds*Battle.TicksPerSecond) return;
        if (WhenBThreatened && !view.Contacts.Any(p=>p.Kind.Captures() && p.Ready(view.Tick) &&
            p.Cell.Within(view.Map.Zones[1].Cell,6))) return;
        field.Weight[0]+=A;
        field.Weight[1]+=B;
        if (C!=0) field.Weight[2]+=C;
    }
}

// Focus only ranks legal building sites. It never grants access to a cell.
internal sealed record OpeningPlan(Cell Focus,int Infantry,int Snipers=0,int Flames=0,
    bool ImmediateAttack=false,OpeningPriority Priority=default,bool GuardGap=false)
{
    private static readonly MatchOptions sectors=new(Sectors:true);
    private static readonly MatchOptions weather=new(Sectors:true,Weather:Intensity.Low);
    private static readonly MatchOptions passages=new(Sectors:true,Passages:true);

    internal static OpeningPlan? Choose(Scenario map,Side side,Difficulty level,MatchOptions rules,
        OpeningSet set=OpeningSet.Varied,int roll=0)
    {
        if (rules!=default && rules!=sectors && rules!=weather && rules!=passages) return null;
        if (map==Somme.TrenchMaps[0] || map==Somme.TrenchMaps[1])
        {
            if (set!=OpeningSet.Varied) return FixedTrenches(map,side,level,set==OpeningSet.Original);
            return rules==default ? Trenches(map,side,level,roll) : TrenchesWithSectors(map,side,level,rules,roll);
        }
        if (map!=Somme.Beaumont && map!=Somme.Pozieres) return null;
        return rules==default ? Headquarters(map,side,level,roll) : HeadquartersWithSectors(map,side,level,rules,roll);
    }

    private static OpeningPlan Headquarters(Scenario map,Side side,Difficulty level,int roll)
    {
        var home=map.Base(side);
        var a=map.Zones[0].Cell;
        var b=map.Zones[1].Cell;
        var supportA=new OpeningPriority(40,A:60);
        var supportB=new OpeningPriority(40,B:60);
        if (map==Somme.Beaumont)
            return (side,level) switch
            {
                (Side.Blue,Difficulty.Leicht)=>roll<33 ?
                    new(b,0,Flames:6) : new(home,0,Flames:6,Priority:supportB),
                (Side.Blue,Difficulty.Normal)=>roll<50 ?
                    new(a,4,Flames:2,Priority:supportA) : new(b,2,Flames:4),
                (Side.Blue,Difficulty.Schwer)=>new(new(9,8),0,Flames:6,Priority:supportA),
                (Side.Gold,Difficulty.Leicht)=>new(home,2,Flames:4),
                (Side.Gold,Difficulty.Normal)=>new(a,2,Flames:4,Priority:new(40,A:30)),
                _=>roll<55 ? new(a,4,Flames:2,Priority:supportA) : new(b,2,Flames:4,Priority:supportB)
            };

        return (side,level) switch
        {
            (Side.Blue,Difficulty.Leicht)=>roll<50 ?
                new(a,0,Flames:6,Priority:supportA) : new(a,0,Flames:6,ImmediateAttack:true),
            (Side.Blue,Difficulty.Normal)=>roll<40 ?
                new(a,12,Priority:supportB) : new(home,0,Flames:6,Priority:supportB),
            (Side.Blue,Difficulty.Schwer)=>new(new(16,20),12,ImmediateAttack:true),
            (Side.Gold,Difficulty.Leicht)=>new(a,12,Priority:supportB),
            (Side.Gold,Difficulty.Normal)=>new(new(68,6),12),
            _=>roll<85 ? new(a,12,ImmediateAttack:true) : new(home,0,Flames:6,Priority:supportB)
        };
    }

    // Poor visibility changes which approaches the first platoon can hold.
    private static OpeningPlan HeadquartersWithSectors(Scenario map,Side side,Difficulty level,
        MatchOptions rules,int roll)
    {
        var home=map.Base(side);
        var a=map.Zones[0].Cell;
        var b=map.Zones[1].Cell;
        var supportA=new OpeningPriority(40,A:60);
        var supportB=new OpeningPriority(40,B:60);
        if (map==Somme.Beaumont)
        {
            if (rules==weather)
                return (side,level) switch
                {
                    (Side.Blue,Difficulty.Leicht)=>new(b,0,Flames:6,Priority:supportB),
                    (Side.Blue,Difficulty.Normal)=>roll<80 ? new(home,8,Snipers:4) : new(home,0,Flames:6),
                    (Side.Blue,Difficulty.Schwer)=>new(new(3,16),12,ImmediateAttack:true),
                    (Side.Gold,Difficulty.Leicht)=>roll<30 ? new(b,0,Flames:6) : new(b,0,Flames:6,Priority:supportA),
                    (Side.Gold,Difficulty.Normal)=>roll<50 ? new(b,12,GuardGap:true) :
                        new(b,8,Snipers:4,Priority:new(60,B:60,WhenBThreatened:true),GuardGap:true),
                    _=>roll<18 ? new(a,0,Flames:6,Priority:supportA) : new(home,12,ImmediateAttack:true)
                };

            return (side,level) switch
            {
                (Side.Blue,Difficulty.Leicht)=>roll<10 ? new(b,0,Flames:6) : new(b,2,Flames:4,Priority:supportB),
                (Side.Blue,Difficulty.Normal)=>roll<12 ? new(b,2,Flames:4) : new(a,0,Flames:6,Priority:supportA),
                (Side.Blue,Difficulty.Schwer) when rules==passages && roll<25=>new(a,2,Flames:4,Priority:supportA),
                (Side.Blue,Difficulty.Schwer)=>new(new(7,6),4,Flames:2,Priority:supportA),
                (Side.Gold,Difficulty.Leicht)=>new(home,2,Flames:4),
                (Side.Gold,Difficulty.Normal)=>roll<56 ? new(a,0,Flames:6,Priority:supportA) :
                    new(home,12,ImmediateAttack:true),
                _=>new(a,12,Priority:supportA)
            };
        }

        if (rules==weather)
            return (side,level) switch
            {
                (Side.Blue,Difficulty.Leicht)=>new(home,0,Flames:6),
                (Side.Blue,Difficulty.Normal)=>new(a,12),
                (Side.Gold,Difficulty.Leicht) when roll<55=>new(home,2,Flames:4),
                (Side.Gold,Difficulty.Schwer)=>new(roll<50 ? new(68,6) : home,12,ImmediateAttack:true),
                _=>new(a,12,ImmediateAttack:true)
            };

        return (side,level) switch
        {
            (Side.Blue,Difficulty.Leicht)=>new(roll<50 ? a : home,0,Flames:6),
            (Side.Blue,Difficulty.Normal)=>new(a,0,Flames:6,Priority:roll<40 ? supportA : default),
            (Side.Blue,Difficulty.Schwer)=>new(new(16,20),12,ImmediateAttack:true),
            (Side.Gold,Difficulty.Leicht)=>new(a,2,Flames:4),
            (Side.Gold,Difficulty.Normal)=>new(home,2,Flames:4),
            _=>roll<12 ? new(home,12) : new(a,12,ImmediateAttack:true)
        };
    }

    private static OpeningPlan Trenches(Scenario map,Side side,Difficulty level,int roll)
    {
        var a=map.Zones[0].Cell;
        var b=map.Zones[1].Cell;
        var c=map.Zones[2].Cell;
        if (!map.IsPozieres)
            return (side,level) switch
            {
                (Side.Blue,Difficulty.Leicht)=>new(b,4,Snipers:2,Priority:new(40,A:30)),
                (Side.Blue,Difficulty.Normal)=>roll<75 ? new(b,12) : new(b,8,Snipers:4),
                (Side.Blue,Difficulty.Schwer)=>roll<70 ?
                    new(c,12,Priority:new(100,B:30)) : new(b,12,Priority:new(100,C:70)),
                (Side.Gold,Difficulty.Leicht)=>roll<65 ? new(b,8,Snipers:4) : new(b,4,Snipers:2),
                (Side.Gold,Difficulty.Normal)=>roll<25 ? new(b,8,Snipers:4) : new(b,12),
                _=>new(b,12,Priority:new(100,A:70))
            };

        return (side,level) switch
        {
            (Side.Blue,Difficulty.Leicht)=>new(b,12,Priority:new(100,B:30)),
            (Side.Blue,Difficulty.Normal)=>new(c,12,Priority:new(100,A:30,C:30)),
            (Side.Blue,Difficulty.Schwer)=>roll<15 ?
                new(c,12,Priority:new(100,A:55,C:55)) : new(a,12,Priority:new(100,A:30)),
            (Side.Gold,Difficulty.Leicht)=>new(c,12,Priority:new(100,B:100,C:100)),
            (Side.Gold,Difficulty.Normal) when roll>=75=>new(a,12,Priority:new(100,C:30)),
            (Side.Gold,Difficulty.Schwer) when roll<50=>new(a,12,Priority:new(100,B:30)),
            _=>new(a,12,Priority:new(100,B:30,C:30))
        };
    }

    private static OpeningPlan TrenchesWithSectors(Scenario map,Side side,Difficulty level,
        MatchOptions rules,int roll)
    {
        var a=map.Zones[0].Cell;
        var b=map.Zones[1].Cell;
        var c=map.Zones[2].Cell;
        if (!map.IsPozieres)
            return (side,level) switch
            {
                (Side.Blue,Difficulty.Leicht)=>new(b,4,Snipers:2,Priority:new(40,A:30)),
                (Side.Blue,Difficulty.Normal)=>new(b,8,Snipers:4,Priority:new(40,B:30)),
                (Side.Blue,Difficulty.Schwer)=>roll<(rules==weather ? 47 : 35) ?
                    new(b,12,Priority:new(100,C:70)) : new(c,12,Priority:new(100,B:30)),
                (Side.Gold,Difficulty.Leicht) when rules!=weather && roll>=50=>new(b,8,Snipers:4),
                (Side.Gold,Difficulty.Leicht)=>new(b,4,Snipers:2),
                (Side.Gold,Difficulty.Normal) when rules==passages=>new(b,12),
                (Side.Gold,Difficulty.Normal)=>new(b,8,Snipers:4,
                    Priority:rules==weather && roll<40 ? new(100,C:30) : default),
                _=>new(b,12,Priority:new(100,A:70))
            };

        return (side,level) switch
        {
            (Side.Blue,Difficulty.Leicht) when rules==weather=>roll<40 ?
                new(b,12,Priority:new(100,B:30)) : new(map.Base(side),6,Snipers:6,Priority:new(100,B:100,C:100)),
            (Side.Blue,Difficulty.Leicht) when roll<50=>new(b,8,Snipers:4),
            (Side.Blue,Difficulty.Leicht)=>new(c,12,Priority:new(100,B:30)),
            (Side.Blue,Difficulty.Normal)=>new(c,12,Priority:new(100,A:30,C:30)),
            (Side.Blue,Difficulty.Schwer) when rules!=weather && roll<50=>new(a,12,Priority:new(100,A:30)),
            (Side.Blue,Difficulty.Schwer)=>new(c,12,Priority:new(100,A:55,C:55)),
            (Side.Gold,Difficulty.Leicht)=>new(c,12,Priority:new(100,B:100,C:100)),
            (Side.Gold,Difficulty.Normal) when roll<(rules==sectors ? 30 : 80)=>new(a,12,Priority:new(100,B:30,C:30)),
            (Side.Gold,_) when rules==weather && (level==Difficulty.Normal || roll>=30)=>
                new(a,12,Priority:new(100,B:55)),
            _=>new(a,12,Priority:new(100,B:30))
        };
    }

    private static OpeningPlan FixedTrenches(Scenario map,Side side,Difficulty level,bool legacy)
    {
        var a=map.Zones[0].Cell;
        var b=map.Zones[1].Cell;
        var c=map.Zones[2].Cell;
        // Rule 10 recorded only standard trench matches. Retain the former
        // roster, site and unweighted assessment when replaying them.
        if (!legacy)
        {
            if (map.IsPozieres && side==Side.Gold)
                return level==Difficulty.Leicht ? new(c,12,Priority:new(100,B:100,C:100))
                    : new(a,12,Priority:new(100,B:30,C:30));
            if (!map.IsPozieres && side==Side.Blue && level==Difficulty.Leicht)
                return new(b,4,Snipers:2,Priority:new(40,A:30));
        }
        return (map.IsPozieres,side,level) switch
        {
            (false,Side.Blue,Difficulty.Leicht)=>new(b,4,Snipers:2),
            (false,Side.Blue,Difficulty.Normal)=>new(b,12),
            (true,Side.Blue,Difficulty.Schwer)=>new(c,12),
            (true,Side.Gold,Difficulty.Schwer)=>new(b,12),
            _=>new(b,8,Snipers:4)
        };
    }

    internal PlatoonPlan FirstPlatoon() => new([
        ..Enumerable.Repeat(Kind.Infantry,Infantry),
        ..Enumerable.Repeat(Kind.Sniper,Snipers),
        ..Enumerable.Repeat(Kind.Flame,Flames)]);
}

internal sealed class OpponentOpening(OpeningPlan plan)
{
    private int guardUntil;
    private Cell? breach;

    internal FieldPlan Prioritize(FieldPlan field,BattleView view)
    {
        plan.Priority.Apply(field,view);
        if (plan.GuardGap)
        {
            // The direct route passes between A and B. An attacker can cross the
            // gap in sight and disappear again long before reaching the HQ.
            if (view.Tick<40*Battle.TicksPerSecond)
            {
                var b=view.Map.Zones[1].Cell;
                var home=view.Map.Base(view.Side);
                var contact=view.Contacts.FirstOrDefault(p=>p.Kind.Captures() && p.Ready(view.Tick) &&
                    p.Cell.X>=b.X && p.Cell.X<home.X && Math.Abs(p.Cell.Y-home.Y)<=2 && !p.Cell.Within(b,6));
                if (contact!=null)
                {
                    breach=contact.Cell;
                    guardUntil=view.Tick+20*Battle.TicksPerSecond;
                }
            }
            if (view.Tick<guardUntil && field.HomeThreat==null)
                return field with { HomeThreat=breach, HomeReserve=2 };
        }
        return plan.ImmediateAttack ? field with { ImmediateAttack=true } : field;
    }

    private Cell? barracks;
    private bool complete;

    // Called only at a normal purchase opportunity. Losing the school or
    // finding another order in its queue returns control to regular planning.
    internal bool Purchase(Battle game,BattleView view)
    {
        if (complete) return false;
        if (barracks==null)
        {
            if (!view.Own.Any(p=>p.Kind==Kind.Barracks) &&
                BattlePlanner.BuildingSite(view,Kind.Barracks,plan.Focus) is Cell site &&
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
    internal OpeningSet Openings { get; init; }
    private readonly OpponentOpening?[] openings=new OpponentOpening?[2];

    // Both draws have fixed positions, even if only one army is computer controlled.
    internal int OpeningRoll(Side side)
    {
        var random=new Random(Seed ^ 0x6B81);
        int blue=random.Next(100), gold=random.Next(100);
        return side==Side.Blue ? blue : gold;
    }

    internal OpponentOpening? OpeningFor(BattleView view,Difficulty level,bool firstDecision)
    {
        ref var opening=ref openings[(int)view.Side];
        if (firstDecision && opening==null && Campaign==null && !IsLesson && view.Front==null &&
            view.Platoons.Length==0 && !view.Own.Any(p=>p.Kind==Kind.Barracks) &&
            OpeningPlan.Choose(view.Map,view.Side,level,view.Options,Openings,OpeningRoll(view.Side)) is { } plan)
            opening=new(plan);
        return opening;
    }
}
