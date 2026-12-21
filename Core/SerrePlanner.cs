namespace Redoubt;

internal readonly record struct SerreOrder(int Tick,int Number,int Zone,Cell Goal,int Travel,string Reason,int? Squad=null)
{
    internal Mission Task => Zone<0 ? Mission.Position : Mission.Capture;
}

// UpdateControl runs after movement, before Evaluate. An arrival on the last
// tick can interrupt a claim. Once B is lost, only a completed takeover counts.
internal readonly record struct SerreDeadline(int Interrupt,int Win,int Progress)
{
    internal static SerreDeadline For(Side side,SerreSection b,int held)
    {
        if (b.Owner==side.Other())
            return new(0,CampaignRun.SerreHoldTicks-held,b.Capture.Claimant==side ? b.Capture.Ticks : 0);
        int claim=Battle.CaptureTicks-(b.Capture.Claimant==side.Other() ? b.Capture.Ticks : 0);
        return new(claim,claim+CampaignRun.SerreHoldTicks-1,0);
    }

    internal bool InTime(int travel)
    {
        int arrival=Math.Max(1,travel);
        if (arrival<=Interrupt) return true;
        // A running reconquest already has a guard. A relief can help
        // maintain that claim until completion, never backdate a new one.
        if (Progress>0) return arrival<=Battle.CaptureTicks-Progress && Battle.CaptureTicks-Progress<=Win;
        return arrival+Battle.CaptureTicks-1<=Win;
    }
}

internal sealed class SerrePlanner(bool useHistory=true)
{
    internal SerreObserver Observer { get; }=new();
    private readonly SerreHistory history=new();
    private PlanningRoutes? previous;
    private int reinforceUntil;
    private static readonly int InfantryPower=MarchDecision.Power(Kind.Infantry,100);
    private static readonly int MinimumPower=4*InfantryPower;
    private sealed record Column(Platoon Group,Piece Leader,int Power,int? Travel)
    {
        internal int Number => Group.Number;
        internal bool GuardsB => Group.Order?.Zone==1;
        internal bool Reserve => Group.Order?.Task==Mission.Position;
    }

    internal static bool Available(Piece p,int tick) => p.Ready(tick) && p.CanFollowPlatoon &&
        !p.Underground(tick) && p.Response==null && p.Repairing==null && !p.Garrisoned && !p.Carrier;

    private static int Power(Piece p) => MarchDecision.Power(p.Kind,100*p.Health/p.Stats.Health);

    internal IReadOnlyList<SerreOrder> Orders(BattleView view,Difficulty difficulty,int held,int remaining)
    {
        Observer.Observe(view);
        var report=Observer.Last!;
        var b=report.Sections[1];
        var deadline=SerreDeadline.For(view.Side,b,held);
        bool advanced=difficulty==Difficulty.Schwer;
        var expected=advanced && useHistory ? history.Observe(report,view.Side) : null;
        if (deadline.Win>remaining) return [];
        bool lastChance=advanced && remaining-deadline.Win<Battle.CaptureTicks;
        if (lastChance || b.Owner==view.Side.Other() || b.Capture.Claimant==view.Side.Other())
            expected=null;
        bool lost=b.Owner==view.Side.Other();
        bool taking=b.Capture.Claimant==view.Side.Other();
        bool repeated=expected?.Zone==1 && b.Visible>=2 && b.From==expected.From;
        bool assault=advanced && (b.Visible>=3 || b.Visible>=2 && b.Approaching>0);
        bool urgent=lost || taking || b.Capture.Contested;
        bool reinforce=difficulty switch
        {
            Difficulty.Leicht => lost,
            Difficulty.Normal => urgent || b.Visible>=4 && b.Pressure>=100,
            _ => urgent || assault || repeated || lastChance && b.Visible>=2
        };
        // A single scout cannot mobilise the reserve. After a confirmed
        // assault, wait for eight quiet seconds before splitting the force.
        if (reinforce || view.Tick<reinforceUntil && b.Visible>0)
            reinforceUntil=view.Tick+SerreObserver.Lifetime;
        bool hold=view.Tick<reinforceUntil;
        previous=PlanningRoutes.For(view,previous);
        var plan=new Allocation(view,previous,deadline);
        var ready=plan.Columns.Where(c=>c.Travel is int t && deadline.InTime(t))
            .OrderBy(c=>taking && c.Travel>deadline.Interrupt)
            .ThenBy(c=>c.Power<MinimumPower && !urgent)
            .ThenByDescending(c=>c.GuardsB)
            .ThenBy(c=>c.Travel).ThenByDescending(c=>c.Power)
            .ThenBy(c=>c.Leader.Cell.Distance(view.Map.Zones[1].Cell)).ThenBy(c=>c.Number).ToArray();

        int cover=urgent || ready.Length==0 ? plan.FreeSquad(ready) : 0;
        // Commit a second column on a confirmed attack. Only a clear local
        // shortfall justifies a third. Count support en route exactly once.
        int required=reinforce ? Math.Max(MinimumPower,InfantryPower*b.Visible+Math.Max(0,b.Need)/2) : MinimumPower;
        bool relief=plan.Columns.Any(c=>c.GuardsB && c.Power<MinimumPower);
        bool fallen=view.Platoons.Any(g=>g.Leader==null && g.Order?.Zone==1);
        int assigned=0;
        foreach (var column in ready)
        {
            if (assigned>0 && cover>=required && !(reinforce && assigned<2) && !(hold && column.GuardsB))
                break;
            int travel=column.Travel!.Value;
            string reason=travel switch
            {
                _ when lost => "B zurückerobern",
                _ when taking && travel<=deadline.Interrupt => "Einnahme stören",
                _ when taking => "Rückeroberung vorbereiten",
                _ when b.Capture.Contested => "B umkämpft",
                _ when repeated => "Wiederholter Vorstoß auf B",
                _ when lastChance && reinforce => "Letzter Angriff auf B",
                _ when reinforce => "Angriff auf B",
                _ when fallen => "Führungsausfall an B",
                _ when relief => "Ablösung an B",
                _ => "B sichern"
            };
            plan.Send(column,1,view.Map.Zones[1].Cell,travel,reason);
            cover+=column.Power;
            assigned++;
        }
        if (assigned>0 && !urgent && !hold)
        {
            plan.Reserve(expected,lastChance,difficulty);
            if (!lastChance) plan.Flanks(report,remaining,difficulty,expected);
        }
        return plan.Changes;
    }

    // One planning pass. Only the terrain cache and the observation history
    // survive it. No mutable view or unit is kept between decisions.
    private sealed class Allocation(BattleView view,PlanningRoutes routes,SerreDeadline deadline)
    {
        private readonly int tick=view.Tick;
        private readonly Zone centre=view.Map.Zones[1];
        internal readonly List<SerreOrder> Changes=[];
        internal readonly List<Column> Columns=Gather(view,routes);

        // Follow the officer's legal route to the centre, counting the
        // first scoring tile. A waiting place outside B cannot stop a claim.
        private static int? Travel(BattleView view,PlanningRoutes routes,Piece officer,int index)
        {
            var zone=view.Map.Zones[index];
            if (routes.Sites.Contains(zone.Cell) || routes.Route(officer,zone.Cell) is not { } path) return null;
            if (zone.Contains(officer.Cell)) return 0;
            int entry=Array.FindIndex(path,zone.Contains);
            return Battle.ArrivalTicks(view,officer,entry<0 || entry==path.Length-1 ? path : path[..(entry+1)]);
        }

        private static List<Column> Gather(BattleView view,PlanningRoutes routes)
        {
            int tick=view.Tick;
            var centre=view.Map.Zones[1];
            List<Column> columns=[];
            foreach (var group in view.Platoons)
            {
                if (group.Leader is not int id || group.Order?.Task is not (null or Mission.Capture or Mission.Position))
                    continue;
                var officer=view.Own.Single(p=>p.Id==id);
                if (!Available(officer,tick)) continue;
                var troops=view.Members(group.Number).Where(p=>p.Kind.Captures() && p.CanFollowPlatoon &&
                    p.Ready(tick) && !p.Underground(tick) && group.Screen?.Includes(p)!=true).ToArray();
                int? travel=Travel(view,routes,officer,1);
                if (travel!=null && troops.Any(p=>centre.Contains(p.Cell))) travel=0;
                // A squad catching up with its officer remains part of the column.
                columns.Add(new(group,officer,troops.Sum(p=>p.Joining ? Power(p)/2 : Power(p)),travel));
            }
            return columns;
        }

        internal void Send(Column column,int zone,Cell goal,int ticks,string reason)
        {
            Columns.Remove(column);
            if (column.Group.Order is { } current && current.Zone==zone && current.Goal==goal) return;
            Changes.Add(new(tick,column.Number,zone,goal,ticks,reason));
        }

        // Use an ordinary duty to close a gap before an officer can arrive.
        internal int FreeSquad(Column[] ready)
        {
            int best=ready.Select(c=>c.Travel!.Value).DefaultIfEmpty(int.MaxValue).Min();
            var free=view.Own.Where(p=>p.PlatoonNumber==null && !p.Kind.SupportRole() && p.Kind.Captures() &&
                Available(p,tick)).Select(p=>(Unit:p,Walk:Battle.PreviewWalk(view,p,centre.Cell,1)))
                .Where(x=>x.Walk is { Waiting:false } walk && deadline.InTime(walk.Ticks) &&
                    (walk.Ticks<best || x.Unit.Duty?.Zone==1 || walk.Ticks==0))
                .OrderBy(x=>x.Walk!.Ticks).ThenBy(x=>x.Unit.Id).FirstOrDefault();
            if (free.Walk is { } walk)
            {
                var goal=walk.Path.Length==0 ? free.Unit.Cell : walk.Path[^1];
                Changes.Add(new(tick,0,1,goal,walk.Ticks,"Freier Trupp für B",free.Unit.Id));
                return Power(free.Unit);
            }
            return 0;
        }

        // Check the return route too, including one-way trench exits.
        internal void Reserve(SerrePush? expected,bool lastChance,Difficulty difficulty)
        {
            var line=view.Map.Lines[(int)view.Side];
            // Once assigned, keep a viable reserve. Varying strength as
            // stragglers join alone should not swap it with a flank guard.
            foreach (var spare in Columns.Where(c=>c.Travel!=null)
                .OrderByDescending(c=>c.Reserve).ThenBy(c=>c.Power<MinimumPower)
                .ThenBy(c=>c.Travel).ThenBy(c=>c.Number))
            {
                // A column approaching from a flank can stage on that
                // shoulder instead of crossing the guard's central route.
                var existing=spare.Reserve ? spare.Group.Order!.Goal : (Cell?)null;
                int gap=spare.Leader.Cell.Y-centre.Cell.Y;
                int lane=existing is Cell at ? at.Y-centre.Cell.Y :
                    Math.Abs(gap)>Platoon.Radius ? 2*Math.Sign(gap) : 0;
                int depthLimit=difficulty==Difficulty.Schwer ? 4 : Platoon.Radius;
                bool forward=expected?.Zone==1 || lastChance;
                // If the forward post is blocked, fall back to the usual
                // staging sites before releasing this column to a flank.
                int nearest=Platoon.Radius/2;
                for (int offset=0;offset<=depthLimit-nearest;offset++)
                {
                    int depth=forward ? nearest+offset : depthLimit-offset;
                    var post=line.Behind(centre.Cell,depth);
                    if (depth==depthLimit && difficulty!=Difficulty.Leicht)
                        post=post with { Y=post.Y+lane };
                    if (routes.Sites.Contains(post) || routes.Route(spare.Leader,post) is not { } approach ||
                        Travel(view,routes,spare.Leader with { Cell=post, MoveAt=tick },1) is not int back ||
                        back>Battle.CaptureTicks) continue;
                    Send(spare,-1,post,Battle.ArrivalTicks(view,spare.Leader,approach),
                        expected?.Zone==1 && depth==nearest ? "Reserve vorziehen" : "Reserve für B");
                    return;
                }
            }
        }

        internal void Flanks(SerreAssessment report,int remaining,Difficulty difficulty,SerrePush? expected)
        {
            // A flank covers an approach to B. Prefer an existing mission
            // unless several contacts have appeared on the opposite approach.
            bool Threatened(SerreSection s) => difficulty!=Difficulty.Leicht &&
                (s.Capture.Claimant==view.Side.Other() || difficulty==Difficulty.Schwer && s.Visible>=3);
            var flanks=report.Sections.Where(s=>s.Zone!=1).ToList();
            while (Columns.Count>0 && flanks.Count>0)
            {
                var choice=(from c in Columns
                            from flank in flanks
                            let time=Travel(view,routes,c.Leader,flank.Zone)
                            let current=c.Group.Order?.Zone
                            where time<remaining && (current is not (0 or 2) || current==flank.Zone ||
                                (Threatened(flank) || expected?.Zone==flank.Zone) && report.Sections[current.Value].Pressure==0)
                            let post=view.Map.Zones[flank.Zone].Cell
                            let back=Travel(view,routes,c.Leader with { Cell=post, MoveAt=tick },1)
                            where back!=null && deadline.InTime(back.Value)
                            orderby Threatened(flank) descending,expected?.Zone==flank.Zone descending,
                                current==flank.Zone descending,
                                flank.Pressure descending,time,flank.Zone,c.Number
                            select (Column:c,Flank:flank,Time:time)).FirstOrDefault();
                if (choice.Time is not int timeToFlank) break;
                var section=choice.Flank;
                flanks.Remove(section);
                Send(choice.Column,section.Zone,view.Map.Zones[section.Zone].Cell,timeToFlank,
                    Threatened(section) ? "Flankenangriff" :
                    expected?.Zone==section.Zone ? "Wiederholter Flankenangriff" : "Zugang zu B decken");
            }
        }
    }
}
