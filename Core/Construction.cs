using System.Collections.Immutable;

namespace Redoubt;

public sealed record ConstructionLine(Kind Kind, ImmutableArray<Cell> Cells, int Next = 0)
{
    public IEnumerable<Cell> Pending => Cells.Skip(Next);
}

public partial record BattleView
{
    public IReadOnlyList<ConstructionLine> Lines { get; init; } = [];
}

public sealed partial class Battle
{
    private readonly List<ConstructionLine>[] lines = [[],[]];
    private readonly int?[] buildingSection = [null,null];

    // Follow every grid edge crossed by the pointer segment. Resolve corner
    // ties in reverse order on the way back so all pieces join on a side.
    public static ImmutableArray<Cell> ConstructionPath(Cell start, Cell end)
    {
        int dx=end.X-start.X, dy=end.Y-start.Y, width=Math.Abs(dx), height=Math.Abs(dy);
        var cells = ImmutableArray.CreateBuilder<Cell>(width+height+1);
        cells.Add(start);
        int x=0,y=0;
        while (x<width || y<height)
        {
            int cross = (2*x+1)*height - (2*y+1)*width;
            if (cross<0 || cross==0 && dx>0) x++;
            else y++;
            cells.Add(new(start.X+x*Math.Sign(dx),start.Y+y*Math.Sign(dy)));
        }
        return cells.MoveToImmutable();
    }

    public static string? SectionError(BattleView view, Kind kind, Cell cell) =>
        view.Lines.Any(line=>line.Pending.Contains(cell)) ? "Abschnitt bereits geplant" :
            PlacementError(view,kind,cell);

    public string? OrderLine(Side side, Kind kind, Cell start, Cell end)
    {
        if (Paused || Finished) return "Partie angehalten";
        if (!kind.Barrier() || start==end || !board.Contains(start) || !board.Contains(end))
            return "Zwei verschiedene Felder für die Baulinie wählen";
        var view = Observe(side);
        var cells = ConstructionPath(start,end);
        foreach (var cell in cells)
            if (SectionError(view,kind,cell) is string error)
                return error;
        lines[(int)side].Add(new(kind,cells));
        StartSection(side);
        return null;
    }

    private void UpdateLines()
    {
        if (lines[0].Count>0) StartSection(Side.Blue);
        if (lines[1].Count>0) StartSection(Side.Gold);
    }

    private void StartSection(Side side)
    {
        int owner = (int)side;
        if (buildingSection[owner] is int id && pieces.TryGetValue(id,out var section) && !section.Ready(Tick))
            return;
        var queue = lines[owner];
        var view = Observe(side);
        while (queue.Count>0)
        {
            var line = queue[0];
            var cell = line.Cells[line.Next];
            bool valid = PlacementError(view,line.Kind,cell)==null &&
                !pieces.Values.Any(p=>p.Kind!=Kind.Biplane && p.BlocksSite(cell));
            if (valid && !Rules.UnlimitedSupply && supply[owner]<line.Kind.Info().Cost)
                return;
            if (line.Next+1==line.Cells.Length) queue.RemoveAt(0);
            else queue[0] = line with { Next=line.Next+1 };
            if (valid && Place(side,line.Kind,cell))
            {
                buildingSection[owner] = nextId-1;
                return;
            }
        }
    }

    public static string? PlacementError(BattleView view, Kind kind, Cell cell)
    {
        if (view.Map.FixedRosterReason is string reason) return reason;
        if (!kind.Trained() && !Roster.Menu.Contains(kind))
            return "Nicht baubar";
        if (view.Finished)
            return "Partie beendet";
        if (kind.PlatoonOnly())
            return NeedsPlatoon;
        if (kind.Trained() || kind.Artillery())
            return view.CanPlace(kind,cell) ? null : kind.Artillery()
                ? "Fertige eigene Waffenfabrik wählen" : "Fertige eigene Kaserne wählen";
        if (kind == Kind.Biplane)
        {
            if (!view.Own.Any(p => p.Kind == Kind.Airfield && p.Cell == cell && p.Ready(view.Tick)))
                return "Fertigen eigenen Flugplatz wählen";
            if (view.Aircraft(cell)!=null)
                return "Diesem Flugplatz ist bereits ein Doppeldecker zugeordnet";
        }
        if (!kind.Barrier() && !view.UnlimitedSupply && view.Supply < kind.Info().Cost)
            return "Zu wenig Nachschub";
        if (kind == Kind.Biplane)
            return null;
        var site = Footprint.Site(kind,cell);
        foreach (var c in site.Cells())
        {
            if (!view.Board.Open(c))
                return "Kein freier Baugrund";
            if (!view.CanPlace(kind, c))
                return "Außerhalb des eigenen Baubereichs";
            if (view.Board.Trenches.Contains(c) || view.Map.RoughGround.Contains(c) || view.ShellCraters.Contains(c))
                return "Für Bauten ebenes Gelände wählen";
            if (view.Map.Zones.Any(z => z.Cell == c))
                return "Zonenmitte freihalten";
            if (view.Own.Concat(view.Contacts).Any(p => p.BlocksSite(c) && p.Kind != Kind.Biplane))
                return OccupiedSite;
        }
        if (kind==Kind.Factory && !Exits(site).Any(c=>GunGround(view.Board,view.Map,view.ShellCraters,c) &&
            !view.Own.Concat(view.Contacts).Any(p=>!p.Kind.Mobile() && p.Occupies(c))))
            return "Ausfahrt vor dem Werkstor freihalten";
        return null;
    }

    public static Cell? AirfieldNearHQ(BattleView view)
    {
        var area = view.Map.Headquarters(view.Side);
        var home = area.Anchor;
        // Leave room between the suggestion and the HQ model and label.
        var anchor = home with { X = home.X + 2 * Math.Sign(view.Map.Base(view.Side.Other()).X - home.X) };
        Cell? best = null;
        int distance = int.MaxValue;
        for (int y = area.Top - BaseRadius; y <= area.Bottom + BaseRadius; y++)
        for (int x = area.Left - BaseRadius; x <= area.Right + BaseRadius; x++)
        {
            var site = new Cell(x,y);
            if (!area.Within(site, BaseRadius) || site.Distance(anchor)>=distance ||
                PlacementError(view, Kind.Airfield, site) != null)
                continue;
            // Keep the hangar clear of the raised banks if a second site
            // is available. This is a preference, not a building restriction.
            int score = site.Distance(anchor);
            if (Board.Cardinal(site).Any(view.Board.Trenches.Contains))
                score += 2;
            if (score>=distance)
                continue;
            best = site;
            distance = score;
        }
        return best;
    }

    public string? Build(Side side, Kind kind, Cell cell,Cell? aim=null)
    {
        if (Paused)
            return "Partie pausiert";
        if (aim is Cell goal && (!Options.Sectors || kind!=Kind.Nest || !board.Contains(goal) || goal==cell))
            return "Ungültige MG-Richtung";
        var error = PlacementError(Observe(side), kind, cell);
        if (error != null)
            return error;
        if (kind.Barrier())
            return "Anfang und Ende der Baulinie wählen";
        if (kind.Trained() || kind.Artillery())
        {
            var post = pieces.Values.Single(p => p.Side==side && p.Kind==(kind.Artillery() ? Kind.Factory : Kind.Barracks)
                && p.Occupies(cell));
            return Train(side,post.Id,kind);
        }
        if (!Place(side,kind,cell)) return OccupiedSite;
        if (aim is Cell direction)
            pieces[nextId-1]=pieces[nextId-1] with { Mount=new(GunMount.Direction(cell,direction),true) };
        return null;
    }

    private Cell? WreckAnchor(Cell cell)
    {
        if (wrecks.ContainsKey(cell)) return cell;
        foreach (var (anchor,site) in wrecks)
            if (site.Kind==Kind.Factory && Footprint.Site(site.Kind,anchor).Contains(cell))
                return anchor;
        return null;
    }

    private bool Place(Side side, Kind kind, Cell cell)
    {
        if (kind!=Kind.Biplane)
        {
            // Hidden occupants must not leak into previews or cost supply.
            var site = Footprint.Site(kind,cell);
            if (site.Cells().Any(c=>pieces.Values.Any(p=>p.BlocksSite(c) && p.Kind!=Kind.Biplane)))
                return false;
            foreach (var c in site.Cells())
            {
                if (WreckAnchor(c) is Cell wreck) wrecks.Remove(wreck);
                houses.Remove(c);
            }
        }
        if (!Rules.UnlimitedSupply)
            supply[(int)side] -= kind.Info().Cost;
        Add(side, kind, cell, Tick + kind.Info().BuildTicks);
        return true;
    }

    public string? Dismantle(Side side, int id)
    {
        if (Map.IsVerdun) return "Feste Aufstellung bei Verdun";
        if (Map.FixedRosterReason is string reason) return reason;
        if (Paused || Finished || !pieces.TryGetValue(id, out var piece) || piece.Side != side ||
            piece.Kind == Kind.HQ || piece.Ready(Tick) && piece.Kind.Mobile() &&
            (!piece.Kind.Artillery() || piece.InTransit(Tick) || pieces.Values.Any(p=>p.Side==side &&
                p.Id!=id && p.BatteryNumber==piece.BatteryNumber)))
            return "Kein eigener Bau ausgewählt";
        if (piece.Kind==Kind.Airfield && pieces.Values.FirstOrDefault(p=>
            p.Side==side && p.Flight?.Field==piece.Cell) is Piece plane)
            pieces.Remove(plane.Id);
        RemoveTraining(piece);
        pieces.Remove(id);
        if (!Rules.UnlimitedSupply && !piece.Ready(Tick))
            CreditSupply(side,piece.Stats.Cost/2);
        return null;
    }

    public const int RepairPerTick = 2;

    private void Repair()
    {
        // Explicit orders get priority. Multiple crews cannot multiply the rate on one site.
        var claimed = new HashSet<int>();
        foreach (var crew in pieces.Values.Where(p => p.PioneerActive(Tick) && p.Response==null && p.Assignment is not PassageWork and not BridgeWork)
                     .OrderBy(p => p.RepairOrder == null).ThenBy(p => p.Id).ToArray())
        {
            var site=RepairSite(crew,claimed);
            if (site == null)
            {
                if (crew.Repairing != null)
                    pieces[crew.Id] = crew with { Repairing = null };
                continue;
            }
            claimed.Add(site.Id);
            int hp = Math.Min(site.Stats.Health, site.Health + RepairPerTick);
            pieces[site.Id] = site with { Health = hp };
            pieces[crew.Id] = hp == site.Stats.Health
                ? crew with { Target = null, RepairOrder = null, Repairing = null }
                : crew with { Repairing = site.Id };
        }
    }

    private Piece? RepairSite(Piece crew,IReadOnlySet<int> claimed)
    {
        if (crew.RepairOrder==null && (crew.Target!=null || Level(crew)<Autonomy.Support ||
            crew.Halted || crew.Automatic is { Bunker:not null } or { Prone:true } ||
            crew.Joining || crew.Station is Cell post && post!=crew.Cell ||
            (crew.Station!=null || crew.Assignment?.Kind==OrderKind.Hold) && pieces.Values.Any(p=>CanEngage(crew,p))))
            return null;
        return pieces.Values.Where(p=>p.Side==crew.Side && p.Damaged(Tick) &&
                p.Cell.Within(crew.Cell,PioneerRadius) && !claimed.Contains(p.Id) &&
                (crew.RepairOrder==null || p.Id==crew.RepairOrder))
            .MinBy(p=>((float)p.Health/p.Stats.Health,p.Id));
    }
}
