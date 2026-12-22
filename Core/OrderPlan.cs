namespace Redoubt;

// Local input buffer. Network turns continue to use Duel.Queue exclusively.
public sealed partial class Session
{
    private sealed record StepOrder(Side Side,PlayerCommand Command,bool Append,bool Mini,
        TargetAction? Intent,int? Contact,int[] Formations)
    {
        public IEnumerable<int> Recipients(BattleView view) => Command.Ids.Concat(
            view.Platoons.Where(g=>Formations.Contains(g.Identity))
                .SelectMany(g=>view.Members(g.Number).Select(p=>p.Id)));
    }
    private readonly List<StepOrder> drafts=[];
    private readonly List<StepOrder> followups=[];
    public bool Planning { get; private set; }
    public int DraftCount => drafts.Count;
    public string? PlanFeedback { get; private set; }
    public IEnumerable<Cell> Waypoints
    {
        get
        {
            foreach (var step in followups.Concat(drafts))
            {
                var command=step.Command;
                if (step.Side!=Player || !step.Recipients(View).Any(Selection.Contains)) continue;
                if (command.Point is Cell point) yield return point;
                if (command.End is Cell end) yield return end;
                if (command.Action==PlayerAction.Order && (OrderKind)command.Value==OrderKind.Capture &&
                    command.Option>0) yield return Match.Map.Zones[command.Option-1].Cell;
            }
        }
    }

    public bool BeginPlan()
    {
        if (Network!=null || Planning || Ended || Attempt?.AwaitingPrediction==true) return false;
        Match.Paused=true;
        Planning=true;
        Attempt?.Assist();
        return true;
    }

    public void UndoDraft()
    {
        if (drafts.Count>0) drafts.RemoveAt(drafts.Count-1);
    }

    public void FinishPlan(bool apply)
    {
        if (!Planning) return;
        Planning=false;
        Match.Paused=false;
        PlanFeedback=null;
        if (apply)
            foreach (var step in drafts)
                if (step.Append) followups.Add(step);
                else ExecuteStep(step);
        drafts.Clear();
    }

    private string? Schedule(PlayerCommand command,bool append=false,bool mini=false)
    {
        if (Network!=null) return "Befehlsfolgen nur im Einzelspiel";
        if (!command.Valid(Match.Map) || !Match.Owns(Player,command.Ids))
            return "Ungültiges Ziel oder Auswahl";
        if (drafts.Count+followups.Count>=128) return "Befehlsliste voll";
        var view=View;
        var ids=command.Ids.ToHashSet();
        TargetAction? intent=null;
        int? contact=null;
        if (command.Action==PlayerAction.Target && command.Point is Cell point)
        {
            intent=view.PlanCommand(ids,point,command.Value==1).Action;
            if (intent==TargetAction.Attack)
                contact=view.Contacts.FirstOrDefault(p=>p.Occupies(point))?.Id;
        }
        var formations=Battle.CompletePlatoons(view,ids);
        foreach (var group in formations) ids.ExceptWith(view.Members(group.Number).Select(p=>p.Id));
        if (intent is TargetAction.Invalid or TargetAction.Occupied) return "Kein gültiges Ziel";
        var step=new StepOrder(Player,command with {Units=[..ids]},append,mini,intent,contact,
            [..formations.Select(g=>g.Identity)]);
        (Planning ? drafts : followups).Add(step);
        return null;
    }

    // Only accepted orders replace a route. As in Attempt.Issued, a successful
    // reissue also produces a new record when the destination did not change.
    private void ReplaceChanged(BattleView before,IReadOnlySet<int> units)
    {
        if (executingStep || followups.Count==0) return;
        var after=View;
        var changed=after.Own.Where(p=>units.Contains(p.Id) && !before.Own.Any(q=>ReferenceEquals(q,p)))
            .Select(p=>p.Id).ToHashSet();
        var formations=Battle.CompletePlatoons(before,units).Where(g=>
            !after.Platoons.Any(a=>ReferenceEquals(a,g)) || before.Members(g.Number).Any(p=>changed.Contains(p.Id)));
        ReplaceSteps(changed,formations.Select(g=>g.Identity));
    }

    private void ReplaceSteps(IEnumerable<int> units,IEnumerable<int>? formations=null)
    {
        if (followups.Count==0) return;
        var replaced=units.ToHashSet();
        var groups=formations?.ToHashSet() ?? [];
        for (int i=followups.Count-1;i>=0;i--)
        {
            var step=followups[i];
            if (step.Side!=Player) continue;
            var ids=step.Command.Ids.Except(replaced).ToArray();
            var remaining=step.Formations.Except(groups).ToArray();
            if (ids.Length==step.Command.Ids.Length && remaining.Length==step.Formations.Length) continue;
            if (ids.Length==0 && remaining.Length==0) followups.RemoveAt(i);
            else followups[i]=step with { Command=step.Command with {Units=ids}, Formations=remaining };
        }
    }

    // Only the platoon owns its route. Personal orders never cancel it.
    private static bool Busy(BattleView view,StepOrder step)
    {
        var ids=view.CompleteBatteries(step.Command.Ids);
        foreach (var group in view.Platoons)
        {
            if (!step.Formations.Contains(group.Identity)) continue;
            int id=group.Leader!.Value;
            var members=view.Members(group.Number).ToArray();
            if (!members.Any(p=>p.CanTakeMission)) return true;
            var guide=members.Single(p=>p.Id==id);
            if (guide.Halted || group.Order is { } job && job.Task switch
            {
                Mission.Position => guide.Cell!=job.Goal,
                Mission.Capture => view.Control[job.Zone]!=view.Side || view.Captures[job.Zone].Contested,
                Mission.Assault => job.Sweep?.Secured!=true,
                Mission.Attack => members.Any(p=>p.Assignment is PlatoonAttack),
                Mission.Patrol => true,
                Mission.Cover => members.Any(p=>p.CanFollowPlatoon && p.Station!=null && p.Station!=p.Cell),
                Mission.Retreat => members.Any(p=>p.PlatoonRetreat && p.Assignment?.Kind==OrderKind.Retreat),
                _ => false
            }) return true;
        }
        return view.Own.Any(p=>ids.Contains(p.Id) && (p.WaitFor!=null || p.Entering ||
            p.PatientOrder!=null || p.RepairOrder!=null || p.Assignment is {Kind:not OrderKind.Hold} ||
            p.Directed && p.Target!=null && p.Target!=p.Cell));
    }

    private void RunSteps()
    {
        PlanFeedback=null;
        if (followups.Count==0) return;
        var taken=new HashSet<int>();
        foreach (var step in followups.ToArray())
        {
            var view=Match.Observe(step.Side);
            var ids=step.Recipients(view).ToArray();
            bool waiting=ids.Any(taken.Contains);
            taken.UnionWith(ids);
            if (waiting) continue;
            if (step.Formations.All(id=>view.Platoons.Any(g=>g.Identity==id)) && Busy(view,step)) continue;
            followups.Remove(step);
            if (step.Side==Player) ExecuteStep(step);
            else
            {
                // In a practice match F3 may switch perspectives mid-route.
                // Keep the other side's selection and feedback private.
                var actor=new Session(()=>Match,step.Side,Difficulty);
                actor.ExecuteStep(step);
            }
        }
    }

    private void ExecuteStep(StepOrder step)
    {
        var view=View;
        var command=step.Command;
        var ids=view.CompleteBatteries(step.Recipients(view).Where(id=>view.Own.Any(p=>p.Id==id)));
        if (step.Formations.Any(id=>!view.Platoons.Any(g=>g.Identity==id)) ||
            command.Ids.Length>0 && ids.Count==0)
        {
            PlanFeedback="Auftrag entfällt · Einheit oder Zug ausgefallen";
            return;
        }
        if (step.Intent!=null && command.Point is Cell at &&
            (view.PlanCommand(ids,at,command.Value==1).Action!=step.Intent ||
             step.Contact is int contact && !view.Contacts.Any(p=>p.Id==contact && p.Occupies(at))))
        {
            PlanFeedback="Ziel geändert · Auftrag entfällt";
            return;
        }
        var previous=Selection.ToArray();
        try
        {
            Selection.Clear();
            Selection.UnionWith(ids);
            executingStep=step.Append;
            PlanFeedback=command.Action==PlayerAction.Order ?
                Order(ids,(OrderKind)command.Value,command.Option==0 ? null : command.Option-1,
                    command.Point,command.End,step.Mini) :
                (command with { Units=[..ids] }).Execute(this);
        }
        finally
        {
            executingStep=false;
            Selection.Clear();
            Selection.UnionWith(previous);
        }
    }

    internal string? Defend(int number,Piece guide)
    {
        var result=Match.DirectPlatoon(Player,number,Mission.Defend,guide.Cell);
        if (result==null) ReplaceSteps([], [View.Platoons.Single(g=>g.Number==number).Identity]);
        return result;
    }

    internal string? ReturnToPlatoon(int[] ids)
    {
        var result=Match.Rejoin(Player,ids);
        if (result==null) ReplaceSteps(ids);
        return result;
    }

    private bool executingStep;
}
