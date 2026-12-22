using Redoubt;

internal static partial class PlatoonChecks
{
    private static void HoldAndResume(Side side)
    {
        var game=Field();
        int leader=Add(game,Kind.Infantry,new(7,9),side);
        int soldier=Add(game,Kind.Infantry,new(7,7),side);
        int medic=Add(game,Kind.Medic,new(5,9),side);
        int bound=Add(game,Kind.Infantry,new(6,12),side);
        int[] team=[leader,soldier,medic,bound];
        var goal=new Cell(24,9);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Cell[] Places()=>game.Observe(side).Members(1).OrderBy(p=>p.Id).Select(p=>p.Cell).ToArray();
        Platoon Group()=>game.Observe(side).Platoons.Single();
        Require(game.Enlist(side,team)==null,"Zug für Stellung und Halt");
        game.Order(side,team,OrderKind.Advance,point:goal);
        game.Order(side,[bound],OrderKind.Hold);
        Step(game,8);
        var here=Places();
        var march=Group().Order;
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Stop);
        Step(game,16);
        Require(Places().SequenceEqual(here) && Group().Order==march && Unit(leader).Halted &&
            game.Release(side,team)==3 && Unit(bound).CanRelease,"Halt oder Freigabe über den Zug");
        Step(game,16);
        Require(Unit(leader).Cell.X>here[0].X,"J setzt Marsch nicht fort");
        game.SetAutonomy(side,Autonomy.Independent);
        here=Places();
        game.Order(side,team,OrderKind.Hold);
        Step(game,80);
        Require(Group().Order?.Task==Mission.Hold && Places().SequenceEqual(here) &&
            game.Release(side,team)==0 && !Unit(bound).CanRelease,"V übernimmt persönlichen Posten, J erhält Zugstellung");
        Step(game,40);
        Require(Places().SequenceEqual(here) && Group().Order?.Task==Mission.Hold,"V ruft den alten Marsch zurück");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Advance,point:goal);
        Step(game,100);
        Require(Unit(leader).Cell==goal && Unit(soldier).Cell.Within(goal,Platoon.Radius),
            "Zugstellung lässt sich nicht ablösen");
        game.Order(side,team,OrderKind.Retreat);
        Step(game,3);
        game.Order(side,team,OrderKind.Stop);
        here=Places();
        Step(game,12);
        Require(Places().SequenceEqual(here) && game.Release(side,team)==team.Length,
            "Zugrückzug nicht angehalten");
        Step(game,160);
        Require(game.Observe(side).Members(1).All(p=>p.Automatic?.AfterRetreat==true),
            "Rückzug nach S und J verloren");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Advance,point:goal);
        Require(game.Observe(side).Members(1).All(p=>!p.Withdrawing),
            "Fortgesetzter Zugrückzug blockiert den nächsten Auftrag");
    }

    private static void ReplaceRetreat(Side side)
    {
        int X(int x)=>side==Blue ? x : 31-x;
        var game=Field(terrain:rows=>
        {
            for (int y=0;y<rows.Length;y++) rows[y][X(8)]=y%4==0 ? 'L' : '~';
        });
        int leader=Add(game,Kind.Infantry,new(X(17),8),side);
        int follower=Add(game,Kind.Infantry,new(X(18),7),side);
        int separate=Add(game,Kind.Infantry,new(X(18),9),side);
        int held=Add(game,Kind.Infantry,new(X(17),10),side);
        int halted=Add(game,Kind.Infantry,new(X(17),6),side);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Require(game.Enlist(side,[leader,follower,separate,held,halted])==null,"Zug zum Absetzen aufstellen");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Retreat);
        Step(game,4);
        Require(game.Observe(side).Members(1).All(p=>p.Withdrawing && p.CanTakeMission),
            "Laufender Zugrückzug bindet die Trupps persönlich");
        game.Order(side,[separate],OrderKind.Retreat);
        game.Order(side,[held],OrderKind.Hold);
        game.Order(side,[halted],OrderKind.Stop);
        var before=game.Observe(side);
        Require(before.Members(1).Count(p=>p.CanTakeMission)==2 &&
            game.DirectPlatoon(side,1,Mission.Attack)!=null &&
            game.Observe(side).Own.SequenceEqual(before.Own),"Abgelehnter Angriff ändert die Rückzugsaufträge");
        var goal=new Cell(X(23),8);
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Advance,point:goal);
        Require(Unit(follower) is { Withdrawing:false, Target:null } && Unit(separate).Withdrawing,
            "Zugmarsch unterscheidet gemeinsamen und persönlichen Rückzug nicht");
        Step(game,120);
        Require(Unit(leader).Cell==goal && Unit(follower).Cell.Within(goal,Platoon.Radius) &&
            Unit(separate).Automatic is { AfterRetreat:true, Trench:true } &&
            Unit(held).CanFollowPlatoon && Unit(halted).CanFollowPlatoon,
            "Abmarsch während des Rückzugs oder Vorrang der Einzelbefehle");
        Require(game.DirectPlatoon(side,1,Mission.Position,new(X(18),8))==null &&
            Unit(separate).CanFollowPlatoon && !Unit(separate).Withdrawing,
            "Neuer Zugauftrag löst abgeschlossenen Einzelrückzug");
    }

    private static void MixedAttack(Side side)
    {
        var game=Field();
        int leader=Add(game,Kind.Infantry,new(7,8),side);
        int troop=Add(game,Kind.Infantry,new(7,10),side);
        int gun=Add(game,Kind.Field,new(5,6),side);
        int enemy=Add(game,Kind.Infantry,new(12,8),side.Other());
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Require(game.Enlist(side,[leader,troop])==null,"Zug für gemischten Angriff");
        game.Order(side,[leader,troop,gun],OrderKind.Attack);
        Require(game.Observe(side).Platoons.Single().Order?.Task==Mission.Attack &&
            Unit(troop).Assignment?.ReferenceId==enemy && Unit(gun).Assignment is FireOrder,
            "F mit Geschütz erreicht den Zug oder das Geschütz nicht");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Stop);
        Require(Unit(gun).Assignment is FireOrder,"Halt beim Zug stoppt das Geschütz");
        game.Order(side,[gun],OrderKind.Stop);
        Require(game.Command(side.Other(),[enemy],new(20,8))==null,"Gegner abziehen");
        Step(game,12);
        Require(game.Observe(side.Other()).Own.Any(p=>p.Id==enemy) &&
            !game.Observe(side).Contacts.Any(p=>p.Id==enemy) && game.Release(side,game.Observe(side).Members(1).Where(p=>p.Assignment is PlatoonPause).Select(p=>p.Id))==2,
            "Sichtkontakt beim Halt nicht verloren oder J fehlt");
        Step(game,12);
        Require(game.Observe(side).Platoons.Single().Order?.Task==Mission.Hold &&
            Unit(leader).Cell==new Cell(7,8) && Unit(troop).Cell==new Cell(7,10),
            "J verfolgt einen nicht mehr sichtbaren Gegner");
    }

    private static void ReinforceFront(Side side)
    {
        Cell goal=new(12,9), threat=new(14,9);
        Cell[] line=[new(11,9),new(12,8),new(9,9),new(9,7),new(9,11),new(8,9)];
        foreach (var mission in new[]{Mission.Position,Mission.Capture,Mission.Attack})
        foreach (var tactic in new[]{MarchTactic.Closed,MarchTactic.Flexible,MarchTactic.Objective})
        foreach (var level in Enum.GetValues<Autonomy>())
        {
            var game=Field(terrain:rows=>{ rows[1][11]='.'; rows[goal.Y][goal.X]='*'; });
            game.SetAutonomy(side,level);
            var ids=line.Select(at=>Add(game,Kind.Infantry,at,side)).ToArray();
            int nest=Add(game,Kind.Nest,threat,side.Other());
            string label=$"Aufschließen · {side} · {mission} · {tactic} · {level}";
            int zone=Enumerable.Range(0,game.Map.Zones.Count).Single(i=>game.Map.Zones[i].Cell==goal);
            Require(game.Enlist(side,ids)==null && game.SetTactic(side,1,tactic)==null &&
                game.DirectPlatoon(side,1,mission,mission==Mission.Attack ? threat : goal,zone:zone)==null,label);
            Step(game,1);
            var first=game.Observe(side);
            Require(first.Members(1).Count(p=>p.LastAttack==1)==2,label+" · vordere Reihe");
            Step(game,4);
            var advancing=game.Observe(side).Members(1).ToDictionary(p=>p.Id);
            Require(Enumerable.Range(2,4).All(i=>advancing[ids[i]].Cell.X>line[i].X),
                label+" · hintere Reihe bleibt stehen");
            Step(game,15);
            var view=game.Observe(side);
            Require(view.Members(1).Count(p=>p.LastAttack>0)>=5 &&
                !game.Observe(side.Other()).Own.Any(p=>p.Id==nest),label+" · gemeinsames Feuer");
            Require(view.Platoons.Single().Order?.Task==(mission==Mission.Attack ? Mission.Hold : mission),
                label+" · Zugauftrag");
        }
    }

    private static void AttackAndSecure(Side side)
    {
        var game=Field();
        int leader=Add(game,Kind.Infantry,new(8,9),side);
        int troop=Add(game,Kind.Infantry,new(8,7),side);
        int post=Add(game,Kind.Infantry,new(10,11),side);
        int[] team=[leader,troop,post];
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Platoon Group()=>game.Observe(side).Platoons.Single();
        Require(game.Enlist(side,team)==null,"Zug für Angriff");
        game.Order(side,team,OrderKind.Advance,point:new(2,9));
        game.Order(side,[post],OrderKind.Hold);
        var before=game.Observe(side);
        Require(game.Order(side,team,OrderKind.Attack)=="Kein sichtbarer Gegner erreichbar" &&
            before.Own.SequenceEqual(game.Observe(side).Own) && before.Platoons.Single()==Group(),
            "F ohne Feindkontakt ersetzt Auftrag");
        int enemy=Add(game,Kind.Sandbags,new(13,9),side.Other(),20);
        Require(game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Attack)=="1. Zug · Angriff" &&
            Unit(troop).Assignment?.ReferenceId==enemy && Unit(post).Assignment is PlatoonAttack,"Angriff des Zugs");
        game.Order(side,[post],OrderKind.Hold);
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Stop);
        Step(game,12);
        Require(game.Release(side,game.Observe(side).Members(1).Where(p=>p.Assignment is PlatoonPause).Select(p=>p.Id))==2 && Unit(troop).Assignment?.ReferenceId==enemy &&
            Unit(post).CanRelease,"Angriff nach S und J fehlt");
        Step(game,50);
        var reached=Unit(leader).Cell;
        Require(Group().Order?.Task==Mission.Hold && reached.X>8 &&
            !game.Observe(side.Other()).Own.Any(p=>p.Id==enemy),"Zug sichert das erreichte Gebiet nicht");
        Step(game,80);
        Require(Unit(leader).Cell==reached && Unit(post).Cell==new Cell(10,11),"Rückkehr nach Angriff");

        var contact=new Cell(reached.X+4,reached.Y);
        int target=Add(game,Kind.Sandbags,contact,side.Other());
        game.Order(side,team,OrderKind.Attack);
        Require(Group().Order?.Task==Mission.Attack && game.DirectPlatoon(side,1,Mission.Patrol,contact,contact)!=null &&
            Unit(leader).Assignment?.ReferenceId==target,"Abgelehnter Auftrag beendet Angriff");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Hold);
        Require(game.Observe(side).Members(1).All(p=>p.Target==null && p.Assignment?.Kind!=OrderKind.Attack),
            "Zugstellung lässt Angreifer weiterlaufen");
        game.Order(side,[troop],OrderKind.Attack);
        Require(Unit(troop).Assignment?.Kind==OrderKind.Attack && Group().Order?.Task==Mission.Hold,
            "Einzelangriff überschreibt Zugstellung");
        Require(game.Dismantle(side.Other(),target)==null,"Feindkontakt entfernen");
        Step(game,25);
        Require(Group().Order?.Task==Mission.Hold && Unit(leader).Cell!=contact &&
            Unit(troop) is { Target:null, Assignment.Kind:OrderKind.Hold },
            "Einzelangriff hält nach Kontaktverlust den erreichten Platz");
    }
}
