namespace Redoubt;

public sealed record BattleRules(bool Computer, bool SwitchSides, bool UnlimitedSupply, bool Score)
{
    public static readonly BattleRules Regular = new(true,false,false,true);
    public static readonly BattleRules FreePractice = new(false,true,true,false);
}

public sealed partial class Battle
{
    public const int TicksPerSecond = 4;
    public const int BaseRadius = 7;
    public const int NestRadius = 5;
    public const int ExtensionRadius = 2;
    internal const string OccupiedSite = "Feld belegt";
    public const int OutpostRadius = 3;
    public const int PioneerRadius = 3;
    public const int ZoneRadius = 3;
    public const int StartingSupply = 340;
    private const int SupplyLimit = 9999;
    public const int BaseIncome = 5;
    public const int ZoneIncome = 3;
    private readonly Dictionary<int, Piece> pieces = [];
    private readonly int[] supply = [StartingSupply, StartingSupply];
    private readonly List<Impact> impacts = [];
    private readonly bool earlySpecialists;
    private readonly Side?[] control;
    private readonly HashSet<Cell> breaches = [];
    private Board board;
    private readonly Dictionary<Cell, int> houses = [];
    private readonly Dictionary<Cell, Wreck> wrecks = [];
    private int nextId;

    public Scenario Map { get; }
    public int Seed { get; }
    // Older input recordings must reconstruct the original traffic and orders.
    internal bool LegacyMovement { get; init; }
    internal bool LegacyTrenches { get; init; }
    internal bool LegacyReplacements { get; init; }
    public BattleRules Rules { get; }
    public int Tick { get; private set; }
    public bool Paused
    {
        get;
        set
        {
            if (value!=field) evaluatorRevision++;
            field=value;
        }
    }
    public bool Finished { get; private set; }
    private Side? winner;

    public Battle(Scenario map, int seed = 1916, bool practice = false)
        : this(map,seed,practice,setup:0) { UseOpenings=!practice; }

    internal Battle(Scenario map,int seed,bool practice,int setup)
        : this(map,seed,practice,practice ? Practice.Starts(map,setup) :
            map.IsNimy ? BridgeStarts() :
            map.WinterExercise ? map.Starts.Where(p=>p.Kind==Kind.HQ) : map.Starts)
    {
        if (map.IsVerdun) { DeployVerdun(); return; }
        if (map.IsNimy)
        {
            PrepareNimy(practice && setup<CampaignMission.NimyChapters.Count ? CampaignMission.NimyChapters[setup].Id : null);
            return;
        }
        if (!practice)
        {
            if (map.WinterExercise) DeployPlatoons();
            return;
        }
        if (map.IsWinter)
        {
            PrepareWinter(CampaignMission.Winter[setup].Id);
            foreach (var side in Enum.GetValues<Side>()) FormStartingPlatoon(side);
        }
        else DeployPlatoons();
    }

    internal Battle(Scenario map, int seed, bool practice, IEnumerable<Deployment> starts)
        : this(map,seed,practice ? BattleRules.FreePractice : BattleRules.Regular,starts) { }

    internal Battle(Scenario map, int seed, BattleRules rules, IEnumerable<Deployment> starts,
        int reserves=InitialReserves)
    {
        replacements=[reserves,reserves];
        if (rules.Computer && rules.SwitchSides)
            throw new ArgumentException("Mit Computergegner ist kein Seitenwechsel möglich.");
        // A stable opening for both sides in a replay. Varying the plan
        // must never consume randomness from combat or terrain.
        Seed = seed;
        earlySpecialists = (seed & 1)==0;
        Random Stream(int value) => map.IsVerdun ? new CountedStream(value) : new Random(value);
        incidents = Stream(seed);
        medicalRoll = Stream(seed ^ 0x741d);
        coverRoll = Stream(seed ^ 0xC0DE);
        movingRoll = Stream(seed ^ 0x2851);
        bayonetRoll = Stream(seed ^ 0x4B19);
        ambushRoll = Stream(seed ^ 0x26B3);
        visualRoll = Stream(seed ^ 0x5E71);
        grenadeRoll = Stream(seed ^ 0x37A1);
        lineRoll = Stream(seed ^ 0x41F3);
        scatter = Stream(seed ^ 0x564f);
        Map = map;
        Rules = rules;
        if (map.IsWinter) weather=new(seed,Chapter.PassAttack);
        if (map.IsNimy) crossings=[new(true),new(true),new(false)];
        board = map.Board;
        foreach (var cell in map.Board.Cells())
            if (map.Terrain(cell) == '#')
                houses[cell] = map.IsNimy ? Buildings.HouseHealth : Buildings.InitialHealth(cell);
            else if (map.Terrain(cell) == 'r')
                houses[cell] = 0;
        control = new Side?[map.Zones.Count];
        captures = new CaptureState[map.Zones.Count];
        points = [new int[map.Zones.Count],new int[map.Zones.Count]];
        if (Map.IsVerdun) { fronts=[new(Side.Blue),new(Side.Gold)]; allocation=[]; }
        foreach (var start in starts)
            Add(start.Side, start.Kind, start.Cell, 0);
        if (map.IsNimy)
        {
            RefreshBoard();
            AdjustMist();
        }
        OrganizeGuns();
        UpdateControl();
    }

    internal void Add(Side side, Kind kind, Cell cell, int readyAt, int? health = null,int batteryNumber=0)
    {
        if (!(Campaign?.Mission.Allows(side,kind) ?? Map.Allows(side,kind)) && (Tick!=0 || !Options.Needs(kind)))
            throw new ArgumentException($"{kind} ist für {side} auf der Karte {Map.Name} nicht verfügbar.");
        pieces.Add(nextId, new Piece(nextId, side, kind, cell, health ?? kind.Info().Health, readyAt)
        {
            BatteryNumber = kind.Artillery() ? (batteryNumber>0 ? batteryNumber : FreeBatteryNumbers(side).FirstOrDefault(nextId+1)) : 0,
            Stats = Map.Info(kind), Weather=weather, InFog=conditions==Conditions.Fog,
            Mount=Options.Sectors && kind==Kind.Nest ? GunMount.Initial(Map,side) : null,
            SightGround=Map.GroundSight ? new(Map,board) : null,
            Opposite = kind==Kind.Factory ? Footprint.Site(kind,cell).Opposite :
                kind==Kind.HQ && Map.Headquarters(side).Opposite!=cell
                ? Map.Headquarters(side).Opposite : null,
            Flight = kind == Kind.Biplane ? Flight.Parked(Map.Board, cell) : null
        });
        allocation?.Add(nextId);
        nextId++;
    }

    private int Income(Side side) => BaseIncome + ZoneIncome * control.Count(owner => owner == side);

    private void CreditSupply(Side side,int amount)
    {
        int owner=(int)side;
        supply[owner]=Math.Min(SupplyLimit,supply[owner]+amount);
    }

    public void Advance()
    {
        if (Paused || Finished)
            return;
        DelegateOrders();
        if (Paused) return;
        Tick++;
        if (weather!=null) WinterTick();
        if (Map.IsNimy && Tick<=60*TicksPerSecond) AdjustMist();
        if (Options!=default) AdvanceConditions();
        impacts.Clear();
        ArrangeFormations();
        // A completed personal order must not reactivate the previous platoon mission.
        List<int>? personal=null;
        if (platoons[0].Count+platoons[1].Count>0)
            foreach (var unit in pieces.Values)
                if (unit.PlatoonNumber!=null && unit.Directed && !unit.CanStartMission)
                    (personal ??= []).Add(unit.Id);
        PrepareAid();
        SpreadMarches();
        UpdateWaitingPlaces();
        Move();
        if (Options.Facilities) UpdateFacilities();
        Heal();
        LeaveShelters();
        Repair();
        if (Rolling is { } plan && !battery.All(OnLine)) CancelRolling(plan.Side);
        ResolveCombat();
        if (impacts.Any(i=>i.Destroyed && i.Kind.Artillery()))
            LeaveShelters();
        if (Options.Passages) UpdatePassages();
        if (Map.IsNimy) UpdateBridges();
        if (Options.Facilities) CheckFacilities();
        UpdateHaze();
        React();
        UpdateControl();
        UpdateConnections();
        UpdateCampaign();
        if (Journal!=null) UpdateJournal(Journal);
        if (Finished) return;

        UpdateAssignments();
        if (personal!=null)
            foreach (int id in personal)
                if (pieces.TryGetValue(id,out var member) && member.CanFollowPlatoon)
                    Hold(member);

        if (Tick%TicksPerSecond==0 && !Rules.UnlimitedSupply)
            foreach (var side in Enum.GetValues<Side>())
                CreditSupply(side,Income(side));
        if ((!Rules.UnlimitedSupply || Options.Facilities) && (Tick%DeliveryTicks==0 || connections!=null || Map.IsVerdun))
            DeliverAmmunition();
        UpdateLines();
        UpdateTraining();
        UpdatePostings();
    }
}
