using System.Collections.Immutable;

namespace Redoubt;

public enum BridgeAction { Open, Close, Prepare, Detonate, Repair, Disarm }

public readonly record struct BridgeState(bool Open,bool Destroyed=false,Side? Charge=null,
    BridgeAction? Work=null,int Remaining=0)
{
    public bool Prepared => Charge!=null;
    internal int? ClosedAt { get; init; }
    public float OpenFraction { get; init; } = Open ? 1 : 0;
    public bool Waiting => Work!=null && Remaining==0;
    public float Progress => Work is {} job ? 1f-Remaining/(float)BridgeWork.Duration(job) : 0;
    public string Status => Destroyed ? "Zerstört" : Open ? "Offen" : "Gesperrt";

    // The railway span is fixed. Keeping one route usable prevents an
    // irrecoverable stalemate when the last engineers have fallen.
    public static string? Error(IReadOnlyList<BridgeState> spans,int index,Side side,BridgeAction action)
    {
        if ((uint)index>=spans.Count || !Enum.IsDefined(action)) return "Unbekannter Übergang";
        var span=spans[index];
        if (span.Destroyed) return action==BridgeAction.Repair ? null : "Erst die Brücke reparieren";
        if (index==1 && action is BridgeAction.Close or BridgeAction.Open) return "Die Bahnbrücke ist fest";
        if (action==BridgeAction.Close && !span.Open) return "Bereits gesperrt";
        if (action==BridgeAction.Open && span.Open) return "Bereits geöffnet";
        if (action==BridgeAction.Repair) return "Die Brücke ist intakt";
        if (action==BridgeAction.Prepare && span.Prepared) return "Ladung liegt bereits";
        if (action==BridgeAction.Detonate && span.Charge!=side) return "Erst eigene Ladung anbringen";
        if (action==BridgeAction.Disarm && !span.Prepared) return "Keine Ladung";
        if (action is BridgeAction.Close or BridgeAction.Detonate && span.Open &&
            spans.Count(s=>s.Open)==1) return "Der letzte Übergang muss offen bleiben";
        return null;
    }
}

public sealed record BridgeWork(int Index,BridgeAction Action,Cell Workplace,int Crew,int? Started=null)
    : Assignment(OrderKind.Advance)
{
    public static int Duration(BridgeAction action) => Battle.TicksPerSecond*(action switch
    {
        BridgeAction.Open or BridgeAction.Close=>4, BridgeAction.Prepare=>6,
        BridgeAction.Detonate=>2, BridgeAction.Disarm=>3, BridgeAction.Repair=>10,
        _=>throw new ArgumentOutOfRangeException(nameof(action))
    });
    public static string Label(BridgeAction action) => action switch
    {
        BridgeAction.Open=>"Öffnen", BridgeAction.Close=>"Sperren", BridgeAction.Prepare=>"Ladung legen",
        BridgeAction.Detonate=>"Sprengen", BridgeAction.Disarm=>"Entschärfen", BridgeAction.Repair=>"Reparieren",
        _=>throw new ArgumentOutOfRangeException(nameof(action))
    };
}

public partial record BattleView
{
    public IReadOnlyList<BridgeState> Bridges { get; init; }=[];
    public float Mist { get; init; }
    public int MonsArrivals { get; init; }
}

public sealed partial class Battle
{
    private ImmutableArray<BridgeState> crossings=[];
    public IReadOnlyList<BridgeState> Bridges => VisibleBridges(null);
    public float Mist => !Map.IsNimy || Campaign?.Mission.Id==Chapter.MonsRetreat ? 0 :
        Math.Max(0,1-Tick/(60f*TicksPerSecond)-(Campaign?.Mission.Id==Chapter.Bridgehead ? .5f : 0));

    private void AdjustMist()
    {
        int limit=Mist>2f/3 ? 3 : Mist>1f/3 ? 4 : Mist>0 ? 5 : 6;
        foreach (var p in pieces.Values)
        {
            int sight=Math.Min(Map.Info(p.Kind).Sight,limit);
            if (p.Stats.Sight!=sight)
                pieces[p.Id]=p with { Stats=p.Stats with { Sight=sight }, InFog=limit==3 };
        }
    }

    private void OpenRoadBridge()
    {
        crossings=crossings.SetItem(2,new(true));
        RefreshBoard();
    }

    // Only physical changes to the crossing are public. A hidden engineer
    // approaching the machinery must not appear through an enemy progress bar.
    private IReadOnlyList<BridgeState> VisibleBridges(Side? observer)
    {
        if (!Map.IsNimy) return [];
        var result=crossings;
        // A charge on one bank must not hide a turn started from the other.
        // The deck has one position, but each side tracks its own job.
        Span<float> opening=stackalloc float[3];
        opening.Clear();
        foreach (var p in pieces.Values)
        {
            if (p.Assignment is not BridgeWork { Started:int start } job ||
                observer!=null && p.Side!=observer && job.Action is not (BridgeAction.Open or BridgeAction.Close)) continue;
            int left=Math.Max(0,BridgeWork.Duration(job.Action)+start-Tick);
            var span=result[job.Index];
            var active=span with { Work=job.Action, Remaining=left };
            if (job.Action==BridgeAction.Open)
                opening[job.Index]=Math.Max(opening[job.Index],active.Progress);
            if (span.Work==null || p.Side==observer || observer==null && left<span.Remaining)
                result=result.SetItem(job.Index,active);
        }
        for (int i=0;i<result.Length;i++)
        {
            var span=result[i];
            float raised=span.ClosedAt is int start ? Math.Max(0,1-(Tick-start)/(2f*TicksPerSecond)) : 0;
            float fraction=span.Open ? 1 : Math.Max(opening[i],raised);
            if (fraction!=span.OpenFraction) result=result.SetItem(i,span with { OpenFraction=fraction });
        }
        return result;
    }

    // Set out for the nearest reachable bank. Never reserve a cell on
    // the span itself, even if a pioneer starts on the bridge.
    public static BridgeWork? PreviewBridge(BattleView view,IReadOnlySet<int> selection,int index,BridgeAction action)
    {
        if (BridgeState.Error(view.Bridges,index,view.Side,action)!=null ||
            view.Own.Any(p=>p.Assignment is BridgeWork job && job.Index==index)) return null;
        int x=Nimy.Axis(index);
        var sites=new HashSet<Cell>();
        foreach (int dir in new[]{-1,1})
        for (int dx=-1;dx<=(index==0 ? 1 : 2);dx++)
        {
            sites.Add(new(x+dx,Nimy.CanalY+dir*3));
            if (dx==0 || dx==1 && index!=0) sites.Add(new(x+dx,Nimy.CanalY+dir*4));
        }
        sites.RemoveWhere(c=>!view.Board.Open(c));
        var taken=view.Own.Concat(view.Contacts).OccupiedCells();
        int best=int.MaxValue;
        BridgeWork? choice=null;
        foreach (var p in view.Own.Where(p=>selection.Contains(p.Id) && p.Kind==Kind.Pioneer &&
            p.Ready(view.Tick) && !p.Underground(view.Tick) && p.Passage==null).OrderBy(p=>p.Id))
        {
            var reserved=Reservations(view.Own,p);
            var goals=sites.Where(c=>p.Cell==c || !taken.Contains(c) && !reserved.Contains(c)).ToHashSet();
            var path=view.Board.NearestRoute(p.Cell,goals,TravelObstacles(view,p),view.Breaches,p.Garrisoned);
            if (path==null) continue;
            int ticks=ArrivalTicks(view,p,path);
            if (ticks>=best) continue;
            best=ticks;
            choice=new(index,action,path.Length>0 ? path[^1] : p.Cell,p.Id);
        }
        return choice;
    }

    public bool WorkBridge(Side side,int pioneerId,int index,BridgeAction action)
    {
        if (!Map.IsNimy || Paused || Finished || !pieces.TryGetValue(pioneerId,out var p) || p.Side!=side ||
            PreviewBridge(Observe(side),new HashSet<int>{pioneerId},index,action) is not {} work ||
            ApplyCommand(side,[pioneerId],null)!=null) return false;
        bool here=p.Cell==work.Workplace && p.MoveAt<=Tick;
        pieces[p.Id]=pieces[p.Id] with { Target=here ? null : work.Workplace,
            Assignment=here ? work with { Started=Tick } : work };
        return true;
    }

    private bool SpanOccupied(int index)
    {
        // Traffic can already have committed a unit to a step through a
        // friendly formation. Let the whole passage finish before closing.
        foreach (var p in pieces.Values)
            if (Nimy.Crossing(p.Cell)==index || p.Passage is {} transit &&
                (transit.Steps.Any(c=>Nimy.Crossing(c)==index) || transit.Corners.Any(c=>Nimy.Crossing(c)==index)))
                return true;
        return false;
    }

    private void UpdateBridges()
    {
        foreach (var p in pieces.Values.Where(p=>p.Assignment is BridgeWork)
            .OrderBy(p=>((BridgeWork)p.Assignment!).Started).ThenBy(p=>p.Id).ToArray())
        {
            var job=(BridgeWork)p.Assignment!;
            int i=job.Index;
            if (BridgeState.Error(crossings,i,p.Side,job.Action)==null)
            {
                if (p.Cell!=job.Workplace && job.Started==null && p.Target==job.Workplace) continue;
                if (p.Cell==job.Workplace && p.Response==null)
                {
                    if (job.Started==null)
                    {
                        if (p.MoveAt>Tick) continue;
                        pieces[p.Id]=p with { Target=null, Assignment=job with { Started=Tick } };
                        continue;
                    }
                    if (Tick-job.Started<BridgeWork.Duration(job.Action)) continue;
                    if (job.Action is BridgeAction.Close or BridgeAction.Detonate && SpanOccupied(i)) continue;
                    FinishBridge(p,job);
                }
            }
            queue.Remove(p.Id);
            pieces[p.Id]=pieces[p.Id] with { Target=null, Assignment=null, Waiting=false };
        }
    }

    private void FinishBridge(Piece crew,BridgeWork job)
    {
        int i=job.Index;
        var before=crossings[i];
        BridgeState next=job.Action switch
        {
            BridgeAction.Open=>before with { Open=true, ClosedAt=null, OpenFraction=1 },
            BridgeAction.Close=>before with { Open=false, ClosedAt=Tick, OpenFraction=0 },
            BridgeAction.Prepare=>before with { Charge=crew.Side },
            BridgeAction.Disarm=>before with { Charge=null },
            BridgeAction.Detonate=>new(false,true),
            BridgeAction.Repair=>new(true),
            _=>throw new InvalidOperationException()
        };
        crossings=crossings.SetItem(i,next);
        if (next.Destroyed)
        {
            var at=new Cell(Nimy.Axis(i),Nimy.CanalY);
            explosions.Add(Explosion.Create(at,crew.Cell,Kind.Field,Tick,++explosionId) with
                { Origin=crew.Side, Variant=visualRoll.Next(Explosion.Variants) });
        }
        if (before.Open!=next.Open) RefreshBoard();
    }
}
