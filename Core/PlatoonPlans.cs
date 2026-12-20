using System.Collections.Immutable;

namespace Redoubt;

// An empty roster means "officer only", optionally gathering free infantry once.
public sealed record PlatoonPlan(ImmutableArray<Kind> Roster, bool TakeFree=false)
{
    public static readonly ImmutableArray<Kind> Types =
        [Kind.Infantry,Kind.Sniper,Kind.Pioneer,Kind.Medic,Kind.Flame];
    public bool Valid => !Roster.IsDefault && Roster.Length<=Platoon.Limit &&
        Roster.All(k=>k.Trained() && k!=Kind.Officer);
}

public sealed record PlatoonQuote(ImmutableArray<Kind> Strength, int[] Volunteers, Batch[] Orders, int Nearby)
{
    public int Count => Orders.Sum(b=>b.Count);
    public int Cost => Orders.Sum(b=>b.Kind.Info().Cost*b.Count);
}

public partial record BattleView
{
    public bool CanFormPlatoon => Platoons.Length+Training.Values.Sum(t=>t.PlannedOfficers)<Platoon.PerSide;

    // At a barracks this is an estimate. Only the officer's actual position
    // and the unassigned squads at deployment decide who joins.
    public PlatoonQuote PreviewPlatoon(Piece source,PlatoonPlan plan)
    {
        var free=Own.Where(p=>p.Kind==Kind.Infantry && p.PlatoonNumber==null &&
            p.Ready(Tick) && p.CanFollowPlatoon && p.Response==null && !p.Garrisoned &&
            p.Cell.Within(source.Cell,Kind.Officer.Info().Sight))
            .OrderBy(p=>p.Cell.Distance(source.Cell)).ThenBy(p=>p.Id)
            .Where(p=>Battle.CanJoin(this,p,source)).ToArray();
        var orders=new List<Batch>();
        int room=plan.Roster.IsEmpty ? Platoon.Limit : plan.Roster.Count(k=>k==Kind.Infantry);
        int take=plan.TakeFree ? Math.Min(free.Length,room) : 0;
        var strength=plan.Roster.IsEmpty ? [..Enumerable.Repeat(Kind.Infantry,take)] : plan.Roster;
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
    public string? PlanOfficer(Side side,int building,PlatoonPlan plan,int? index=null)
    {
        if (Paused || Finished) return "Partie angehalten";
        if (!plan.Valid) return "Bis zu zwölf Trupps wählen";
        if (!pieces.TryGetValue(building,out var post) || post.Side!=side ||
            post.Kind!=Kind.Barracks || !post.Ready(Tick)) return "Fertige eigene Kaserne wählen";
        var line=training.GetValueOrDefault(building);
        if (index is int i && (line==null || i<0 || i>=line.Batches.Length || !line.Batches[i].CanPlan))
            return "Kein freier Offiziersauftrag";
        bool reserve=plan.TakeFree || !plan.Roster.IsEmpty;
        if (reserve && (index==null || line!.Batches[index.Value].Plan==null) && !Observe(side).CanFormPlatoon)
            return AllPlatoonsTaken;
        var job=new Batch(Kind.Officer,1) { Plan=reserve ? plan : null };
        if (index==null) return Enqueue(side,building,job);

        // Editing the next officer in a series never resets the deadline
        // or charges the supply cost a second time.
        int slot=index.Value;
        var batch=line!.Batches[slot];
        if (batch.Plan==job.Plan) return null;
        if (line.Reserved-(batch.Plan?.Roster.Length ?? 0)+plan.Roster.Length>int.MaxValue)
            return "Warteschlange zu lang";
        var batches=line.Batches.SetItem(slot,job);
        if (batch.Count>1) batches=batches.Insert(slot+1,batch with { Count=batch.Count-1 });
        training[building]=line with { Batches=batches };
        return null;
    }

    public string? FormPlatoon(Side side,int officerId,PlatoonPlan plan) => FormPlatoon(side,officerId,plan,null);

    private string? FormPlatoon(Side side,int officerId,PlatoonPlan plan,Piece? origin)
    {
        if (Paused || Finished) return "Partie angehalten";
        if (!plan.Valid) return "Bis zu zwölf Trupps wählen";
        if (!pieces.TryGetValue(officerId,out var officer) || officer.Side!=side ||
            officer.Kind!=Kind.Officer || officer.PlatoonNumber!=null || !officer.Ready(Tick))
            return "Freien Offizier wählen";
        if (GroupFor(officer) is not Platoon group) return AllPlatoonsTaken;
        var view=Observe(side);
        var quote=view.PreviewPlatoon(officer,plan);
        if (quote.Count+quote.Volunteers.Length==0)
            return "Keine freie Infanterie in Reichweite";
        var post=quote.Count==0 ? null : origin ?? School(view,officer.Cell,quote.Count);
        if (quote.Count>0 && post==null) return "Zuerst eine Kaserne bereitstellen";

        AssignOfficer(officer,group with { Strength=quote.Strength });
        foreach (int id in quote.Volunteers) pieces[id]=Attach(pieces[id],group.Number);
        if (post!=null) QueuePlatoon(post,group.Number,quote.Orders,origin!=null);
        return null;
    }
}
