using System.Collections.Immutable;

namespace Redoubt;

public sealed partial record Piece
{
    // Numbers are local to the owner. Zero is reserved for other unit types.
    public int BatteryNumber { get; init; }
}

public sealed record Battery(int Number, Kind Kind, Piece[] Guns, int Pending)
{
    public const int Limit=10;
    public static int Size(Kind kind) => kind switch
    {
        Kind.Light => 4, Kind.Field => 3, Kind.Heavy => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
    public static string Name(Kind kind) => kind switch
    {
        Kind.Light => "Leichte Batterie", Kind.Field => "Feldbatterie", Kind.Heavy => "Schwere Batterie",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
    public int Missing => Size(Kind)-Guns.Length-Pending;
    public string Strength => $"{Guns.Length}/{Size(Kind)}";
    public string Key => $"B{Number%10}";
    public FireOrder? Fire => Guns.Select(p=>p.Assignment).OfType<FireOrder>().FirstOrDefault();
    public string Task => Fire?.Label ?? (Guns.Any(p=>p.Assignment is GunMove) ? "Verlegen" : "Stellung halten");
}

public partial record BattleView
{
    public Battery[] Batteries => Own.Where(p=>p.BatteryNumber>0).GroupBy(p=>p.BatteryNumber)
        .OrderBy(g=>g.Key).Select(g=>new Battery(g.Key,g.First().Kind,g.OrderBy(p=>p.Id).ToArray(),
            Training.Values.SelectMany(line=>line.Batches).Where(b=>b.BatteryNumber==g.Key).Sum(b=>b.Count))).ToArray();

    // Expand once before toggling, even when a selection frame hit several models.
    public HashSet<int> CompleteBatteries(IEnumerable<int> ids)
    {
        var selected=ids.ToHashSet();
        var numbers=Own.Where(p=>p.BatteryNumber>0 && selected.Contains(p.Id)).Select(p=>p.BatteryNumber).ToHashSet();
        if (numbers.Count>0) selected.UnionWith(Own.Where(p=>numbers.Contains(p.BatteryNumber)).Select(p=>p.Id));
        return selected;
    }

    public bool GunReady(Piece gun) => gun.Ready(Tick) && !gun.InTransit(Tick) && !gun.Packed &&
        gun.Assignment is not GunMove && gun.NextShot<=Tick+1 && HasAmmunition(gun);
}

public sealed partial class Battle
{
    private IEnumerable<int> FreeBatteryNumbers(Side side)
    {
        var used=pieces.Values.Where(p=>p.Side==side).Select(p=>p.BatteryNumber).ToHashSet();
        used.UnionWith(training.Where(t=>pieces[t.Key].Side==side).SelectMany(t=>t.Value.Batches).Select(b=>b.BatteryNumber));
        return Enumerable.Range(1,Battery.Limit).Where(n=>!used.Contains(n));
    }

    // Keep the firepower of fixed deployments, including understrength batteries.
    private void OrganizeGuns()
    {
        foreach (var army in pieces.Values.Where(p=>p.Kind.Artillery()).GroupBy(p=>p.Side))
        {
            int number=0;
            foreach (var type in army.GroupBy(p=>p.Kind))
            foreach (var formation in type.Chunk(Battery.Size(type.Key)))
            {
                number++;
                foreach (var gun in formation) pieces[gun.Id]=gun with { BatteryNumber=number };
            }
        }
    }

    private string? TrainBatteries(Side side,int factory,Kind kind,int count)
    {
        if (count is <1 or >Battery.Limit) return "Ungültige Batterieanzahl";
        var numbers=FreeBatteryNumbers(side).Take(count).ToArray();
        if (numbers.Length<count) return $"Nur {numbers.Length} freie Batterienummern";
        foreach (int number in numbers)
            if (Enqueue(side,factory,new(kind,Battery.Size(kind)){BatteryNumber=number}) is string error) return error;
        return null;
    }

    internal string? RefillBattery(Side side,int number)
    {
        if (Map.IsVerdun) return FortReserves;
        if (Map.IsWinter || Map.IsJournal) return FixedRoster;
        var view=Observe(side);
        var battery=view.Batteries.FirstOrDefault(b=>b.Number==number);
        if (battery==null || battery.Missing<=0) return "Keine offene Stelle in der Batterie";
        var factory=view.Own.Where(p=>p.Kind==Kind.Factory && p.Ready(Tick))
            .MinBy(p=>(view.Training.GetValueOrDefault(p.Id)?.Count ?? 0,p.Cell.Distance(battery.Guns[0].Cell),p.Id));
        return factory==null ? "Fertige Waffenfabrik benötigt" :
            Enqueue(side,factory.Id,new(battery.Kind,battery.Missing){BatteryNumber=number});
    }

    // Compute the whole transfer without touching either formation. The simulation
    // repeats this check on confirmation, including in the remote player's turn.
    private sealed record BatteryTransfer(Battery Receiver,Dictionary<int,Cell> Stations)
    {
        public string Description => $"{Receiver.Key} · {Receiver.Guns.Length+Stations.Count}/{Battery.Size(Receiver.Kind)} · {Receiver.Task}";
    }

    private string? TransferPlan(Side side,IReadOnlySet<int> ids,out BatteryTransfer? plan)
    {
        plan=null;
        if (Paused || Finished) return "Erst die Partie fortsetzen";
        var view=Observe(side);
        var groups=view.Batteries.Where(b=>b.Guns.Any(p=>ids.Contains(p.Id)))
            .OrderByDescending(b=>b.Guns.Length).ThenBy(b=>b.Number).ToArray();
        if (groups.Length<2 || !ids.SetEquals(groups.SelectMany(b=>b.Guns).Select(p=>p.Id)))
            return "Mindestens zwei eigene Batterien vollständig wählen";
        var receiver=groups[0];
        if (groups.Any(b=>b.Kind!=receiver.Kind)) return "Nur gleichartige Batterien zusammenführen";
        if (groups.Skip(1).Any(b=>b.Pending>0)) return "Abgebende Batterie erwartet Ersatz";
        var incoming=groups.Skip(1).SelectMany(b=>b.Guns).ToArray();
        if (incoming.Length>receiver.Missing) return "Sollstärke einschließlich Ersatz überschritten";
        if (Rolling!=null && battery.Any(ids.Contains)) return "Zuerst die Feuerwalze beenden";
        var guide=receiver.Guns.FirstOrDefault(p=>p.Assignment is GunMove && p.Target!=null) ?? receiver.Guns[0];
        var goal=guide.Assignment is GunMove ? guide.Target ?? guide.Cell : guide.Cell;
        var occupied=GunObstacles(view);
        occupied.UnionWith(view.Own.Where(p=>p.Assignment is GunMove && p.Target!=null && !ids.Contains(p.Id))
            .Concat(receiver.Guns.Where(p=>p.Assignment is GunMove && p.Target!=null)).Select(p=>p.Target!.Value));
        var stations=new Dictionary<int,Cell>();
        foreach (var gun in incoming)
        {
            var lane=GunObstacles(view,gun);
            var station=Nearby(goal,2).Where(c=>GunGround(board,Map,shellCraters,c) &&
                    (!occupied.Contains(c) || c==gun.Cell))
                .OrderBy(c=>c.Distance(goal)).ThenBy(c=>gun.Cell.Distance(c))
                .Where(c=>c==gun.Cell || board.Route(gun.Cell,c,lane,allowed:GunPath(Map,gun))!=null)
                .Cast<Cell?>().FirstOrDefault();
            if (station==null) return "Kein freier Fahrweg zur Batterie";
            stations.Add(gun.Id,station.Value);
            occupied.Add(station.Value);
        }
        plan=new(receiver,stations);
        return null;
    }

    public string? PreviewBatteryMerge(Side side,IReadOnlySet<int> ids,out string preview)
    {
        var error=TransferPlan(side,ids,out var plan);
        preview=plan?.Description ?? "";
        return error;
    }

    internal string? MergeBatteries(Side side,IReadOnlySet<int> ids,out int[] donors)
    {
        donors=[];
        if (TransferPlan(side,ids,out var plan) is string error) return error;
        donors=plan!.Stations.Keys.ToArray();
        foreach (var (id,cell) in plan.Stations)
        {
            var gun=pieces[id];
            pieces[id]=gun with { BatteryNumber=plan.Receiver.Number,Target=cell,LastAim=null,
                Assignment=new GunMove(false,Joining:true) };
            if (gun.Cell==cell) ArriveAtBattery(pieces[id]);
        }
        return null;
    }

    private void ArriveAtBattery(Piece gun)
    {
        pieces[gun.Id]=gun=gun with { Target=null,Assignment=null };
        // A reinforcement joins an ongoing mission only after reaching its post.
        // Never repeat a finite salvo or fire at the donor's previous target.
        var order=pieces.Values.Where(p=>p.Side==gun.Side && p.BatteryNumber==gun.BatteryNumber)
            .Select(p=>p.Assignment).OfType<FireOrder>().FirstOrDefault();
        if (order==null || order.Mode==OrderKind.Salvo || order.Rolling) return;
        var targets=order.Requested.Where(c=>CanBombard(gun,Map,c)).ToImmutableArray();
        if (targets.Length==0) return;
        pieces[gun.Id]=gun with { Target=order.Mode==OrderKind.FireLine ? null : targets[0],
            Assignment=order with { Section=targets,Index=0 } };
        var posts=pieces.Values.Where(p=>p.Assignment is FireOrder f && f.Group==order.Group).ToArray();
        Schedule(posts,Tick+1);
    }
}

public sealed partial class Session
{
    internal string? MergeBatteries(int[] ids)
    {
        var error=Match.MergeBatteries(Player,ids.ToHashSet(),out var donors);
        if (error!=null) return error;
        ReplaceSteps(donors);
        // Keep the receiver's route even if its original crews fall on the way.
        var receivers=ids.Except(donors).ToHashSet();
        for (int i=0;i<followups.Count;i++)
        {
            var step=followups[i];
            if (step.Side==Player && step.Command.Ids.Any(receivers.Contains))
                followups[i]=step with { Command=step.Command with { Units=[..step.Command.Ids.Union(donors)] } };
        }
        return null;
    }
}
