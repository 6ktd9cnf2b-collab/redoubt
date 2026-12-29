namespace Redoubt;

// Local input buffer. Network turns continue to use Duel.Queue exclusively.
public sealed partial class Session
{
    private const int PlanLimit=128;
    private sealed record StepOrder(Side Side,PlayerCommand Command,bool Append,bool Mini,
        TargetAction? Intent,int? Contact,int[] Formations)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Dispatch? Timed { get; init; }
        // TrimSteps can copy a shared waypoint with fewer recipients.
        // Its identity is needed only while applying the current plan.
        internal object? WaypointKey { get; }=Append ? new() : null;
        // The bank is a provisional marker. Execution finds a free site again.
        [System.Text.Json.Serialization.JsonIgnore]
        public Cell? BridgeSite { get; init; }
        public Cell? Point(BattleView view) =>
            Command.Action==PlayerAction.Order && (OrderKind)Command.Value==OrderKind.Capture && Command.Option>0
                ? view.Map.Zones[Command.Option-1].Cell : BridgeSite ?? Command.Point;
        public IEnumerable<int> Recipients(BattleView view,bool freeMembersOnly=false) => Command.Ids.Concat(
            view.Platoons.Where(g=>Formations.Contains(g.Identity))
                .SelectMany(g=>view.Members(g.Number)).Where(p=>!freeMembersOnly || p.CanStartMission)
                .Select(p=>p.Id));
    }
    private readonly List<StepOrder> drafts=[];
    private readonly List<StepOrder> followups=[];
    // RecordedBattle must replay the original orders even after a recipient was lost.
    internal bool LegacyRoutes { get; init; }
    internal bool LegacyDrafts { get; init; }
    public bool Planning { get; private set; }
    public int DraftCount => drafts.Count;
    public string? PlanFeedback { get; private set; }
    public bool ManualBayonet(Piece unit)
    {
        for (int i=drafts.Count-1;i>=0;i--)
        {
            var command=drafts[i].Command;
            if (command.Action==PlayerAction.Bayonet && command.Ids.Contains(unit.Id)) return command.Value==1;
        }
        return unit.ManualBayonet;
    }

    // Keep the edit history for Undo. Project route changes onto a copy of
    // the queue, preserving other owners of shared waypoints.
    private IEnumerable<StepOrder> PreviewSteps(BattleView view)
    {
        if (drafts.Count==0) return followups;
        var route=new List<StepOrder>(followups);
        foreach (var step in drafts)
        {
            var command=step.Command;
            if (step.Timed!=null)
                ApplyTimed(route,view,step);
            else if (command.Action==PlayerAction.CeaseFire)
                RemoveFire(route,view.Side,command.Value==0 ? null : command.Ids.ToHashSet());
            else if (command.Action==PlayerAction.Retreat)
                TrimSteps(route,view,RetreatTargets(view),RetreatFormations(view));
            else if (command.Action is PlayerAction.Defend or PlayerAction.Relieve)
                TrimSteps(route,view,[],view.Platoons.Where(g=>g.Number==command.Value).Select(g=>g.Identity));
            else if (command.Action is PlayerAction.Target or PlayerAction.Order or PlayerAction.Assist or
                PlayerAction.Rejoin or PlayerAction.OpenPassage or PlayerAction.Bridge)
            {
                if (!step.Append) TrimSteps(route,view,command.Ids,step.Formations);
                route.Add(step);
            }
        }
        return route;
    }

    public BridgeAction? PlannedBridge(int index)
    {
        if (!Planning || drafts.Count==0) return null;
        var step=PreviewSteps(View).FirstOrDefault(s=>s.Command.Action==PlayerAction.Bridge && s.Command.Option==index);
        return step==null ? null : (BridgeAction)step.Command.Value;
    }

    public IEnumerable<Cell> Waypoints => RoutePreview.Select(w=>w.Cell);
    public IEnumerable<(Cell Cell,bool Append)> RoutePreview
    {
        get
        {
            if (followups.Count==0 && drafts.Count==0) yield break;
            var view=View;
            foreach (var step in PreviewSteps(view))
            {
                if (step.Side!=Player || !step.Recipients(view).Any(Selection.Contains)) continue;
                if (step.Point(view) is Cell point) yield return (point,step.Append);
                if (step.Command.End is Cell end) yield return (end,step.Append);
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
        {
            var events=new List<(BattleView After,StepOrder Step,string? Label)>(drafts.Count);
            foreach (var step in drafts)
            {
                var before=View;
                string? result=null;
                if (step.Timed!=null) ApplyTimed(followups,before,step);
                else if (step.Append) followups.Add(step);
                else
                {
                    result=ExecuteStep(step,before);
                    Feedback(result);
                }
                events.Add((View,step,step.Append && step.Timed==null ? null : PlanEntry(before,step,result)));
            }
            // An edit replaces a dispatch. Distinct batteries can have
            // identical times and targets, so compare the actual entries.
            foreach (var (after,step,label) in events)
            {
                if (step.Timed is { Cancelled:false } timed && !followups.Any(s=>ReferenceEquals(s.Timed,timed))) continue;
                var entry=label;
                if (entry==null)
                {
                    if (followups.FirstOrDefault(s=>s.WaypointKey==step.WaypointKey) is not {} kept) continue;
                    entry=PlanEntry(after,kept,null);
                }
                History.Record(after,"Planwechsel · "+entry);
            }
        }
        drafts.Clear();
    }

    private string? Schedule(PlayerCommand command,bool append=false,bool mini=false)
    {
        if (Network!=null) return "Befehlsfolgen nur im Einzelspiel";
        if (!Match.Accepts(Player,command)) return "Ungültiges Ziel oder Auswahl";
        if (drafts.Count+followups.Count>=PlanLimit) return "Befehlsliste voll";
        var view=View;
        if (!LegacySupplyDrafts && view.FrontReport is {} front &&
            command.Action is PlayerAction.Divert or PlayerAction.SupportSector or PlayerAction.Relieve)
        {
            int zone=command.Action==PlayerAction.Relieve ? command.Option : command.Value;
            if (SupplyError(front.Sectors[zone],command.Action) is string blocked) return blocked;
        }
        var ids=command.Ids.ToHashSet();
        Cell? bridgeSite=null;
        TargetAction? intent=null;
        int? contact=null;
        if (command.Action==PlayerAction.Target && command.Point is Cell point)
        {
            var plan=view.PlanCommand(ids,point,command.Value==1);
            intent=plan.Action;
            ids.IntersectWith(plan.Participants.Concat(plan.Guns));
            if (intent==TargetAction.Attack)
                contact=view.Contacts.FirstOrDefault(p=>p.Occupies(point))?.Id;
        }
        // Preferences and support tasks belong to individuals, even if the
        // selection happens to include an entire platoon.
        if (command.Action==PlayerAction.Assist)
            ids.IntersectWith(view.Own.Where(p=>p.Kind==(Kind)command.Value).Select(p=>p.Id));
        else if (command.Action==PlayerAction.Bridge)
        {
            var action=(BridgeAction)command.Value;
            if (BridgeState.Error(view.Bridges,command.Option,Player,action) is string message) return message;
            if (PlannedBridge(command.Option)!=null) return "Übergang bereits im Plan";
            if (Battle.PreviewBridge(view,ids,command.Option,action) is not {} work) return NoEngineer;
            bridgeSite=work.Workplace;
            ids=[work.Crew];
        }
        else if (command.Action==PlayerAction.OpenPassage)
        {
            if (Battle.PreviewPassage(view,ids,command.Point!.Value) is not {} work) return Battle.NoPassage;
            ids=[work.Crew];
        }
        else if (!LegacyRoutes && command.Action==PlayerAction.Order && (OrderKind)command.Value==OrderKind.Retreat)
        {
            ids.IntersectWith(view.Own.Where(Battle.CanRetreat).Select(p=>p.Id));
            if (ids.Count==0) return Battle.NoRetreatUnit;
        }
        else if (!Match.LegacyMovement && command.Action==PlayerAction.Order && Battle.GroundOrder((OrderKind)command.Value))
        {
            ids.IntersectWith(view.Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id));
            if (ids.Count==0) return "Einen Bodentrupp wählen";
            // A rejected draft must not hide an existing route or consume Undo.
            if (!LegacyDrafts && (OrderKind)command.Value is OrderKind.Advance or OrderKind.Patrol &&
                Battle.MarchError(view,command.Point!.Value,command.End) is string error) return error;
        }
        var formations=command.Action is PlayerAction.Target or PlayerAction.Order ?
            Battle.CompletePlatoons(view,ids) : [];
        foreach (var group in formations) ids.ExceptWith(view.Members(group.Number).Select(p=>p.Id));
        if (intent is TargetAction.Invalid or TargetAction.Occupied) return "Kein gültiges Ziel";
        var step=new StepOrder(Player,command with {Units=[..ids]},append,mini,intent,contact,
            [..formations.Select(g=>g.Identity)]) { BridgeSite=bridgeSite };
        (Planning ? drafts : followups).Add(step);
        return null;
    }

    private void ReplaceChanged(BattleView before,IReadOnlySet<int> units)
    {
        if (executingStep || followups.Count==0) return;
        var after=View;
        var changed=after.ChangedRecipients(before,units).ToHashSet();
        var formations=Battle.CompletePlatoons(before,units).Where(g=>
            !after.Platoons.Any(a=>ReferenceEquals(a,g)) || before.Members(g.Number).Any(p=>changed.Contains(p.Id)));
        ReplaceSteps(changed,formations.Select(g=>g.Identity));
    }

    private void ReplaceSteps(IEnumerable<int> units,IEnumerable<int>? formations=null)
    {
        if (followups.Count==0) return;
        TrimSteps(followups,View,units,formations ?? []);
    }

    private static void TrimSteps(List<StepOrder> route,BattleView view,IEnumerable<int> units,IEnumerable<int> formations)
    {
        var replaced=units.ToHashSet();
        var groups=formations.ToHashSet();
        for (int i=route.Count-1;i>=0;i--)
        {
            var step=route[i];
            if (step.Side!=view.Side) continue;
            var ids=step.Command.Ids.Except(replaced).ToArray();
            var remaining=step.Formations.Except(groups).ToArray();
            if (ids.Length==step.Command.Ids.Length && remaining.Length==step.Formations.Length) continue;
            if (step.Timed!=null || ids.Length==0 && remaining.Length==0) { route.RemoveAt(i); continue; }
            // Removing the foot troops changes a combined move to a gun
            // relocation. Keep the intent check against later changes on the map.
            var intent=step.Intent;
            if (intent!=null && remaining.Length==0 && ids.All(id=>view.Own.Any(p=>p.Id==id && p.Kind.Artillery())))
                intent=TargetAction.Relocate;
            route[i]=step with { Command=step.Command with {Units=ids}, Formations=remaining, Intent=intent };
        }
    }

    // Only the platoon owns its route. Personal orders never cancel it.
    private (Platoon? Group,Piece Unit)? Busy(BattleView view,StepOrder step)
    {
        var ids=view.CompleteBatteries(step.Command.Ids);
        foreach (var group in view.Platoons)
        {
            if (!step.Formations.Contains(group.Identity)) continue;
            int id=group.Leader!.Value;
            var members=view.Members(group.Number).ToArray();
            var guide=members.Single(p=>p.Id==id);
            // A personal march ends in a post. If everyone has finished,
            // the next platoon order can release those posts itself.
            if (!members.Any(p=>p.CanTakeMission))
            {
                if (!Match.LegacyMovement && members.Any(p=>p.CanStartMission)) continue;
                return (group,guide);
            }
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
            }) return (group,guide);
        }
        var unit=view.Own.FirstOrDefault(p=>ids.Contains(p.Id) && (p.WaitFor!=null || p.Entering ||
            p.PatientOrder!=null || p.RepairOrder!=null || p.Assignment is {Kind:not OrderKind.Hold} ||
            p.Directed && p.Target!=null && p.Target!=p.Cell));
        return unit==null ? null : (null,unit);
    }

    private void RunSteps()
    {
        PlanFeedback=null;
        if (followups.Count==0) return;
        var taken=new HashSet<int>();
        foreach (var step in followups.ToArray())
        {
            var view=Match.Observe(step.Side);
            // A personal assignment keeps that squad out of a platoon move.
            // Its own queue must not hold up the remaining members.
            var ids=step.Recipients(view,freeMembersOnly:!LegacyRoutes).ToArray();
            bool waiting=ids.Any(taken.Contains);
            taken.UnionWith(ids);
            // DispatchNow checks the guide and the route at the deadline.
            if (waiting && step.Timed==null) continue;
            if (step.Timed is {} order)
            {
                if (order.Due>view.Tick) continue;
                followups.Remove(step);
                var issuer=step.Side==Player ? this : new Session(()=>Match,step.Side,Difficulty);
                issuer.DispatchNow(step);
                continue;
            }
            if (LegacyRoutes && step.Formations.Any(id=>!view.Platoons.Any(g=>g.Identity==id)))
            {
                followups.Remove(step);
                Feedback("Auftrag entfällt · Einheit oder Zug ausgefallen");
                continue;
            }
            if (Busy(view,step)!=null) continue;
            followups.Remove(step);
            if (step.Side==Player) Feedback(ExecuteStep(step,view));
            else
            {
                // In a practice match F3 may switch perspectives mid-route.
                // Keep the other side's selection and feedback private.
                var actor=new Session(()=>Match,step.Side,Difficulty);
                actor.ExecuteStep(step,view);
            }
        }
    }

    private string? ExecuteStep(StepOrder step,BattleView view)
    {
        var command=step.Command;
        var ids=view.CompleteBatteries(step.Recipients(view).Where(id=>view.Own.Any(p=>p.Id==id)));
        if (ids.Count==0 && (command.Ids.Length>0 || step.Formations.Length>0))
            return "Auftrag entfällt · Einheit oder Zug ausgefallen";
        var intent=step.Intent;
        if (!LegacyRoutes && intent is TargetAction.Position or TargetAction.Move &&
            !view.Platoons.Any(g=>step.Formations.Contains(g.Identity)))
        {
            // The same ground waypoint is a personal move once the last
            // formation is gone. Still reject a new contact or occupied site.
            intent=view.Own.Any(p=>ids.Contains(p.Id) && !p.Kind.Artillery()) ? TargetAction.Move : TargetAction.Relocate;
        }
        if (intent!=null && command.Point is Cell at &&
            (view.PlanCommand(ids,at,command.Value==1).Action!=intent ||
             step.Contact is int contact && !view.Contacts.Any(p=>p.Id==contact && p.Occupies(at))))
            return "Ziel geändert · Auftrag entfällt";
        try
        {
            executingStep=step.Append;
            return Execute(command with { Units=[..ids] },step.Mini);
        }
        finally
        {
            executingStep=false;
        }
    }

    private string? Defend(int number)
    {
        var view=View;
        var group=view.Platoons.FirstOrDefault(g=>g.Number==number);
        if (group==null) return "Zug nicht verfügbar";
        var guide=view.Own.Single(p=>p.Id==group.Leader);
        var result=Match.DirectPlatoon(Player,number,Mission.Defend,guide.Cell);
        if (result==null) ReplaceSteps([], [group.Identity]);
        return result;
    }

    private string? ReturnToPlatoon(int[] ids)
    {
        var result=Match.Rejoin(Player,ids);
        if (result==null) ReplaceSteps(ids);
        return result;
    }

    private bool executingStep;
}
