using Redoubt;

internal static partial class TrafficChecks
{
    private static void AbortStorm(Side side,Autonomy level,bool all)
    {
        var map=Somme.Serre;
        var game=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
        var s=new Session(()=>game,side,Difficulty.Normal);
        game.SetAutonomy(side,level);
        var line=map.Lines[(int)side.Other()];
        var ladder=line.Front.Single(c=>c.Y==17);
        Cell At(int depth,int row)=>line.Behind(ladder,depth) with { Y=row };
        int Add(int depth,int row)=>Place(game,side,At(depth,row));
        int patrol=Add(-11,16);
        int[] one=[Add(-1,17),Add(-4,15),Add(-4,16),Add(-4,17),Add(-4,18),patrol];
        int[] two=[Add(-6,21),Add(-6,22),Add(-6,23)];
        int nest=Place(game,side.Other(),At(2,17),Kind.Nest);
        Platoon Team(int n)=>s.View.Platoons.Single(p=>p.Number==n);
        Piece UnitAt(int id)=>Unit(game,side,id);
        string Trace()=>$"Serre {side} {level} {game.Seed} Schritt {game.Tick} · Sturm auf {ladder}, "+
            $"Patrouille {patrol}, MG {nest}, {(all ? "Umschalt + T" : "T")} · "+
            string.Join(" ",s.View.Own.Where(p=>p.Kind.GroundTroop()).Select(p=>$"{p.Id}:{p.Cell}>{p.Target}"));
        Check(s.Submit(new(PlayerAction.Enlist,Units:one))==null &&
            s.Submit(new(PlayerAction.Enlist,Units:two))==null,"Sturmzüge bilden");
        s.Order([patrol],OrderKind.Patrol,point:At(-11,15),end:At(-11,18));
        s.Order([..one,..two],OrderKind.Assault,point:ladder);
        bool Contact()=>Team(1).Contact?.Enemy==nest && s.View.Members(1).Any(p=>line.Front.Contains(p.Cell));
        for (int i=0;i<24 && !Contact();i++) s.Step();
        Check(Contact() && Team(2).Order?.Task==Mission.Assault && UnitAt(patrol).Assignment is MarchOrder,Trace());
        var detail=Team(1).Contact!.Detail;
        var home=map.Lines[(int)side];
        var start=home.Front.Single(c=>c.Y==17);
        int gun=Place(game,side,home.Behind(start,-4),Kind.Field);
        var gunGoal=home.Behind(start,-9);
        s.Select([gun],false);
        s.Command(home.Behind(start,-6));
        s.Command(gunGoal,append:true);
        s.Select(one,false);
        if (all) s.RetreatAll();
        else s.Order(s.Selection,OrderKind.Retreat);
        Check(s.Selection.SetEquals(one) && Team(1).Order?.Task==Mission.Retreat &&
            Team(2).Order?.Task==(all ? Mission.Retreat : Mission.Assault) &&
            detail.Length>0 && detail.All(id=>UnitAt(id).Withdrawing) &&
            (all ? UnitAt(patrol).Withdrawing : UnitAt(patrol).Assignment?.Kind==OrderKind.Patrol),Trace());
        s.Select([gun],false);
        Check(s.Waypoints.SequenceEqual([gunGoal]),Trace());
        Check(game.Dismantle(side.Other(),nest)==null,Trace());
        for (int i=0;i<420;i++) s.Step();
        var returning=all ? one.Concat(two) : one.Except([patrol]);
        Check(returning.All(id=>UnitAt(id).Automatic?.AfterRetreat==true) &&
            (all || UnitAt(patrol).Assignment?.Kind==OrderKind.Patrol && Team(2).Order?.Task==Mission.Assault) &&
            UnitAt(gun).Cell==gunGoal && !s.Waypoints.Any(),Trace());
    }
}
