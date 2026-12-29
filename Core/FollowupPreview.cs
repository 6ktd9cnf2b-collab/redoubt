namespace Redoubt;

public readonly record struct Followup(int Number,Cell? Point,Cell? End,string Name,string Reason);

public sealed partial class Session
{
    // Number only the visible waypoints, but look for dependencies among all
    // recipients. A gun may still hold up a joint move after it was deselected.
    public IEnumerable<Followup> FollowupPreview
    {
        get
        {
            if (Selection.Count==0 || followups.Count==0 && drafts.Count==0) yield break;
            var view=View;
            var route=PreviewSteps(view);
            if (drafts.Count>0 && !LegacyRoutes) view=WithPersonalPatrols(view,route);
            var prior=new Dictionary<int,(StepOrder Step,int Number)>();
            int points=0;
            foreach (var step in route)
            {
                if (step.Side!=Player) continue;
                bool shown=step.Recipients(view).Any(Selection.Contains);
                var point=step.Point(view);
                int number=shown && point!=null ? ++points : 0;
                if (shown && step.Command.End!=null) points++;
                var ids=step.Recipients(view,freeMembersOnly:!LegacyRoutes).ToArray();
                if (shown && step.Append)
                {
                    var previous=ids.Select(id=>prior.GetValueOrDefault(id)).FirstOrDefault(p=>p.Step!=null);
                    string reason=previous.Step!=null ? After(previous.Step,previous.Number,view.Tick) :
                        Busy(view,step) is {} block ? WaitingFor(view,block.Group,block.Unit) : "Bereit";
                    yield return new(number,point,step.Command.End,OrderName(step.Command),reason);
                }
                foreach (int id in ids) prior[id]=(step,number);
            }
        }
    }

    // FinishPlan starts direct patrols before RunSteps checks the platoons.
    // Project only personal assignments, keeping the formation's own route.
    private static BattleView WithPersonalPatrols(BattleView view,IEnumerable<StepOrder> route)
    {
        var patrols=route.Where(s=>s.Side==view.Side && !s.Append &&
            s.Command is { Action:PlayerAction.Order, Value:(int)OrderKind.Patrol })
            .SelectMany(s=>s.Command.Ids).ToHashSet();
        if (patrols.Count==0) return view;
        return view with { Own=[..view.Own.Select(p=>p.PlatoonNumber!=null && patrols.Contains(p.Id) ?
            p with { Assignment=new(OrderKind.Patrol), Halted=false, Automatic=null, PlatoonRetreat=false } : p)] };
    }

    private const string PatrolWait="Patrouille · Direktbefehl nötig";

    private static string After(StepOrder step,int number,int tick)
    {
        if (step.Timed is {} order)
            return $"{order.Name} startet in {(order.Due-tick)*StepSeconds:0.##} s";
        if (step.Command is { Action:PlayerAction.Order, Value:(int)OrderKind.Patrol }) return PatrolWait;
        return number>0 ? $"Nach Ziel {number}" : "Nach "+OrderName(step.Command);
    }

    private static string OrderName(PlayerCommand command) => command.Action!=PlayerAction.Order ?
        "Auftrag" : (OrderKind)command.Value switch
        {
            OrderKind.Hold => "Stellung halten", OrderKind.Stop => "Halt", OrderKind.Cover => "Deckung",
            OrderKind.Retreat => "Rückzug", OrderKind.Capture => "Einnahme", OrderKind.Attack => "Angriff",
            OrderKind.Patrol => "Patrouille", OrderKind.Assault => "Grabenangriff", OrderKind.Advance => "Vorrücken",
            OrderKind.Barrage => "Trommelfeuer", OrderKind.Salvo => "Feuerstoß", OrderKind.FireLine => "Sperrfeuer",
            OrderKind.Ambush => "Hinterhalt", _ => "Auftrag"
        };

    private static string WaitingFor(BattleView view,Platoon? group,Piece unit)
    {
        if (group!=null)
        {
            string status=group.Order?.Task==Mission.Patrol && unit.CanTakeMission ?
                PatrolWait : group.Status(view);
            return $"Zug {group.Number} · {status}";
        }
        string reason=unit switch
        {
            { Assignment.Kind:OrderKind.Patrol } => PatrolWait,
            { Waiting:true } => "Weg blockiert",
            { WaitFor:not null } => "Ziel besetzt",
            { Entering:true } => "Bezieht Gebäude",
            { PatientOrder:not null } => "Versorgung",
            { RepairOrder:not null } => "Reparatur",
            { Assignment:GunMove } => "Verlegung",
            { Assignment:FireOrder fire } => fire.Label,
            { Assignment.Kind:OrderKind.Capture } => "Einnahme",
            { Assignment.Kind:OrderKind.Assault } => "Grabenangriff",
            { Assignment.Kind:OrderKind.Attack } => "Angriff",
            { Assignment.Kind:OrderKind.Retreat } => "Rückzug",
            { Assignment.Kind:OrderKind.Cover } => "Sucht Deckung",
            { Assignment.Kind:OrderKind.Ambush } => "Hinterhalt",
            { Flight:{} flight } => flight.Label,
            _ => "Unterwegs"
        };
        return $"{unit.Name} · {reason}";
    }
}
