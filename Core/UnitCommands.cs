namespace Redoubt;

public sealed partial class Battle
{
    internal bool Owns(Side side,int[] ids) =>
        ids.All(id=>pieces.TryGetValue(id,out var unit) && unit.Side==side);

    internal bool Accepts(Side side,PlayerCommand input) => input.Valid(Map) && Owns(side,input.Ids);

    public string? SetPosture(Side side, IEnumerable<int> ids, Posture preference)
    {
        if (Paused || Finished)
            return "Partie angehalten";
        if (preference is not (Posture.Auto or Posture.Kneel or Posture.Prone))
            return "Unbekannte Haltung";
        var group = ids.Distinct().Select(id => pieces.GetValueOrDefault(id)).ToArray();
        if (group.Any(p => p == null || p.Side != side || !p.Ready(Tick)))
            return "Einheit nicht verfügbar";
        if (!group.Any(p => p!.Kind.GroundTroop()))
            return "Zuerst einen Bodentrupp wählen";
        foreach (var member in group)
            if (member!.Kind.GroundTroop())
                pieces[member.Id] = member with
                {
                    Preference = preference,
                    Automatic = member.Automatic is { AfterRetreat:true } ? member.Automatic : null,
                    Target = member.Automatic is { AfterRetreat:false } ? null : member.Target
                };
        return null;
    }

    public string? Command(Side side, IEnumerable<int> ids, Cell? target, bool occupy = false)
    {
        var selected=ids.ToHashSet();
        if (selected.Any(id=>pieces.TryGetValue(id,out var p) && p.Kind.Artillery()))
            selected=Observe(side).CompleteBatteries(selected);
        return target==null && platoons[(int)side].Count>0 ? StopSelection(side,selected) :
            ApplyCommand(side,selected,target,occupy,halt:target==null,direct:true);
    }

    // Clearing an old order during a transition is distinct from a player's Halt.
    private string? ApplyCommand(Side side, IEnumerable<int> ids, Cell? target, bool occupy = false,
        bool halt = false, bool direct = false)
    {
        if (Paused || Finished)
            return "Partie angehalten";
        var group = ids.Distinct().ToArray();
        if (group.Length == 0)
            return "Zuerst eine Einheit wählen";
        if (target is Cell at && group.Length==1 && pieces.TryGetValue(group[0],out var medic) &&
            medic.Side==side && medic.Kind==Kind.Medic &&
            pieces.Values.FirstOrDefault(p=>p.Cell==at && p.PatientOf(medic,Tick)) is Piece patient)
            return Treat(medic,patient);
        if (occupy && target is Cell siteToEnter)
            return EnterHouse(side, group, siteToEnter);
        if (target is Cell building && houses.GetValueOrDefault(building) > 0 &&
            pieces.Values.Any(p => p.Garrisoned && p.Cell == building && p.Side == side))
            return "Eigener Trupp im Gebäude";
        var repair = pieces.Values.FirstOrDefault(p => p.Side == side && p.Cell == target && p.Damaged(Tick));
        bool repairGroup = repair != null && group.Any(id => pieces.GetValueOrDefault(id)?.Kind == Kind.Pioneer);
        bool balloon = target is Cell site && pieces.Values.Any(p => p.Cell == site &&
            p.Side != side && p.Kind == Kind.Balloon) && pieces.Values.Any(p => p.Side == side && p.Sees(site, Tick));
        // Only units that will receive the order need a route to its target.
        bool Participates(Piece unit) => (!balloon || unit.Kind.CanEngageAir()) &&
            (!repairGroup || unit.Kind == Kind.Pioneer);
        HashSet<Cell>? fixedSites = null;
        Dictionary<int,Cell>? waiting = null;
        foreach (int id in group)
        {
            if (!pieces.TryGetValue(id, out var piece) || piece.Side != side || !piece.Ready(Tick))
                return "Einheit nicht verfügbar";
            if (target is not Cell goal || !Participates(piece))
                continue;
            if (!Map.Board.Contains(goal))
                return "Außerhalb der Karte";
            if (Map.TrenchVictory && Map.Headquarters(side.Other()).Contains(goal))
                return ProtectedHeadquarters;
            if (piece.Packed) return "Gebirgskanone noch im Transport";
            if (piece.Kind==Kind.Heavy && Map.Headquarters(side.Other()).Contains(goal))
                return "Schwere Artillerie kann das gegnerische HQ nicht direkt anvisieren";
            if (!piece.Kind.Mobile() || piece.Kind.Artillery())
            {
                if (piece.Stats.Power == 0 || !piece.Stats.Reaches(piece.Cell,goal))
                    return piece.Kind.Artillery() ? $"Ziel muss {piece.Stats.MinimumRange} bis {piece.Stats.Range} Felder entfernt sein" :
                        "Ziel außerhalb der Reichweite";
                if (piece.Mount is { } mount && !Observe(side).Contacts.Any(c=>c.Kind.Airborne() && c.Occupies(goal)))
                {
                    if (mount.TurningTo!=null || !piece.InSector(goal))
                        return "Außerhalb des Feuerbereichs · MG mit Ausrichten schwenken";
                    if (!piece.Sees(goal,Tick) || !ClearSight(piece.Cell,goal)) return "Keine freie Sicht";
                }
                if (houses.GetValueOrDefault(goal)>0 || piece.Kind.Artillery())
                    continue;
                if (!Observe(side).Contacts.Any(c => c.Occupies(goal)))
                    return "Sichtbares gegnerisches Ziel wählen";
            }
            else if (piece.Kind.GroundTroop())
            {
                if (direct && !repairGroup && !balloon && board.Open(goal) && pieces.Values.Any(p=>p.Side==side &&
                    !group.Contains(p.Id) && HoldsPlace(p,goal)) && !Observe(side).Contacts.Any(p=>p.Occupies(goal)))
                {
                    waiting ??= [];
                    var path=WaitingRoute(Observe(side),piece,goal,waiting.Values.ToHashSet());
                    if (path==null) return "Kein freier Warteplatz";
                    waiting[id]=path.Length==0 ? piece.Cell : path[^1];
                    continue;
                }
                fixedSites ??= FixedSites(Map,side,pieces.Values.Where(p=>p.Side==side));
                int reach = houses.GetValueOrDefault(goal) > 0 ? piece.Stats.Range : repairGroup ? PioneerRadius : 0;
                if (board.Route(piece.Cell,goal,fixedSites,breaches,reach,leaveHouse:piece.Garrisoned) != null)
                    continue;
                // A visible target already in range needs no movement, even from a closed-in house.
                if (!piece.Stats.Reaches(piece.Cell,goal) || !Observe(side).Contacts.Any(c=>c.Occupies(goal)))
                    return "Ziel unerreichbar";
            }
        }
        if (balloon && !group.Any(id => pieces[id].Kind.CanEngageAir()))
            return "Für Ballone Infanterie, MG-Nest oder Doppeldecker wählen";
        if (!balloon && !repairGroup && target is Cell land && group.Any(id=>pieces[id].Kind.Artillery()))
            AssignFire(group.Select(id=>pieces[id]),OrderKind.Barrage,[land]);
        foreach (int id in group)
        {
            var unit = pieces[id];
            if (target!=null && unit.Kind.Artillery())
                continue;
            if (!Participates(unit))
                continue;
            if (unit.PlatoonNumber is int n)
            {
                var groups=platoons[(int)side];
                groups[n]=LeaveDetail(groups[n],id);
            }
            bool recall = unit.Flight != null && pieces.Values.Any(p =>
                p.Side == side && p.Kind == Kind.Airfield && p.Cell == target && p.Ready(Tick));
            pieces[id] = unit with
            {
                Station = null, Joining = false, Waiting = false, WaitFor = null, HoldingCover = false, FightingOnMarch = false,
                Treating = null, PatientOrder = null, AidBase = null,
                Response = null, Duty = null, Halted = halt && unit.Kind.GroundTroop(),
                MoveAt = unit.Packed && target==null ? Math.Max(unit.MoveAt,Tick+RollTicks) : unit.MoveAt,
                Target = recall ? null : target, Automatic = null, Entering = false, PlatoonRetreat = false,
                Assignment = null,
                WindowOrder = unit.Garrisoned && target is Cell aim && unit.Cell.Within(aim, unit.Stats.Range) &&
                    houses.GetValueOrDefault(aim) == 0 && pieces.Values.Any(p => p.Occupies(aim) && p.Side != side && !p.Concealed),
                Flight = !recall && target == unit.Target ? unit.Flight : unit.Flight?.Order(),
                RepairOrder = repairGroup ? repair!.Id : null, Repairing = null
            };
            queue.Remove(id);
            if (waiting!=null && waiting.TryGetValue(id,out var place))
                pieces[id]=WaitAt(pieces[id],target!.Value,place);
        }
        return null;
    }
}
