namespace Redoubt;

public partial record BattleView
{
    public bool BridgeBattle { get; init; }
    public bool BridgeElimination => BridgeBattle && Finished && Math.Max(Score,RivalScore)<Battle.VictoryScore;
    public bool BridgeScores(int index) => BridgeBattle && Battle.ScoringBridge(index,Bridges,Control,Captures)!=null;

    public int BridgeRate(Side side)
    {
        if (!BridgeBattle) return 0;
        int rate=0;
        for (int i=0;i<Bridges.Count;i++)
            if (Battle.ScoringBridge(i,Bridges,Control,Captures)==side) rate++;
        return rate;
    }
}

public sealed partial class Battle
{
    // Same units as the second chapter, but neither side owns any sites yet.
    internal static IEnumerable<Deployment> BridgeStarts() => CampaignMission.NimyChapters[1].NimyStarts();

    public static Battle CreateNimyBattle(int seed,bool computer=true)
    {
        var battle=new Battle(Nimy.Map,seed,BattleRules.Regular with { Computer=computer },BridgeStarts()) { UseOpenings=computer };
        battle.PrepareNimy(null);
        return battle;
    }

    // A counterattack immediately interrupts scoring. The road junction
    // remains a capture target, but has no corresponding crossing.
    internal static Side? ScoringBridge(int index,IReadOnlyList<BridgeState> bridges,Side?[] control,CaptureState[] captures)
        => (uint)index<bridges.Count && bridges[index].Open && control[index] is Side owner &&
            CampaignRun.Secured(control,captures,index,owner) ? owner : null;

    private bool BridgeBattle => Map.IsNimy && Rules.Score;

    private bool CheckBridgeElimination()
    {
        bool blue=false,gold=false;
        foreach (var p in pieces.Values)
        {
            if (!p.Kind.Captures()) continue;
            if (p.Side==Side.Blue) blue=true;
            else gold=true;
            if (blue && gold) return false;
        }
        Finished=true;
        winner=blue ? Side.Blue : gold ? Side.Gold : null;
        return true;
    }
}
