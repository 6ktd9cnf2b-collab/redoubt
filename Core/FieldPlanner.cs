namespace Redoubt;

// A separate observer for each army and match. Feed it only the same snapshot
// as the target planner, never campaign waypoints or the opponent's orders.
internal sealed class FieldPlanner
{
    private readonly SerreObserver observer=new();
    private readonly SerreHistory history=new();
    private int homeUntil;
    private Cell? approach;
    private bool crossedA;

    internal FieldPlan Assess(BattleView view,Difficulty level,Chapter? mission)
    {
        observer.Observe(view);
        var report=observer.Last!;
        var enemy=view.Side.Other();
        bool hard=level==Difficulty.Schwer, easy=level==Difficulty.Leicht;
        var expected=hard ? history.Observe(report,view.Side) : null;
        var weights=new int[report.Sections.Length];
        foreach (var s in report.Sections)
        {
            bool claim=s.Capture.Claimant==enemy || s.Capture.Contested;
            bool wave=s.Visible>=3 || s.Visible>=2 && s.Approaching>0;
            // Do not respond to a lone scout. A confirmed push fades with
            // the sightings, and friendly support reduces the need for relief.
            int weight=claim && (!easy || s.Owner==view.Side) ? 26+s.Capture.Ticks : 0;
            if (!easy && (wave || s.Visible+s.Remembered>=3))
                weight+=Math.Clamp(s.Need,0,hard ? 76 : 50);
            if (expected?.Zone==s.Zone)
                weight+=s.Visible>=2 && s.From==expected.From ? 54 : 18;
            weights[s.Zone]=weight;
        }

        // Mission progress visible on the map is enough. Never look up
        // which individual enemy squads have passed the checkpoint.
        if (mission==Chapter.LaBoisselle) weights[0]+=160;
        if (mission==Chapter.Longueval)
        {
            crossedA|=view.Control[0]==enemy || view.Contacts.Any(p=>p.Kind.Captures() &&
                p.Ready(view.Tick) && view.Map.Zones[0].Contains(p.Cell));
            weights[crossedA ? 1 : 0]+=130;
        }
        if (mission==Chapter.PassAttack && view.Side==Side.Gold && view.Control[1]==enemy)
            weights[1]+=100;
        if (mission==Chapter.Beaumont)
        {
            int held=view.Control.Count(c=>c==enemy);
            foreach (var s in report.Sections)
            {
                if (held>=2 && s.Owner==enemy) weights[s.Zone]+=105;
                if (held==1 && s.Owner!=enemy && s.Capture.Claimant==enemy) weights[s.Zone]+=75;
            }
        }
        if (view.Front==null && view.Map.TrenchVictory && mission is null or Chapter.Pozieres && !easy)
        {
            // When the rival clock will run out first, strengthen a
            // reconquest already in progress before opening another front.
            int mine=view.Control.Count(c=>c==view.Side), theirs=view.Control.Count(c=>c==enemy);
            int left=Battle.VictoryScore-view.RivalScore;
            if (theirs>0 && left<=40*theirs && left*mine<=(Battle.VictoryScore-view.Score)*theirs)
                foreach (var s in report.Sections)
                    if (s.Owner==enemy)
                        weights[s.Zone]+=55+(s.Capture.Claimant==view.Side ? s.Capture.Ticks : 0);
        }
        if (view.Front is { } front)
        {
            // The next objective becomes actionable only on announcement.
            // If the round is decided there is no reason to feed the old one.
            bool decided=Math.Abs(front.Blue-front.Gold)>front.Remaining;
            for (int i=0;i<weights.Length;i++)
                if (i!=front.Active && i!=front.Next) weights[i]=0;
            if (front.Next is int next && decided)
            {
                weights[front.Active]=0;
                weights[next]+=120;
            }
            else weights[front.Active]+=front.Next==null ? 48 : 25;
        }
        if (!view.Map.TrenchVictory && mission==null)
        {
            var hq=view.Map.Headquarters(view.Side);
            var threats=view.Contacts.Where(p=>p.Kind.Captures() && hq.Within(p.Cell,hard ? 9 : 6)).ToArray();
            if (threats.Length>=(easy ? 3 : 2))
            {
                homeUntil=view.Tick+SerreObserver.Lifetime;
                approach=threats.MinBy(p=>(p.Cell.Distance(hq.Anchor),p.Id))!.Cell;
            }
        }
        return new(weights,mission,view.Tick<homeUntil ? approach : null);
    }
}

internal sealed record FieldPlan(int[] Weight,Chapter? Mission,Cell? HomeThreat)
{
    internal bool ImmediateAttack { get; init; }
    private const int Reinforce=48;
    internal bool NeedsRelief => Weight.Any(w=>w>=Reinforce);
    internal bool Intercept => Mission is Chapter.LaBoisselle or Chapter.Longueval;
    internal bool Urgent(int zone) => Weight[zone]>=Reinforce;
    internal bool Redirect(int from,int to) => Urgent(to) && Weight[to]-Weight[from]>=35;
}

public sealed partial class Battle
{
    internal bool IsLesson { get; init; }
    private readonly FieldPlanner?[] fieldPlanners=new FieldPlanner?[2];

    internal FieldPlan AssessField(BattleView view,Difficulty level) =>
        (fieldPlanners[(int)view.Side]??=new()).Assess(view,level,Campaign?.Mission.Id);
}
