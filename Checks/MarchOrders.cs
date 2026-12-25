using Redoubt;

internal static partial class PlatoonChecks
{
    private static Session MarchSession(Side side,Autonomy level)
    {
        var map=Field().Map;
        var game=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
        game.SetAutonomy(side,level);
        return new(()=>game,side,Difficulty.Normal);
    }

    private static void PlanChange(Side side,Autonomy level)
    {
        foreach (var edit in new[]{"Umleiten","Verwerfen","Ablehnen"})
        {
            var s=MarchSession(side,level);
            var game=s.Match;
            int[] Group(int row)
            {
                int[] team=[Add(game,Kind.Infantry,new(4,row),side),Add(game,Kind.Infantry,new(5,row),side)];
                Require(s.Submit(new(PlayerAction.Enlist,Units:team))==null,"Zug für Marschplan");
                return team;
            }
            var one=Group(3);
            var two=Group(7);
            int foot=Add(game,Kind.Infantry,new(4,10),side);
            int gun=Add(game,Kind.Field,new(5,14),side);
            Cell first=new(13,7),next=new(21,8),other=new(10,3),blocked=new(8,12);
            Add(game,Kind.Sandbags,blocked,side);
            Piece Unit(int id)=>s.View.Own.Single(p=>p.Id==id);
            Platoon Team(int number)=>s.View.Platoons.Single(p=>p.Number==number);
            string Trace()=>$"{game.Map.Name} {side} {game.Seed} · {level} Schritt {game.Tick} · "+
                $"Zug 1 {one[0]}, Zug 2 {two[0]}, Trupp {foot}, Geschütz {gun} · {first} → {next} · {edit} · {s.PlanFeedback}";
            s.Order([gun],OrderKind.Barrage,point:new(13,14));
            s.Select([..one,..two,foot,gun],false);
            s.BeginPlan();
            s.Order(s.Selection,OrderKind.Advance,point:first);
            s.Order(s.Selection,OrderKind.Advance,point:next,append:true);
            s.Select([gun],false);
            Require(!s.Waypoints.Any(),Trace());
            s.FinishPlan(true);
            s.Step();
            Require(Team(1).Order?.Goal==first && Team(2).Order?.Task==Mission.Position &&
                Unit(foot).Assignment is MarchOrder && Unit(gun).Assignment is FireOrder,Trace());
            s.BeginPlan();
            s.Select(one,false);
            var result=s.Order(one,OrderKind.Advance,point:edit=="Ablehnen" ? blocked : other);
            if (edit=="Ablehnen")
            {
                Require(result==Battle.PointError(s.View,blocked) && s.DraftCount==0 && s.Waypoints.SequenceEqual([next]),
                    Trace()+" · abgewiesenes Ziel verdeckt die Folge · "+result);
                var patrol=s.Order(one,OrderKind.Patrol,point:other,end:blocked);
                Require(patrol==result && s.DraftCount==0 && s.Waypoints.SequenceEqual([next]),Trace()+" · Patrouille");
            }
            else Require(s.Waypoints.SequenceEqual([other]),Trace());
            s.Select([..two,foot],false);
            Require(s.Waypoints.SequenceEqual([next]),Trace());
            s.FinishPlan(edit!="Verwerfen");
            s.Select(one,false);
            Require(s.Waypoints.Any()==(edit!="Umleiten"),Trace());
            // Stufe 4 darf den freien Trupp nach der Ankunft wieder einsetzen.
            bool arrived=false;
            for (int tick=0;tick<160;tick++)
            {
                s.Step();
                arrived|=Unit(foot).Cell.Within(next,2);
            }
            Require(Team(1).AtPosition && Team(2).AtPosition && Team(1).Order?.Goal==(edit=="Umleiten" ? other : next) &&
                Team(2).Order?.Goal is Cell goal && goal.Within(next,2) && arrived &&
                Unit(gun).Assignment is FireOrder && !s.Waypoints.Any(),
                $"{Trace()} · {Team(1).Order?.Goal} / {Team(2).Order?.Goal}, angekommen {arrived}, {Unit(gun).Assignment}");
        }
    }

    private static void PauseMarch(Side side,Autonomy level)
    {
        foreach (var action in new[]{"S","V","Einzelhalt"})
        {
            var s=MarchSession(side,level);
            var game=s.Match;
            int[] ids=[Add(game,Kind.Infantry,new(4,7),side),Add(game,Kind.Infantry,new(4,9),side)];
            Cell goal=new(21,8);
            Require(s.Submit(new(PlayerAction.Enlist,Units:ids))==null,"Zug für Halt");
            s.Order(ids,OrderKind.Advance,point:goal);
            for (int i=0;i<8;i++) s.Step();
            bool individual=action=="Einzelhalt";
            s.Select(individual ? [ids[1]] : ids,false);
            var report=s.Order(s.Selection,action=="V" ? OrderKind.Hold : OrderKind.Stop);
            string Trace()=>$"{game.Map.Name} {side} {game.Seed} · {level} Schritt {game.Tick} · "+
                $"Trupps {string.Join(',',ids)} · Marsch {goal} → {action} · {report}";
            var posts=s.View.Own.Where(p=>s.Selection.Contains(p.Id)).ToDictionary(p=>p.Id,p=>p.Cell);
            bool AtPost()=>s.View.Own.Where(p=>posts.ContainsKey(p.Id)).All(p=>p.Cell==posts[p.Id]);
            for (int i=0;i<12;i++) s.Step();
            Require(AtPost(),Trace());
            if (!individual) s.Release();
            for (int i=0;i<120;i++) s.Step();
            Require(action=="V" ? AtPost() : s.View.Members(1).Any(p=>p.Cell==goal) && (!individual || AtPost()),Trace());
        }
    }
}
