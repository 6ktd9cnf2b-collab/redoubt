namespace Redoubt;

// Local input buffer. Network turns continue to use Duel.Queue exclusively.
public sealed partial class Session
{
    private sealed record StepOrder(Side Side,PlayerCommand Command,bool Append,bool Mini,
        TargetAction? Intent,int? Contact,int[] Leaders);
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
                if (step.Side!=Player || !command.Ids.Any(Selection.Contains)) continue;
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
        var leaders=Battle.CompletePlatoons(view,ids).Select(g=>g.Leader!.Value).ToArray();
        if (intent is TargetAction.Invalid or TargetAction.Occupied) return "Kein gültiges Ziel";
        var step=new StepOrder(Player,command with {Units=[..command.Ids]},append,mini,intent,contact,leaders);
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
        foreach (var group in after.Platoons)
            if (group.Leader is int id && units.Contains(id) && !before.Platoons.Any(g=>ReferenceEquals(g,group)))
                changed.Add(id);
        if (changed.Count>0) ReplaceSteps(changed);
    }

    private void ReplaceSteps(IEnumerable<int> units)
    {
        if (followups.Count==0) return;
        var replaced=units.ToHashSet();
        for (int i=followups.Count-1;i>=0;i--)
        {
            var step=followups[i];
            if (step.Side!=Player || !step.Command.Ids.Any(replaced.Contains)) continue;
            var ids=step.Command.Ids.Except(replaced).ToHashSet();
            // The leader owns a formation route. A separate order to one
            // subordinate doesn't cancel it. ExecuteStep refreshes the roster.
            var view=View;
            foreach (var group in view.Platoons)
                if (group.Leader is int id && step.Leaders.Contains(id) && replaced.Contains(id))
                    ids.ExceptWith(view.Members(group.Number).Select(p=>p.Id));
            if (ids.Count==0) followups.RemoveAt(i);
            else followups[i]=step with { Command=step.Command with {Units=[..ids]},
                Leaders=step.Leaders.Where(ids.Contains).ToArray() };
        }
    }

    // A follow-up waits for the selected formations as a whole. A detached
    // medic or a personal sentry must never stall the officer's itinerary.
    private static bool Busy(BattleView view,StepOrder step)
    {
        var ids=step.Command.Ids.ToHashSet();
        foreach (var group in view.Platoons)
        {
            if (group.Leader is not int id || !ids.Contains(id)) continue;
            var members=view.Members(group.Number).ToArray();
            if (!step.Leaders.Contains(id) && ids.Count!=1) continue;
            ids.ExceptWith(members.Select(p=>p.Id));
            var officer=members.Single(p=>p.Id==id);
            if (officer.Halted || group.Order is { } job && job.Task switch
            {
                Mission.Position => officer.Cell!=job.Goal,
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
            bool waiting=step.Command.Ids.Any(taken.Contains);
            taken.UnionWith(step.Command.Ids);
            if (waiting) continue;
            var view=Match.Observe(step.Side);
            if (step.Leaders.All(id=>view.Platoons.Any(g=>g.Leader==id)) && Busy(view,step)) continue;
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
        var ids=command.Ids.Where(id=>view.Own.Any(p=>p.Id==id)).ToHashSet();
        if (step.Leaders.Any(id=>!view.Platoons.Any(g=>g.Leader==id)) ||
            command.Ids.Length>0 && ids.Count==0)
        {
            PlanFeedback="Auftrag entfällt · Einheit oder Führung ausgefallen";
            return;
        }
        foreach (var group in view.Platoons.Where(g=>g.Leader is int id && step.Leaders.Contains(id)))
            ids.UnionWith(view.Members(group.Number).Select(p=>p.Id));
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

    internal string? Defend(int number,Piece officer)
    {
        var result=Match.DirectPlatoon(Player,number,Mission.Defend,officer.Cell);
        if (result==null) ReplaceSteps([officer.Id]);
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
