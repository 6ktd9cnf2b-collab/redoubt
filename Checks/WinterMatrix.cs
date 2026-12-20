using System;
using System.Collections.Generic;
using System.Linq;
using Redoubt;

internal static class WinterMatrix
{
    internal static IEnumerable<string> Run(int seed=1915)
    {
        foreach(var mission in CampaignMission.Winter)
        foreach(var player in Enum.GetValues<Side>())
        foreach(var level in Enum.GetValues<Difficulty>())
        {
            var battle=mission.Create(player,seed);
            int steps=0,orders=0,longestWait=0;
            Dictionary<int,int> waiting=[];
            Dictionary<int,Piece> last=[];
            while(!battle.Finished && battle.Tick<=mission.Limit*Battle.TicksPerSecond)
            {
                foreach(var side in Enum.GetValues<Side>())
                {
                    BattlePlanner.Play(battle,side,side==player ? Difficulty.Normal : level);
                    foreach(var p in battle.Observe(side).Own)
                    {
                        if (last.TryGetValue(p.Id,out var old) && old.Cell!=p.Cell) steps++;
                        if (old?.Target!=p.Target) orders++;
                        // Count only consecutive ticks explicitly waiting for
                        // a free cell, excluding scheduled holds and combat.
                        int delay=p.Waiting || p.WaitFor!=null ? waiting.GetValueOrDefault(p.Id)+1 : 0;
                        waiting[p.Id]=delay;
                        longestWait=Math.Max(longestWait,delay);
                        last[p.Id]=p;
                    }
                }
                battle.Advance();
            }
            var run=battle.Campaign!;
            if (!battle.Finished || steps==0 || run.DecisionTick!=battle.Tick)
                throw new Exception($"Winterpartie ohne Entscheidung {mission.Name} {player} {level}");
            if (level==Difficulty.Normal && seed==1915)
            {
                // Both possible outcomes for each perspective. The losing
                // force stands down beyond the playable choke points.
                foreach(var active in Enum.GetValues<Side>())
                {
                    var demo=mission.Create(player,seed);
                    var other=active==Side.Blue ? Side.Gold : Side.Blue;
                    var defenders=demo.Observe(other).Own.Where(p=>p.Kind.GroundTroop()).ToArray();
                    for(int i=0;i<defenders.Length;i++)
                        demo.Command(other,[defenders[i].Id],other==Side.Blue ? new Cell(4,23+i) : new Cell(40+i,6));
                    while(!demo.Finished && demo.Tick<=mission.Limit*Battle.TicksPerSecond)
                    {
                        BattlePlanner.Play(demo,active,Difficulty.Normal);
                        demo.Advance();
                    }
                    if (!demo.Finished || (demo.Campaign!.Stars>0)!=(active==player))
                        throw new Exception($"Wertung {mission.Name} {player} {active} {demo.Campaign?.Result}");
                }
            }
            yield return $"WINTER {mission.Id} {player} {level} {battle.Tick} {run.Stars} {steps} {orders} {longestWait} {run.Result}";
        }
    }
}
