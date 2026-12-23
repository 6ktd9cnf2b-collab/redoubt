using System;
using System.Linq;
using Redoubt;

// The console check and the Metal benchmark must start with the same force.
internal static class FrontDeployment
{
    private const int TroopsPerSide=23;

    internal static Cell BarracksSite(BattleView view)
    {
        var home=view.Map.Base(view.Side);
        return view.Board.Cells().Where(c=>Battle.PlacementError(view,Kind.Barracks,c)==null)
            .MinBy(c=>c.Distance(home with { Y=home.Y+2 }));
    }

    internal static int Prepare(Battle battle,Side player,bool platoons)
    {
        var sides=new[]{player,player.Other()};
        foreach (var side in sides)
            if (battle.Build(side,Kind.Barracks,BarracksSite(battle.Observe(side))) is string failure)
                throw new InvalidOperationException(failure);
        for (int i=0;i<Kind.Barracks.Info().BuildTicks;i++) battle.Advance();
        foreach (var side in sides)
        {
            var school=battle.Observe(side).Own.Single(p=>p.Kind==Kind.Barracks);
            foreach (var extra in new[]{Kind.Sniper,platoons ? Kind.Medic : Kind.Infantry})
            {
                var plan=new PlatoonPlan([..Enumerable.Repeat(Kind.Infantry,7),Kind.Sniper,Kind.Sniper,extra]);
                if (battle.PlanPlatoon(side,school.Id,plan) is string error)
                    throw new InvalidOperationException(error);
            }
        }
        for (int i=0;i<300*Battle.TicksPerSecond && !battle.Finished;i++)
        {
            battle.Advance();
            if (i%Battle.TicksPerSecond==0 && sides.All(s=>battle.Observe(s).Training.Count==0)) break;
        }
        foreach (var side in sides)
        {
            var view=battle.Observe(side);
            int count=view.Own.Count(p=>p.Kind.GroundTroop());
            if (battle.Finished || view.Training.Count>0 || count!=TroopsPerSide)
                throw new InvalidOperationException($"{battle.Map.Name} · {side} · Frontaufstellung · " +
                    $"{count}/{TroopsPerSide} Trupps, {view.Training.Count} laufende Ausbildungen, Schritt {battle.Tick}");
            foreach (var group in view.Platoons)
            {
                string? error=platoons ? battle.DirectPlatoon(side,group.Number,Mission.Capture,zone:1)
                    : battle.Disband(side,group.Number);
                if (error!=null) throw new InvalidOperationException(error);
            }
        }
        return sides.Length*TroopsPerSide;
    }
}
