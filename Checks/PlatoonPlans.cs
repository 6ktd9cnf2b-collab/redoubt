using Redoubt;

internal static partial class PlatoonChecks
{
    private static void Templates()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            var game=Field();
            BattleView View()=>game.Observe(side);
            int school=Add(game,Kind.Barracks,new(6,7),side);
            int second=Add(game,Kind.Barracks,new(20,7),side);
            var rifles=new PlatoonPlan([..Enumerable.Repeat(Kind.Infantry,8),Kind.Sniper,Kind.Sniper,Kind.Pioneer,Kind.Medic]);
            var quote=View().PreviewPlatoon(View().Own.Single(p=>p.Id==school),rifles);
            Require(quote.Cost+Batch.Preparation.Cost==629 &&
                rifles.Roster.Sum(k=>k.Info().Seconds)+Batch.Preparation.Seconds==62,"Kosten Schützenzug");
            Require(game.PlanPlatoon(side,school,new([]))!=null &&
                game.PlanPlatoon(side,school,new([..Enumerable.Repeat(Kind.Infantry,13)]))!=null &&
                game.PlanPlatoon(side,school,new([Kind.Nest]))!=null,"Ungültige Pläne");
            int supply=View().Supply;
            Require(game.PlanPlatoon(side,school,rifles)==null && View().Supply==supply-100 &&
                game.PlanPlatoon(side,school,new([Kind.Infantry,Kind.Medic]),0)==null &&
                View().Supply==supply-100,"Einmalige Aufstellung");
            Require(game.PlanPlatoon(side,second,new([Kind.Pioneer]))==null,"Zweite Kaserne");
            for (int i=0;i<8;i++) Require(game.PlanPlatoon(side,second,rifles)==null,"Platz reservieren");
            Require(!View().CanFormPlatoon && game.PlanPlatoon(side,school,rifles)!=null,"Zehn Pläne");
            Step(game,8*Battle.TicksPerSecond);
            Require(View().Platoons.Length==0 && !View().CanFormPlatoon,"Kein leerer Zug im Feld");
            Require(game.Dismantle(side,second)==null && View().CanFormPlatoon,"Plätze bei Verlust freigeben");
            Step(game,4*Battle.TicksPerSecond);
            var first=View().Platoons.Single();
            Require(View().Members(first.Number).Single().Kind==Kind.Infantry &&
                game.DirectPlatoon(side,first.Number,Mission.Position,new(12,7))==null,"Erster Trupp steuerbar");
            Require(game.CancelTraining(side,school,0,true) && View().Platoons.Single().Strength.Length==1,
                "Storno gibt Sollplatz frei");
            Require(game.TrainForPlatoon(side,first.Number,Kind.Nest)!=null &&
                game.TrainForPlatoon(side,first.Number,Kind.Infantry,12)!=null &&
                game.TrainForPlatoon(side,first.Number,Kind.Medic)==null,"Erweitern und Platzgrenze");
            Step(game,60*Battle.TicksPerSecond);
            Require(View().Members(first.Number).Count()==2 && !View().Missing(View().Platoons.Single()).Any(),
                "Erweiterung ausgeliefert");

            foreach (var roster in new[]{rifles,
                new([..Enumerable.Repeat(Kind.Infantry,8),Kind.Pioneer,Kind.Medic,Kind.Flame,Kind.Flame]),
                new([..Enumerable.Repeat(Kind.Infantry,7),Kind.Sniper,Kind.Pioneer,Kind.Pioneer,Kind.Pioneer,Kind.Medic]),
                new([Kind.Sniper,Kind.Medic])})
            {
                var map=Field().Map;
                var ready=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
                int yard=Add(ready,Kind.Barracks,new(6,7),side);
                Require(ready.PlanPlatoon(side,yard,roster)==null,"Vorlage bestellen");
                int ticks=Batch.Preparation.BuildTicks+roster.Roster.Sum(k=>k.Info().BuildTicks);
                Step(ready,ticks-1);
                Require(ready.Observe(side).Members(1).Count()==roster.Roster.Length-1,"Ausbildungsdauer");
                ready.Advance();
                var result=ready.Observe(side);
                Require(result.Members(1).Select(p=>p.Kind).Order().SequenceEqual(roster.Roster.Order()) &&
                    result.Training.Count==0 && !result.Missing(result.Platoons.Single()).Any(),
                    $"Vorlage vollständig · {result.Members(1).Count()} von {roster.Roster.Length} · {result.Supply}");
            }

            var blocked=Field();
            int baseId=Add(blocked,Kind.Barracks,new(6,7),side);
            foreach (var door in new Cell[]{new(6,6),new(6,8),new(5,7),new(7,7)})
                Add(blocked,Kind.Sandbags,door,side);
            Require(blocked.PlanPlatoon(side,baseId,new([Kind.Infantry]))==null,"Blockierte Kaserne");
            Step(blocked,14*Battle.TicksPerSecond);
            int balance=blocked.Observe(side).Supply;
            var waiting=blocked.Observe(side);
            Require(waiting.Forming==1 && waiting.Platoons.Length==0 &&
                blocked.DirectPlatoon(side,1,Mission.Hold)!=null && waiting.Training[baseId].Count==1 &&
                blocked.CancelTraining(side,baseId,0,true) && !blocked.CancelTraining(side,baseId,0,true) &&
                blocked.Observe(side).Supply==balance+Kind.Infantry.Info().Cost/2 &&
                blocked.Observe(side).Forming==0,"Blockierter Ausgang und einmaliges Storno");

            var lone=Field();
            int medic=Add(lone,Kind.Medic,new(8,7),side);
            Require(lone.Enlist(side,[medic])==null &&
                lone.DirectPlatoon(side,1,Mission.Capture,zone:1)!=null &&
                lone.DirectPlatoon(side,1,Mission.Attack)!=null &&
                lone.DirectPlatoon(side,1,Mission.Position,new(12,7))==null,
                "Alleiniger Sanitäter bleibt unbewaffnet");

            var volunteer=Field();
            int post=Add(volunteer,Kind.Barracks,new(6,7),side);
            int available=Add(volunteer,Kind.Infantry,new(8,7),side);
            int bound=Add(volunteer,Kind.Infantry,new(7,8),side);
            volunteer.Order(side,[bound],OrderKind.Hold);
            Require(volunteer.PlanPlatoon(side,post,new([Kind.Infantry],true))==null,"Übernahme planen");
            Step(volunteer,8*Battle.TicksPerSecond);
            Require(volunteer.Observe(side).Members(1).Single().Id==available &&
                volunteer.Observe(side).Training.Count==0,"Nur freie Infanterie anschließen");
        }
    }
}
