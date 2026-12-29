namespace Redoubt;

public enum OrderKind { Attack, Retreat, Stop, Hold, Cover, Capture, Advance, Patrol, Assault, Barrage, FireLine, Ambush, Salvo }
public record Assignment(OrderKind Kind, int ReferenceId = -1);

public sealed partial class Battle
{
    internal static bool GroundOrder(OrderKind kind) =>
        kind is OrderKind.Capture or OrderKind.Cover or OrderKind.Advance or OrderKind.Patrol;

    // One command may cover troops, aircraft and fixed positions. Each
    // participant gets its own legal target from the same observation.
    public string Order(Side side, IEnumerable<int> ids, OrderKind kind, int? zone = null,
        Cell? point = null, Cell? end = null)
    {
        if (Paused || Finished)
            return "Partie angehalten";
        var view = Observe(side);
        var selected = view.CompleteBatteries(ids);
        var group = view.Own.Where(p => selected.Contains(p.Id) && p.Commandable(Tick)).OrderBy(p => p.Id).ToArray();
        if (group.Length == 0 || group.Length != selected.Count)
            return "Einsatzbereite Einheiten wählen";
        if (PlatoonOrder.MissionFor(kind)!=null)
        {
            var formations=CompletePlatoons(view,selected);
            if (formations.Length>1 || formations.Length==1 &&
                group.Any(p=>p.Kind.GroundTroop() && p.PlatoonNumber!=formations[0].Number))
            {
                var reports=new List<string>();
                var goals=new HashSet<Cell>();
                foreach (var formation in formations)
                {
                    var members=view.Members(formation.Number).Select(p=>p.Id).ToArray();
                    var destination=point;
                    if (kind==OrderKind.Advance && point is Cell goal && PointError(view,goal)==null && !goals.Add(goal))
                    {
                        // Each guide needs a separate rally point, also for
                        // the completion check of a queued move.
                        var leader=view.Own.Single(p=>p.Id==formation.Leader);
                        var sites=FixedSites(view);
                        destination=Nearby(goal,Platoon.Radius).Where(c=>!goals.Contains(c) &&
                            PointError(view,c)==null && !view.Own.Any(p=>HoldsPlace(p,c) ||
                                !LegacyMovement && p.Kind.Artillery() && GunPost(p)==c))
                            .OrderBy(c=>c.Distance(goal)).ThenBy(c=>leader.Cell.Distance(c))
                            .Where(c=>board.Route(leader.Cell,c,sites,breaches,leaveHouse:leader.Garrisoned)!=null)
                            .Cast<Cell?>().FirstOrDefault();
                        if (destination is Cell next) goals.Add(next);
                    }
                    reports.Add(Order(side,members,kind,zone,destination,end));
                    selected.ExceptWith(members);
                }
                if (selected.Count>0)
                {
                    var foot=group.Where(p=>selected.Contains(p.Id) && p.Kind.GroundTroop()).ToArray();
                    if (kind==OrderKind.Advance && point is Cell at && foot.Length>0)
                        reports.Add(March(foot,Observe(side),at,null,goals));
                    else reports.Add(Order(side,selected,kind,zone,point,end));
                }
                return string.Join(" · ",reports);
            }
        }
        if (kind==OrderKind.Attack && group.Any(p=>p.Kind.Artillery()))
        {
            int acceptedGuns=0;
            foreach (var battery in group.Where(p=>p.Kind.Artillery()).GroupBy(p=>p.BatteryNumber))
            {
                var shot=(from gun in battery
                          from enemy in view.Contacts
                          where (point==null || enemy.Occupies(point.Value)) && CanAttack(gun,enemy,view)
                          orderby enemy.Kind==Kind.Flame descending,gun.Cell.Distance(enemy.Cell),enemy.Id,gun.Id
                          select (Cell?)enemy.AimFrom(gun)).FirstOrDefault();
                if (shot is Cell aim) acceptedGuns+=AssignFire(battery,OrderKind.Barrage,[aim]);
            }
            var others=group.Where(p=>!p.Kind.Artillery()).Select(p=>p.Id).ToArray();
            string report=others.Length==0 ? "" : Order(side,others,kind,zone,point,end);
            return acceptedGuns>0 ? (report.Length>0 ? report+" · " : "")+$"Angriff · {acceptedGuns} Geschütze" :
                others.Length>0 ? report : "Kein sichtbarer Gegner erreichbar";
        }
        if (kind==OrderKind.Ambush)
            return Ambush(view,group,point);
        if (PlatoonOrder.MissionFor(kind) is Mission mission && SelectedGroundPlatoon(view,group) is Platoon platoon)
        {
            string? error=DirectPlatoon(side,platoon.Number,mission,point,end,zone);
            // F can also address selected guns, emplacements and planes.
            int supporting=0;
            if (mission==Mission.Attack)
                foreach (var unit in group.Where(p=>!p.Kind.GroundTroop()))
                    if (AttackTarget(unit,view,point)) supporting++;
            if (error!=null)
            {
                if (supporting>0) return $"Angriff   ·   {supporting} von {group.Length} bestätigt   ·   Zug unverändert";
                return error;
            }
            string missionLabel = $"{platoon.Number}. Zug · {platoons[(int)side][platoon.Number].Order!.Label}";
            if (supporting>0) missionLabel+=$" + {supporting} weitere";
            if (mission==Mission.Retreat && group.Any(p=>p.Flight!=null))
            {
                foreach (var plane in group.Where(p=>p.Flight!=null)) Withdraw(plane,view);
                missionLabel+=" + Rückflug";
            }
            return missionLabel;
        }
        if (kind is OrderKind.Barrage or OrderKind.Salvo)
        {
            if (point is not Cell aim || !board.Contains(aim))
                return "Ein Kartenfeld wählen";
            if (Map.TrenchVictory && Map.Headquarters(side.Other()).Contains(aim))
                return ProtectedHeadquarters;
            if (Map.Headquarters(side.Other()).Contains(aim) && group.All(p=>p.Kind==Kind.Heavy))
                return "Schwere Artillerie kann das gegnerische HQ nicht direkt anvisieren";
            if (view.FriendlyHouse(aim))
                return "Eigener Trupp im Gebäude";
            int guns = AssignFire(group,kind,[aim]);
            return guns==0 ? "Keine ausgewählte Artillerie in Reichweite" :
                (kind==OrderKind.Salvo ? "Feuerstoß" : "Trommelfeuer · Einzelfeld") +
                $"   ·   {guns} von {group.Count(p=>p.Kind.Artillery())} in Reichweite";
        }
        if (kind==OrderKind.FireLine)
        {
            if (point is not Cell first || end is not Cell last || first==last ||
                !board.Contains(first) || !board.Contains(last))
                return "Zwei verschiedene Kartenfelder wählen";
            var line = FireLine(first,last).RemoveAll(view.FriendlyHouse);
            int guns = AssignFire(group,kind,line);
            return guns==0 ? "Kein Feld der Linie in Reichweite" :
                $"Sperrfeuer   ·   {guns} von {group.Length} in Reichweite";
        }
        if (kind==OrderKind.Assault && !HasEnemyTrenches(Map,side)) return "Keine gegnerischen Gräben verfügbar";
        if (kind == OrderKind.Assault)
            return Assault(group,view,point);
        if (kind == OrderKind.Stop)
        {
            if (Command(side,selected,null) is string failure) return failure;
            var stopped=view.StopTargets(selected).ToArray();
            int personal=group.Length-stopped.Length;
            string detail=stopped.Any(p=>pieces[p.Id].PausedByPlatoon) ? "J setzt den Zug fort" : "Einzelaufträge beendet";
            return $"Halt · {stopped.Length} von {group.Length} · {detail}"+
                (personal>0 ? $" · {personal} mit Einzelauftrag unverändert" : "");
        }

        if (GroundOrder(kind) && !group.Any(p => p.Kind.GroundTroop()))
            return "Einen Bodentrupp wählen";
        if (kind is OrderKind.Advance or OrderKind.Patrol)
        {
            if (point == null || kind == OrderKind.Patrol && end == null)
                return kind == OrderKind.Advance ? "Marschziel wählen" : "Zwei Patrouillenpunkte wählen";
            return March(group,view,point.Value,kind == OrderKind.Patrol ? end : null);
        }
        if (kind == OrderKind.Capture)
        {
            if (zone is int number && (number < 0 || number >= Map.Zones.Count))
                return "Unbekannte Kontrollzone";
            if (zone == null && view.Control.All(owner => owner == side))
                return "Alle Zonen in eigener Hand   ·   Zum Verstärken direkt wählen";
            zone ??= NearestZone(group,view);
            if (zone == null)
                return "Keine freie oder gegnerische Kontrollzone erreichbar";
        }

        int given = 0;
        foreach (var unit in group)
        {
            bool accepted = kind switch
            {
                OrderKind.Attack => AttackTarget(unit,view,point),
                OrderKind.Retreat => Withdraw(unit with { PlatoonRetreat=false }, view),
                OrderKind.Hold => Hold(unit),
                OrderKind.Cover => SeekCover(unit, view),
                OrderKind.Capture => TakeZone(unit, view, zone!.Value),
                _ => false
            };
            if (accepted)
                given++;
        }
        if (given == 0)
            return kind switch
            {
                OrderKind.Attack => "Kein sichtbarer Gegner erreichbar",
                OrderKind.Cover => "Keine freie Deckung erreichbar",
                OrderKind.Hold => "Bodentrupp oder Stellung wählen",
                OrderKind.Capture => "Kein freier Platz an der Kontrollzone",
                _ => group.Any(CanRetreat) ? "Kein Rückzugsweg frei" : NoRetreatUnit
            };
        string label = kind switch
        {
            OrderKind.Attack => "Angriff", OrderKind.Retreat => "Rückzug",
            OrderKind.Hold => "Stellung halten", OrderKind.Cover => "In Deckung gehen",
            OrderKind.Capture => $"{(Map.TrenchVictory && !Map.IsNimy && (!Map.IsWinter || Map.WinterExercise) ? "Graben" : "Kontrollzone")} {(char)('A'+zone!.Value)}",
            _ => "Auftrag"
        };
        return $"{label}   ·   {given} von {group.Length} bestätigt";
    }

    public static bool CanBombard(Piece unit,Scenario map,Cell aim) =>
        !unit.Packed && unit.Kind.Artillery() && map.Board.Contains(aim) && unit.Stats.Reaches(unit.Cell,aim) &&
        !((map.TrenchVictory || unit.Kind==Kind.Heavy) && map.Headquarters(unit.Side.Other()).Contains(aim));

    // Decide whether F needs a field click before issuing (or queuing) an order.
    // Use the same contacts and target rules as AttackNearest, including smoke.
    public bool HasArtilleryTarget(BattleView view, IEnumerable<Piece> guns) =>
        guns.Any(gun => gun.Side==view.Side && gun.Kind.Artillery() && gun.Commandable(view.Tick) &&
            view.Contacts.Any(enemy => CanAttack(gun,enemy,view)));

    private static bool InAttackRange(Piece unit, Piece enemy, BattleView view)
    {
        if (unit.Kind.Mobile() && !unit.Kind.Artillery()) return true;
        var aim=enemy.AimFrom(unit);
        return unit.Kind.Artillery() ? CanBombard(unit,view.Map,aim) && !view.FriendlyHouse(aim) :
            unit.Stats.Reaches(unit.Cell,aim) && InFiringSector(unit,enemy);
    }

    private bool PlatoonSees(Piece unit,Piece enemy,BattleView view) =>
        unit.PlatoonNumber is int number && view.Members(number).Any(p=>Spots(p,enemy));

    // A platoon can approach a contact reported by one of its members.
    // Firing still requires the shooter's own line of sight in CanEngage.
    private bool CanAttack(Piece unit, Piece enemy, BattleView view,bool platoon=false) =>
        unit.Stats.Power > 0 && EligibleTarget(unit,enemy) &&
        // Enemy HQs stay marked on the map even when out of sight.
        (enemy.Kind!=Kind.HQ || view.SeesAnyTile(enemy)) &&
        InAttackRange(unit,enemy,view) &&
        (ClearSight(unit,enemy,spotting:!Map.TerrainSight && unit.Kind.Mobile() && !unit.Kind.Artillery() &&
            !unit.Stats.Reaches(unit.Cell,enemy.AimFrom(unit))) || platoon && PlatoonSees(unit,enemy,view));

    private bool AttackTarget(Piece unit,BattleView view,Cell? point,bool platoon=false) =>
        point is not Cell at ? AttackNearest(unit,view,platoon) :
        view.Contacts.Any(enemy=>enemy.Occupies(at) && CanAttack(unit,enemy,view,platoon) && AttackEnemy(unit,enemy,platoon));

    private bool AttackNearest(Piece unit, BattleView view,bool platoon=false)
    {
        int DistanceSquared(Cell c) => (c.X-unit.Cell.X)*(c.X-unit.Cell.X) + (c.Y-unit.Cell.Y)*(c.Y-unit.Cell.Y);
        foreach (var enemy in view.Contacts.Where(p => CanAttack(unit,p,view,platoon))
                     .OrderByDescending(p => p.Kind==Kind.Flame && unit.Stats.Reaches(unit.Cell,p.Cell))
                     .ThenByDescending(p => platoon && PlatoonSees(unit,p,view))
                     .ThenBy(p => DistanceSquared(p.Nearest(unit.Cell))).ThenBy(p => p.Id))
        {
            if (AttackEnemy(unit,enemy,platoon)) return true;
        }
        return false;
    }

    private bool AttackEnemy(Piece unit,Piece enemy,bool platoon)
    {
        if (Command(unit.Side,[unit.Id],enemy.AimFrom(unit))!=null) return false;
        if (!unit.Kind.Artillery())
            pieces[unit.Id]=pieces[unit.Id] with
            {
                Assignment=platoon ? new PlatoonAttack(enemy.Id) : new Assignment(OrderKind.Attack,enemy.Id)
            };
        return true;
    }

    private void UpdateAssignments()
    {
        // March orders turn or finish when moving onto the waypoint.
        bool NeedsUpdate(Piece p) => !p.Halted && p.Response == null && p.Passage == null &&
            (p.HoldingCover && !Shelter(p.Cell) || p.Assignment is { Kind: not OrderKind.Hold }
            and not PassageWork and not BridgeWork and not GunMove and not MarchOrder and not TrenchOrder and not FireOrder and not AmbushOrder);
        if (!pieces.Values.Any(NeedsUpdate))
            return;
        foreach (var side in Enum.GetValues<Side>())
        {
            var ordered = pieces.Values.Where(p => p.Side == side && NeedsUpdate(p)).ToArray();
            if (ordered.Length == 0)
                continue;
            var view = Observe(side);
            foreach (var unit in ordered)
            {
                if (unit.HoldingCover && !Shelter(unit.Cell))
                {
                    if (!SeekCover(unit,view)) Hold(unit,completed:true);
                    continue;
                }
                var job = unit.Assignment!;
                if (job.Kind is OrderKind.Cover or OrderKind.Capture)
                {
                    UpdatePositionOrder(unit,view,job);
                    continue;
                }
                if (job.Kind == OrderKind.Attack)
                {
                    var enemy = view.Contacts.FirstOrDefault(p => p.Id == job.ReferenceId);
                    if (enemy != null && CanAttack(unit,enemy,view,job is PlatoonAttack))
                    {
                        if (unit.Target is Cell mark && enemy.Occupies(mark))
                            continue;
                        if (Command(side,[unit.Id],enemy.AimFrom(unit)) == null)
                        {
                            pieces[unit.Id] = pieces[unit.Id] with { Assignment = job };
                            continue;
                        }
                    }
                }
                else if (job.Kind == OrderKind.Retreat)
                {
                    UpdateRetreat(unit,view,job);
                    continue;
                }
                // A lost contact never turns into a move to its last known position.
                ApplyCommand(side,[unit.Id],null);
            }
        }
    }
}
