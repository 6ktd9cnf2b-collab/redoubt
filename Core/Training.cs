using System.Collections.Immutable;

namespace Redoubt;

// Replacements leave first. Only the tail expands the platoon's roster
// and releases those new slots on cancellation or loss of the school.
public readonly record struct Batch(Kind Kind, int Count, int? PlatoonNumber = null, int NewSlots = 0)
{
    // Plans belong to a single officer, never to the building or the saved preset.
    public PlatoonPlan? Plan { get; init; }
    public bool CanPlan => Kind==Kind.Officer && PlatoonNumber==null;
    internal bool FreeSupport => PlatoonNumber==null && Kind is Kind.Pioneer or Kind.Medic;
    internal Batch Tail => this with { Count=Count-1, NewSlots=Math.Min(NewSlots,Count-1) };
}
public sealed record TrainingLine(ImmutableArray<Batch> Batches, int? ReadyAt = null)
{
    public int Count => Batches.Sum(b => b.Count);
    internal long Reserved => Batches.Sum(b=>(long)b.Count+(b.Plan?.Roster.Length ?? 0));
    internal int PlannedOfficers => Batches.Count(b=>b.Plan!=null);
    public Kind Current => Batches[0].Kind;

    // Keep the platoon's turn even while a free specialist is being trained
    // or the next squad is waiting for supply.
    internal int? ActivePlatoon { get; init; }

    internal TrainingLine Remaining(ImmutableArray<Batch> batches,bool restart) => new(batches,restart ? null : ReadyAt)
    {
        ActivePlatoon=ActivePlatoon is int number && batches.Any(b=>b.PlatoonNumber==number) ? number : null
    };

    internal TrainingLine Start(int readyAt)
    {
        var line=this with { ReadyAt=readyAt };
        if (Batches[0].PlatoonNumber is not int number || number==ActivePlatoon) return line;
        // Individual orders for several officers can arrive interleaved.
        // When one starts, gather its pending squads in their original order.
        return line with { ActivePlatoon=number, Batches=[..Batches.OrderBy(b=>b.PlatoonNumber!=number)] };
    }

    private enum Priority { FreeSupport, Active, Replacement, Regular }

    private Priority Rank(Batch batch) => batch.FreeSupport ? Priority.FreeSupport :
        batch.PlatoonNumber==null ? Priority.Regular :
        batch.PlatoonNumber==ActivePlatoon ? Priority.Active :
        batch.NewSlots<batch.Count ? Priority.Replacement : Priority.Regular;

    internal TrainingLine Insert(Batch job)
    {
        var priority=Rank(job);
        bool Before(Batch other) => priority<Rank(other) ||
            job is { Kind:Kind.Officer, PlatoonNumber:int n } && other.PlatoonNumber==n;

        var batches=Batches;
        int index=0;
        if (ReadyAt!=null)
        {
            // Only the first unit has been paid for. A priority order may
            // interrupt a series, but never this unit or its deadline.
            var first=batches[0];
            if (first.Count>1 && Before(first))
                batches=batches.SetItem(0,first with { Count=1, NewSlots=first.Count==first.NewSlots ? 1 : 0 })
                    .Insert(1,first.Tail);
            index=1;
        }
        while (index<batches.Length && !Before(batches[index])) index++;
        if (index>0 && batches[index-1] is { Plan:null } previous && job.Plan==null &&
            previous.Kind==job.Kind && previous.PlatoonNumber==job.PlatoonNumber)
            batches=batches.SetItem(index-1,job with
                { Count=previous.Count+job.Count, NewSlots=previous.NewSlots+job.NewSlots });
        else
            batches=batches.Insert(index,job);
        return this with { Batches=batches };
    }
}

public sealed partial class Battle
{
    // One immutable queue per building. Existing observations do not change
    // when the next squad completes or the player cancels a batch.
    private readonly Dictionary<int,TrainingLine> training = [];

    public const string NeedsPlatoon = "Diesen Trupp bei einem Offizier oder mit einer Zugvorlage bestellen";

    public string? Train(Side side, int building, Kind kind, int count = 1)
        => Map.IsWinter ? FixedRoster : Enqueue(side,building,new(kind,count));

    // School (or the officer's plan) has reserved room for the whole order.
    private void QueuePlatoon(Piece post,int number,Batch[] jobs,bool continuing=false)
    {
        var line=training.GetValueOrDefault(post.Id) ?? new TrainingLine([]);
        if (continuing) line=line with { ActivePlatoon=number };
        foreach (var job in jobs) line=line.Insert(job with { PlatoonNumber=number });
        training[post.Id]=line;
        if (!continuing) StartNext(post);
    }

    private string? Enqueue(Side side, int building, Batch job)
    {
        var (kind,count,number,_) = job;
        if (Paused || Finished)
            return "Partie angehalten";
        if (!kind.Trained() && !kind.Artillery() || count < 1)
            return "Ungültiger Ausbildungsauftrag";
        if (kind.PlatoonOnly() && number==null)
            return NeedsPlatoon;
        if (!pieces.TryGetValue(building,out var post) || post.Side != side ||
            post.Kind != (kind.Artillery() ? Kind.Factory : Kind.Barracks) || !post.Ready(Tick))
            return kind.Artillery() ? "Fertige eigene Waffenfabrik wählen" : "Fertige eigene Kaserne wählen";
        var line = training.GetValueOrDefault(building) ?? new TrainingLine([]);
        if (line.Reserved+count+(job.Plan?.Roster.Length ?? 0)>int.MaxValue)
            return "Warteschlange zu lang";
        training[building]=line.Insert(job);
        StartNext(post);
        return null;
    }

    public bool CancelTraining(Side side, int building, int index, bool wholeBatch)
    {
        if (Paused || Finished || !training.TryGetValue(building,out var line) ||
            pieces[building].Side != side || index < 0 || index >= line.Batches.Length)
            return false;
        var post = pieces[building];
        var batch = line.Batches[index];
        bool remove = wholeBatch || batch.Count == 1;
        if (remove && index==0) RefundTraining(side,line);
        int release = remove ? batch.NewSlots : Math.Min(1,batch.NewSlots);
        var remaining = remove ? line.Batches.RemoveAt(index) :
            line.Batches.SetItem(index,batch with { Count=batch.Count-1, NewSlots=batch.NewSlots-release });
        if (remaining.IsEmpty)
            training.Remove(building);
        else
        {
            training[building]=line.Remaining(remaining,remove && index==0);
            StartNext(post);
        }
        // Releasing the last slot can disband the platoon. It must not
        // find the same order in the queue and refund it twice.
        ReleaseSlots(side,batch,release);
        return true;
    }

    private void RefundTraining(Side side,TrainingLine line)
    {
        if (!Rules.UnlimitedSupply && line.ReadyAt!=null)
            supply[(int)side]=Math.Min(9999,supply[(int)side]+line.Current.Info().Cost/2);
    }

    private void ReleaseSlots(Side side, Batch batch, int count)
    {
        if (count==0 || batch.PlatoonNumber is not int number ||
            !platoons[(int)side].TryGetValue(number,out var group)) return;
        var slots = group.Strength.RemoveRange(Enumerable.Repeat(batch.Kind,count));
        if (slots.IsEmpty) Disband(side,number);
        else platoons[(int)side][number] = group with { Strength=slots };
    }

    private void RemoveTraining(Piece building)
    {
        if (training.Remove(building.Id,out var line))
            foreach (var batch in line.Batches)
                ReleaseSlots(building.Side,batch,batch.NewSlots);
    }

    private void StartNext(Piece post)
    {
        var line = training[post.Id];
        var stats = line.Current.Info();
        int owner = (int)post.Side;
        if (line.ReadyAt != null || !Rules.UnlimitedSupply && supply[owner] < stats.Cost)
            return;
        if (!Rules.UnlimitedSupply)
            supply[owner] -= stats.Cost;
        training[post.Id]=line.Start(Tick+stats.BuildTicks);
    }

    private void UpdateTraining()
    {
        if (training.Count == 0)
            return;
        foreach (int id in training.Keys.Order().ToArray())
        {
            var post = pieces[id];
            var line = training[id];
            if (line.ReadyAt == null)
            {
                StartNext(post);
                continue;
            }
            int recruit = nextId;
            if (line.ReadyAt > Tick || !Deploy(post,line.Batches[0]))
                continue;
            var batch = line.Batches[0];
            var remaining = batch.Count == 1 ? line.Batches.RemoveAt(0) :
                line.Batches.SetItem(0,batch.Tail);
            if (remaining.IsEmpty)
                training.Remove(id);
            else
                training[id]=line.Remaining(remaining,true);
            // Release the officer's reservation, then insert his squads at
            // this school before the next officer can consume any supply.
            if (batch.Plan is PlatoonPlan plan && FormPlatoon(post.Side,recruit,plan,post)!=null &&
                defaults[(int)post.Side]>=Autonomy.Support)
                BeginPosting(pieces[recruit],post.Id);
            if (training.ContainsKey(id)) StartNext(post);
        }
    }

    private bool Deploy(Piece post, Batch job)
    {
        var kind = job.Kind;
        var occupied = pieces.Values.Where(p=>p.Kind!=Kind.Biplane).OccupiedCells();
        foreach (var unit in pieces.Values) unit.Passage?.Reserve(occupied);
        if (kind.Artillery())
            return DeployGun(post,kind,occupied);
        var home = post.Cell;
        Cell[] exits = [home with { Y=home.Y+1 },home with { X=home.X-1 },
            home with { X=home.X+1 },home with { Y=home.Y-1 }];
        // Keep the doorway rule even if the only available exit is a dead end.
        var doors = exits.Where(c=>board.Open(c) && !occupied.Contains(c)).ToArray();
        if (doors.Length==0)
            return false;
        var door = doors.FirstOrDefault(c=>board.PassingPlaces(c,occupied,breaches).Any(),doors[0]);
        int id = nextId;
        Add(post.Side,kind,door,Tick);
        if (kind.GroundTroop()) Campaign?.Serre?.Arrived(post.Side,id);
        var groups = platoons[(int)post.Side];
        if (job.PlatoonNumber is int number && groups.TryGetValue(number,out var group))
        {
            pieces[id] = Attach(pieces[id],number);
            if (kind==Kind.Officer)
                groups[number] = group with { Replacement=id };
        }
        else if (defaults[(int)post.Side]>=Autonomy.Support && job.Plan==null)
            BeginPosting(pieces[id],post.Id);
        return true;
    }
}
