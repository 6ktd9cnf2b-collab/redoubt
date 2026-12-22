namespace Redoubt;

public sealed record Attrition(int Reserves,int Losses,int NextWave,bool Access,string Reason);

public partial record BattleView
{
    public Attrition? VerdunStatus { get; init; }
}

public sealed partial class Battle
{
    internal const int WaveInterval=60*TicksPerSecond;
    public const int InitialReserves=900;
    internal const string FortReserves="Verstärkung kommt über die Forts";
    private readonly int[] replacements, due=[WaveInterval,WaveInterval], fallen=[0,0];
    private string decision="";

    private IEnumerable<int> Entrances(Side side)
    {
        if (side==Side.Blue)
        {
            if (control[Verdun.Souville]==side) yield return Verdun.Souville;
            yield break;
        }
        if (control[Verdun.Douaumont]==side) yield return Verdun.Douaumont;
        if (control[Verdun.Vaux]==side) yield return Verdun.Vaux;
    }

    private Attrition Status(Side side) =>
        new(replacements[(int)side],fallen[(int)side],due[(int)side],Entrances(side).Any(),decision);

    private void DeployVerdun()
    {
        for (int i=0;i<control.Length;i++)
            control[i]=i is Verdun.Douaumont or Verdun.Vaux ? Side.Gold : Side.Blue;
        foreach (var side in Enum.GetValues<Side>())
        {
            int sign=side==Side.Blue ? 1 : -1;
            for (int i=0;i<4;i++)
            {
                var spawn=Map.Zones[i].Cell with { Y=Map.Zones[i].Cell.Y+sign*7 };
                var sites=DeploymentSites(spawn,4).Take(6).ToArray();
                if (sites.Length!=6) throw new InvalidOperationException("Unvollständige Aufstellung");
                SendInfantry(side,sites);
            }
            var battery=side==Side.Blue ? new Cell(84,74) : new Cell(76,36);
            foreach (var cell in DeploymentSites(battery,3).Take(2))
                Add(side,Kind.Field,cell,0,batteryNumber:1);
        }
    }

    private IEnumerable<Cell> DeploymentSites(Cell center,int radius)
    {
        var occupied=pieces.Values.OccupiedCells();
        return Nearby(center,radius).Where(c=>board.Open(c) && !board.Trenches.Contains(c) &&
            !occupied.Contains(c) && !Map.Crater(c)).OrderBy(c=>c.Distance(center));
    }

    private void SendInfantry(Side side,Cell[] sites)
    {
        int first=nextId;
        foreach (var c in sites) Add(side,Kind.Infantry,c,Tick);
        // Keep replacements available even if the player split all ten formations.
        if (Observe(side).CanFormPlatoon && Enlist(side,Enumerable.Range(first,sites.Length)) is string error)
            throw new InvalidOperationException(error);
    }

    private bool Exhausted(Side side)
    {
        int index=(int)side;
        int strength=pieces.Values.Count(p=>p.Side==side && p.Kind.Captures());
        if (replacements[index]==0 || !Entrances(side).Any()) return strength==0;
        if (strength>=48 || strength>0 && Tick<due[index]) return false;
        int count=Math.Min(6,Math.Min(replacements[index],48-strength));
        var sites=Entrances(side).SelectMany(i=>DeploymentSites(Map.Zones[i].Cell,4))
            .Take(count).ToArray();
        if (sites.Length==0) return false;
        SendInfantry(side,sites);
        replacements[index]-=sites.Length;
        due[index]=Tick+WaveInterval;
        return false;
    }

    private void AttritionStep()
    {
        if (Tick==0) return;
        if (control[0] is Side owner && control.All(s=>s==owner))
        {
            Finished=true;
            winner=owner;
            decision="Alle sieben Schlüsselstellungen gehalten";
            return;
        }
        bool france=Exhausted(Side.Blue),germany=Exhausted(Side.Gold);
        if (!france && !germany) return;
        Finished=true;
        winner=france==germany ? null : france ? Side.Gold : Side.Blue;
        decision=winner==null ? "Beide Seiten ohne einsetzbare Infanterie" :
            (france ? "Frankreich" : "Deutsches Reich")+" ohne einsetzbare Infanterie";
    }
}

public static partial class BattlePlanner
{
    // A basic opponent for the first playable map. Only public ownership
    // and the side's own formations enter the choice of destination.
    private static void VerdunOrders(Battle game,BattleView view)
    {
        var targets=Enumerable.Range(0,view.Control.Length)
            .Where(i=>view.Control[i]!=view.Side).ToArray();
        if (targets.Length==0) return;
        var assigned=new int[view.Control.Length];
        // Guard each entrance with a nearby formation that can still fight.
        // On the first move contest the four forward positions immediately.
        var mobile=view.Platoons.ToList();
        if (view.Tick>=30*Battle.TicksPerSecond)
        {
            int[] rear=view.Side==Side.Blue ? [Verdun.Souville] : [Verdun.Douaumont,Verdun.Vaux];
            foreach (int i in rear.OrderByDescending(i=>view.Captures[i].Claimant==view.Side.Other())
                .ThenByDescending(i=>view.Control[i]==view.Side))
            {
                // Keep the last formation at the gate until relief arrives.
                // With no further wave it must remain free to counterattack.
                if (mobile.Count==0 || mobile.Count==1 &&
                    (view.VerdunStatus is not { Access:true,Reserves:>0 } || view.Control[i]!=view.Side)) break;
                var group=mobile.MinBy(g=>g.Rally.Distance(view.Map.Zones[i].Cell)-
                    3*view.Members(g.Number).Count())!;
                mobile.Remove(group);
                if (group.Order?.Zone!=i)
                    game.DirectPlatoon(view.Side,group.Number,Mission.Capture,zone:i);
            }
        }
        foreach (var group in mobile)
        {
            if (view.Tick<30*Battle.TicksPerSecond && group.Number is >=1 and <=4)
            {
                int i=group.Number-1;
                if (group.Order?.Zone!=i)
                    game.DirectPlatoon(view.Side,group.Number,Mission.Capture,zone:i);
                continue;
            }
            if (group.Order is { Task:Mission.Capture,Zone:>=0 } order && view.Control[order.Zone]!=view.Side)
            {
                assigned[order.Zone]++;
                continue;
            }
            int target=targets.MinBy(i=>group.Rally.Distance(view.Map.Zones[i].Cell)+assigned[i]*30);
            game.DirectPlatoon(view.Side,group.Number,Mission.Capture,zone:target);
            assigned[target]++;
        }
        foreach (var unit in view.Own.Where(p=>p.Kind.Captures() && p.PlatoonNumber==null && p.Assignment==null))
            game.Order(view.Side,[unit.Id],OrderKind.Capture,targets.MinBy(i=>unit.Cell.Distance(view.Map.Zones[i].Cell)));
        foreach (var battery in view.Batteries)
            if (battery.Fire==null && game.HasArtilleryTarget(view,battery.Guns))
                game.Order(view.Side,battery.Guns.Select(p=>p.Id),OrderKind.Attack);
    }
}
