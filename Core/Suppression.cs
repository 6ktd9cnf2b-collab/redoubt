namespace Redoubt;

// Shared by the rolling barrage drill and the optional MG sectors.
// One simultaneous volley counts once, independently of attacker iteration.
public readonly record struct Suppression(int Level,int LastFire,bool Hit,bool Loss)
{
    public const int Threshold=8;
    public bool Slowed => Level>=Threshold;

    internal Suppression Step(int tick,bool exposed,bool hit,bool loss,bool covered,bool led)
    {
        if (!exposed && !hit && !loss)
            return Level==0 || tick-LastFire<=Battle.TicksPerSecond ? this :
                this with { Level=Level-1 };
        int stress=(exposed || hit ? 6 : 0)+(hit ? 2 : 0)+(loss ? 4 : 0);
        if (covered) stress-=2;
        if (led) stress--;
        return new(Math.Min(20,Level+stress),tick,hit,loss);
    }
}

public partial record BattleView
{
    internal IReadOnlyDictionary<int,Suppression>? OwnPressure { get; init; }
    public Suppression Pressure(Piece troop) =>
        troop.Side==Side ? OwnPressure?.GetValueOrDefault(troop.Id) ?? default : default;
}

public sealed partial class Battle
{
    private Dictionary<int,Suppression>? pressure;
    public Suppression Pressure(Piece troop) => pressure?.GetValueOrDefault(troop.Id) ?? default;

    private void UpdatePressure(Piece[] units,Dictionary<int,int> damage)
    {
        bool drill=DrillAttacker!=null;
        var fallen=units.Where(p=>p.Kind.GroundTroop() && damage.GetValueOrDefault(p.Id)>=p.Health).ToArray();
        foreach (var unit in units)
        {
            if (!unit.Kind.GroundTroop()) continue;
            if (damage.GetValueOrDefault(unit.Id)>=unit.Health) { pressure!.Remove(unit.Id); continue; }
            bool exposed=!unit.Underground(Tick) && (machineGunFire.Contains(unit.Id) ||
                drill && (smallArms.ContainsKey(unit.Id) ||
                    explosions.Any(e=>e.Born==Tick && (e.Contains(unit.Cell) || e.At.Within(unit.Cell,2)))));
            bool hit=(drill || exposed) && damage.ContainsKey(unit.Id);
            bool loss=(drill || exposed) && fallen.Any(p=>p.Side==unit.Side && p.Cell.Within(unit.Cell,3));
            var previous=Pressure(unit);
            if (!exposed && !hit && !loss && previous.Level==0) continue;
            bool covered=Shelter(unit.Cell) || NearSandbags(unit,units);
            bool led=unit.PlatoonNumber!=null && units.Any(p=>p.Id!=unit.Id && p.Side==unit.Side &&
                p.PlatoonNumber==unit.PlatoonNumber && p.Ready(Tick) && !p.Underground(Tick) &&
                p.Cell.Within(unit.Cell,3) && damage.GetValueOrDefault(p.Id)<p.Health);
            pressure![unit.Id]=previous.Step(Tick,exposed,hit,loss,covered,led);
        }
    }
}
