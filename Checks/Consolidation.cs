using Redoubt;

internal static partial class PlatoonChecks
{
    private static void Consolidation()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            Battle SetUp(params int[] sizes)
            {
                var map=Field().Map;
                var game=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
                int column=6;
                foreach (int count in sizes)
                {
                    var members=Enumerable.Range(0,count).Select(i=>Add(game,Kind.Infantry,
                        new(column,i+3),side,100+i)).ToArray();
                    Require(game.Enlist(side,members)==null,"Züge für die Zusammenlegung");
                    column+=2;
                }
                return game;
            }

            ulong? reference=null;
            foreach (bool selected in new[]{false,true})
            {
                var game=SetUp(2,3,7);
                var play=new Session(()=>game,side,Difficulty.Normal);
                game.SetTactic(side,3,MarchTactic.Closed);
                game.DirectPlatoon(side,3,Mission.Position,new(14,7));
                var before=play.View;
                var original=before.Platoons[2];
                int[] Ids(int n)=>before.Members(n).Select(p=>p.Id).ToArray();
                Require(game.Enlist(side,[..Ids(1),..Ids(2)])!=null,"Zwei Züge manuell verbunden");
                play.Select([..Ids(2),..Ids(3)],false);
                play.Command(new(20,7),append:true);
                play.Select(selected ? Ids(1) : [],false);
                var result=play.Submit(new(PlayerAction.Consolidate));
                var after=play.View;
                Require(after.Platoons.Length==1,$"Zusammenlegung {side} · {result}");
                var final=after.Platoons.Single();
                Require(result!=null && result.Contains("1+2 → 3") && result.Contains("2 Plätze frei") &&
                    original.Identity==final.Identity && original.Tactic==final.Tactic && original.Order==final.Order &&
                    final.Strength.Length==12 && after.Members(3).Count()==12 && after.Supply==before.Supply &&
                    before.Own.Select(p=>(p.Id,p.Health,p.Cell)).SequenceEqual(after.Own.Select(p=>(p.Id,p.Health,p.Cell))),
                    "2 + 3 + 7 ohne Versetzen, Heilung oder Kosten · "+result);
                reference??=game.Checksum();
                Require(game.Checksum()==reference && game.Consolidate(side).Contains("Mindestens zwei") &&
                    game.Checksum()==reference,"Auswahl oder Wiederholung ändert die Zusammenlegung");
                for (int i=0;i<120;i++) play.Step();
                Require(play.View.Platoons.Single().Order?.Goal==new Cell(20,7) &&
                    play.View.Members(3).All(p=>!p.Joining),"Übernommener Folgeauftrag");
            }

            var full=SetUp(5,5,12,12,12,12,12,12,12,12);
            var prior=full.Observe(side);
            Require(!prior.CanFormPlatoon && full.Consolidate(side).Contains("2 → 1") &&
                full.Observe(side) is { CanFormPlatoon:true,Platoons.Length:9 } reduced &&
                reduced.Members(1).Count()==10 && reduced.Platoons[0].Identity==prior.Platoons[0].Identity &&
                reduced.Supply==prior.Supply && reduced.Own.Length==prior.Own.Length &&
                reduced.Own.Select(p=>p.Health).SequenceEqual(prior.Own.Select(p=>p.Health)) &&
                full.Consolidate(side).Contains("freie Plätze"),"Gleichstand und zehn belegte Zugplätze");

            var blocked=SetUp(2,3,7);
            int held=blocked.Observe(side).Members(1).First().Id;
            blocked.Order(side,[held],OrderKind.Stop);
            Require(blocked.Consolidate(side).Contains("2 → 3") &&
                blocked.Observe(side).Members(1).Single(p=>p.Id==held).Halted &&
                blocked.Observe(side).Members(3).Count()==10 && blocked.Consolidate(side).Contains("gebunden"),
                "Gebundenen kleinsten Zug überspringen");

            foreach (int reserved in new[]{2,3})
            {
                var game=SetUp(3,7);
                int school=Add(game,Kind.Barracks,new(15,10),side);
                Require(game.TrainForPlatoon(side,2,Kind.Medic,reserved)==null,"Plätze reservieren");
                var queue=game.Observe(side).Training[school];
                game.Consolidate(side);
                var after=game.Observe(side);
                Require(after.Platoons.Length==(reserved==2 ? 1 : 2) && after.Training[school]==queue,
                    "Reservierte Plätze im Zielzug");
                Step(game,100);
                Require(game.Observe(side).Members(2).Count()==(reserved==2 ? 12 : 10),
                    $"Auslieferung nach der Zusammenlegung · {side} · {reserved} · {game.Observe(side).Members(2).Count()}");
            }

            var waiting=SetUp(2,3,7);
            Add(waiting,Kind.Barracks,new(14,9),side);
            Require(waiting.TrainForPlatoon(side,1,Kind.Infantry)==null &&
                waiting.Consolidate(side).Contains("2 → 3") && waiting.Observe(side).Pending(1,Kind.Infantry)==1,
                "Bestellung des kleinen Zugs schützen");

            var split=Field();
            for (int y=0;y<split.Map.Board.Height;y++)
                Add(split,Kind.Barracks,new(6,y),side);
            int a=Add(split,Kind.Infantry,new(4,8),side), b=Add(split,Kind.Infantry,new(8,8),side);
            split.Enlist(side,[a]);
            split.Enlist(side,[b]);
            Require(split.Consolidate(side).Contains("sicherer Weg") && split.Observe(side).Platoons.Length==2,
                "Unpassierbare Trennung");

            CheckAssembly(side);
            CheckReplacements(side);
            CompareReorganization(side);
        }
    }

    // Same setup, casualties and objective in every run. One organization
    // order followed by one march. Men who are still on the way do not count.
    private static void CompareReorganization(Side side)
    {
        foreach (var choice in new[]{"Auffüllen","Zusammenlegen","Neu aufstellen"})
        {
            var map=Field().Map;
            var battle=new Battle(map,1916,false,map.Starts.Where(p=>p.Kind==Kind.HQ));
            battle.SetAutonomy(side,Autonomy.Manual);
            battle.SetAutonomy(side.Other(),Autonomy.Manual);
            BattleView View()=>battle.Observe(side);
            int yard=Add(battle,Kind.Barracks,new(4,8),side);
            var nests=new List<int>();
            foreach (int y in new[]{5,11})
            {
                var ids=Enumerable.Range(0,5).Select(i=>Add(battle,Kind.Infantry,new(10+i,y),side)).ToList();
                ids.Add(Add(battle,Kind.Infantry,new(12,y-1),side,1));
                Require(battle.Enlist(side,ids)==null,"Vergleichszug aufstellen");
                nests.Add(Add(battle,Kind.Nest,new(12,y-2),side.Other()));
            }
            battle.Advance();
            foreach (int id in nests) battle.Dismantle(side.Other(),id);
            var start=View();
            Require(start.Platoons.All(g=>start.Members(g.Number).Count()==5),"Gleiche Ausfälle");
            int number=choice=="Neu aufstellen" ? 3 : 1;
            if (choice=="Auffüllen") Require(battle.Reinforce(side,1)==null,"Auffüllen");
            else if (choice=="Zusammenlegen")
            {
                Require(battle.Consolidate(side).Contains("2 → 1"),"Zusammenlegen");
                var merged=View();
                Require(merged.Platoons.Single().Strength.Length==10 && !merged.Missing(merged.Platoons[0]).Any() &&
                    merged.Training.Count==0,"Offene Sollstelle zuerst nutzen, keine Altverluste übernehmen");
            }
            else Require(battle.PlanPlatoon(side,yard,new([..Enumerable.Repeat(Kind.Infantry,6)]))==null,
                "Neubau");
            int Together(Cell? goal=null)
            {
                var state=View();
                var group=state.Platoons.FirstOrDefault(g=>g.Number==number);
                return group==null ? 0 : state.Members(number).Count(p=>!p.Joining &&
                    p.Cell.Within(goal ?? group.Rally,Platoon.Radius));
            }
            int received=0;
            while (battle.Tick<320 && Together()<6)
            {
                battle.Advance();
                if (battle.Tick%Battle.TicksPerSecond==0) received+=View().Income;
            }
            int ready=battle.Tick-start.Tick;
            int cost=start.Supply+received-View().Supply;
            var goal=new Cell(22,8);
            Require(Together()>=6 && battle.DirectPlatoon(side,number,Mission.Position,goal)==null,
                $"Einsatzbereit · {choice} · {Together()}");
            while (battle.Tick<480 && (Together(goal)<6 ||
                View().Platoons.Single(g=>g.Number==number).Rally!=goal)) battle.Advance();
            int survivors=View().Own.Count(p=>p.Kind.GroundTroop() && start.Own.Any(q=>q.Id==p.Id));
            Require(battle.Tick<480 && survivors==10 &&
                cost==choice switch { "Auffüllen"=>28, "Zusammenlegen"=>0, _=>268 },
                $"Vergleich · {choice} · {cost} · {survivors} · {battle.Tick}");
            Console.WriteLine($"REORGANISATION {side} · {choice} · Kosten {cost} · bereit {ready} · "+
                $"Ziel {battle.Tick-start.Tick} · Überlebende {survivors} · 2 Befehle");
        }
    }

    private static void CheckAssembly(Side side)
    {
        var game=Field(7);
        int school=Add(game,Kind.Barracks,new(3,3),side);
        int scout=Add(game,Kind.Infantry,new(5,3),side);
        int main=Add(game,Kind.Infantry,new(24,3),side);
        Add(game,Kind.Balloon,new(8,4),side);
        int nest=Add(game,Kind.Nest,new(13,3),side.Other());
        BattleView View()=>game.Observe(side);
        Require(game.Enlist(side,[main])==null && game.Enlist(side,[scout])==null &&
            game.Consolidate(side).Contains("Kein sicherer Weg"),"Bekannter Feuerbereich trennt die Züge");
        Require(game.DirectPlatoon(side,1,Mission.Hold)==null &&
            game.TrainForPlatoon(side,1,Kind.Infantry)==null,"Stellung verstärken");
        Step(game,60);
        var recruit=View().Members(1).Single(p=>p.Id!=main);
        Require(recruit.Joining && recruit.Waiting && recruit.Cell.X<8 &&
            !View().Training.ContainsKey(school),"Ersatz wartet vor dem Feuerbereich");
        game.Dismantle(side.Other(),nest);
        Require(game.Consolidate(side).Contains("2 → 1"),"Weg nach Beseitigung der Gefahr");
        Step(game,120);
        Require(View().Platoons.Single().Order?.Task==Mission.Hold &&
            View().Members(1).All(p=>!p.Joining && !p.Waiting && p.Cell.Within(new(24,3),4)),
            "Ersatz und übernommener Trupp erreichen die Stellung");
    }

    private static void CheckReplacements(Side side)
    {
        var battle=Field();
        BattleView View()=>battle.Observe(side);
        int school=Add(battle,Kind.Barracks,new(3,8),side);
        int first=Add(battle,Kind.Infantry,new(11,4),side,1);
        int last=Add(battle,Kind.Infantry,new(11,1),side,1);
        Require(battle.Enlist(side,[first,last])==null,"Verluste vorbereiten");
        int nest=Add(battle,Kind.Nest,new(11,5),side.Other());
        battle.Advance();
        Require(View().Members(1).Single().Id==last && battle.Reinforce(side,1)==null,
            "Ersatz für den letzten Überlebenden");
        int paid=View().Supply;
        Require(battle.Reinforce(side,1)!=null && View().Pending(1,Kind.Infantry)==1 && View().Supply==paid &&
            battle.CancelTraining(side,school,0,true) && View().Supply==paid+Kind.Infantry.Info().Cost/2 &&
            View().Missing(View().Platoons.Single()).Single().Count==1,"Kein doppelter Ersatz oder Storno");
        Require(battle.Reinforce(side,1)==null && battle.Dismantle(side,school)==null &&
            View().Training.Count==0 && View().Missing(View().Platoons.Single()).Any(),"Kaserne verloren");
        Add(battle,Kind.Barracks,new(3,9),side);
        Require(battle.Reinforce(side,1)==null,"Ersatz erneut bestellen");
        int balance=View().Supply;
        battle.Dismantle(side.Other(),nest);
        Add(battle,Kind.Nest,new(11,2),side.Other());
        battle.Advance();
        Require(View().Platoons.Length==0 && View().Training.Count==0 &&
            View().Supply==balance+Kind.Infantry.Info().Cost/2,"Letzter Verlust während der Ausbildung");
    }
}
