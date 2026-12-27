using System.Collections.Immutable;

namespace Redoubt;

internal sealed record ContactReport(int Id,Cell Cell,int Seen,int Health);
internal sealed record AssignmentReport(int Identity,int Zone,int Since,int Travel,string Reason);
internal sealed record Assessment(ImmutableArray<ContactReport> Sightings,ImmutableArray<int> AvoidUntil,
    ImmutableArray<AssignmentReport> Orders,int Next,int Idle,int Rebuffs);

public partial record BattleView
{
    internal Assessment? Assessment { get; init; }
}

public sealed partial class Battle
{
    internal VerdunPlan PlanFor(Side side) => fronts![(int)side].Plan;
}

// Only the command adapter below has access to a Battle. Observations,
// including the ages of individual sightings, belong to one staff only.
internal sealed class VerdunPlan
{
    private const int Second=Battle.TicksPerSecond;
    internal Assessment Last { get; set; }=new([],new int[7].ToImmutableArray(),[],0,0,0);
    private PlanningRoutes? routes;

    internal Cell[]? Approach(BattleView view,Piece guide,Cell goal,HashSet<Cell> sites)
    {
        routes=PlanningRoutes.For(view,routes,sites);
        return routes.Route(guide,goal);
    }

    internal Assessment Evaluate(BattleView v,Difficulty difficulty)
    {
        if (v.Tick<Last.Next) return Last;
        var front=v.FrontReport!;
        var reports=Last.Sightings.Where(s=>v.Tick-s.Seen<40*Second).ToDictionary(s=>s.Id);
        foreach (var p in v.Contacts.Where(p=>p.Kind.Captures()))
            reports[p.Id]=new(p.Id,p.Cell,v.Tick,p.Health);
        var threats=new int[7];
        var avoid=Last.AvoidUntil.ToArray();
        int rebuffs=Last.Rebuffs;
        var reasons=new string[7];
        var priority=new int[7];
        for (int i=0;i<7;i++)
        {
            var at=v.Map.Zones[i].Cell;
            foreach (var s in reports.Values)
                if (s.Cell.Within(at,12))
                    threats[i]+=s.Health<60 || v.Tick-s.Seen>=16*Second ? 1 : 3;
            var sector=front.Sectors[i];
            bool defending=v.Control[i]==v.Side;
            bool challenged=v.Captures[i].Contested || v.Captures[i].Claimant==v.Side.Other();
            bool lost=!defending && sector.Message=="Verloren" && v.Tick-sector.Changed<90*Second;
            bool link=!front.Line.Open && front.Line.Route.Via.Contains(i) && i!=front.Focus;
            bool rear=v.Side==Side.Blue ? i==6 : i is 4 or 5;
            if (!defending && avoid[i]<=v.Tick && Last.Orders.Any(o=>o.Zone==i &&
                !v.Platoons.Any(g=>g.Identity==o.Identity && g.Leader!=null)))
            {
                avoid[i]=v.Tick+60*Second;
                rebuffs++;
            }
            (priority[i],reasons[i])= (defending,challenged) switch
            {
                (true,true)=>(140,"Zugang verteidigen"),
                _ when link=>(120,"Nachschub sichern"),
                (true,_) when threats[i]>=6=>(90+Math.Min(40,threats[i]),"Angriff abfangen"),
                (true,_) when rear && v.VerdunStatus!.Reserves>0=>(85,"Reserve am Fort"),
                (true,_)=>(18,"Halten"),
                _ when lost || rear=>(108,"Gegenangriff"),
                _ when threats[i] is >0 and <4=>(95,"Schwäche nutzen"),
                _=>(74,"Umgehen")
            };
            if (!defending)
                priority[i]-=Math.Min(55,threats[i]*3)+(avoid[i]>v.Tick ? 95 : 0);
            if (!sector.Open) priority[i]-=20;
            if (i==2) priority[i]+=12;
        }
        routes=PlanningRoutes.For(v,routes);
        var assignments=ImmutableArray.CreateBuilder<AssignmentReport>();
        var candidates=v.Platoons.Where(g=>g.Leader!=null && g.Identity!=front.Relief).ToList();
        var assigned=new int[7];
        void Assign(Platoon g,int z,int eta,string reason)
        {
            var prev=Last.Orders.FirstOrDefault(o=>o.Identity==g.Identity && o.Zone==z);
            assignments.Add(new(g.Identity,z,prev?.Since ?? v.Tick,eta,reason));
            candidates.Remove(g);
            assigned[z]++;
        }
        // Preserve the opening and let new orders run for at least 24 seconds,
        // unless their line has been cut or the approach has become impassable.
        foreach (var g in candidates.ToArray())
        {
            var prior=Last.Orders.FirstOrDefault(o=>o.Identity==g.Identity);
            if (v.Tick==0 && g.Number<=4 && routes.EntryTicks(v,v.Own.First(p=>p.Id==g.Leader),g.Number-1) is int start)
                Assign(g,g.Number-1,start,"Ausgangsstellung");
            else if (prior!=null && v.Tick-prior.Since<24*Second && front.Sectors[prior.Zone].Open &&
                g.Order?.Zone==prior.Zone && routes.EntryTicks(v,v.Own.First(p=>p.Id==g.Leader),prior.Zone) is int ticks)
                Assign(g,prior.Zone,ticks,prior.Reason);
        }
        // Give the most urgent sector the fastest available formation.
        // Penalise additional waves and changes of an existing destination.
        var excluded=new bool[7];
        while (candidates.Count>0)
        {
            int z=Enumerable.Range(0,7).Where(i=>!excluded[i])
                .OrderByDescending(i=>priority[i]-assigned[i]*60).FirstOrDefault(-1);
            if (z<0) break;
            Platoon? best=null;
            int score=int.MaxValue,travel=0;
            foreach (var g in candidates)
            {
                var leader=v.Own.First(p=>p.Id==g.Leader);
                if (routes.EntryTicks(v,leader,z) is not int eta) continue;
                int cost=eta+(g.Order?.Zone==z ? 0 : 20*Second);
                if (cost>=score) continue;
                (best,score,travel)=(g,cost,eta);
            }
            if (best==null) excluded[z]=true;
            else Assign(best,z,travel,reasons[z]);
        }
        int interval=difficulty switch { Difficulty.Leicht=>16,Difficulty.Normal=>10,_=>6 };
        return Last=new([..reports.Values.OrderBy(r=>r.Id)],[..avoid],assignments.ToImmutable(),
            v.Tick+interval*Second,Last.Idle+candidates.Count,rebuffs);
    }
}

public static partial class BattlePlanner
{
    private static void VerdunOrders(Battle game,BattleView view,Difficulty difficulty)
    {
        if (view.Options.Facilities || view.Options.Passages) view=PlanVillage(game,view,[]);
        var side=view.Side;
        var staff=game.PlanFor(side);
        if (view.Tick<staff.Last.Next) return;
        var front=view.FrontReport!;
        if (front.Dispatch is int waiting && !front.Sectors[waiting].Open)
        {
            if (front.Sectors[waiting].Alternative) game.SupportSector(side,waiting,true);
            else if (front.Sectors[waiting].ClosedUntil<=view.Tick) game.CancelRelief(side);
            front=game.Observe(side).FrontReport!;
        }
        if (!front.Line.Open && front.Line.Alternative)
            game.SupportSector(side,front.Focus,true);
        else if (!front.Line.Open && front.Line.ClosedUntil<=view.Tick &&
            front.Sectors.Take(4).FirstOrDefault(s=>s.Open) is Sector fallback)
            game.SupportSector(side,fallback.Zone,false);
        front=game.Observe(side).FrontReport!;
        if (front.Relief==null && front.Dispatch==null && view.VerdunStatus!.Reserves>0 &&
            view.Platoons.Length>2)
        {
            var tired=view.Platoons.FirstOrDefault(g=>g.Order is { Zone:>=0 } order &&
                front.Sectors[order.Zone].Open && view.Members(g.Number).Count() is 1 or 2);
            if (tired!=null) game.Relieve(side,tired.Order!.Zone,tired.Number);
        }
        view=game.Observe(side);
        var plan=staff.Evaluate(view,difficulty);
        foreach (var order in plan.Orders)
        {
            var group=view.Platoons.First(g=>g.Identity==order.Identity);
            if (group.Order?.Zone!=order.Zone)
                game.DirectPlatoon(side,group.Number,Mission.Capture,zone:order.Zone);
        }
        foreach (var unit in view.Own.Where(p=>p.Kind.Captures() && p.PlatoonNumber==null && p.Assignment==null && !p.HasHouseOrder))
        {
            int z=Enumerable.Range(0,7).Where(i=>view.Control[i]!=side)
                .OrderBy(i=>unit.Cell.Distance(view.Map.Zones[i].Cell)).FirstOrDefault(-1);
            if (z>=0) game.Order(side,[unit.Id],OrderKind.Capture,z);
        }
        foreach (var battery in view.Batteries)
            if (battery.Fire==null && game.HasArtilleryTarget(view,battery.Guns))
                game.Order(side,battery.Guns.Select(p=>p.Id),OrderKind.Attack);
    }
}
