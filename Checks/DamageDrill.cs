using Redoubt;
using System;
using System.Linq;

internal static class DamageDrill
{
    internal static readonly Cell Bank=Somme.SerreSections.Zones[1].Cell;
    internal static readonly Cell Field=Bank with { X=Bank.X-1 };

    internal static void Issue(Battle game)
    {
        void Order(Side side,Kind kind,Cell? aim)
        {
            var id=game.Observe(side).Own.Single(p=>p.Kind==kind).Id;
            if (game.Command(side,[id],aim) is string reason) throw new Exception(reason);
        }

        switch (game.Tick)
        {
            case 0 or 16 or 32 or 48:
                int step=game.Tick%32==0 ? 2 : 0;
                Order(Side.Blue,Kind.Infantry,new(37+step,18));
                Order(Side.Gold,Kind.Infantry,new(45-step,18));
                break;
            case 64: Order(Side.Blue,Kind.Field,Bank); break;
            case 65: Order(Side.Blue,Kind.Field,null); break;
            case 76: Order(Side.Gold,Kind.Field,Field); break;
            case 87: Order(Side.Gold,Kind.Field,null); break;
        }
    }

    internal static void Check()
    {
        var game=Practice.SerreScars();
        var before=game.Observe(Side.Blue);
        for (int tick=1;tick<=240;tick++)
        {
            Issue(game);
            game.Advance();
            foreach (var side in Enum.GetValues<Side>())
            {
                var state=game.Observe(side);
                if (state.Explosions.Any(e=>e.Born==tick) || tick%16==0)
                    Console.WriteLine($"TREFFER {side} {tick} · {state.Own.Single(p=>p.Kind==Kind.Infantry).Cell} · {state.Breaches.Count}/{state.ShellCraters.Count} · {string.Join(" ",state.Explosions.Select(e=>e.At))}");
                if (tick==100 && (!before.Cover(Bank) || state.Cover(Bank) || !state.Breaches.Contains(Bank) ||
                    !state.Crater(Field) || state.ShellCraters.Count!=1 || state.Explosions.Count!=3 ||
                    state.TravelTicks(Field,Field with { X=39 })!=before.TravelTicks(Field,Field with { X=39 })+2))
                    throw new Exception("Beschuss am Hang");
                if (tick==240 && (state.Explosions.Count!=0 || !state.Crater(Field) || state.Cover(Bank)))
                    throw new Exception("Dauerhafte Schäden am Hang");
            }
        }
    }
}
