namespace Redoubt;

public partial record BattleView
{
    public IReadOnlyDictionary<int,ColumnGoal>? Column { get; init; }
    internal bool LegacyTrenches { get; init; }

    // A confirmed order replaces the piece even when reissued at the same target.
    // Observe also copies units under shell fire to hide the reaction deadline.
    internal IEnumerable<int> ChangedRecipients(BattleView before,IReadOnlySet<int> ids)
    {
        foreach (var unit in Own)
        {
            if (!ids.Contains(unit.Id)) continue;
            var previous=before.Own.FirstOrDefault(p=>p.Id==unit.Id);
            if (ReferenceEquals(previous,unit)) continue;
            if ((unit.Ducking || unit.Response?.Shell==true) && previous==unit) continue;
            yield return unit.Id;
        }
    }
}

public sealed partial class Battle
{
    // The trajectory audit consumes only this side's units and public totals
    // immediately after a step. Avoid constructing contacts and visual effects.
    internal (int Supply,int Score,int RivalScore,IEnumerable<Piece> Own) OwnState(Side side) =>
        (supply[(int)side], Map.TrenchVictory ? points[(int)side].Sum() : 0,
            Map.TrenchVictory ? points[(int)side.Other()].Sum() : 0, pieces.Values.Where(p=>p.Side==side));

    private bool SeenByOpponent(Piece target, Piece[] observers)
    {
        foreach (var observer in observers)
            if (observer.Side != target.Side && Spots(observer,target)) return true;
        return false;
    }

    public BattleView Observe(Side side)
    {
        using var timing = SimulationProfile.Current?.Views.Measure();
        Piece[] own = pieces.Values.Where(p => p.Side == side).ToArray();
        // Show the actual movement and posture, never an external shell's
        // destination, reaction deadline, warning flag or bunker itinerary.
        if (Options.Artillery!=0 || Options.Trial)
            for (int i=0;i<own.Length;i++)
                if (own[i] is { Response:{Shell:true} response } p)
                    own[i]=p.WarningUntil>Tick ? p with { Response=response with { Until=p.WarningUntil } } :
                        p with { Ducking=true, Below=p.Underground(Tick), Response=null };
        bool Visible(Cell c) => own.Any(p => p.Sees(c, Tick) && (!ClearLineRequired || ClearSight(p.Nearest(c),c)));
        var contacts = pieces.Values.Where(p => p.Side != side && (p.Kind == Kind.HQ || SeenByOpponent(p,own)))
            .Select(p => p with {
                RollFrom = p.RollFrom is Cell gate && Footprint.Site(Kind.Factory,gate).Cells().Any(Visible) ? gate : null,
                Target = null, Assignment = null, Automatic = null, Response = null, LastAim = null, Entering = false,
                WindowOrder = false, MoveAt = 0, FireAt = 0, GrenadeAt = 0, Preference = Posture.Auto,
                ManualBayonet = false, ContactBayonet = BayonetActive(p),
                PlatoonNumber = null, PlatoonRetreat = false, Station = null, Joining = false, Waiting = false, WaitFor = null,
                HoldingCover = false, DefenceHouse = false, FightingOnMarch = false, PassingContact = false,
                PatientOrder = null, Treating = null, AidBase = null, Passage = null,
                Flight = p.Flight?.Contact(), RepairOrder = null, Repairing = null,
                Mount=p.Mount?.Observed(), Lookout=false,
                BatteryNumber = 0, WarningUntil = 0, ArtilleryUntil = 0, Override = null, Duty = null, Halted = false }).ToArray();
        bool OriginVisible(Cell from, Kind kind) => kind.GroundTroop()
            ? own.Any(p=>p.Cell==from && p.Kind==kind) || contacts.Any(p=>p.Cell==from && p.Kind==kind)
            : Visible(from);
        var effects = impacts.Where(e => e.Loss == side || Visible(e.At))
            .Select(e => OriginVisible(e.From,e.Kind) ? e : e with { From = e.At }).ToArray();
        string result = !Finished ? "" : winner == null ? "Unentschieden" : winner == side ? "Sieg" : "Niederlage";
        return new BattleView(Map, side, Tick, supply[(int)side], Income(side), own, contacts,
            [.. control], effects, new HashSet<Cell>(breaches), Finished, result)
        {
            VerdunStatus=Map.IsVerdun ? Status(side) : null,
            FrontReport=fronts?[(int)side].Report,
            Assessment=fronts?[(int)side].Plan.Last,
            Column=Campaign?.Mission.Exit!=null ? Campaign.VisibleColumn(side,side==Side.Blue ? own : contacts) : null,
            Bridges=VisibleBridges(side), Mist=Mist, BridgeBattle=BridgeBattle,
            MonsArrivals=Campaign?.Mission.Id==Chapter.MonsRetreat ? Campaign.Arrivals : 0,
            Whiteout=weather?.Storm(Tick)==true,
            Options=Options, Weather=conditions,
            Forecast=changeAt>Tick && changeAt-Tick<=5*TicksPerSecond ? nextConditions : null,
            ChangeIn=changeAt>Tick && changeAt-Tick<=5*TicksPerSecond ? changeAt-Tick : 0,
            Facilities=VisibleFacilities(side,contacts), Obstacles=obstacles,
            SightSmoke=ClearLineRequired && haze.Count>0 ? new Dictionary<Cell,float>(haze) : null,
            Tracks=trail.Count==0 ? [] : trail.Values.Where(t=>Visible(t.Cell) && Visible(t.From)).ToArray(),
            Platoons = [..platoons[(int)side].Values.Where(g=>g.Leader!=null).OrderBy(g=>g.Number)],
            OwnPressure=pressure is { Count:>0 } ? own.Where(p=>pressure.ContainsKey(p.Id))
                .ToDictionary(p=>p.Id,Pressure) : null,
            Forming=platoons[(int)side].Values.Count(g=>g.Leader==null),
            DefaultAutonomy = defaults[(int)side],
            EarlySpecialists = earlySpecialists,
            Captures = [.. captures], Front = front,
            Points = Map.TrenchVictory ? [.. points[(int)side]] : [],
            RivalPoints = Map.TrenchVictory ? [.. points[(int)side.Other()]] : [],
            BunkerHits = new Dictionary<Cell,int>(bunkerHits),
            Board = board, LegacyTrenches=LegacyTrenches,
            ShellCraters = shellCraters, UnlimitedSupply = Rules.UnlimitedSupply,
            Ammunition = ammunition[(int)side],
            Connection=connections?[(int)side],
            Incoming = [..incoming],
            Throws = throws.Where(t=>OriginVisible(t.From,Kind.Infantry)).ToArray(),
            Explosions = explosions.Where(e => Visible(e.At) ||
                own.Any(p=>p.Cell.Within(e.At,e.Width) || e.Kind.Artillery() &&
                    p.Kind.GroundTroop() && ArtilleryEffect.InRange(e.At,p.Cell))).ToArray(),
            Lines = [..lines[(int)side]],
            Training = training.Where(t=>pieces[t.Key].Side==side).ToDictionary(),
            Houses = new Dictionary<Cell, int>(houses),
            Wrecks = wrecks.Where(pair => pair.Value.Kind == Kind.HQ ||
                pair.Value.Side == side || Visible(pair.Key) || pair.Value.Kind==Kind.Factory &&
                Footprint.Site(Kind.Factory,pair.Key).Cells().Any(Visible)).ToDictionary()
        };
    }
}
