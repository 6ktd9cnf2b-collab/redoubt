namespace Redoubt;

public sealed partial record CampaignMission
{
    // These are scaled, designed forces, not claimed historical headcounts.
    internal static readonly Cell[] Loads=[new(10,25),new(11,25),new(12,25)];
    internal static readonly Cell[] Tired=[new(59,16),new(60,16)];

    public bool Allows(Side side,Kind kind) => Map.Allows(side,kind) &&
        (!IsWinter || kind!=Kind.Light || Id==Chapter.PassAttack);

    internal IEnumerable<Deployment> WinterStarts()
    {
        foreach (var unit in WinterDeployments())
        {
            if (!Allows(unit.Side,unit.Kind)) throw new ArgumentException(Battle.FixedRoster);
            yield return unit;
        }
    }

    private IEnumerable<Deployment> WinterDeployments()
    {
        foreach (var hq in Map.Starts.Where(p=>p.Kind==Kind.HQ)) yield return hq;
        Cell[] blue=Id switch
        {
            Chapter.PassAttack => [new(12,24),new(12,25),new(13,24),new(13,25),new(14,24)],
            Chapter.Supply => [..Loads,new(13,24),new(13,25),new(13,26),new(14,24)],
            Chapter.Withdrawal => [..Tired,new(22,24),new(23,24),new(24,24)],
            _ => throw new InvalidOperationException()
        };
        Cell[] gold=Id switch
        {
            Chapter.PassAttack => [new(44,16),new(46,16),new(51,16),new(52,16),new(45,17),new(48,17)],
            Chapter.Supply => [new(48,16),new(49,16),new(45,14),new(38,11),new(37,11)],
            Chapter.Withdrawal => [new(43,10),new(44,10),new(45,10),new(46,10)],
            _ => throw new InvalidOperationException()
        };
        foreach (var at in blue) yield return new(Side.Blue,at,Kind.Infantry);
        if (Id==Chapter.PassAttack) yield return new(Side.Blue,new(14,25),Kind.Light);
        foreach (var at in gold) yield return new(Side.Gold,at,Kind.Infantry);
    }
}

public sealed partial class Battle
{
    private void PrepareWinter(Chapter id)
    {
        SetWeather(id);
        if (id==Chapter.PassAttack) control[1]=Side.Gold;
        if (id==Chapter.Withdrawal) control[0]=Side.Blue;
        foreach (var unit in pieces.Values.Where(p=>p.Side==Side.Blue && p.Kind==Kind.Infantry).ToArray())
        {
            if (id==Chapter.Supply && CampaignMission.Loads.Contains(unit.Cell))
                pieces[unit.Id]=unit with { Carrier=true, Stats=unit.Stats with
                    { Power=0, Name="Lasttrupp", Description=Rules==BattleRules.FreePractice
                        ? "Unbewaffnet   ·   Trägt Nachschub" : "Unbewaffnet   ·   A → B → Sianki" } };
            if (id==Chapter.Withdrawal && CampaignMission.Tired.Contains(unit.Cell))
                pieces[unit.Id]=unit with { Fatigue=80 };
        }
    }
}

public enum ColumnGoal { A, B, Sianki, Ungtal, Unknown, Mons }

public sealed partial class CampaignRun
{
    public IReadOnlySet<int> ConvoyIds => convoy;
    public int Arrivals => arrived.Count;
    public int Lost => lost.Count;
    public int Waiting { get; private set; }
    public int Moving => convoy.Count-Arrivals-Lost-Waiting;
    public string Result { get; private set; }="";
    public string NextHint { get; private set; }="";
    private readonly HashSet<int> crossed=[], lost=[], guards=[];
    internal IEnumerable<int> Evacuated => arrived;
    private bool cededPass, lostBend;

    public string WinterStatus(Side side) => Mission.Id switch
    {
        Chapter.PassAttack => Held==0 ? "B   ·   Russland hält die Höhe   ·   0 / 30 s" :
            $"B   ·   Österreich-Ungarn   ·   {Held*Session.StepSeconds:0.##} / 30 s",
        Chapter.Supply when side==Side.Blue =>
            $"Wartend {Waiting}   ·   Unterwegs {Moving}   ·   Angekommen {Arrivals}/2   ·   Ausfälle {Lost}",
        Chapter.Supply => $"Angekommen {Arrivals}/2   ·   Ausfälle {Lost}/2",
        _ => $"Gerettet {Arrivals}/2   ·   Kehre A bei {(lostBend ? "Russland" : "Österreich-Ungarn")}"
    };

    internal void RegisterColumn(IEnumerable<Piece> units)
    {
        foreach (var p in units.Where(p=>p.Side==Side.Blue && p.Kind==Kind.Infantry))
        {
            if (Mission.Id==Chapter.Supply && p.Carrier || Mission.Id==Chapter.Withdrawal && p.Exhausted)
                convoy.Add(p.Id);
            else guards.Add(p.Id);
        }
        Waiting=convoy.Count;
        NextHint=Mission.Tip(Player);
    }

    internal Zone? RetreatExit(int id) =>
        Mission.Id is Chapter.Withdrawal or Chapter.MonsRetreat && convoy.Contains(id) ? Mission.Exit : null;

    // Only the original start units are eligible. Once a squad has left the
    // map or was killed, an apparent replacement can never resume its route.
    internal ColumnGoal? NextGoal(int id)
    {
        if (!convoy.Contains(id) || arrived.Contains(id) || lost.Contains(id)) return null;
        if (Mission.Id==Chapter.MonsRetreat) return ColumnGoal.Mons;
        if (Mission.Id==Chapter.Withdrawal) return ColumnGoal.Ungtal;
        return !passed.Contains(id) ? ColumnGoal.A : !crossed.Contains(id) ? ColumnGoal.B : ColumnGoal.Sianki;
    }

    public Zone? Waypoint(int id) => NextGoal(id) switch
    {
        ColumnGoal.A => Mission.Map.Zones[0],
        ColumnGoal.B => Mission.Map.Zones[1],
        ColumnGoal.Sianki or ColumnGoal.Ungtal or ColumnGoal.Mons => Mission.Exit,
        _ => null
    };

    internal Dictionary<int,ColumnGoal> VisibleColumn(Side side,Piece[] visible)
    {
        var goals=new Dictionary<int,ColumnGoal>();
        foreach (var p in visible)
            if (NextGoal(p.Id) is {} goal)
                goals.Add(p.Id,side==Side.Blue ? goal : ColumnGoal.Unknown);
        return goals;
    }

    private void AdvanceColumn(IEnumerable<Piece> units)
    {
        Waiting=0;
        foreach (int id in convoy)
        {
            if (Waypoint(id) is not { } target) continue;
            var unit=units.FirstOrDefault(p=>p.Id==id);
            if (unit==null)
            {
                lost.Add(id);
                continue;
            }
            if (target.Contains(unit.Cell))
            {
                if (target==Mission.Exit)
                {
                    arrived.Add(id);
                    continue;
                }
                if (target==Mission.Map.Zones[0]) passed.Add(id);
                else crossed.Add(id);
            }
            if (unit.Waiting || unit.WaitFor!=null || unit.Target==null) Waiting++;
        }
    }

    private bool EvaluateWinter(int tick,Side?[] control,IEnumerable<Piece> units)
    {
        bool timeout=tick>=Mission.Limit*Battle.TicksPerSecond;
        bool blue=Player==Side.Blue;
        bool saved;
        string reason;
        bool fast=tick<=Mission.Fast*Battle.TicksPerSecond;
        switch (Mission.Id)
        {
            case Chapter.PassAttack:
                // Control includes the ten-second capture phase. Empty or
                // contested ground still belongs to the last actual owner.
                bool ours=control[1]==Side.Blue;
                Held=ours ? Held+1 : 0;
                cededPass|=ours;
                NextHint=ours==blue ? "B sichern   ·   Besitz bleibt bis zur Übernahme" :
                    "B 10 s allein besetzen   ·   Leerstand ändert nichts";
                saved=Held>=30*Battle.TicksPerSecond;
                if (!saved && !timeout) return false;
                reason=$"{(saved ? "Pass gehalten" : "Frist abgelaufen")}   ·   Haltezeit {Held*Session.StepSeconds:0.##} s";
                Fast=blue ? fast : !cededPass;
                Bonus=control[2]==Player;
                break;
            case Chapter.Supply:
                AdvanceColumn(units);
                if (blue) NextHint=$"Über A {passed.Count}/3   →   über B {crossed.Count}/3   →   Sianki";
                saved=Arrivals>=2;
                if (!saved && Lost<2 && !timeout) return false;
                reason=saved ? "Zweite Lieferung in Sianki" : Lost>=2 ? "Zwei Lasttrupps ausgefallen" : "Lieferfrist abgelaufen";
                Fast=blue ? fast : Arrivals==0;
                Bonus=blue ? Lost==0 : control[1]==Side.Gold;
                break;
            case Chapter.Withdrawal:
                AdvanceColumn(units);
                // Russia must not own A on the evacuation tick either.
                lostBend=control[0]==Side.Gold;
                saved=!lostBend && Arrivals==2;
                if (!saved && !lostBend && Lost==0 && !timeout) return false;
                reason=lostBend ? "Russland hat A eingenommen" : saved ? "Beide Trupps im Ungtal" :
                    Lost>0 ? "Ein Rückzugstrupp ist ausgefallen" : "Rettungsfrist abgelaufen";
                Fast=blue ? fast : lostBend;
                Bonus=blue ? guards.All(id=>units.Any(p=>p.Id==id)) : Arrivals==0;
                break;
            default:
                throw new InvalidOperationException();
        }
        DecisionTick=tick;
        Result=$"{tick*Session.StepSeconds:0.##} s   ·   {reason}";
        Winner=saved ? Side.Blue : Side.Gold;
        Stars=!Duel && Player==Winner ? 1+(Fast ? 1 : 0)+(Bonus ? 1 : 0) : 0;
        return true;
    }
}
