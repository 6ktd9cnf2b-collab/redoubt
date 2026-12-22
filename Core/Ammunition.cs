namespace Redoubt;

public sealed partial class Battle
{
    public const int StartingAmmunition = 24;
    public const int MaxAmmunition = 32;
    public const int BaseAmmunitionDelivery = 8;
    public const int DeliveryTicks = 30 * TicksPerSecond;
    private readonly int[] ammunition = [StartingAmmunition, StartingAmmunition];

    internal static int AmmunitionDelivery(Side side, Side?[] owners) =>
        BaseAmmunitionDelivery + owners.Count(owner=>owner==side);

    private void DeliverAmmunition()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            int i = (int)side;
            if (fronts!=null)
            {
                var front=fronts[i];
                if (front.Report.Arrival is not int at || Tick<at) continue;
                front.Sent=Tick;
                RefreshFront(side);
            }
            if (connections!=null)
            {
                var line=connections[i];
                if (line.Arrival is not int at || Tick<at) continue;
                // At most one consignment waits. Resume the regular cadence.
                connections[i]=line with { Due=Tick-Tick%DeliveryTicks+DeliveryTicks };
            }
            ammunition[i] = Math.Min(MaxAmmunition,ammunition[i]+AmmunitionDelivery(side,control)+
                (Controls(Facility.Depot,side) ? 2 : 0));
            if (connections!=null || fronts!=null) RegroupFireOrders(afterDelivery:true,supplied:side);
        }

        if (connections==null && fronts==null) RegroupFireOrders(afterDelivery:true);
    }

    private bool SpendAmmunition(Piece gun)
    {
        if (Rules.UnlimitedSupply && !Options.Facilities) return true;
        int side = (int)gun.Side;
        if (ammunition[side]<gun.Stats.AmmunitionCost) return false;
        ammunition[side] -= gun.Stats.AmmunitionCost;
        return true;
    }
}

public partial record BattleView
{
    public int Ammunition { get; init; }
    public int AmmunitionDelivery => Battle.AmmunitionDelivery(Side,Control)+
        (Facilities.Any(p=>p.Function==Facility.Depot && p.Side==Side && p.Active) ? 2 : 0);
    public SupplyLine? Connection { get; init; }
    public bool DeliveryBlocked => Connection is { Arrival:null } || FrontReport is { Arrival:null };
    public int DeliverySeconds => DeliveryBlocked ? 0 : (Math.Max(0,FrontReport?.Arrival-Tick ?? Connection?.Arrival-Tick ?? Battle.DeliveryTicks-Tick%Battle.DeliveryTicks)
        +Battle.TicksPerSecond-1)/Battle.TicksPerSecond;
    public bool HasAmmunition(Piece gun) => UnlimitedAmmunition || Ammunition>=gun.Stats.AmmunitionCost;

    // Estimate at sustained fire, without future deliveries. Include other
    // active orders sharing the reserve, counting each selected gun just once.
    public int? ReserveSeconds(IReadOnlySet<int>? selection)
    {
        if (UnlimitedAmmunition) return null;
        double perSecond = 0;
        foreach (var gun in Own)
            if (gun.Kind.Artillery() && gun.Ready(Tick) && HasAmmunition(gun) &&
                (gun.Assignment is FireOrder || selection?.Contains(gun.Id)==true))
                perSecond += (double)gun.Stats.AmmunitionCost*Battle.TicksPerSecond/gun.Stats.Cooldown;
        return perSecond>0 ? (int)Math.Ceiling(Ammunition/perSecond) : 0;
    }
}
