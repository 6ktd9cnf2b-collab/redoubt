using System.Collections.Immutable;

namespace Redoubt;

public enum Mission { Position, Defend, Capture, Patrol, Retreat, Assault, Cover, Hold, Attack }

public sealed record PlatoonOrder(Mission Task, Cell Goal, Cell? Return = null, int Zone = -1)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ImmutableArray<Cell>? Course { get; init; }
    internal TrenchSweep? Sweep { get; init; }

    public static Mission? MissionFor(OrderKind? kind) => kind switch
    {
        OrderKind.Advance => Mission.Position,
        OrderKind.Patrol => Mission.Patrol,
        OrderKind.Capture => Mission.Capture,
        OrderKind.Retreat => Mission.Retreat,
        OrderKind.Cover => Mission.Cover,
        OrderKind.Hold => Mission.Hold,
        OrderKind.Attack => Mission.Attack,
        _ => null
    };

    public string Label => Task switch
    {
        Mission.Capture => $"Zone {(char)('A'+Zone)}",
        Mission.Defend => "Verteidigen",
        Mission.Patrol => "Patrouille",
        Mission.Retreat => "Rückzug",
        Mission.Assault => "Grabenangriff",
        Mission.Cover => "Deckung",
        Mission.Hold => "Stellung halten",
        Mission.Attack => "Angriff",
        _ => "Position"
    };
}

public readonly record struct PlatoonProgress(string Text,bool Blocked=false,int ReportedWaiting=0,
    bool Approaching=false);

public sealed record Platoon(int Number, int? Leader, Cell Rally, ImmutableArray<Kind> Strength,
    PlatoonOrder? Order = null)
{
    // Stable across losses, reassignment of the formation anchor and changes of strength.
    public int Identity { get; init; }
    public const int Limit = 12;
    public const int PerSide = 10;
    public const int Radius = 6;
    // A partial selection never changes the strength of the whole platoon.
    // Vacant and pending places count towards the nominal strength only.
    public int CombatPercent(IEnumerable<Piece> members)
    {
        int maximum=Strength.Sum(kind=>kind.Info().Health);
        int current=members.Where(p=>p.PlatoonNumber==Number).Sum(p=>p.Health);
        return maximum==0 || current==0 ? 0 : Math.Clamp(100*current/maximum,1,100);
    }

    internal bool AtPosition => Leader!=null && Order?.Task==Mission.Position && Rally==Order.Goal;
    public bool PausesWithPlatoon(Piece member) => member.PlatoonNumber==Number &&
        member.CanTakeMission;
    public MarchTactic Tactic { get; init; } = MarchTactic.Flexible;
    public MarchDecision? Decision { get; init; }
    public MarchContact? Contact { get; init; }
    public MarchContact? Returning { get; init; }
    // Derived from the current observations before treatment and movement.
    [System.Text.Json.Serialization.JsonIgnore]
    public Cell? AidContact { get; init; }
    public MarchBound? Bound { get; init; }
    public Rearguard? Guard { get; init; }
    internal ImmutableArray<int> Regrouping { get; init; } = [];
    public MarchContact? Screen => Returning ?? (Contact is { Bypass:false } ? Contact : null);
    internal int? ReleasedEnemy { get; init; }
    internal int ResumeAt { get; init; }
    public string TacticLabel => Tactic switch
    {
        MarchTactic.Closed => "Geschlossen",
        MarchTactic.Objective => "Auftragsorientiert",
        MarchTactic.Bounding => "Überschlagend",
        _ => "Flexibel"
    };
    public string Status(BattleView view) => Progress(view).Text;

    public PlatoonProgress Progress(BattleView view)
    {
        if (!view.Members(Number).Any(p=>p.CanTakeMission))
            return new(view.Members(Number).Any(p=>p.CanStartMission) ? "Hält Stellung" : "Alle Trupps gebunden");
        var guide = view.Own.Single(p=>p.Id==Leader);
        if (Order?.Task==Mission.Retreat && guide.Withdrawing)
        {
            if (Guard is { } guard) return new(guard.Label);
            if (view.Members(Number).Any(p=>p.Assignment?.Kind==OrderKind.Retreat && p.Waiting))
                return new("Rückweg blockiert",Blocked:true);
            if (view.Members(Number).Any(p=>p.Assignment?.Kind==OrderKind.Retreat))
            {
                if (view.Tick<ResumeAt) return new("Rückzug · Sammeln");
                return new(view.Members(Number).Any(p=>p.Assignment is RetreatToPost { Post.Trench:true })
                    ? "Graben besetzen" : "Rückzug · Geschlossen");
            }
            var line=view.Members(Number).Where(p=>p.Automatic is {AfterRetreat:true,Trench:true});
            return new(!line.Any() ? "Reserve · J" : line.Any(p=>p.Target!=null) ? "Graben besetzen" : "Graben verteidigen");
        }
        if (guide.CanRelease)
            return new(guide.Automatic?.AfterRetreat==true ? "Rückzug · J" : "Hält · J");
        if (guide.BoundToHouse) return new("Im Haus");
        if (guide.Directed && guide.Assignment is not PlatoonAttack && guide.Assignment?.Kind!=OrderKind.Retreat)
            return new("Einzelauftrag");
        if (Order?.Task==Mission.Cover)
        {
            var following=view.Members(Number).Where(p=>p.CanFollowPlatoon).ToArray();
            return new($"Deckung · {following.Count(p=>view.Shelter(p.Cell))}/{following.Length}");
        }
        if (Order?.Sweep is { } sweep)
        {
            if (Contact is { } mg) return new($"MG angreifen · {mg.Detail.Length}");
            if (sweep.Secured) return new("Graben gesichert");
            if (!view.Members(Number).Any(p=>p.CanFollowPlatoon && Battle.CanAssault(p.Kind)))
                return new("Kein Sturmtrupp frei");
            return new(sweep.Searching ? "Graben durchsuchen" : "Graben stürmen");
        }
        if (Contact is { } contact)
        {
            if (contact.Bypass) return new("Umgeht Gegner");
            return new($"Sicherung · {contact.Detail.Length}");
        }
        if (Returning is { } returning)
        {
            if (view.Members(Number).Any(p=>returning.Includes(p) && p.Waiting))
                return new("Rückweg blockiert",Blocked:true);
            return new(Decision?.Choice.Action==MarchAction.Regroup ? "Sammelt Zug" : "Schließt auf");
        }
        if (Bound is { CheckingRoute:true }) return new("Prüft Marschweg");
        if (Bound is { } bound) return new($"{bound.MovingName} vor · {bound.CoverName} sichert");
        int waiting=0;
        bool moving=false;
        foreach (var unit in view.Members(Number))
        {
            if (!unit.CanFollowPlatoon) continue;
            if (unit.Waiting) waiting++;
            else if (unit.MoveAt>view.Tick) moving=true;
        }
        if (waiting>0)
        {
            if (!moving) return new("Weg blockiert",Blocked:true);
            return new(waiting==1 ? "Rückt vor · 1 wartet" : $"Rückt vor · {waiting} warten",ReportedWaiting:waiting);
        }
        if (Order is not { } job) return new("Sammeln");
        if (job.Task==Mission.Capture)
        {
            if (view.Captures[job.Zone].Contested) return new($"{(char)('A'+job.Zone)} umkämpft");
            if (view.Control[job.Zone]==view.Side) return new(job.Label+" sichern");
            return new(job.Label+" einnehmen",Approaching:true);
        }
        if (job.Task==Mission.Position && guide.Cell==job.Goal) return new("Vor Ort");
        return new(job.Label,Approaching:job.Task==Mission.Position);
    }
}

public partial record BattleView
{
    public Platoon[] Platoons { get; init; } = [];
    public int Pending(int number, Kind kind) => Training.Values.SelectMany(l=>l.Batches)
        .Where(b=>b.PlatoonNumber==number && b.Kind==kind).Sum(b=>b.Count);
    public IEnumerable<Piece> Members(int number) => Own.Where(p=>p.PlatoonNumber==number);
    internal int Vacancies(Platoon group, Kind kind) => group.Strength.Count(k=>k==kind) -
        Members(group.Number).Count(p=>p.Kind==kind) - Pending(group.Number,kind);
    public int PlacesFor(Platoon? group, Kind kind) => group==null ? (CanFormPlatoon ? Platoon.Limit : 0) :
        Platoon.Limit-group.Strength.Length+Vacancies(group,kind);

    public IEnumerable<Batch> Missing(Platoon group)
    {
        foreach (var kind in group.Strength.Distinct())
        {
            int need = Vacancies(group,kind);
            if (need>0) yield return new(kind,need,group.Number);
        }
    }
}

public sealed partial class Battle
{
    private readonly Dictionary<int,Platoon>[] platoons = [[],[]];
    private int nextPlatoonId;
    private const string AllPlatoonsTaken = "Höchstens zehn Züge pro Seite";

    // BattleView hides bunker routes and shortens reaction deadlines. Never
    // write those copies back when changing a squad's station or platoon.
    private IEnumerable<Piece> PlatoonMembers(Side side,int number) =>
        pieces.Values.Where(p=>p.Side==side && p.PlatoonNumber==number);

    private int FreeNumber(Side side) => Enumerable.Range(1,Platoon.PerSide)
        .First(n=>!platoons[(int)side].ContainsKey(n));

    // Apply only to a playable side at deployment. Keep authored formations,
    // support teams and the marked winter column in their assigned roles.
    internal void FormStartingPlatoon(Side side)
    {
        if (platoons[(int)side].Count!=0) return;
        var ids=pieces.Values.Where(p=>p.Side==side && p.Kind.PlatoonOnly() && !p.Carrier && !p.Exhausted)
            .Select(p=>p.Id).ToArray();
        if (ids.Length>0 && Enlist(side,ids) is string error) throw new InvalidOperationException(error);
    }

    private static Piece Attach(Piece unit, int? number)
    {
        if (unit.Assignment is PlatoonAttack or PlatoonPause) unit=EndManoeuvre(unit);
        bool clear = unit.Duty!=null || unit.Automatic is {AfterRetreat:false};
        return unit with
        {
            PlatoonNumber=number, PlatoonRetreat=false, Station=null, Joining=false, Waiting=false,
            // Temporary shelter stays temporary when changing platoons.
            DefenceHouse=number!=null && unit.DefenceHouse,
            Target=clear ? null : unit.Target, Duty=null, Automatic=clear ? null : unit.Automatic,
            Assignment=unit.Assignment is SecuredPosition ? null : unit.Assignment, AidBase=null
        };
    }

    // Only free squads may join a single existing formation. Never use
    // this command to combine platoons or take over another platoon's orders.
    public string? Enlist(Side side, IEnumerable<int> selection)
    {
        if (Paused || Finished) return "Partie angehalten";
        var ids=selection.Distinct().Order().ToArray();
        if (ids.Length==0 || ids.Any(id=>!pieces.TryGetValue(id,out var p) || p.Side!=side ||
            !p.Kind.GroundTroop() || !p.Ready(Tick)))
            return "Einsatzbereite eigene Fußtrupps wählen";
        var chosen=ids.Select(id=>pieces[id]).ToArray();
        var existing=chosen.Where(p=>p.PlatoonNumber!=null).Select(p=>p.PlatoonNumber!.Value).Distinct().ToArray();
        if (existing.Length>1) return "Nur freie Trupps einem Zug zuweisen";
        var recruits=chosen.Where(p=>p.PlatoonNumber==null).ToArray();
        if (recruits.Length==0) return "Freie Trupps wählen";
        var view=Observe(side);
        if (existing.Length==0 && !view.CanFormPlatoon) return AllPlatoonsTaken;
        var groups=platoons[(int)side];
        var group=existing.Length==0 ? new Platoon(FreeNumber(side),null,chosen[0].Cell,[]) : groups[existing[0]];
        var slots=WithRecruits(view,group,recruits);
        if (slots.Length>Platoon.Limit) return "Höchstens zwölf Trupps einschließlich bestelltem Ersatz";
        foreach (var unit in recruits) pieces[unit.Id]=Attach(unit,group.Number);
        if (existing.Length==0)
            group=WithAnchor(group with { Identity=++nextPlatoonId },recruits);
        groups[group.Number]=group with { Strength=slots };
        return null;
    }

    private static ImmutableArray<Kind> WithRecruits(BattleView view,Platoon group,Piece[] recruits)
    {
        var slots = group.Strength;
        var vacancies = view.Missing(group).ToDictionary(b=>b.Kind,b=>b.Count);
        foreach (var unit in recruits)
        {
            if (vacancies.GetValueOrDefault(unit.Kind)>0)
                vacancies[unit.Kind]--;
            else
                slots = slots.Add(unit.Kind);
        }
        return slots;
    }

    public string? TrainForPlatoon(Side side,int number,Kind kind,int count=1)
    {
        if (Map.FixedRosterReason is string reason) return reason;
        if (Paused || Finished) return "Partie angehalten";
        if (!platoons[(int)side].TryGetValue(number,out var group) || group.Leader==null)
            return "Zug nicht verfügbar";
        if (!kind.Trained() || count<1) return "Fußtrupp und Anzahl wählen";
        var view=Observe(side);
        int places = view.PlacesFor(group,kind);
        if (count>places) return $"Nur noch {places} Plätze für {kind.Info().Name}";
        var post = School(view,group.Rally,count);
        if (post==null) return "Zuerst eine Kaserne bereitstellen";
        int added = Math.Max(0,count-view.Vacancies(group,kind));
        var error = Enqueue(side,post.Id,new(kind,count,group.Number,added));
        if (error!=null) return error;
        platoons[(int)side][number]=group with { Strength=group.Strength.AddRange(Enumerable.Repeat(kind,added)) };
        return null;
    }

    public string? Detach(Side side, int number, IEnumerable<int> selection)
    {
        if (Paused || Finished) return "Partie angehalten";
        var ids = selection.Distinct().ToArray();
        var groups = platoons[(int)side];
        if (!groups.TryGetValue(number,out var group) || ids.Length==0 ||
            ids.Any(id=>!pieces.TryGetValue(id,out var p) || p.Side!=side ||
                p.PlatoonNumber!=number))
            return "Unterstellte Trupps desselben Zugs wählen";
        var slots = group.Strength;
        foreach (int id in ids)
        {
            group=LeaveDetail(group,id);
            slots = slots.Remove(pieces[id].Kind);
            pieces[id] = Attach(pieces[id],null);
        }
        var remaining=PlatoonMembers(side,number).ToArray();
        if (remaining.Length>0) groups[number] = WithAnchor(group with { Strength=slots },remaining);
        // Vacant roster positions cannot keep a leaderless platoon alive.
        // The same cancellation rules apply as after the last casualty.
        if (slots.IsEmpty || !pieces.Values.Any(p=>p.Side==side && p.PlatoonNumber==number))
            Disband(side,number);
        return null;
    }

    public string? Disband(Side side, int number)
    {
        if (Paused || Finished) return "Partie angehalten";
        if (!RemovePlatoon(side,number)) return "Zug nicht verfügbar";
        foreach (var unit in pieces.Values.Where(p=>p.Side==side && p.PlatoonNumber==number))
            pieces[unit.Id] = Attach(unit,null);
        return null;
    }

    // Remove all cancelled batches before starting the next one. Only the
    // current recruit can have been paid for, even across several batches.
    private bool RemovePlatoon(Side side,int number)
    {
        if (!platoons[(int)side].Remove(number)) return false;
        foreach (var (id,line) in training)
        {
            if (pieces[id].Side!=side || !line.Batches.Any(b=>b.PlatoonNumber==number)) continue;
            bool Cancel(Batch b) => b.PlatoonNumber==number && b.Kind.PlatoonOnly();
            bool restart=Cancel(line.Batches[0]);
            if (restart) RefundTraining(side,line);
            var remaining=line.Batches.Where(b=>!Cancel(b))
                .Select(b=>b.PlatoonNumber==number ? new Batch(b.Kind,b.Count) : b).ToImmutableArray();
            if (remaining.IsEmpty) training.Remove(id);
            else
            {
                training[id]=line.Remaining(remaining,restart);
                if (restart) StartNext(pieces[id]);
            }
        }
        return true;
    }

    public string? Reinforce(Side side, int number)
    {
        if (Map.FixedRosterReason is string reason) return reason;
        if (Paused || Finished) return "Partie angehalten";
        if (!platoons[(int)side].TryGetValue(number,out var group) || group.Leader==null) return "Zug nicht verfügbar";
        var view = Observe(side);
        var jobs=view.Missing(group).ToArray();
        if (jobs.Length==0) return "Keine offenen Plätze";
        int count = jobs.Sum(b=>b.Count);
        var post = School(view,group.Rally,count);
        if (post==null) return "Zuerst eine Kaserne bereitstellen";
        QueuePlatoon(post,number,jobs);
        return null;
    }

    private static Piece? School(BattleView view, Cell rally, int count) =>
        view.Own.Where(p=>p.Kind==Kind.Barracks && p.Ready(view.Tick) &&
                (view.Training.GetValueOrDefault(p.Id)?.Reserved ?? 0)<=int.MaxValue-count)
            .MinBy(p=>(view.Training.GetValueOrDefault(p.Id)?.Count ?? 0,p.Cell.Distance(rally),p.Id));

    private void LostMember(Piece lost)
    {
        if (lost.PlatoonNumber is not int number) return;
        var groups = platoons[(int)lost.Side];
        var group = groups[number];
        if (!pieces.Values.Any(p=>p.Side==lost.Side && p.PlatoonNumber==number))
        {
            RemovePlatoon(lost.Side,number);
            return;
        }
        group=LeaveDetail(group,lost.Id);
        groups[number]=WithAnchor(group,PlatoonMembers(lost.Side,number).ToArray());
    }

    // A real member supplies a reachable position, never a separate unit.
    // Keep a stable reference during a manoeuvre. On loss or reassignment
    // prefer the largest local cluster and avoid detached and returning troops.
    private static Platoon WithAnchor(Platoon group,Piece[] members)
    {
        bool Main(Piece p) => p.CanTakeMission && !p.Joining && p.Response==null && group.Screen?.Includes(p)!=true;
        var current=members.FirstOrDefault(p=>p.Id==group.Leader);
        if (current!=null && Main(current)) return group;
        var free=members.Where(Main).ToArray();
        if (free.Length==0) free=members.Where(p=>p.CanTakeMission).ToArray();
        if (free.Length==0) free=members;
        var anchor=free.MinBy(p=>(-free.Count(q=>q.Cell.Within(p.Cell,Platoon.Radius)),
            p.Kind.SupportRole(),p.Health*2<=p.Stats.Health,p.Cell.Distance(group.Rally),p.Id))!;
        return current==anchor ? group : group with { Leader=anchor.Id,Rally=anchor.Cell };
    }
}
