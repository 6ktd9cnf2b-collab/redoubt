namespace Redoubt;

// A campaign ledger for the player's original formation. Ownership changes
// are public. Never read a contact, an enemy roster or a planner report.
public sealed class SerreProgress
{
    private readonly Side player;
    private readonly Dictionary<int,int> starting;
    private readonly HashSet<int> recruits=[];
    public int InitialCount => starting.Count;
    public int Recruited => recruits.Count;
    public Side? Owner { get; private set; }
    public int? ChangedAt { get; private set; }
    public int Longest { get; private set; }

    internal SerreProgress(Side player,IEnumerable<Piece> units)
    {
        this.player=player;
        starting=units.Where(p=>p.Side==player && p.Kind.GroundTroop())
            .ToDictionary(p=>p.Id,p=>p.PlatoonNumber!.Value);
    }

    internal void Arrived(Side side,int id)
    {
        if (side==player) recruits.Add(id);
    }

    internal void Update(int tick,Side? owner,int held)
    {
        if (owner!=Owner)
        {
            Owner=owner;
            ChangedAt=tick;
        }
        Longest=Math.Max(Longest,held);
    }

    public (int Lost,int LostRecruits,int WorstPlatoon,int WorstLoss) Losses(BattleView view)
    {
        if (view.Side!=player) throw new ArgumentException("Eigene Sicht erforderlich",nameof(view));
        var alive=view.Own.Select(p=>p.Id).ToHashSet();
        var losses=starting.Where(entry=>!alive.Contains(entry.Key)).Select(entry=>entry.Value).ToArray();
        var worst=losses.GroupBy(number=>number).OrderByDescending(group=>group.Count())
            .ThenBy(group=>group.Key).FirstOrDefault();
        return (losses.Length,recruits.Count(id=>!alive.Contains(id)),worst?.Key ?? 0,worst?.Count() ?? 0);
    }
}
