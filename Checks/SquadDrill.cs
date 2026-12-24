using System;
using System.Linq;
using Redoubt;

// Same five orders in the CPU checks and the Metal capture. Issue each
// command once before the given turn, regardless of the render frequency.
internal enum SquadScene { Bound, Fire, Crossing, Aid, Crew }

internal static class SquadDrill
{
    internal static Session Start(SquadScene drill,Side side)
    {
        Battle Create()
        {
            switch (drill)
            {
                case SquadScene.Bound:
                    var lesson=LessonBook.Open(new(LessonBook.Bounds,4,side,1916,LessonMode.Guided,Source:RunSource.Check));
                    return new Session(lesson with { Map=Somme.SerreSections,Rules=BattleRules.FreePractice }).Match;
                case SquadScene.Fire: return Battle.RailwayHollow(side);
                case SquadScene.Crossing: return Practice.SerreCrossing(side);
                case SquadScene.Aid: return Practice.SerreAid(side);
                case SquadScene.Crew: return Practice.SerreGuns(side);
                default: throw new ArgumentOutOfRangeException(nameof(drill));
            }
        }
        return new(Create,side,Difficulty.Normal);
    }

    internal static int Length(SquadScene drill) => drill switch
    {
        SquadScene.Bound => 48, SquadScene.Fire => 64, SquadScene.Crossing => 48, SquadScene.Aid => 86, _ => 18
    };

    internal static void Compare(Battle first,Battle second)
    {
        foreach (var side in new[]{Side.Blue,Side.Gold})
        {
            var a=first.Observe(side);
            var b=second.Observe(side);
            static object State(Piece p) => (p.Id,p.Cell,p.Kind,p.Health,p.LastAttack,p.FireAt,p.MoveAt,
                p.LastAim,p.Target,p.Treating,p.Station,p.Withdrawing,p.Preference,p.PatientOrder,p.GrenadeAt);
            if (a.Tick!=b.Tick || a.Outcome!=b.Outcome || a.Finished!=b.Finished || a.Supply!=b.Supply ||
                a.Ammunition!=b.Ammunition || !a.Control.SequenceEqual(b.Control) ||
                !a.Points.SequenceEqual(b.Points) || !a.Impacts.SequenceEqual(b.Impacts) ||
                !a.Explosions.SequenceEqual(b.Explosions) || !a.FiringGuns().SequenceEqual(b.FiringGuns()) ||
                !a.Shots(.5f).SequenceEqual(b.Shots(.5f)) ||
                !a.Own.Select(State).SequenceEqual(b.Own.Select(State)) ||
                !a.Contacts.Select(State).SequenceEqual(b.Contacts.Select(State)) ||
                !a.Own.Select(a.Pressure).SequenceEqual(b.Own.Select(b.Pressure)) ||
                a.Contacts.Any(p=>p.Treating!=null || p.PlatoonNumber!=null || a.Pressure(p)!=default))
                throw new InvalidOperationException($"Abweichung bei {side}, Schritt {a.Tick}/{b.Tick}");
        }
    }

    internal static void Orders(Session game,SquadScene drill)
    {
        static void Accept(string? error)
        {
            if (error!=null) throw new InvalidOperationException(error);
        }
        var side=game.Player;
        var battle=game.Match;
        int now=battle.Tick;
        var b=battle.Map.Zones[1].Cell;
        switch (drill,now)
        {
            case (SquadScene.Bound,0):
                Accept(battle.SetTactic(side,1,MarchTactic.Bounding));
                game.Order(game.View.Members(1).Select(a=>a.Id),OrderKind.Advance,point:b);
                break;
            case (SquadScene.Fire,0):
                Accept(battle.StartRolling(new(side,8,false,false)));
                game.Order(game.View.Members(1).Select(a=>a.Id),OrderKind.Capture,1);
                break;
            case (SquadScene.Fire,36):
                game.Order(game.View.Members(1).Select(a=>a.Id),OrderKind.Retreat);
                break;
            case (SquadScene.Crossing,0 or 6 or 14 or 28 or 36):
                game.Select([game.View.Own.Single(p=>p.Kind==Kind.Infantry).Id],false);
                game.Command(now switch { 0=>new(36,16), 6=>new(37,16), 14=>new(40,19), 28=>b, _=>new(42,19) });
                break;
            case (SquadScene.Aid,0 or 30):
                game.Select([game.View.Own.Single(p=>p.Kind==Kind.Medic).Id],false);
                Accept(game.Assist(Kind.Medic,game.View.Own.Single(p=>p.Health<p.Stats.Health).Cell));
                break;
            case (SquadScene.Aid,18):
                game.Order([game.View.Own.Single(p=>p.Kind==Kind.Medic).Id],OrderKind.Advance,
                    point:new(side==Side.Blue ? 28 : 54,15));
                break;
            case (SquadScene.Crew,4):
                game.Order([game.View.Own.Single(p=>p.Kind==Kind.Field).Id],OrderKind.Barrage,
                    point:new(side==Side.Blue ? 38 : 44,15));
                break;
            case (SquadScene.Crew,5): battle.StopBarrage(side); break;
        }
    }
}
