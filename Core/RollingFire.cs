using System.Collections.Immutable;

namespace Redoubt;

// A drill on the existing Serre map. Distances, timings and mirrored roles
// are game parameters, not a reconstruction of a fire table.
public sealed record RollingFire(Side Side,int Start,bool Reverse,bool Slow)
{
    public const int Steps=4;
    public static int Cost => Steps*2*Kind.Field.Info().AmmunitionCost;
    public int Interval => Kind.Field.Info().Cooldown*(Slow ? 2 : 1);
    public int LastShot => Start+(Steps-1)*Interval+Kind.Field.Info().Cooldown/2;
    public int Phase(int tick) => tick<Start ? -1 : Math.Min(Steps-1,(tick-Start)/Interval);
    public int Column(int step) => 41+(Side==Side.Blue ? -1 : 1)*(Reverse ? step : Steps-1-step);
    internal ImmutableArray<Cell> Line(int step) => Battle.FireLine(new(Column(step),18),new(Column(step),21));

    // Union of all possible 3 x 3 blasts. Keep the previous line in the
    // warning while rounds are in flight. Never consult enemy positions.
    public bool AtRisk(Piece troop,int tick)
    {
        if (troop.Side!=Side || !troop.Kind.GroundTroop() || troop.Underground(tick) ||
            troop.Cell.Y is <17 or >22) return false;
        for (int i=Math.Max(0,Phase(tick-Battle.WarningTicks));i<Steps;i++)
            if (Math.Abs(troop.Cell.X-Column(i))<=1) return true;
        return false;
    }
}

public sealed partial class Battle
{
    public Side? DrillAttacker { get; private set; }
    public RollingFire? Rolling { get; private set; }
    private int[] battery=[];
    private int rollingGroup;

    public static Battle RailwayHollow(Side attacker,int seed=1916)
    {
        var map=Somme.SerreSections;
        var match=new Battle(map,seed,BattleRules.FreePractice with { UnlimitedSupply=false },
            map.Starts.Where(s=>s.Kind==Kind.HQ)) { DrillAttacker=attacker, pressure=[] };
        int sign=attacker==Side.Blue ? -1 : 1;
        Cell Place(int offset,int row) => new(41+sign*offset,row);
        void Add(Side side,Kind kind,Cell at) => match.Add(side,kind,at,0);
        int first=match.nextId;
        for (int y=17;y<=22;y++) Add(attacker,y==19 ? Kind.Officer : Kind.Infantry,Place(11,y));
        foreach (int y in new[]{18,20}) Add(attacker,Kind.Infantry,Place(10,y));
        if (match.Enlist(attacker,Enumerable.Range(first,8)) is string error)
            throw new InvalidOperationException(error);
        foreach (int y in new[]{17,19,21}) Add(attacker,Kind.Sandbags,Place(12,y));
        match.battery=[match.nextId,match.nextId+1];
        foreach (int y in new[]{18,21}) Add(attacker,Kind.Field,Place(7,y));
        foreach (var cell in map.Zones[1].Section.Skip(2).Take(3))
            Add(attacker.Other(),Kind.Infantry,cell);
        Add(attacker.Other(),Kind.Nest,Place(-1,19));
        match.UpdateControl();
        return match;
    }

    public string? CheckRolling(RollingFire plan)
    {
        if (DrillAttacker!=plan.Side || Rolling!=null) return "Keine freie Batterie";
        if (plan.Start<=Tick || plan.Start-Tick>60*TicksPerSecond) return "Start in der nächsten Minute wählen";
        if (ammunition[(int)plan.Side]<RollingFire.Cost) return "Zu wenig Munition";
        foreach (int id in battery)
        {
            if (!pieces.TryGetValue(id,out var gun) || !gun.Ready(Tick) || gun.InTransit(Tick) ||
                gun.Assignment!=null || gun.FireAt>plan.Start)
                return "Beide Feldgeschütze müssen frei und geladen sein";
            for (int i=0;i<RollingFire.Steps;i++)
                if (plan.Line(i).Any(c=>!CanBombard(gun,Map,c))) return "Linie außer Reichweite";
        }
        return null;
    }

    public string? StartRolling(RollingFire plan)
    {
        if (Paused || Finished) return "Partie angehalten";
        if (CheckRolling(plan) is string error) return error;
        AssignFire(battery.Select(id=>pieces[id]),OrderKind.FireLine,plan.Line(0));
        rollingGroup=fireGroup;
        Rolling=plan;
        ScheduleLine(plan,0);
        return null;
    }

    private void ScheduleLine(RollingFire plan,int step)
    {
        var line=plan.Line(step);
        int at=plan.Start+step*plan.Interval;
        foreach (int id in battery)
        {
            var gun=pieces[id];
            var order=(FireOrder)gun.Assignment!;
            pieces[id]=gun with { Assignment=order with { Section=line,Scheduled=at } };
            at+=gun.Stats.Cooldown/2;
        }
    }

    private bool OnLine(int id) => pieces.TryGetValue(id,out var p) &&
        p.Assignment is FireOrder order && order.Group==rollingGroup;

    // A replacement order or a lost gun ends the plan for the remaining
    // battery. Do not recall shots or touch any new orders or cooldowns.
    public void CancelRolling(Side side)
    {
        if (Rolling?.Side!=side) return;
        foreach (int id in battery.Where(OnLine))
            pieces[id]=pieces[id] with { Assignment=null,Target=null };
        Rolling=null;
    }

    private void AfterSalvo(RollingFire plan)
    {
        int step=plan.Phase(Tick);
        if (step<0) return;
        int elapsed=Tick-(plan.Start+step*plan.Interval);
        bool first=elapsed==0;
        if (!first && elapsed!=Kind.Field.Info().Cooldown/2) return;
        // Other guns can exhaust the shared reserve on this very tick.
        // Never catch up a missed slot on a later line.
        if (pieces[battery[first ? 0 : 1]].LastAttack!=Tick) { CancelRolling(plan.Side); return; }
        if (first) return;
        if (Tick==plan.LastShot) CancelRolling(plan.Side);
        else ScheduleLine(plan,step+1);
    }
}

public partial record BattleView
{
    public bool OwnBlastRisk(Piece troop) => troop.Side==Side && troop.Kind.GroundTroop() &&
        !troop.Underground(Tick) && Incoming.Any(s=>s.Side==Side && s.Impact.Contains(troop.Cell));
}
