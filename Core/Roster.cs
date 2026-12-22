namespace Redoubt;

public enum Side { Blue, Gold }
public enum Difficulty { Leicht, Normal, Schwer }
public enum Posture { Auto, Stand, Kneel, Prone }
public enum Kind { Infantry, Sniper, Flame, Sandbags, Nest, Light, Field, Heavy, Airfield, Biplane, Wire, Pioneer, Balloon, HQ, Barracks, Medic=16, Factory }

// All values are game balance parameters. Times use the fixed simulation clock.
public record Stats(string Name, string Description, int Cost, int Seconds, int Health,
    int Range, int Power, int Cooldown, int Sight = 5, int MinimumRange = 0, int AmmunitionCost = 0)
{
    public string Hint => MinimumRange == 0 ? Description : $"{MinimumRange}–{Range} Felder   ·   {Description}";
    public int BuildTicks => Seconds * Battle.TicksPerSecond;
    public bool Reaches(Cell from, Cell to)
    {
        int dx = from.X-to.X, dy = from.Y-to.Y;
        int squared = dx*dx+dy*dy;
        return squared >= MinimumRange*MinimumRange && squared <= Range*Range;
    }
}

public static class Roster
{
    public static IReadOnlyList<Kind> Construction { get; } =
        [Kind.Barracks, Kind.Factory, Kind.Airfield, Kind.Nest, Kind.Balloon, Kind.Wire, Kind.Sandbags];

    // The scenario and test catalogue also includes units ordered at production buildings.
    public static IReadOnlyList<Kind> Menu { get; } =
        [Kind.Infantry, Kind.Sniper, Kind.Flame, Kind.Sandbags, Kind.Nest,
         Kind.Light, Kind.Field, Kind.Heavy, Kind.Airfield, Kind.Biplane, Kind.Wire, Kind.Pioneer, Kind.Balloon, Kind.Barracks, Kind.Factory];

    private static readonly Dictionary<Kind, Stats> types = new()
    {
        [Kind.Infantry] = new("Infanterie", "Robuster Trupp für die Einnahme von Zonen", 28, 4, 140, 3, 12, 4),
        [Kind.Sniper] = new("Scharfschütze", "Großes Sichtfeld und hohe Reichweite", 80, 6, 80, 5, 24, 9, 7),
        [Kind.Flame] = new("Flammenwerfer", "38 Schaden · 19 auf Nachbarfeldern, auch für eigene Truppen", 90, 6, 120, 2, 38, 5),
        [Kind.Pioneer] = new("Pionier", "Baut und repariert Stellungen und Ballone im Umkreis", 75, 5, 110, 2, 7, 5),
        [Kind.Medic] = new("Sanitäter", "Unbewaffnet · Versorgt jeweils einen Verwundeten", 70, 5, 80, 0, 0, 0),
        [Kind.Wire] = new("Stacheldraht", "Verbindet sich mit Draht und sperrt das Feld", 20, 2, 95, 0, 0, 0, 2),
        [Kind.Sandbags] = new("Sandsäcke", "Bilden eine durchgehende Linie und geben Deckung", 35, 3, 200, 0, 0, 0),
        [Kind.Nest] = new("MG-Nest", "Verteidigt die Stellung auch gegen Flugzeuge", 110, 7, 240, 4, 9, 2),
        [Kind.Light] = new("Leichte Art.", "Bauten 2 × 2 · Im Freien 5 × 5", 120, 7, 150, 6, 18, 5, MinimumRange:4, AmmunitionCost:1),
        [Kind.Field] = new("Feldartillerie", "Bauten 3 × 3 · Im Freien 5 × 5", 155, 9, 170, 8, 29, 10, MinimumRange:4, AmmunitionCost:2),
        [Kind.Heavy] = new("Schwere Art.", "Alle 30 s · Streuung 5 × 5 · Bauten 4 × 4 · Im Freien 5 × 5", 630, 12, 180, 84, 55, 30*Battle.TicksPerSecond, MinimumRange:10, AmmunitionCost:4),
        [Kind.Factory] = new("Waffenfabrik", "2 × 2 Felder · Produziert drei Geschützklassen", 180, 12, 440, 0, 0, 0),
        [Kind.Airfield] = new("Flugplatz", "Hangar für einen Doppeldecker", 150, 9, 300, 0, 0, 0),
        [Kind.Biplane] = new("Doppeldecker", "Kehrt nach dem Auftrag zum Flugplatz zurück", 95, 6, 100, 3, 11, 4, 8),
        [Kind.Balloon] = new("Beobachtungsballon", "Fester Standort mit Sicht auf 12 Felder im Umkreis",
            100, 8, 90, 0, 0, 0, 12),
        [Kind.Barracks] = new("Kaserne", "Bildet Züge, Pioniere und Sanitäter aus", 120, 8, 320, 0, 0, 0),
        [Kind.HQ] = new("Hauptquartier", "Bei Verlust endet das Gefecht", 0, 0, 1600, 0, 0, 0, 6)
    };

    public static string Label(this Posture posture) => posture switch
    {
        Posture.Auto => "Automatisch", Posture.Stand => "Stehen",
        Posture.Kneel => "Knien", Posture.Prone => "Liegen",
        _ => throw new ArgumentOutOfRangeException(nameof(posture))
    };
    public static bool Barrier(this Kind kind) => kind is Kind.Wire or Kind.Sandbags;
    public static bool Repairable(this Kind kind) => kind.Outpost() || kind == Kind.Balloon;
    public static bool Outpost(this Kind kind) => kind == Kind.Nest || kind.Artillery();
    public static Stats Info(this Kind kind) => types[kind];
    public static bool Artillery(this Kind kind) => kind is Kind.Light or Kind.Field or Kind.Heavy;
    public static bool PlatoonOnly(this Kind kind) => kind is Kind.Infantry or Kind.Sniper or Kind.Flame;
    public static bool Trained(this Kind kind) => kind.GroundTroop();
    public static bool GroundTroop(this Kind kind) => kind is Kind.Infantry or Kind.Sniper or Kind.Flame or Kind.Pioneer or Kind.Medic;
    public static bool SupportRole(this Kind kind) => kind == Kind.Medic;
    public static bool Captures(this Kind kind) => kind.GroundTroop() && kind != Kind.Medic;
    public static bool Airborne(this Kind kind) => kind is Kind.Biplane or Kind.Balloon;
    public static bool CanEngageAir(this Kind kind) => kind is Kind.Infantry or Kind.Nest or Kind.Biplane;
    public static bool Mobile(this Kind kind) => kind.GroundTroop() || kind.Artillery() || kind == Kind.Biplane;
    public static Side Other(this Side side) => side == Side.Blue ? Side.Gold : Side.Blue;
}

public sealed partial record Piece(int Id, Side Side, Kind Kind, Cell Cell, int Health,
    int ReadyAt = 0, Cell? Target = null, int MoveAt = 0, int FireAt = 0, Posture Preference = Posture.Auto,
    int LastAttack = -100, int AlertUntil = 0)
{
    // Cosmetic only. Neither ordering nor planning reads the grade.
    public string Name => Stats.Name;
    public Cell? Opposite { get; init; }
    public Footprint Area => new(Cell,Opposite ?? Cell);
    public bool Occupies(Cell at) => Cell==at || Opposite!=null && Area.Contains(at);
    public Cell Nearest(Cell to) => Opposite==null ? Cell : Area.Nearest(to);
    internal Cell AimFrom(Piece actor)
    {
        if (Opposite==null)
            return Cell;
        if (actor.Target is Cell at && Occupies(at) && actor.Stats.Reaches(actor.Cell,at))
            return at;
        var nearest = Nearest(actor.Cell);
        return actor.Stats.MinimumRange>0 && !actor.Stats.Reaches(actor.Cell,nearest)
            ? Area.Cells().FirstOrDefault(c=>actor.Stats.Reaches(actor.Cell,c),nearest) : nearest;
    }

    public int? PlatoonNumber { get; init; }
    public Cell? Station { get; init; }
    public bool Joining { get; init; }
    public bool Waiting { get; init; }
    public bool FightingOnMarch { get; init; }
    internal bool PassingContact { get; init; }
    // While approaching a waiting place Target is the free tile, not the
    // protected destination. Keep the order even after reaching that tile.
    public Cell? WaitFor { get; init; }
    // Independent squads may accept a new job after reaching cover. Until
    // then a passing column still has no authority to move them.
    internal bool HoldingCover { get; init; }
    public int? Treating { get; init; }
    public int? PatientOrder { get; init; }
    public Cell? AidBase { get; init; }
    public CoverResponse? Response { get; init; }
    public int WarningUntil { get; init; }
    public Autonomy? Override { get; init; }
    public Duty? Duty { get; init; }
    public bool Halted { get; init; }
    public bool PausedByPlatoon => Assignment is PlatoonPause;
    public bool Advancing => Assignment is MarchOrder { Second:null } ||
        Kind.GroundTroop() && Assignment==null && Target!=null && Automatic==null && Duty==null &&
        WaitFor==null && !Entering && RepairOrder==null && PatientOrder==null && !WindowOrder && !Joining;
    public bool CanRelease => Halted || Assignment?.Kind == OrderKind.Hold || Automatic is { AfterRetreat:true };
    public bool Withdrawing => Assignment?.Kind==OrderKind.Retreat || Automatic is {AfterRetreat:true};
    // Both the march and the subsequent posting can belong to the guide.
    internal bool PlatoonRetreat { get; init; }
    public bool SupportingRetreat => Kind.SupportRole() && PlatoonNumber!=null && Automatic is {AfterRetreat:true};
    public bool Directed => Halted || WaitFor!=null || Entering || RepairOrder != null || PatientOrder != null ||
        Assignment is not SecuredPosition &&
        (Assignment != null || Target != null && Automatic == null && Duty == null);
    public Posting? Automatic { get; init; }
    public int GrenadeAt { get; init; }
    public Cell? LastAim { get; init; }
    public Flight? Flight { get; init; }
    public Assignment? Assignment { get; init; }
    public bool Entering { get; init; }
    public bool WindowOrder { get; init; }
    public bool Garrisoned { get; init; }
    public bool DefenceHouse { get; init; }
    public bool BoundToHouse => Garrisoned && !DefenceHouse;
    public bool HasHouseOrder => BoundToHouse || Entering && Assignment is not RetreatToPost and not {Kind:OrderKind.Cover};
    public bool CanLead(Mission task) => task==Mission.Cover ? !BoundToHouse : !HasHouseOrder;
    public bool CanFollowPlatoon => Kind.GroundTroop() && (!Directed || Assignment is PlatoonAttack) &&
        !CanRelease && !BoundToHouse;
    public bool CanTakeMission => CanFollowPlatoon || Assignment is PlatoonPause || PlatoonRetreat;
    // A personal post blocks the current formation, but a new mission can replace it.
    public bool CanStartMission => CanTakeMission ||
        Kind.GroundTroop() && CanRelease && !BoundToHouse && Assignment is not TrenchWork;
    public int? RepairOrder { get; init; }
    public int? Repairing { get; init; }
    public bool Damaged(int tick) => Kind.Repairable() && Ready(tick) && Health < Stats.Health;
    internal WinterWeather? Weather { get; init; }
    internal HollowSight? SightGround { get; init; }
    public bool Carrier { get; init; }
    public int Fatigue { get; init; }
    public bool Exhausted => Fatigue>=75;
    public bool Packed { get; init; }
    public Stats Stats { get; init; } = Kind.Info();
    public bool Ready(int tick) => tick >= ReadyAt;
    public bool Commandable(int tick) => Ready(tick) && (Kind.Mobile() || Kind.Outpost());
    public Cell? RollFrom { get; init; }
    public bool InTransit(int tick) => Kind.Artillery() && (MoveAt > tick || Assignment is GunMove && Target != null);
    public bool Firing(int tick) => Ready(tick) && tick - LastAttack < Battle.TicksPerSecond;
    public int BuildRadius(int tick) => !Ready(tick) || InTransit(tick) ? 0 : Kind switch
    {
        Kind.HQ => Battle.BaseRadius,
        Kind.Nest => Battle.NestRadius,
        Kind.Barracks or Kind.Factory or Kind.Airfield or Kind.Wire or Kind.Sandbags => Battle.ExtensionRadius,
        _ => Kind.Artillery() ? Battle.OutpostRadius : 0
    };
    public bool PioneerActive(int tick) => Kind == Kind.Pioneer && !Underground(tick) && Ready(tick) && MoveAt <= tick;
    internal bool Ducking { get; init; }
    internal bool Below { get; init; }
    public bool Underground(int tick) => Below || Shelter is { } visit && tick>=visit.InsideAt;
    internal bool Observing(int tick) => Ready(tick) && !Underground(tick) && Flight?.OnGround != true;
    public bool Sees(Cell cell, int tick) => Observing(tick) &&
        (Weather?.Sees(Nearest(cell),cell,Sight,tick) ?? Nearest(cell).Within(cell,Sight)) &&
        (!InFog || Weather==null || Nearest(cell).Within(cell,Sight)) &&
        (SightGround is not {} ground || Kind.Airborne() || ground.Clear(Nearest(cell),cell));
}

public record Impact(Cell From, Cell At, Kind Kind, bool Destroyed, Kind? Victim = null, Side? Loss = null)
{
    public bool Melee { get; init; }
    public bool Airborne => Victim?.Airborne() == true;
}
public partial record BattleView(Scenario Map, Side Side, int Tick, int Supply, int Income, Piece[] Own,
    Piece[] Contacts, Side?[] Control, Impact[] Impacts, IReadOnlySet<Cell> Breaches, bool Finished, string Outcome)
{
    public required Board Board { get; init; }
    public Autonomy DefaultAutonomy { get; init; } = Autonomy.Support;
    internal bool EarlySpecialists { get; init; }
    public Autonomy Level(Piece unit) => unit.Override ?? DefaultAutonomy;
    public MovingFront? Front { get; init; }
    public CaptureState[] Captures { get; init; } = [];
    public int[] Points { get; init; } = [];
    public int[] RivalPoints { get; init; } = [];
    public int Score => Points.Sum();
    public int RivalScore => RivalPoints.Sum();
    public IReadOnlyDictionary<Cell,int> BunkerHits { get; init; } = new Dictionary<Cell,int>();
    public bool UnlimitedSupply { get; init; }
    public IReadOnlyList<Toss> Throws { get; init; } = [];
    public IReadOnlyList<Explosion> Explosions { get; init; } = [];
    public IReadOnlyDictionary<int,TrainingLine> Training { get; init; } = new Dictionary<int,TrainingLine>();
    public required IReadOnlyDictionary<Cell, int> Houses { get; init; }
    public required IReadOnlyDictionary<Cell, Wreck> Wrecks { get; init; }

    public Piece? Aircraft(Cell field) => Own.FirstOrDefault(p => p.Flight?.Field == field);

    public static int Link(Cell from, Cell to) => (to.X-from.X,to.Y-from.Y) switch
    {
        (1,0) => 1, (0,1) => 2, (-1,0) => 4, (0,-1) => 8, _ => 0
    };

    // Four cardinal edges in clockwise order, starting at +X. Hidden sections
    // must not change the outline of an enemy position in the fog.
    public int Links(Side side, Kind kind, Cell cell)
    {
        int mask = 0;
        foreach (var piece in side == Side ? Own : Contacts)
        {
            if (piece.Kind != kind || !piece.Ready(Tick))
                continue;
            mask |= Link(cell,piece.Cell);
        }
        return mask;
    }

    // The renderer keeps one wreck at the anchor even for a four-cell building.
    public Wreck? WreckAt(Cell cell)
    {
        if (Wrecks.TryGetValue(cell,out var wreck)) return wreck;
        foreach (var (anchor,site) in Wrecks)
            if (site.Kind==Kind.Factory && Footprint.Site(site.Kind,anchor).Contains(cell) ||
                Finished && site.Kind==Kind.HQ && anchor==Map.Base(site.Side) && Map.Headquarters(site.Side).Contains(cell))
                return site;
        return null;
    }
    public bool Ruin(Cell cell) => Houses.GetValueOrDefault(cell, -1) == 0 || WreckAt(cell)!=null;
    public bool StandingHouse(Cell cell) => Houses.GetValueOrDefault(cell) > 0;
    public bool FriendlyHouse(Cell cell) => StandingHouse(cell) && Occupant(cell)?.Side==Side;
    public Piece? Occupant(Cell cell) => Own.FirstOrDefault(p => p.Garrisoned && p.Cell == cell)
        ?? Contacts.FirstOrDefault(p => p.Garrisoned && p.Cell == cell);
    public bool Shelter(Cell cell) => StandingHouse(cell) || Crater(cell) ||
        Board.Trenches.Contains(cell) && !Breaches.Contains(cell);
    public bool Cover(Cell cell) => Shelter(cell) || Ruin(cell);

    // Posture is a presentation of activity. Protection comes from the ground itself.
    public Posture Stance(Piece piece)
    {
        if (!piece.Kind.GroundTroop() || !piece.Ready(Tick))
            return Posture.Stand;
        if (piece.Garrisoned)
            return piece.Firing(Tick) ? Posture.Stand : Posture.Kneel;
        if (piece.Preference != Posture.Auto)
            return piece.Preference;
        if (piece.Automatic?.Prone==true)
            return Posture.Prone;
        if ((piece.Ducking || piece.Response is {Shell:true}) && !Cover(piece.Cell))
            return Posture.Prone;
        if (piece.Repairing != null || piece.Treating != null && piece.Station==null)
            return Posture.Kneel;
        if (Cover(piece.Cell))
            return Board.Trenches.Contains(piece.Cell) && piece.Firing(Tick) ?
                Posture.Stand : Posture.Kneel;
        if (piece.Station==piece.Cell && piece.PlatoonNumber is int n &&
            Platoons.Any(g=>g.Number==n && g.Order?.Task is Mission.Defend or Mission.Hold or Mission.Attack))
            return Posture.Kneel;
        if (piece.Assignment?.Kind == OrderKind.Hold && !piece.Firing(Tick))
            return Posture.Kneel;
        if (piece.AlertUntil > Tick || Tick - piece.LastAttack < 9)
            return piece.Kind == Kind.Sniper || piece.AlertUntil > Tick && piece.Kind == Kind.Infantry
                ? Posture.Prone : Posture.Kneel;
        return Posture.Stand;
    }

    public bool InTerritory(Cell cell)
    {
        for (int i = 0; i < Control.Length; i++)
            if (Control[i] == Side && cell.Within(Map.Zones[i].Cell, Battle.ZoneRadius))
                return true;
        if (Map.Lines[(int)Side].Buildable(cell,Breaches)) return true;
        foreach (var post in Own)
        {
            int radius=post.BuildRadius(Tick);
            if (radius>0 && post.Area.Within(cell,radius)) return true;
        }
        return false;
    }

    public bool CanPlace(Kind type, Cell cell)
    {
        if (Map.IsVerdun) return false;
        if (type.Artillery())
            return Own.Any(p => p.Kind == Kind.Factory && p.Ready(Tick) && p.Occupies(cell));
        if (type.Trained())
            return !type.PlatoonOnly() && Own.Any(p => p.Kind == Kind.Barracks && p.Ready(Tick) && p.Cell == cell);
        if (InTerritory(cell))
            return true;
        if (type.Mobile())
            return false;
        foreach (var pioneer in Own)
            if (pioneer.PioneerActive(Tick) && cell.Within(pioneer.Cell, Battle.PioneerRadius))
                return true;
        return false;
    }

    public float Ground(Cell cell) => Breaches.Contains(cell) ? Map.Grade(cell.X, cell.Y) - .07f :
        ShellCraters.Contains(cell) ? Map.Grade(cell.X,cell.Y)-Scenario.CraterDepth : Map.Elevation(cell);

    public bool Whiteout { get; init; }
    public IReadOnlyList<SnowTrack> Tracks { get; init; } = [];
    internal IReadOnlyDictionary<Cell,float>? SightSmoke { get; init; }
    private bool Observes(Piece p,Cell cell) => p.Sees(cell,Tick) &&
        (SightSmoke==null || Battle.SmokeClear(SightSmoke,p.Nearest(cell),cell));
    public bool SeesAnyTile(Piece target) => Own.Any(p => Observes(p,target.Nearest(p.Cell)));
    public bool Visible(Cell cell) => Own.Any(s => Observes(s,cell));

    // Same visibility query for an entire row-major mask. Visit only the
    // neighbourhood of each observer, including all edges of a large HQ.
    public void FillVisibility(Span<bool> visible)
    {
        int width = Board.Width, height = Board.Height;
        if (visible.Length!=width*height) throw new ArgumentException("Falsche Größe der Sichtmaske",nameof(visible));
        visible.Clear();
        foreach (var unit in Own)
        {
            if (!unit.Observing(Tick)) continue;
            var area = unit.Area;
            int r = unit.Sight+(Map.IsWinter ? 2 : 0);
            int right = Math.Min(width-1,area.Right+r), bottom = Math.Min(height-1,area.Bottom+r);
            for (int y=Math.Max(0,area.Top-r); y<=bottom; y++)
            for (int x=Math.Max(0,area.Left-r); x<=right; x++)
            {
                int i = y*width+x;
                if (!visible[i] && Observes(unit,new(x,y))) visible[i] = true;
            }
        }
    }

    // A conservative test for reusing the visibility mask. Read each observer
    // at its own tick, even when both snapshots share the same piece.
    public bool SameObservers(BattleView previous)
    {
        if (SightSmoke!=previous.SightSmoke || Whiteout!=previous.Whiteout || Map != previous.Map ||
            Board!=previous.Board || Side != previous.Side || Own.Length != previous.Own.Length)
            return false;
        for (int i = 0; i < Own.Length; i++)
        {
            var now = Own[i];
            var old = previous.Own[i];
            if (now.Area != old.Area || now.Sight != old.Sight ||
                now.Observing(Tick) != old.Observing(previous.Tick))
                return false;
        }
        return true;
    }
}
