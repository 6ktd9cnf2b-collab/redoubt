namespace Redoubt;

public sealed partial class Battle
{
    // Partial selections always issue personal orders, including to the anchor.
    public static Platoon? SelectedPlatoon(BattleView view, IReadOnlySet<int> ids)
    {
        if (ids.Count==0 || view.Platoons.Length==0) return null;
        return view.Platoons.FirstOrDefault(g=>g.Leader is int id && ids.Contains(id) &&
            ids.SetEquals(view.Members(g.Number).Select(p=>p.Id)));
    }

    // M, U, D, V, F, Z and T address the foot troops. An accompanying gun or
    // aircraft cannot turn a mission into individual orders for the men.
    public static Platoon? SelectedGroundPlatoon(BattleView view, IEnumerable<Piece> units) =>
        view.Platoons.Length==0 ? null :
            SelectedPlatoon(view,units.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToHashSet());

    public static Platoon[] CompletePlatoons(BattleView view,IReadOnlySet<int> ids) =>
        view.Platoons.Where(g=>g.Leader is int id && ids.Contains(id) &&
            view.Members(g.Number).All(p=>ids.Contains(p.Id))).OrderBy(g=>g.Number).ToArray();

    // Let a temporary reaction finish before assigning the next post.
    // A retreat is issued only once and must reach those members as well.
    private static bool Available(Piece p) => p.CanFollowPlatoon && p.Response==null;

    public string? DirectPlatoon(Side side, int number, Mission task, Cell? point=null,
        Cell? end=null, int? zone=null)
    {
        if (Paused || Finished) return "Partie angehalten";
        var groups = platoons[(int)side];
        if (!groups.TryGetValue(number,out var group) || group.Leader==null) return "Zug nicht verfügbar";
        if (!Enum.IsDefined(task)) return "Unbekannter Zugauftrag";
        // Evaluate the new mission with completed posts and previous manoeuvres
        // lifted, even if every member is holding. Restore them on rejection.
        var prior=PlatoonMembers(side,number).Where(p=>p.CanStartMission &&
            (p.CanRelease || p.Assignment is PlatoonAttack || p.PlatoonRetreat)).ToArray();
        foreach (var unit in prior) pieces[unit.Id]=EndManoeuvre(unit);
        var previous=group;
        group=WithAnchor(group,PlatoonMembers(side,number).ToArray());
        var guide=pieces[group.Leader!.Value];
        groups[number]=group;
        var error=!guide.CanTakeMission ? "Alle Trupps gebunden" :
            !guide.CanLead(task) ? "Zuerst das Gebäude verlassen" :
            IssueMission(Observe(side),group,guide,task,point,end,zone);
        if (error!=null)
        {
            groups[number]=previous;
            foreach (var unit in prior) pieces[unit.Id]=unit;
        }
        return error;
    }

    private string? IssueMission(BattleView view,Platoon group,Piece guide,Mission task,Cell? point,Cell? end,int? zone)
    {
        var side=view.Side;
        int id=guide.Id,number=group.Number;
        var groups=platoons[(int)side];
        var members=PlatoonMembers(side,number).ToArray();
        if (task is Mission.Hold or Mission.Attack)
            return SecureGround(view,group,guide,members,task,point);
        if (task==Mission.Cover)
            return CoverPlatoon(view,group,guide,members);
        if (task==Mission.Assault)
            return StormTrench(view,group,guide,members,point);
        if (task==Mission.Retreat)
            return WithdrawPlatoon(view,group,guide,members,false) ? null : "Kein Rückzugsweg frei";
        if (task==Mission.Capture)
        {
            var fighters=members.Where(p=>p.CanFollowPlatoon && p.Kind.Captures()).ToArray();
            if (fighters.Length==0) return "Kein freier Trupp zur Einnahme";
            zone ??= NearestZone(fighters,view);
            if (zone is not int i || i<0 || i>=Map.Zones.Count)
                return "Keine erreichbare Kontrollzone";
            point = Map.Zones[i].Cell;
        }
        if (point is not Cell goal) return "Ziel wählen";
        if (task==Mission.Defend && guide.DefenceHouse && goal==guide.Cell &&
            group.Order?.Task==Mission.Defend) goal = group.Order.Goal;
        if (PointError(view,goal) is string error) return error;
        if (task==Mission.Patrol && (end is not Cell turn || PatrolPath(view,goal,turn)==null))
            return "Kein begehbarer Hin- und Rückweg";
        if (GuideRoute(view,guide,goal,FixedSites(view))==null)
            return "Ziel unerreichbar";
        // The guide carries the destination. Followers receive their own stations.
        ApplyCommand(side,[id],null);
        groups[number] = groups[number] with { Order=new(task,goal,end,zone ?? -1), Decision=null };
        return null;
    }

    // The staff and formation can share the same approach in Verdun. A
    // detour around a contact always needs its own clearance check.
    private Cell[]? GuideRoute(BattleView view,Piece guide,Cell goal,HashSet<Cell> sites)
        => Map.IsVerdun ? PlanFor(view.Side).Approach(view,guide,goal,sites) :
            board.Route(guide.Cell,goal,sites,breaches,leaveHouse:guide.Garrisoned);

    // Compare the formation immediately around the manoeuvre. Orders between
    // ticks and casualties in ResolveCombat must not count as reunions.
    internal Action<int,Side,Platoon,Platoon>? RecordMarch { get; set; }

    private void ArrangeFormations()
    {
        if (platoons[0].Count+platoons[1].Count==0) return;
        foreach (var side in Enum.GetValues<Side>())
        {
            var groups = platoons[(int)side];
            if (groups.Count==0) continue;
            var view = Observe(side);
            var occupied = view.Own.Concat(view.Contacts).Where(p=>p.Kind!=Kind.Biplane).OccupiedCells();
            HashSet<Cell>? exits=null;
            var reserved = new HashSet<Cell>();
            foreach (var p in view.Own) ReservePlaces(p,reserved,station:false);
            foreach (var group in view.Platoons)
            {
                var members = PlatoonMembers(side,group.Number).OrderBy(p=>p.Id).ToArray();
                var current=WithAnchor(group,members);
                if (current.AidContact!=null) current=current with { AidContact=null };
                if (!pieces[current.Leader!.Value].CanTakeMission)
                {
                    groups[group.Number]=current;
                    continue;
                }
                var guide = pieces[current.Leader!.Value];
                var order = current.Order;
                // Replacements also have to walk to a stationary formation.
                // Keep them out of local manoeuvres until they have caught up.
                if (order?.Task is Mission.Hold or Mission.Attack or Mission.Cover or Mission.Assault &&
                    members.Any(p=>p.Joining))
                {
                    foreach (var recruit in members.Where(p=>p.Joining && p.Id!=guide.Id && Available(p) &&
                        !p.Cell.Within(guide.Cell,4)))
                        Assemble(recruit,guide.Cell,view,reserved);
                    members=members.Where(p=>p.Id==guide.Id || !p.Joining ||
                        p.Cell.Within(guide.Cell,4) || !Available(p)).ToArray();
                }
                if (order?.Task==Mission.Retreat && !members.Any(p=>p.PlatoonRetreat && p.Withdrawing || p.Assignment is PlatoonPause))
                    order = null;
                if (order is { Task:Mission.Patrol, Return:Cell back } && guide.Cell==order.Goal)
                    order = order with { Goal=back, Return=order.Goal };
                current = current with { Rally=guide.Cell, Order=order };
                if (order?.Task is Mission.Hold or Mission.Attack)
                {
                    if (order.Task==Mission.Attack && !members.Any(p=>p.Assignment is PlatoonAttack or
                        PlatoonPause { ReferenceId:>=0 }))
                        current=current with { Order=new(Mission.Hold,guide.Cell) };
                    groups[current.Number]=current;
                    HoldGround(members);
                    continue;
                }
                if (order?.Task==Mission.Cover)
                {
                    groups[current.Number]=current;
                    ArrangeCover(members,CoverPosts(view,members,reserved));
                    continue;
                }
                if (order?.Task==Mission.Retreat)
                {
                    // Recruits arriving after the recall have no withdrawal order.
                    // Keep following the guide until the column reaches its post.
                    if (!LegacyReplacements)
                        foreach (var recruit in members.Where(p=>p.Joining && p.Id!=guide.Id && Available(p)))
                        {
                            if (!recruit.Cell.Within(guide.Cell,4)) Assemble(recruit,guide.Cell,view,reserved);
                            else if (guide.Target!=null) SetStation(recruit,recruit.Cell,true);
                            else SetStation(recruit,null,false);
                        }
                    groups[current.Number]=ArrangeRetreat(current,guide,members,view);
                    continue;
                }
                bool conducting = Available(guide);
                if (order?.Sweep is { } sweep)
                {
                    if (conducting)
                        groups[current.Number]=ArrangeAssault(current,guide,members,view,sweep,occupied,reserved);
                    else
                    {
                        foreach (var member in members) SetStation(member,null,false);
                        groups[current.Number]=current with { Contact=null, Returning=null };
                    }
                    continue;
                }
                current=PlanContact(current,guide,members,view,conducting);
                bool gathering=current.Decision?.Choice.Action==MarchAction.Regroup;
                current=ArrangeDetail(current,guide,members,view,occupied,reserved);
                if (current.Tactic==MarchTactic.Bounding || current.Bound!=null ||
                    current.Decision?.Choice.Action is MarchAction.Fight or MarchAction.Cover)
                    current=ArrangeBound(current,guide,members,view,conducting,occupied,reserved);
                RecordMarch?.Invoke(Tick,side,group,current);
                groups[current.Number]=current;
                if (current.Bound!=null) continue;
                if (current.Screen is { } detail)
                    members=members.Where(p=>!detail.Includes(p)).ToArray();
                var passing=current.Contact;
                if (conducting && order?.Task==Mission.Defend)
                {
                    ArrangeDefence(guide,members,order.Goal,view,occupied,reserved);
                    continue;
                }
                var centre = guide.Cell;
                Cell? destination = conducting ? order?.Goal : null;
                // A newly formed platoon gathers around its guide. Keep the
                // doors of active barracks clear, even on a single-exit site.
                // A direct order or a platoon mission takes precedence.
                bool assembling=conducting && order==null && view.Training.Count>0;
                if (assembling)
                {
                    exits??=view.Own.Where(p=>p.Kind==Kind.Barracks && view.Training.ContainsKey(p.Id))
                        .SelectMany(p=>Board.Cardinal(p.Cell)).ToHashSet();
                    if (exits.Contains(centre) && !guide.Garrisoned)
                    {
                        var clear=SafeSupportRoute(view);
                        destination=board.PassingPlaces(centre,occupied,breaches)
                            .Where(c=>!exits.Contains(c) && !reserved.Contains(c) && clear(c))
                            .Select(c=>(Cell?)c).FirstOrDefault();
                    }
                }
                if (gathering) destination=centre;
                if (destination is Cell goal && order?.Task is Mission.Position or Mission.Patrol &&
                    view.Own.Any(p=>p.Id!=guide.Id && HoldsPlace(p,goal) &&
                        (p.PlatoonNumber!=group.Number || !Available(p))))
                {
                    var path=WaitingRoute(view,guide,goal,reserved);
                    // A full ring of waiting places must not pin the column
                    // at its starting point. Keep approaching the original goal.
                    if (path!=null) destination=path.Length>0 ? path[^1] : centre;
                }
                Zone? section = order?.Task==Mission.Capture ? Map.Zones[order.Zone] : null;
                // Keep one non-support squad on the scoring area. Leave the
                // guide in cover nearby once a guard can take over.
                var guard = section==null || !section.Cell.Within(centre,Platoon.Radius) ? null : members.Where(p=>p.Id!=guide.Id && !p.Kind.SupportRole() &&
                    p.Cell.Within(centre,Platoon.Radius) && Available(p))
                    .MinBy(p=>(!section.Contains(p.Cell),p.Cell.Distance(section.Cell),p.Id));
                // An escort takes the exposed place nearest a contact. The guide
                // has ordinary health and protection from the terrain, like his men.
                bool GuardsGoal(Piece p) => current.Tactic is MarchTactic.Flexible or MarchTactic.Objective &&
                    order is { Task:Mission.Position or Mission.Capture or Mission.Patrol } &&
                    p.InSector(order.Goal) && p.Cell.Within(order.Goal,p.GroundRange+1);
                var enemies=view.Contacts.Where(p=>p.Id!=passing?.Enemy && p.Id!=current.ReleasedEnemy &&
                    (p.Kind.Captures() || p.Kind==Kind.Nest));
                var contacts=enemies.Where(p=>p.Cell.Within(centre,Platoon.Radius));
                // At a defended goal a nearer threat can be between the
                // guide and the defender, even on a diagonal approach.
                bool approach=current.Screen==null &&
                    current.Decision is { Choice.Action:MarchAction.Fight or MarchAction.Cover,Situation.Urgent:false } &&
                    contacts.Any(p=>p.Ready(Tick) && GuardsGoal(p));
                bool Ahead(Piece p,Cell aim) =>
                    (p.Cell.X-centre.X)*(aim.X-centre.X)+(p.Cell.Y-centre.Y)*(aim.Y-centre.Y)>0;
                bool InFront(Piece p) => approach && p.Ready(Tick) && destination is Cell aim &&
                    p.InSector(centre) && centre.Within(p.Cell,p.GroundRange+1) && Ahead(p,aim);
                var contact=contacts.MinBy(p=>(!InFront(p),!GuardsGoal(p),p.Cell.Distance(centre),p.Id));
                // The first squad in contact can be well ahead of the guide.
                // Keep screens, detours and regrouping on their assigned routes.
                bool together=conducting && !gathering && passing==null && current.Screen==null;
                bool OnApproach(Piece p) => p.Ready(Tick) && (order==null || centre==order.Goal ||
                    section?.Contains(centre)==true || Ahead(p,order.Goal));
                bool Separated(Piece p) => !p.Cell.Within(guide.Cell,Platoon.Radius) ||
                    p.Joining && !p.Cell.Within(guide.Cell,4);
                bool spread=members.Any(p=>Available(p) && Separated(p));
                var (fight,aid)=together ? SupportContact(enemies.Where(p=>!p.Carrier && p.Ready(Tick)),members,
                    p=>OnApproach(p) && (order==null || spread || p.Cell.Within(order.Goal,Platoon.Radius))) : default;
                if (aid!=null)
                {
                    current=current with { AidContact=aid };
                    groups[current.Number]=current;
                }
                bool reinforce=together && order!=null && contact!=null && OnApproach(contact) &&
                    members.Any(p=>Available(p) && p.Stats.Power>0 && CanEngage(p,contact));
                var escort = contact==null ? null : members.Where(p=>p.Id!=guide.Id && p.Id!=guard?.Id && !p.Kind.SupportRole() &&
                    p.Cell.Within(centre,Platoon.Radius) && Available(p))
                    .MinBy(p=>(p.Cell.Distance(contact.Cell),p.Id));
                bool threatened=contact!=null && InFront(contact);
                // Keep one free squad close enough to support the escort.
                // Both stay in formation and keep their usual combat stops.
                var support=escort==null || contact==null || !threatened ? null :
                    members.Where(p=>p.Id!=guide.Id && p.Id!=escort.Id && p.Id!=guard?.Id && Fit(p) && p.Ready(Tick) &&
                        p.Cell.Within(centre,Platoon.Radius) && !CanEngage(p,contact))
                    .MinBy(p=>(p.Cell.Distance(contact.Cell),p.Id));
                if (destination is Cell target && centre.Within(target,3) && guard!=null &&
                    Campaign?.MustEnterZone(guide.Id)!=true)
                    destination = centre;
                // Let the escort engage defenders of the capture zone.
                // A passing flank contact must not pin the guide.
                if (section!=null && contact!=null && section.Contains(contact.Cell) && escort!=null &&
                    contact.Threatens(centre)) destination=centre;
                if (guide.DefenceHouse && destination==centre) destination = order?.Goal;
                if (destination is Cell march && march!=centre && !march.Within(centre,1))
                {
                    var route = OnCourse(view,current,guide,march) ?? (passing==null
                        ? GuideRoute(view,guide,march,FixedSites(view))
                        : board.Route(centre,march,FixedSites(view),breaches,leaveHouse:guide.Garrisoned,allowed:passing.Clear));
                    if (route is { Length:>0 }) centre = route[Math.Min(1,route.Length-1)];
                }
                // Support the scoring squad from the objective when an
                // enemy approaches. Keep the guide's assigned post.
                if (section!=null && guard!=null && section.Contains(guard.Cell) && contact!=null &&
                    contact.Cell.Within(section.Cell,Platoon.Radius)) centre=section.Cell;
                if (order!=null || destination!=null || fight==null || !SupportFromPost(guide,fight,view,reserved))
                    SetStation(guide,destination,false);
                reserved.Add(destination ?? guide.Cell);
                // Keep the existing spacing for up to ten squads plus the
                // guide. Larger formations need one more ring of cells.
                int radius = members.Length>11 ? Platoon.Radius-1 : 4;
                bool protect=current.Decision?.Choice.Action==MarchAction.Cover;
                var assigned = new List<(Cell Cell,Kind Kind)> { (centre,guide.Kind) };
                foreach (var member in members.Where(p=>p.Id!=guide.Id)
                    .OrderBy(p=>p.Id==guard?.Id ? 0 : p.Id==support?.Id ? 1 : 2))
                {
                    if (!Available(member) || !conducting || SupportsFront(member,current) ||
                        member.Treating!=null && member.Cell.Within(guide.Cell,AidRadius))
                    {
                        SetStation(member,null,false);
                        continue;
                    }
                    bool separated=Separated(member);
                    if (fight!=null && member.Id!=guard?.Id &&
                        (order==null || separated || !fight.Cell.Within(guide.Cell,Platoon.Radius)) &&
                        SupportFromPost(member,fight,view,reserved)) continue;
                    if (separated)
                    {
                        Assemble(member,guide.Cell,view,reserved);
                        continue;
                    }
                    bool scoring = member.Id==guard?.Id || section!=null && section.Cell.Within(centre,Platoon.Radius) &&
                        Campaign?.MustEnterZone(member.Id)==true;
                    var places = scoring ? section!.Sites() : Nearby(centre,radius);
                    bool Free(Cell c) => board.Open(c) && !reserved.Contains(c) && (passing==null || passing.Clear(c)) &&
                        (!assembling || !exits!.Contains(c)) &&
                        (c==member.Cell || !occupied.Contains(c));
                    int Cost(Cell c)
                    {
                        int crowd = 0;
                        foreach (var other in assigned)
                            crowd += Crowding(member.Kind,c,other.Kind,other.Cell);
                        int gap = Math.Abs(c.Distance(centre)-(member.Kind==Kind.Medic ? 2 : 3));
                        int shield = member.Id==escort?.Id ? 5*c.Distance(contact!.Cell) : 0;
                        if (member.Id==support?.Id && !member.Stats.Reaches(c,contact!.Cell)) shield=24;
                        return 8*crowd + 2*gap + c.Distance(member.Cell) + shield -
                            (member.Station==c ? 3 : 0);
                    }
                    // Keep the mission, scoring guard and ordinary combat stops.
                    // Under pressure prefer a nearby sheltered place in formation.
                    bool Shelter(Cell c) => (c==member.Cell || board.Adjacent(member.Cell,c)) && view.Cover(c) &&
                        !view.Incoming.Any(s=>s.Threatens(c)) &&
                        (!board.Trenches.Contains(c) || board.Trenches.Contains(member.Cell) ||
                            board.Route(c,guide.Cell,FixedSites(view),breaches)!=null);
                    var free=places.Where(Free);
                    bool help=reinforce && !scoring && !member.Kind.SupportRole() && !member.Carrier;
                    bool cover=protect && !scoring && view.Level(member)>=Autonomy.Protection;
                    bool FireFrom(Cell c) => member.Stats.Reaches(c,contact!.Cell) &&
                        !view.Incoming.Any(s=>s.Threatens(c)) && CanEngage(member with { Cell=c },contact);
                    var ranked=cover ? free.OrderByDescending(Shelter).ThenBy(Cost) : free.OrderBy(Cost);
                    // Once the guide has arrived, a post requiring a trip
                    // outside the formation would trigger another reunion.
                    bool Reachable(Cell c) => c==member.Cell || board.Route(member.Cell,c,occupied,breaches,
                        leaveHouse:member.Garrisoned,allowed:p=>p.Within(centre,Platoon.Radius))!=null;
                    // A long route around the enemy can outlast the fight.
                    // Prefer the nearest firing place within the formation.
                    var post=help ? free.Where(FireFrom).OrderByDescending(c=>cover && Shelter(c))
                        .ThenBy(c=>DistanceSquared(member.Cell,c)).ThenBy(Cost)
                        .Where(Reachable).Select(c=>(Cell?)c).FirstOrDefault() : null;
                    var best=post ?? ranked.FirstOrDefault(member.Cell);
                    if (post==null && current.AtPosition && !Reachable(best))
                        best=ranked.FirstOrDefault(Reachable,member.Cell);
                    else if (!LegacyTrenches && post==null && !current.AtPosition && member.Waiting && best!=member.Cell &&
                        board.Trenches.Contains(member.Cell) && order?.Task is Mission.Position or Mission.Patrol or Mission.Capture)
                    {
                        // A post across the bank can be unreachable. The file
                        // may share a trench while approaching another post.
                        var obstacles=TravelObstacles(view,member);
                        bool InReach(Cell c) => c==member.Cell || board.Route(member.Cell,c,obstacles,breaches,
                            allowed:passing==null ? null : passing.Clear)!=null;
                        if (!InReach(best)) best=ranked.FirstOrDefault(InReach,member.Cell);
                    }
                    reserved.Add(best);
                    assigned.Add((best,member.Kind));
                    SetStation(member,best,false);
                }
            }
        }
    }

    private static IEnumerable<Cell> Nearby(Cell centre,int radius)
    {
        for (int y=centre.Y-radius;y<=centre.Y+radius;y++)
        for (int x=centre.X-radius;x<=centre.X+radius;x++)
        {
            var cell = new Cell(x,y);
            if (cell.Within(centre,radius)) yield return cell;
        }
    }

    private void SetStation(Piece unit, Cell? goal, bool joining)
    {
        pieces[unit.Id] = unit with
        {
            Station=goal, Joining=joining, Waiting=unit.WaitFor!=null && unit.Target==null || joining && goal==null ||
                unit.Waiting && goal!=null && goal!=unit.Cell && goal==unit.Station
        };
    }

    private void Assemble(Piece unit,Cell centre,BattleView view,HashSet<Cell> reserved)
    {
        var blocked = Blocked(unit,view);
        var allies = view.Own.Where(p=>p.Kind.GroundTroop() && p.Id!=unit.Id).ToArray();
        var clear = SafeSupportRoute(view);
        var goals = Nearby(centre,3).Where(c=>board.Open(c) && !reserved.Contains(c) &&
            !blocked.Contains(c) && clear(c)).ToHashSet();
        var spaced = goals.Where(c=>!allies.Any(p=>Crowding(unit.Kind,c,p.Kind,p.Cell)>=3) &&
            !reserved.Any(p=>Crowding(unit.Kind,c,Kind.Infantry,p)>=3)).ToHashSet();
        Cell? Find(HashSet<Cell> candidates) => board.Closest(unit.Cell,candidates,blocked,breaches,unit.Garrisoned,clear);
        var place = Find(spaced) ?? Find(goals);
        // A manned ladder may be the only way back. Share a stationary
        // guard's tile en route, leaving the moving column and goals clear.
        if (place==null && goals.Count>0)
        {
            var passage=TravelObstacles(view,unit);
            foreach (var ally in allies.Where(Leaving)) passage.Add(ally.Cell);
            place=board.Closest(unit.Cell,goals,passage,breaches,unit.Garrisoned,clear);
        }
        bool waiting = place==null;
        if (waiting && !view.Cover(unit.Cell))
        {
            // Wait nearby, without committing to a second long journey.
            bool Local(Cell c) => c.Within(unit.Cell,2) && clear(c);
            var shelter = Nearby(unit.Cell,2).Where(c=>board.Open(c) && view.Cover(c) &&
                !blocked.Contains(c) && !reserved.Contains(c)).ToHashSet();
            place = board.Closest(unit.Cell,shelter,blocked,breaches,unit.Garrisoned,Local);
        }
        if (place is Cell stop) reserved.Add(stop);
        SetStation(unit,place,true);
        if (waiting) pieces[unit.Id] = pieces[unit.Id] with { Waiting=true };
    }

    internal static Piece[] Threats(BattleView view) => view.Contacts.Where(p=>p.GroundThreat(view.Tick)).ToArray();

    // Shared by movement and the player's route preview. No unrestricted
    // fallback through a known danger area when a reunion is blocked.
    public static Cell[]? FormationRoute(BattleView view, Piece unit, Cell goal)
    {
        var group=unit.PlatoonNumber is int n ? view.Platoons.FirstOrDefault(g=>g.Number==n) : null;
        if (OnCourse(view,group,unit,goal) is {} course) return course;
        if (group?.Order?.Sweep!=null && unit.Treating==null && !unit.Joining)
            return AssaultPath(view,unit,goal,TravelObstacles(view,unit));
        // Keep tactical spacing on open ground. Share a passage when
        // the formation cannot reach its station around the other squads.
        var occupied = TravelObstacles(view.Board,unit,view.Tick,view.Own.Concat(view.Contacts),share:false);
        // A mission can point at an occupied tile, including the enemy HQ.
        // Board permits that tile only as the endpoint. MoveColumn still
        // checks the actual last step. Ordinary formation posts must be free.
        if (occupied.Contains(goal) && !(group?.Leader==unit.Id && group.Order?.Goal==goal &&
            group.Order.Task is Mission.Position or Mission.Patrol)) return null;
        var contact=group?.Contact;
        bool returning=group?.Returning?.Includes(unit)==true;
        var leap=!unit.Joining && group?.Bound is { } bound && (unit.Id==group.Leader || bound.Includes(unit.Id))
            ? bound : null;
        var area = !unit.Joining && unit.Treating==null && unit.PatientOrder==null &&
            (group?.Order?.Task==Mission.Defend || group?.AtPosition==true && unit.Id!=group.Leader &&
                unit.Cell.Within(group.Rally,Platoon.Radius) && goal.Within(group.Rally,Platoon.Radius) &&
                contact==null && leap==null) ? group.Order : null;
        // A moving search window can alternate the costs of two routes on
        // every step. Include the whole formation and its neighbours.
        var friends = view.Own.Where(p=>p.Id!=unit.Id && p.Kind.GroundTroop() &&
            (area==null ? p.Cell.Within(unit.Cell,7) : p.Cell.Within(area.Goal,Platoon.Radius+3))).ToArray();
        int Cost(Cell c)
        {
            int cost = 0;
            foreach (var ally in friends)
                cost += Crowding(unit.Kind,c,ally.Kind,ally.Cell);
            // Once the guide has arrived, a squad catching up must not
            // circle the rear ranks. Keep tactical spacing on the march.
            if (unit.Joining && !returning && group?.AtPosition==true ||
                leap!=null || unit.SupportingRetreat && unit.Treating!=null)
                return Math.Min(cost,1);
            if (returning)
            {
                // Avoid spending the entire march circling the rear ranks.
                cost=Math.Min(cost,view.Level(unit)>=Autonomy.Support ? 2 : 1);
                if (view.Level(unit)==Autonomy.Independent && !view.Cover(c)) cost++;
            }
            return cost;
        }
        Func<Cell,bool>? limit = null;
        if (unit.Joining || unit.SupportingRetreat || SupportsFront(unit,group))
            limit=SafeSupportRoute(view);
        else if (unit.Kind==Kind.Medic && unit.PatientOrder==null &&
            unit.AidBase is Cell home && (unit.Treating!=null || unit.PlatoonNumber==null ||
                view.Platoons.Any(g=>g.Number==unit.PlatoonNumber && g.Leader==null)))
        {
            var clear=SafeSupportRoute(view,avoidShells:false);
            limit = c=>c.Within(home,AidRadius) && clear(c);
        }
        // A detour outside the formation would trigger reunion and
        // release the post. Use the same boundary for movement and preview.
        else if (area!=null)
            limit = c=>c.Within(area.Goal,Platoon.Radius);
        else if (leap!=null)
        {
            var clear=unit.Id==group?.Leader ? SafeSupportRoute(view,avoidShells:false) : null;
            limit=c=>BoundStep(view,leap,c) && (clear==null || clear(c));
        }
        else if (contact!=null && unit.Treating==null && unit.PatientOrder==null)
            limit=contact.Includes(unit) ? c=>c==goal && view.Board.Adjacent(unit.Cell,c) : contact.Clear;
        var first=Blocked(unit,view);
        Cell[]? Route(HashSet<Cell> obstacles) => view.Board.WeightedRoute(unit.Cell,goal,obstacles,view.Breaches,
            Cost,limit,enterHouse:view.StandingHouse(goal),firstStep:first);
        if (!view.LegacyTrenches && view.Board.Trenches.Count>0 && (limit==null || contact?.Bypass==true && !unit.Joining) &&
            group?.Leader==unit.Id && group.Order?.Goal==goal &&
            group.Order.Task is Mission.Position or Mission.Patrol or Mission.Capture)
        {
            // Use the same costs on entry and exit. A moving follower's
            // spacing cost must not send the guide back down the ladder.
            var shared=TravelObstacles(view,unit);
            if (view.Board.Trenches.Contains(unit.Cell))
                return TrenchRoute(view,unit,goal,shared,first,limit);
            var spaced=Route(occupied) ?? Route(shared);
            bool entering=spaced is { Length:>0 } && view.Board.Trenches.Contains(spaced[0]);
            return TrenchRoute(view,unit,goal,shared,first,limit,entering) ?? spaced;
        }
        return Route(occupied) ?? Route(TravelObstacles(view,unit));
    }

}
