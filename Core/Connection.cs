using System.Collections.Immutable;

namespace Redoubt;

public sealed record PositionReport(int Observed,int Received,int Troops);
public sealed record TrenchWork(int Crew,ImmutableArray<Cell> Sites,bool Repair) : Assignment(OrderKind.Hold)
{
    public int Seconds => Repair ? 6 : 12;
    public int Cost => Repair ? 10 : 30;
    public string Action => Repair ? "Reparieren" : "Ausheben";
}

// Only the player's own line is part of their snapshot. Reports in transit
// stay in Battle until the runner reaches the receiving post.
public sealed record SupplyLine(Side Side)
{
    public static readonly Cell Front=new(41,19);
    public static Cell Rear(Side side,Cell? front=null) => Route(side,front).First();
    public static IEnumerable<Cell> Route(Side side,Cell? front=null)
    {
        var b=front ?? Front;
        for (int i=6;i>=0;i--) yield return new(b.X+(side==Side.Blue ? -i : i),b.Y);
    }

    public const int ExtraSeconds=10;
    public bool Built { get; internal init; }
    public bool Open { get; internal init; }
    internal int? ReroutedAt { get; init; }
    public bool Detour => ReroutedAt!=null;
    public int Due { get; internal init; } = Battle.DeliveryTicks;
    public int? Arrival => Open ? Due : ReroutedAt is int start ?
        Math.Max(Due,start)+ExtraSeconds*Battle.TicksPerSecond : null;
    public TrenchWork? Work { get; internal init; }
    public int Finish { get; internal init; }
    public PositionReport? Report { get; internal init; }
    public bool MessageOnWay { get; internal init; }
    public string State => Open ? "frei" : Detour ? "Umleitung" : Built ? "unterbrochen" : "Lücke";

    // The preview uses public earthworks and friendly crews only. Recheck
    // the same sites and the price on confirmation, even while time passes.
    public static TrenchWork? Preview(BattleView view)
    {
        if (view.Connection is not { Open:false, Work:null } line) return null;
        var gaps=Route(view.Side,view.Map.Zones[1].Cell).Where(view.Breaches.Contains).ToArray();
        return view.Own.Where(p=>p.PioneerActive(view.Tick) && p.Response==null && p.PlatoonNumber==null &&
                p.Target==null && p.RepairOrder==null && p.Assignment is null or { Kind:OrderKind.Hold })
            .Select(p=>new TrenchWork(p.Id,[..gaps.Where(c=>c.Within(p.Cell,Battle.PioneerRadius))],line.Built))
            .Where(w=>w.Sites.Length>0).OrderByDescending(w=>w.Sites.Length).ThenBy(w=>w.Crew).FirstOrDefault();
    }

    public static Cell[]? Bypass(BattleView view)
    {
        if (view.Connection==null) return null;
        var b=view.Map.Zones[1].Cell;
        var rear=Rear(view.Side,b);
        var occupied=view.Own.Where(p=>!p.Kind.Mobile()).OccupiedCells();
        return view.Board.Route(rear,b,occupied,view.Breaches,allowed:c=>c.Y<b.Y || c==b);
    }
}

public sealed partial class Battle
{
    private SupplyLine[]? connections;
    private PositionReport?[] couriers=[];

    public static Battle ConnectionDrill(int seed=1916,Scenario? terrain=null)
    {
        var map=terrain ?? Somme.SerreConnection;
        var front=map.Zones[1].Cell;
        var game=new Battle(map,seed,BattleRules.FreePractice with { UnlimitedSupply=false },
            map.Starts.Where(s=>s.Kind==Kind.HQ))
            { connections=[new(Side.Blue),new(Side.Gold)], couriers=new PositionReport?[2] };
        foreach (var side in Enum.GetValues<Side>())
        {
            var route=SupplyLine.Route(side,front).ToArray();
            game.breaches.UnionWith(route[2..5]);
            game.Add(side,Kind.Infantry,route[0],0);
            game.Add(side,Kind.Pioneer,game.ExerciseSite(route[3] with { Y=front.Y-1 }),0);
            game.Add(side,Kind.Field,game.ExerciseSite(new(front.X+(side==Side.Blue ? -10 : 10),front.Y-1),
                c=>!map.RoughGround.Contains(c)),0);
            game.FormStartingPlatoon(side);
        }
        return game;
    }

    public string? Dig(Side side,TrenchWork plan)
    {
        if (Paused || Finished || connections==null) return "Keine laufende Verbindungsübung";
        var work=SupplyLine.Preview(Observe(side));
        if (work==null || work.Crew!=plan.Crew || work.Repair!=plan.Repair || !work.Sites.SequenceEqual(plan.Sites))
            return "Baustelle geändert. Anschlüsse erneut prüfen.";
        int i=(int)side;
        if (supply[i]<work.Cost) return "Zu wenig Nachschub";
        if (ApplyCommand(side,[work.Crew],null,halt:true) is string error) return error;
        supply[i]-=work.Cost;
        pieces[work.Crew]=pieces[work.Crew] with { Assignment=work };
        connections[i]=connections[i] with { Work=work, Finish=Tick+work.Seconds*TicksPerSecond };
        return null;
    }

    public string? Reroute(Side side)
    {
        if (Paused || Finished || connections?[(int)side] is not { Open:false, Detour:false } line ||
            SupplyLine.Bypass(Observe(side))==null) return "Keine Umleitung möglich";
        connections[(int)side]=line with { ReroutedAt=Tick };
        return null;
    }

    public string? InterruptLine(Side side)
    {
        if (Paused || Finished || connections?[(int)side] is not { Open:true } line ||
            !BreakTrench(SupplyLine.Route(side,Map.Zones[1].Cell).ElementAt(3))) return "Zuerst die Verbindung öffnen";
        connections[(int)side]=line with { Open=false };
        return null;
    }

    private void UpdateConnections()
    {
        if (connections==null) return;
        for (int i=0;i<connections.Length;i++)
        {
            var line=connections[i];
            if (line.Work is {} work)
            {
                if (!pieces.TryGetValue(work.Crew,out var crew) || crew.Assignment!=work)
                    line=line with { Work=null }; // Replacement orders always win.
                else if (Tick>=line.Finish)
                {
                    breaches.ExceptWith(work.Sites);
                    pieces[crew.Id]=crew with { Assignment=null, Halted=false };
                    line=line with { Work=null };
                }
            }
            bool open=!SupplyLine.Route(line.Side,Map.Zones[1].Cell).Any(breaches.Contains);
            if (open!=line.Open) line=line with { Open=open, Built=line.Built || open, ReroutedAt=null };
            if (Tick%(15*TicksPerSecond)==0)
            {
                int count=pieces.Values.Count(p=>p.Side==line.Side && p.Kind.GroundTroop() && Map.Zones[1].Contains(p.Cell));
                couriers[i]=new(Tick,Tick+(open ? 0 : 8*TicksPerSecond),count);
                line=line with { MessageOnWay=true };
            }
            if (couriers[i] is {} message && Tick>=message.Received)
            {
                line=line with { Report=message, MessageOnWay=false };
                couriers[i]=null;
            }
            connections[i]=line;
        }
    }
}
