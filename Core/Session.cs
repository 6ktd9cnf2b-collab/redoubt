namespace Redoubt;

public sealed partial class Session(Func<Battle> create, Side player, Difficulty difficulty)
{
    // Only regular single-player battles can be reconstructed from their
    // map, rules and seed. Lessons and custom deployments own their setup.
    public Session(Scenario map,int seed,Side player,Difficulty difficulty,MatchOptions options,bool moving=false)
        : this(()=>CreateBattle(map,seed,player,options,moving),player,difficulty) => CanRepeatBattle=true;

    public bool CanRepeatBattle { get; }
    private static Battle CreateBattle(Scenario map,int seed,Side side,MatchOptions options,bool moving)
    {
        var battle=moving ? Battle.FrontMatch(map,seed) : new Battle(map,seed);
        battle.FormStartingPlatoon(side);
        return battle.Configure(options);
    }

    public Session(Lesson lesson) : this(lesson.Create,lesson.Start.Side,lesson.Start.Opponent ?? Difficulty.Normal)
    {
        Attempt = new(lesson);
        InitialSelection();
    }

    public Attempt? Attempt { get; private set; }
    public bool Ended => Match.Finished || Attempt?.Ended==true;
    public LessonResult? Result => Attempt?.Result(Match.Observe(initialSide));
    public void Abort()
    {
        if (Attempt==null) return;
        Attempt.Stop(AttemptState.Aborted);
        Match.Paused = true;
    }

    public const double StepSeconds = 1.0 / Battle.TicksPerSecond;
    public Battle Match { get; private set; } = create();
    private readonly Side initialSide = player;
    public Side Player { get; private set; } = player;
    public Side Computer => Player.Other();
    public Difficulty Difficulty { get; } = difficulty;
    public HashSet<int> Selection { get; } = [];
    public BattleView View => Match.Observe(Player);

    private void InitialSelection()
    {
        if (Attempt?.Lesson.Start is { Id:LessonBook.Drum, Mode:LessonMode.Challenge })
            Select([2,3],false);
        if (Attempt?.Lesson.Start.Id==LessonBook.Route) Select([2],false);
    }

    public bool SwitchSide()
    {
        if (!Match.Rules.SwitchSides || Match.Paused || Ended || Attempt?.CanInspect==false)
            return false;
        Attempt?.Assist();
        Player = Player.Other();
        History=new();
        Attempt?.Inspect(View);
        Selection.Clear();
        return true;
    }

    public void Restart(int? seed=null)
    {
        if (Network!=null) return;
        if (seed!=null && !CanRepeatBattle) throw new InvalidOperationException("Vorgegebene Aufstellung");
        var previous = Match;
        var next=CanRepeatBattle ?
            CreateBattle(previous.Map,seed ?? previous.Seed,initialSide,previous.Options,View.Front!=null) : create();
        Planning=false;
        drafts.Clear();
        followups.Clear();
        PlanFeedback=null;
        foreach (var side in Enum.GetValues<Side>()) previous.SetTargetEvaluator(side,null);
        Match = next;
        History=new();
        Player = initialSide;
        if (Attempt is { } old)
        {
            old.Stop(AttemptState.Restarted);
            Attempt = new(old.Lesson);
        }
        else
        {
            Match.SetAutonomy(Player,previous.Observe(Player).DefaultAutonomy);
            if (Match.Rules.SwitchSides)
                Match.SetAutonomy(Computer,previous.Observe(Computer).DefaultAutonomy);
        }
        Selection.Clear();
        InitialSelection();
    }

    public string? DismantleSelected()
    {
        if (Selection.Count!=1) return "Einen Bau auswählen";
        if (Network!=null || Planning) return Submit(new(PlayerAction.Dismantle,Units:[..Selection]));
        return Dismantle(Selection.Single());
    }

    private string? Dismantle(int id)
    {
        if (View.Own.Any(p=>p.Id==id && p.Kind.Artillery())) return "Einen Bau auswählen";
        var error=Match.Dismantle(Player,id);
        if (error==null) Selection.Remove(id);
        return error;
    }

    public void Select(IEnumerable<int> ids, bool extend)
    {
        var view=View;
        var own=view.Own;
        var selected=view.CompleteBatteries(ids);
        if (!extend) Selection.Clear();
        foreach (var id in selected)
        {
            var unit=own.FirstOrDefault(p=>p.Id==id);
            if (unit==null) continue;
            if (!unit.Commandable(Match.Tick) || own.Any(p=>!p.Commandable(Match.Tick) && Selection.Contains(p.Id)))
                Selection.Clear();
            if (!Selection.Add(id)) Selection.Remove(id);
        }
    }

    public string Order(IEnumerable<int> participants, OrderKind kind, int? zone = null,
        Cell? point = null, Cell? end = null, bool mini=false,bool append=false)
    {
        if (Planning || append || Network!=null)
            return QueueOrder(new(PlayerAction.Order,(int)kind,(zone ?? -1)+1,[..participants],point,end),append,mini);
        if (Attempt==null && followups.Count==0 || Match.Paused)
            return Match.Order(Player,participants,kind,zone,point,end);
        var ids=participants.ToHashSet();
        var before=View;
        string feedback=Match.Order(Player,ids,kind,zone,point,end);
        ReplaceChanged(before,ids);
        Attempt?.Issued(before,View,ids,kind,point,end,mini);
        return feedback;
    }

    private string QueueOrder(PlayerCommand input,bool append,bool mini=false)
    {
        if (Network!=null && !append) return Network.Queue(input) ?? "Auftrag vorgemerkt";
        return Schedule(input,append,mini) ?? (append ? "Auftrag angehängt" : "Auftrag geplant");
    }

    public string Command(Cell? target, bool attackBuilding=false, bool append=false) =>
        Command(Selection,target,attackBuilding,append);

    private string Command(IReadOnlySet<int> ids,Cell? target,bool attackBuilding,bool append)
    {
        if (attackBuilding && target is Cell aim &&
            View.PlanCommand(ids,aim,true) is { Action:TargetAction.Barrage } fire)
            return Order(fire.Participants,OrderKind.Barrage,point:aim,append:append);
        if (Planning || append || Network!=null)
            return QueueOrder(new(PlayerAction.Target,attackBuilding ? 1 : 0,Units:[..ids],Point:target),append);
        if (Attempt==null && followups.Count==0 || Match.Paused) return ExecuteCommand(ids,target,attackBuilding);
        if (Attempt?.Lesson.Start.Id==LessonBook.Route && target!=null && !attackBuilding)
            return Order(ids,OrderKind.Advance,point:target);
        var before=View;
        var feedback=ExecuteCommand(ids,target,attackBuilding);
        ReplaceChanged(before,ids);
        Attempt?.Issued(before,View,ids,target==null ? OrderKind.Stop : null,target,null,false,attackBuilding);
        return feedback;
    }

    private static IEnumerable<int> RetreatTargets(BattleView view) =>
        view.Own.Where(p=>p.Kind.GroundTroop() && p.Ready(view.Tick)).Select(p=>p.Id);
    private static IEnumerable<int> RetreatFormations(BattleView view) =>
        view.Platoons.Where(g=>g.Leader is int id && view.Own.Any(p=>p.Id==id && p.Ready(view.Tick))).Select(g=>g.Identity);

    public string RetreatAll()
    {
        if (Network!=null || Planning) return Submit(new(PlayerAction.Retreat)) ?? "Rückzug vorgemerkt";
        if (Match.Paused || Match.Finished || Attempt==null && followups.Count==0) return Match.RetreatAll(Player);
        var before=View;
        var ids=RetreatTargets(before).ToHashSet();
        var result=Match.RetreatAll(Player);
        ReplaceSteps(ids,RetreatFormations(before));
        Attempt?.Issued(before,View,ids,OrderKind.Retreat,null,null,false);
        return result;
    }

    public string StopBarrage(bool selectedOnly=false)
    {
        if (Network!=null || Planning)
            return Submit(new(PlayerAction.CeaseFire,selectedOnly ? 1 : 0,Units:selectedOnly ? [..Selection] : [])) ?? "Feuerstopp vorgemerkt";
        return StopBarrage(selectedOnly ? Selection : null);
    }

    private static int RemoveFire(List<StepOrder> orders,Side side,IReadOnlySet<int>? scope) =>
        orders.RemoveAll(s=>s.Side==side && s.Timed?.Fire==true && (scope==null || s.Command.Ids.Any(scope.Contains)));

    private string StopBarrage(IReadOnlySet<int>? scope)
    {
        if (!Match.Paused && RemoveFire(followups,Player,scope)>0)
        {
            Match.StopBarrage(Player,scope);
            return "Feuerplan abgebrochen · Geschosse im Flug bleiben wirksam";
        }
        if (Attempt==null || Match.Paused) return Match.StopBarrage(Player,scope);
        var before=View;
        var ids=before.Own.Where(p=>p.Assignment is FireOrder && (scope==null || scope.Contains(p.Id)))
            .Select(p=>p.Id).ToHashSet();
        var result=Match.StopBarrage(Player,scope);
        Attempt.Issued(before,View,ids,OrderKind.Stop,null,null,false);
        return result;
    }

    public int Release()
    {
        if (Network==null && !Planning) return Release(Selection);
        Submit(new(PlayerAction.Release,Units:[..Selection]));
        return 0;
    }

    private int Release(IReadOnlySet<int> ids)
    {
        var before=View;
        int count=Match.Release(Player,ids);
        if (!Match.Paused) Attempt?.Released(before,View,ids,count);
        return count;
    }

    private string ExecuteCommand(IReadOnlySet<int> ids,Cell? target,bool attackBuilding)
    {
        if (target == null)
            return Match.Command(Player,ids,null) ?? "Angehalten";
        var view=View;
        var plan=view.PlanCommand(ids,target.Value,attackBuilding);
        bool alongside=!Match.LegacyMovement && plan.Guns.Length>0 && (plan.Action==TargetAction.Position ||
            plan.Action==TargetAction.Move && view.Own.Any(p=>plan.Participants.Contains(p.Id) && p.Kind.GroundTroop()));
        string? moved=plan.Guns.Length>0 ? Match.Relocate(Player,plan.Guns,target.Value,alongside) : null;
        if (plan.Action==TargetAction.Relocate) return moved!;
        if (plan.Action==TargetAction.Storm)
            return Match.Order(Player,plan.Participants,OrderKind.Assault,point:target);
        if (plan.Action==TargetAction.Attack && !attackBuilding && View.Contacts.Any(p=>p.Occupies(target.Value)))
            return Match.Order(Player,plan.Participants,OrderKind.Attack,point:target);
        if (plan.Action is TargetAction.Shelter or TargetAction.Entrench)
            return Match.TakePost(Player,plan.Participants,target.Value);
        if (plan.Action==TargetAction.Position)
            return Match.Order(Player,plan.Participants,OrderKind.Advance,point:target);
        if (plan.Action==TargetAction.Wait)
            return Match.Command(Player,plan.Participants,target,occupy:View.StandingHouse(target.Value)) ??
                "Warteplatz neben dem Ziel";
        if (plan.Action is TargetAction.Occupy or TargetAction.Occupied)
            return Match.Command(Player,plan.Participants,target,occupy:true) ?? "Gebäude besetzen";
        return Match.Command(Player,plan.Participants,target) ?? moved ?? "Auftrag bestätigt";
    }

    public void Step()
    {
        if (Network==null) AdvanceTurn();
    }

    internal void AdvanceTurn()
    {
        if (Ended || Match.Paused || Attempt?.AwaitingPrediction==true)
            return;
        if (Network==null && History.Moments.Count==0) History.Record(View);
        RunSteps();
        Attempt?.Prepare(Match);
        var active=Match;
        BattlePlanner.Play(active, Computer, Difficulty);
        if (active!=Match || active.Paused) return;
        active.Advance();
        if (active!=Match || active.Paused) return;
        var view = View;
        if (Network==null) History.Record(view,PlanFeedback);
        if (Match.Journal is { Report:{} report } journal)
            journal.Report=report with { Moments=[..History.Moments] };
        if (Attempt is { } run)
        {
            run.Evaluate(Player==initialSide ? view : Match.Observe(initialSide),Match);
            if (run.Ended) Match.Paused = true;
        }
        Selection.RemoveWhere(id => !view.Own.Any(p => p.Id == id));
        if (Selection.Count>0) Selection.UnionWith(view.CompleteBatteries(Selection));
    }
}
