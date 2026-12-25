namespace Redoubt;

// The observer remembers sightings for at most eight seconds. A single
// scout warrants observation, not moving the reserve out of the centre.
internal sealed class ReserveWatch
{
    private readonly SerreObserver observer=new();
    private int focus=1;

    internal int Decide(BattleView view)
    {
        observer.Observe(view);
        var sections=observer.Last!.Sections;
        var centre=sections[1];
        if (centre.Owner==view.Side.Other() || centre.Capture.Contested || centre.Visible>=2)
            return focus=1;
        var flank=sections.Where(s=>s.Zone!=1 && s.Visible>=2)
            .OrderByDescending(s=>(s.Approaching,s.Pressure)).FirstOrDefault();
        if (flank.Visible>=2) return focus=flank.Zone;
        if (focus!=1 && sections[focus] is {Visible:0,Remembered:>=2} && centre.Visible==0) return focus;
        return focus=1;
    }
}

public sealed partial class Battle
{
    public static Scenario AttackGround => Somme.SerreAttack;
    internal ReserveWatch? Watch { get; private init; }

    public static Battle Coordinated(Side attacker,int seed=1916)
    {
        var map=AttackGround;
        var defender=attacker.Other();
        var run=new JournalRun(null) { Side=attacker };
        var game=new Battle(map,seed,new BattleRules(true,false,false,false),
            map.Starts.Where(s=>s.Kind==Kind.HQ)) { DrillAttacker=attacker, Journal=run, Watch=new(), pressure=[] };
        void Group(Side side,int count,Cell start,int offset=0)
        {
            int first=game.nextId;
            for (int i=0;i<count;i++)
            {
                var cell=game.ExerciseSite(start);
                if (side==attacker) game.SendJournalUnit(run,run.Team[offset+i],cell);
                else game.Add(side,Kind.Infantry,cell,0);
            }
            if (game.Enlist(side,Enumerable.Range(first,count)) is string error)
                throw new InvalidOperationException(error);
        }
        Group(attacker,5,new(28,10));
        Group(attacker,3,new(29,24),5);
        game.AddRollingBattery(attacker);
        game.OrganizeGuns();
        Group(defender,2,new(42,19));
        Group(defender,2,new(40,13));
        game.Add(defender,Kind.Infantry,game.ExerciseSite(map.Post),0);
        game.Campaign=new(FieldExercises.For(Somme.Serre).Contest with { Map=map },attacker);
        game.Campaign.Register(game.pieces.Values);
        game.UpdateControl();
        return game;
    }

    internal void GuardApproaches(BattleView view,ReserveWatch watch)
    {
        int focus=watch.Decide(view);
        foreach (var group in view.Platoons)
        {
            int zone=group.Number==1 ? 1 : focus;
            if (group.Order is { Task:Mission.Capture } order && order.Zone==zone) continue;
            DirectPlatoon(view.Side,group.Number,Mission.Capture,zone:zone);
        }
    }
}
