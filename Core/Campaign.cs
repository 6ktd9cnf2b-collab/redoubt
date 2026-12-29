namespace Redoubt;

// Names are persistent keys. Never derive progress from a translated title
// or from the position of a mission in the campaign menu.
public enum Chapter
{
    LaBoisselle, Beaumont, Longueval, Serre, Pozieres, PassAttack, Supply, Withdrawal,
    FirstContact, Bridgehead, MonsRetreat
}

public sealed partial record CampaignMission(Chapter Id, Scenario Map, string Objective, int Limit,
    int Fast, string Bonus)
{
    public bool Training { get; init; }
    public bool IsWinter => Id is Chapter.PassAttack or Chapter.Supply or Chapter.Withdrawal;
    public bool IsNimy => Id is Chapter.FirstContact or Chapter.Bridgehead or Chapter.MonsRetreat;
    public string CampaignName => Training ? "Übung um B" : IsNimy ? "Die Brücken von Nimy" :
        IsWinter ? "Karpatenwinter 1915" : "Die Somme";
    public string Name => Id switch
    {
        Chapter.PassAttack => "Passangriff", Chapter.Supply => "Nachschub",
        Chapter.Withdrawal => "Rückzug", Chapter.FirstContact => "Der erste Kontakt",
        Chapter.Bridgehead => "Über den Kanal", Chapter.MonsRetreat => "Der Rückzug nach Mons", _ => Map.Name
    };
    public IReadOnlyList<CampaignMission> Chapters => IsNimy ? NimyChapters : IsWinter ? Winter : All;
    public int Index => Chapters.TakeWhile(m=>m.Id!=Id).Count();
    public bool Last => Training || Index==Chapters.Count-1;
    public bool OptionalOpponent => Id is Chapter.LaBoisselle or Chapter.Longueval;
    public bool Unopposed { get; init; }
    public bool Opponent => !OptionalOpponent || !Unopposed;
    public string SpeedGoal => $"In höchstens {Fast} s gewinnen";
    public static IReadOnlyList<CampaignMission> All { get; } =
    [
        new(Chapter.LaBoisselle,Somme.LaBoisselle,"Erreiche A innerhalb von 90 Sekunden.",90,45,"Vor A auch B erreichen"),
        new(Chapter.Beaumont,Somme.TrenchMaps[0],"Halte zwei Gräben gleichzeitig für 15 Sekunden.",240,90,"Dabei B halten"),
        new(Chapter.Longueval,Somme.Longueval,"Führe zwei Starttrupps jeweils über A nach B.",150,75,"Alle drei durch A führen"),
        new(Chapter.Serre,Somme.SerreSections,"Halte mit deinen drei Zügen B für 30 Sekunden.",300,105,"Am Ende auch A oder C halten"),
        new(Chapter.Pozieres,Somme.TrenchMaps[1],"Gewinne die Grabenherrschaft mit 300 Punkten.",0,210,"Am Ende alle drei Gräben halten")
    ];

    public Battle Create(Side side,int seed) => Create(side,seed,false);

    public Battle Create(Side side,int seed,bool fixedSerre)
    {
        if (fixedSerre && Id!=Chapter.Serre) throw new ArgumentException(nameof(fixedSerre));
        var rules=BattleRules.Regular with { Computer=Opponent, Score=Id==Chapter.Pozieres };
        var starts=IsNimy ? NimyStarts() : IsWinter ? WinterStarts() :
            Map.Starts.Where(p=>p.Kind==Kind.HQ || Id!=Chapter.Serre &&
                (p.Side==side || !OptionalOpponent || Opponent && p.Kind==Kind.Infantry));
        var match=new Battle(Map,seed,rules,starts);
        match.BeginCampaign(this,side,fixedSerre:fixedSerre);
        match.FormStartingPlatoon(side);
        return match;
    }
}

public sealed partial class CampaignRun(CampaignMission mission,Side player)
{
    public const int SerreHoldTicks=30*Battle.TicksPerSecond;
    public SerreProgress? Serre { get; private set; }
    public CampaignMission Mission { get; } = mission;
    public Side Player { get; } = player;
    public int Held { get; private set; }
    public bool Bonus { get; private set; }
    public bool Fast { get; private set; }
    public int Stars { get; private set; }
    internal bool Duel { get; init; }
    internal bool FixedSerre { get; init; }
    internal Side? Winner { get; private set; }
    public int? DecisionTick { get; private set; }
    private readonly HashSet<int> convoy = [], passed = [], arrived = [];
    public string Status => Mission.Id switch
    {
        Chapter.LaBoisselle => Bonus ? "B erreicht   ·   Weiter nach A" : "Ziel A   ·   Bonus über B",
        Chapter.Longueval => $"Über A   {passed.Count}/3     ·     In B   {arrived.Count}/2",
        Chapter.Beaumont => $"Zwei Gräben   {Held/Battle.TicksPerSecond}/15 s",
        Chapter.Serre => $"Graben B   {Held/Battle.TicksPerSecond}/30 s",
        _ when Mission.IsWinter => WinterStatus(Player),
        _ when Mission.IsNimy => NimyStatus(Player),
        _ => "300 Punkte"
    };

    internal void Register(IEnumerable<Piece> units)
    {
        if (Mission.Id==Chapter.Serre && !Duel) Serre=new(Player,units);
        if (Mission.IsNimy)
        {
            RegisterNimy(units);
            return;
        }
        if (Mission.IsWinter)
        {
            RegisterColumn(units);
            return;
        }
        convoy.UnionWith(units.Where(p=>p.Side==Player && p.Kind.Captures()).Select(p=>p.Id));
    }

    // Longueval scores each original squad that physically enters A and B.
    internal bool MustEnterZone(int id) => Mission.Id==Chapter.Longueval && convoy.Contains(id);

    internal bool Evaluate(int tick,Side?[] control,IEnumerable<Piece> units,bool finalVictory)
    {
        if (DecisionTick!=null) return true;
        if (Mission.IsWinter) return EvaluateWinter(tick,control,units);
        int count=control.Count(c=>c==Player);
        bool success;
        switch (Mission.Id)
        {
            case Chapter.LaBoisselle:
                success=control[0]==Player;
                if (!success && control[1]==Player) Bonus=true;
                break;
            case Chapter.Longueval:
                foreach (var p in units.Where(p=>convoy.Contains(p.Id)))
                {
                    if (Mission.Map.Zones[0].Contains(p.Cell)) passed.Add(p.Id);
                    if (passed.Contains(p.Id) && Mission.Map.Zones[1].Contains(p.Cell)) arrived.Add(p.Id);
                }
                Bonus=passed.Count==3;
                success=arrived.Count>=2;
                break;
            case Chapter.Beaumont:
                Held=count>=2 ? Held+1 : 0;
                Bonus=control[1]==Player;
                success=Held>=15*Battle.TicksPerSecond;
                break;
            case Chapter.Serre:
                Held=control[1]==Player ? Held+1 : 0;
                Serre?.Update(tick,control[1],Held);
                Bonus=count>=2;
                success=Held>=SerreHoldTicks;
                break;
            default:
                Bonus=count==3;
                success=finalVictory;
                break;
        }
        Fast=tick<=Mission.Fast*Battle.TicksPerSecond;
        Stars=success ? 1+(Fast ? 1 : 0)+(Bonus ? 1 : 0) : 0;
        if (!success && (Mission.Limit==0 || tick<Mission.Limit*Battle.TicksPerSecond)) return false;
        Winner=success ? Player : Player.Other();
        DecisionTick=tick;
        return true;
    }
}

public sealed partial class Battle
{
    public CampaignRun? Campaign { get; private set; }

    internal void BeginCampaign(CampaignMission mission,Side player,bool duel=false,bool fixedSerre=false)
    {
        if (mission.Id==Chapter.Serre) DeployPlatoons();
        if (mission.IsWinter) PrepareWinter(mission.Id);
        if (mission.IsNimy) PrepareNimy(mission.Id);
        Campaign=new(mission,player) { Duel=duel, FixedSerre=fixedSerre };
        Campaign.Register(pieces.Values);
    }

    private void UpdateCampaign()
    {
        if (Campaign is not { } run) return;
        bool decided=run.Mission.IsNimy ?
            run.EvaluateNimy(Tick,control,captures,crossings,pieces.Values) :
            run.Evaluate(Tick,control,pieces.Values,Finished && winner==run.Player);
        if (run.Mission.Exit!=null)
            foreach (int id in run.Evacuated)
            {
                if (!pieces.Remove(id,out var unit)) continue;
                LostMember(unit);
                queue.Remove(id);
            }
        if (!decided) return;
        Finished=true;
        winner=run.Winner;
    }
}
