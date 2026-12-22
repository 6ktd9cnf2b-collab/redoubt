using System.Collections.Immutable;

namespace Redoubt;

public sealed record PlatoonPlan(ImmutableArray<Kind> Roster, bool TakeFree=false)
{
    public static readonly ImmutableArray<Kind> Types =
        [Kind.Infantry,Kind.Sniper,Kind.Pioneer,Kind.Medic,Kind.Flame];
    public bool Valid => !Roster.IsDefaultOrEmpty && Roster.Length<=Platoon.Limit &&
        Roster.All(k=>k.Trained());
}

public sealed record PlatoonQuote(ImmutableArray<Kind> Strength, int[] Volunteers, Batch[] Orders, int Nearby)
{
    public int Count => Orders.Sum(b=>b.Count);
    public int Cost => Orders.Sum(b=>b.Kind.Info().Cost*b.Count);
}

public partial record BattleView
{
    internal int Forming { get; init; }
    public bool CanFormPlatoon => Platoons.Length+Forming+Training.Values.Sum(t=>t.PlannedPlatoons)<Platoon.PerSide;

    // Recheck reachable volunteers when the school finishes preparation.
    public PlatoonQuote PreviewPlatoon(Piece source,PlatoonPlan plan)
    {
        var free=Own.Where(p=>p.Kind==Kind.Infantry && p.PlatoonNumber==null &&
            p.Ready(Tick) && p.CanFollowPlatoon && p.Response==null && !p.Garrisoned &&
            p.Cell.Within(source.Cell,Platoon.Radius))
            .OrderBy(p=>p.Cell.Distance(source.Cell)).ThenBy(p=>p.Id)
            .Where(p=>Battle.CanJoin(this,p,source)).ToArray();
        var orders=new List<Batch>();
        int room=plan.Roster.Count(k=>k==Kind.Infantry);
        int take=plan.TakeFree ? Math.Min(free.Length,room) : 0;
        var strength=plan.Roster;
        foreach (var kind in PlatoonPlan.Types)
        {
            int count=strength.Count(k=>k==kind)-(kind==Kind.Infantry ? take : 0);
            if (count>0) orders.Add(new(kind,count,NewSlots:count));
        }
        return new(strength,[..free.Take(take).Select(p=>p.Id)],[..orders],free.Length);
    }
}

public sealed partial class Battle
{
    public string? PlanPlatoon(Side side,int building,PlatoonPlan plan,int? index=null)
    {
        if (Paused || Finished) return "Partie angehalten";
        if (!plan.Valid) return "Einen bis zwölf Trupps wählen";
        if (Map.IsVerdun) return FortReserves;
        if (Map.IsWinter) return FixedRoster;
        if (!pieces.TryGetValue(building,out var post) || post.Side!=side ||
            post.Kind!=Kind.Barracks || !post.Ready(Tick)) return "Fertige eigene Kaserne wählen";
        var line=training.GetValueOrDefault(building);
        if (index is int i && (line==null || i<0 || i>=line.Batches.Length || !line.Batches[i].CanPlan))
            return "Kein Zugplan";
        if (index==null && !Observe(side).CanFormPlatoon) return AllPlatoonsTaken;
        var job=new Batch(Kind.Barracks,1) { Plan=plan };
        if (index==null) return Enqueue(side,building,job);

        // Editing a plan never resets its deadline or charges twice.
        int slot=index.Value;
        var batch=line!.Batches[slot];
        if (batch.Plan==job.Plan) return null;
        if (line.Reserved-(batch.Plan?.Roster.Length ?? 0)+plan.Roster.Length>int.MaxValue)
            return "Warteschlange zu lang";
        var batches=line.Batches.SetItem(slot,job);
        training[building]=line with { Batches=batches };
        return null;
    }

    // Before the first squad deploys, the group only reserves a number.
    // It is not selectable and cannot receive orders yet.
    private void StartPlatoon(Piece post,PlatoonPlan plan)
    {
        var side=post.Side;
        int number=FreeNumber(side);
        var quote=Observe(side).PreviewPlatoon(post,plan);
        foreach (int id in quote.Volunteers) pieces[id]=Attach(pieces[id],number);
        var group=new Platoon(number,null,post.Cell,quote.Strength) { Identity=++nextPlatoonId };
        if (quote.Volunteers.Length>0)
        {
            group=WithAnchor(group,PlatoonMembers(side,number).ToArray());
            group=group with { Rally=pieces[group.Leader!.Value].Cell };
        }
        platoons[(int)side][number]=group;
        if (quote.Count>0) QueuePlatoon(post,number,quote.Orders,true);
    }

    internal static bool CanJoin(BattleView view,Piece from,Piece to)
    {
        var obstacles=FixedSites(view);
        obstacles.UnionWith(view.Contacts.Where(p=>!p.Kind.Mobile()).OccupiedCells());
        var threats=Threats(view);
        bool Clear(Cell c) => !threats.Any(t=>t.Threatens(c)) && !view.Incoming.Any(s=>s.Threatens(c));
        if (!Clear(from.Cell)) return false;
        return view.Board.Route(from.Cell,to.Cell,obstacles,view.Breaches,
            reach:to.Kind==Kind.Barracks ? 1 : 0,leaveHouse:from.Garrisoned,
            enterHouse:to.Garrisoned,allowed:Clear)!=null;
    }
}
