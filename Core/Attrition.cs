namespace Redoubt;

public sealed record ChangeOfControl(int Tick,int Zone,Side Owner);
public sealed record Attrition(int Reserves,int Losses,int NextWave,bool Access,string Reason,
    int Changes,System.Collections.Immutable.ImmutableArray<ChangeOfControl> Recent);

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
    private int changes;
    private System.Collections.Immutable.ImmutableArray<ChangeOfControl> recent=[];

    private void Taken(int zone,Side owner)
    {
        changes++;
        if (recent.Length==3) recent=recent.RemoveAt(0);
        recent=recent.Add(new(Tick,zone,owner));
    }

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
        new(replacements[(int)side],fallen[(int)side],WaveAt(side),Entrances(side).Any(),decision,changes,recent);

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
        UpdateFronts();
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

    private int WaveAt(Side side)
    {
        var front=fronts![(int)side];
        int delay=front.Dispatch is int zone ? front.Report.Sectors[zone].Delay :
            Entrances(side).Any(i=>DamageAt(i)!=Condition.Ruin) ? 0 : Extra;
        return due[(int)side]+delay;
    }

    public string? Relieve(Side side,int zone,int number)
    {
        if (fronts==null || Rules.SwitchSides || zone is <0 or >=7 || Paused || Finished) return "Keine Ablösung möglich";
        var front=fronts[(int)side];
        if (front.Dispatch!=null || front.Relief!=null) return "Ablösung schon unterwegs";
        if (replacements[(int)side]==0) return "Reserve erschöpft";
        var line=front.Report.Sectors[zone];
        if (!line.Open) return "Weg gesperrt";
        if (!platoons[(int)side].TryGetValue(number,out var group)) return "Zug fehlt";
        var home=Map.Zones[line.Route.Via[0]].Cell;
        if (DirectPlatoon(side,number,Mission.Position,home) is string error) return error;
        front.Dispatch=zone;
        front.Relief=group.Identity;
        front.Home=home;
        RefreshFront(side);
        return null;
    }

    public string? CancelRelief(Side side)
    {
        if (fronts==null || Paused || Finished) return "Keine laufende Ablösung";
        var front=fronts[(int)side];
        if (front.Dispatch==null && front.Relief==null) return "Keine laufende Ablösung";
        front.Dispatch=front.Relief=null;
        RefreshFront(side);
        return null;
    }

    private bool Exhausted(Side side)
    {
        int index=(int)side;
        int strength=pieces.Values.Count(p=>p.Side==side && p.Kind.Captures());
        if (replacements[index]==0 || !Entrances(side).Any()) return strength==0;
        var front=fronts![index];
        if (strength==0)
        {
            due[index]=Math.Min(due[index],Tick);
            front.Dispatch=null;
        }
        if (strength>=48 || Tick<WaveAt(side)) return false;
        int count=Math.Min(6,Math.Min(replacements[index],48-strength));
        var target=front.Dispatch is int z ? front.Report.Sectors[z] : null;
        if (target is { Open:false }) return false;
        IEnumerable<int> gates=target==null ? Entrances(side).OrderByDescending(i=>front.Relief!=null && Map.Zones[i].Cell==front.Home) :
            [target.Route.Via[0]];
        // A formation must be able to assemble at a single entrance.
        var sites=gates.Where(i=>DamageAt(i)!=Condition.Ruin || Tick>=due[index]+Extra)
            .Select(i=>DeploymentSites(Map.Zones[i].Cell,4).Take(count).ToArray())
            .FirstOrDefault(c=>c.Length>0) ?? [];
        if (sites.Length==0) return false;
        int first=nextId;
        // Top up a relieved formation only after its return. A reused
        // platoon number must never inherit the old replacement request.
        var old=platoons[index].Values.FirstOrDefault(g=>g.Identity==front.Relief);
        int fill=0;
        if (old?.Leader is int leader && pieces[leader].Cell.Within(front.Home,5) && sites[0].Within(front.Home,4))
        {
            fill=Math.Min(sites.Length,Observe(side).Vacancies(old,Kind.Infantry));
            for (int k=0;k<fill;k++) Add(side,Kind.Infantry,sites[k],Tick);
            if (fill>0 && Enlist(side,Enumerable.Range(first,fill).Prepend(leader)) is string error)
                throw new InvalidOperationException(error);
            if (PlatoonMembers(side,old.Number).Count()>=old.Strength.Length) front.Relief=null;
        }
        else if (old==null) front.Relief=null;
        if (fill<sites.Length)
        {
            SendInfantry(side,sites[fill..]);
            if (target!=null)
            {
                Order(side,Enumerable.Range(first+fill,sites.Length-fill),OrderKind.Capture,target.Zone);
                front.Dispatch=null;
            }
        }
        replacements[index]-=sites.Length;
        if (replacements[index]==0) front.Dispatch=front.Relief=null;
        due[index]=Tick+WaveInterval;
        RefreshFront(side);
        return false;
    }

    private void AttritionStep()
    {
        UpdateFronts();
        if (Tick==0 || Rules.SwitchSides) return;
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
