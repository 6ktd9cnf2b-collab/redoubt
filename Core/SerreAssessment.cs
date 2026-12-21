using System.Collections.Immutable;

namespace Redoubt;

// Pressure describes the observed attack. Need also accounts for our local
// support and who holds the trench. Neither value issues an order.
internal readonly record struct SerreSection(int Zone, Side? Owner, CaptureState Capture,
    int Available, int Support, int Visible, int Approaching, int Remembered, int Pressure, int Need)
{
    internal SerreDirection? From { get; init; }
}

internal sealed record SerreAssessment(int Tick, ImmutableArray<SerreSection> Sections)
{
    // Keep A, B, C order on exact ties. Ownership alone is not a sighting.
    internal int? Focus => Sections.MaxBy(s=>(s.Pressure,s.Need)) is { Pressure:>0 } section
        ? section.Zone : null;
}

internal sealed class SerreObserver
{
    // Two planning intervals even on Leicht. Distances use the nearest
    // trench tile, not the midpoint of the seven-tile objective.
    internal const int Lifetime = 8*Battle.TicksPerSecond;
    private const int Radius = 2*Platoon.Radius;
    private const int OnSite = 2*(Radius+1);
    private readonly record struct Sighting(Cell Cell, int Tick, int Zone, int Approach, int Weight,
        SerreDirection From);
    private readonly Dictionary<int,Sighting> sightings = [];
    internal SerreAssessment? Last { get; private set; }

    internal void Observe(BattleView view)
    {
        int tick=view.Tick;
        if (Last?.Tick==tick) return;
        var zones=view.Map.Zones;
        static int Distance(Cell at,Zone zone)
        {
            if (zone.Section.IsEmpty) return Math.Max(0,at.Distance(zone.Cell)-1);
            int best=int.MaxValue;
            foreach (var cell in zone.Section) best=Math.Min(best,at.Distance(cell));
            return best;
        }
        (int Zone,int Distance) Nearest(Cell at)
        {
            int best=0, distance=Distance(at,zones[0]);
            for (int i=1;i<zones.Count;i++)
            {
                int next=Distance(at,zones[i]);
                if (next<distance) (best,distance)=(i,next);
            }
            return (best,distance);
        }

        foreach (var (id,report) in sightings)
            if (tick-report.Tick>=Lifetime) sightings.Remove(id);
        foreach (var p in view.Contacts)
        {
            if (!p.Kind.Captures() || !p.Ready(tick)) continue;
            var (zone,distance)=Nearest(p.Cell);
            // A gap in observation breaks the movement estimate. A new
            // sighting always replaces the old one, even outside the radius.
            int approach=sightings.TryGetValue(p.Id,out var prior) && prior.Tick==Last?.Tick
                ? Math.Sign(Distance(prior.Cell,zones[zone])-distance) : 0;
            int weight=Math.Max(0,Radius+1-distance)*(2+approach);
            var origin=approach>0 ? prior.Cell : p.Cell;
            sightings[p.Id]=new(p.Cell,tick,zone,approach,weight,Direction(origin,zones[zone].Cell));
        }

        var sections=new SerreSection[zones.Count];
        foreach (var p in view.Own)
        {
            if (!p.Kind.Captures() || !p.Ready(tick) || p.Underground(tick)) continue;
            var (zone,distance)=Nearest(p.Cell);
            if (distance>Radius || distance>0 && (!p.CanFollowPlatoon || p.Response!=null)) continue;
            var s=sections[zone];
            sections[zone]=s with { Available=s.Available+1, Support=s.Support+OnSite-2*distance };
        }
        // Prefer a closing contact, then the strongest observation. Ties
        // are independent of dictionary insertion and hidden contacts.
        var bearings=new (bool Closing,int Weight,int Direction)[zones.Count];
        foreach (var report in sightings.Values)
        {
            if (report.Weight==0) continue;
            int age=tick-report.Tick;
            var s=sections[report.Zone];
            var rank=(report.Approach>0,report.Weight,-(int)report.From);
            if (age==0 && rank.CompareTo(bearings[report.Zone])>0)
            {
                bearings[report.Zone]=rank;
                s=s with { From=report.From };
            }
            sections[report.Zone]=s with
            {
                Visible=s.Visible+(age==0 ? 1 : 0),
                Approaching=s.Approaching+(age==0 && report.Approach>0 ? 1 : 0),
                Remembered=s.Remembered+(age>0 ? 1 : 0),
                Pressure=s.Pressure+(report.Weight*(Lifetime-age)+Lifetime-1)/Lifetime
            };
        }
        for (int i=0;i<sections.Length;i++)
        {
            var s=sections[i];
            var owner=view.Control[i];
            var capture=view.Captures[i];
            int progress=OnSite*capture.Ticks/Battle.CaptureTicks;
            int pressure=s.Pressure+(capture.Contested ? OnSite/2 :
                capture.Claimant==view.Side.Other() ? OnSite/2+progress : 0);
            int need=pressure-s.Support+(owner==view.Side.Other() ? OnSite : 0)
                -(capture.Claimant==view.Side ? progress : 0);
            sections[i]=s with { Zone=i, Owner=owner, Capture=capture, Pressure=pressure, Need=need };
        }
        Last=new(tick,[..sections]);
    }

    private static SerreDirection Direction(Cell origin,Cell centre)
    {
        int x=origin.X-centre.X, y=origin.Y-centre.Y;
        if (Math.Abs(y)>Math.Abs(x)) return y<0 ? SerreDirection.North : SerreDirection.South;
        return x<0 ? SerreDirection.West : SerreDirection.East;
    }
}

public sealed partial class CampaignRun
{
    private readonly SerrePlanner?[] planners=new SerrePlanner?[2];
    internal SerreAssessment? SerreReport(Side side) => planners[(int)side]?.Observer.Last;
    internal Action<SerreOrder>? RecordSerreOrder { get; set; }

    internal IReadOnlyList<SerreOrder> PlanSerre(BattleView view,Difficulty difficulty)
    {
        var planner=planners[(int)view.Side]??=new();
        return planner.Orders(view,difficulty,Held,Mission.Limit*Battle.TicksPerSecond-view.Tick);
    }
}
