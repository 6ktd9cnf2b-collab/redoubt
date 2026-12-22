using Redoubt;

internal static partial class TrafficChecks
{
    private static void MarchCombat(Side side)
    {
        Cell start=new(10,6), end=new(19,6);
        foreach (var kind in Enum.GetValues<Kind>().Where(k=>k.GroundTroop()))
        {
            var game=Course(side);
            int id=Place(game,side,start,kind);
            int enemy=Place(game,side.Other(),new(10,7),Kind.Nest);
            Check(game.Command(side,[id],end)==null,"Rechtsklick");
            Step(game,side);
            var unit=Unit(game,side,id);
            if (kind==Kind.Medic)
            {
                Check(unit.Cell!=start && !unit.Firing(game.Tick),"Unbewaffneter Sanitäter bleibt stehen");
                continue;
            }
            Check(unit.Cell==start && unit.Target==end && unit.Firing(game.Tick) &&
                unit.Health<unit.Stats.Health && Unit(game,side.Other(),enemy).Health<Kind.Nest.Info().Health,
                $"Feuerwechsel vor dem ersten Schritt · {kind}");
            Step(game,side,2);
            Check(Unit(game,side,id).Cell!=start,"Nachladen blockiert Marsch");
            Check(game.Dismantle(side.Other(),enemy)==null,"MG abbauen");
            Step(game,side,32);
            Check(Unit(game,side,id).Cell==end,"Marsch nach Feuerwechsel · "+kind);
        }

        var approach=Course(side);
        int moving=Place(approach,side,start);
        int following=Place(approach,side,new(8,6));
        int defender=Place(approach,side.Other(),new(15,6),Kind.Pioneer);
        approach.Order(side.Other(),[defender],OrderKind.Hold);
        approach.Command(side,[moving],end);
        Step(approach,side);
        Check(Unit(approach,side,moving).Cell==new Cell(11,6) && !Unit(approach,side,moving).Firing(approach.Tick),
            "Halt vor Erreichen der Waffenreichweite");
        Step(approach,side,3);
        var firstShot=Unit(approach,side,moving);
        var follower=Unit(approach,side,following);
        Check(firstShot.LastAttack==approach.Tick && firstShot.MoveAt>approach.Tick &&
            !Battle.TravelObstacles(approach.Observe(side),follower).Contains(firstShot.Cell),
            "Schuss im laufenden Schritt sperrt den Weg");
        Step(approach,side,4);
        var fighting=Unit(approach,side,moving);
        Check(fighting.Cell==new Cell(13,6) && fighting.Target==end && fighting.LastAttack==8 &&
            (approach.Observe(side).Impacts.Any(i=>i.From==fighting.Cell && i.At==new Cell(15,6)) ||
                approach.Observe(side).Throws.Any(t=>t.From==fighting.Cell)),
            "Während des Nachladens vorgehen und weiterfeuern");

        foreach (bool ordered in new[]{false,true})
        {
            var choice=Course(side);
            int shooter=Place(choice,side,start,Kind.Sniper);
            Cell obstacle=new(11,6), flank=new(10,8);
            int blocker=Place(choice,side.Other(),obstacle,Kind.Pioneer);
            int flame=Place(choice,side.Other(),flank,Kind.Flame);
            choice.Order(side.Other(),[blocker,flame],OrderKind.Hold);
            if (ordered) choice.Order(side,[shooter],OrderKind.Attack,point:flank);
            else choice.Command(side,[shooter],end);
            Step(choice,side);
            Check(choice.Observe(side).Impacts.Any(i=>i.From==start && i.At==(ordered ? flank : obstacle)),
                "Angriffsziel vor Wegsperre vor Flankenkontakt");
        }

        foreach (char terrain in new[]{'O','L','#','~'})
        {
            var sheltered=Course(side,rows=>rows[6][11]=terrain);
            var target=new Cell(19,10);
            int walkerId=Place(sheltered,side,start);
            Place(sheltered,side.Other(),new(12,8),Kind.Nest);
            sheltered.Command(side,[walkerId],target);
            Step(sheltered,side,2);
            var p=Unit(sheltered,side,walkerId);
            Check(p.Target==target && p.Garrisoned==(terrain=='#') &&
                (p.Cell==new Cell(11,6))==(terrain!='~'),$"Gedeckter Weg mit Ausgang · {terrain} · {p.Cell}");
            Step(sheltered,side,50);
            Check(Unit(sheltered,side,walkerId).Cell==target,"Deckung unterbricht Marsch");
        }

        // An issued D is still active when its trench collapses. A
        // subsequent explicit V at the same place must instead stay put.
        foreach (bool hold in new[]{false,true})
        {
            var collapse=Course(side,rows=>{ rows[6][10]='~'; rows[6][12]='O'; });
            int owner=Place(collapse,side,start);
            int battery=Place(collapse,side.Other(),new(5,6),Kind.Light);
            collapse.Order(side,[owner],OrderKind.Cover);
            if (hold) collapse.Order(side,[owner],OrderKind.Hold);
            Check(collapse.Command(side.Other(),[battery],start)==null,"Graben beschießen");
            Step(collapse,side);
            collapse.StopBarrage(side.Other());
            Step(collapse,side,23);
            Check(collapse.Observe(side).Breaches.Contains(start) &&
                Unit(collapse,side,owner).Cell==(hold ? start : new Cell(12,6)),"Deckungsverlust und Gegenbefehl");
        }

        var column=Course(side);
        Cell behind=new(9,6);
        int rear=Place(column,side,behind);
        int front=Place(column,side,start);
        Place(column,side.Other(),new(13,6),Kind.Pioneer);
        column.Command(side,[front],end);
        column.Command(side,[rear],new(17,6));
        Step(column,side);
        Check(Unit(column,side,front).Cell==start && Unit(column,side,rear).Cell!=behind,
            "Nachzügler wartet trotz freiem Weg neben dem feuernden Trupp");

        foreach (var order in new[]{OrderKind.Capture,OrderKind.Patrol,OrderKind.Advance,OrderKind.Cover})
        {
            var game=Course(side,rows=>rows[end.Y][end.X]='O');
            int id=Place(game,side,start);
            game.Add(side.Other(),Kind.Pioneer,new(10,9),0,13);
            game.Order(side,[id],order,zone:1,point:end,end:start);
            var before=Unit(game,side,id);
            Check(before.Assignment?.Kind==order && before.Target!=null,"Auftrag vor Sichtkontakt · "+order);
            Step(game,side);
            var firing=Unit(game,side,id);
            Check(firing.Target==before.Target && firing.Assignment==before.Assignment &&
                (order==OrderKind.Cover ? firing.Cell!=start : firing.LastAttack==1),
                "Sichtkontakt ohne Beschuss · "+order);
            Step(game,side);
            Check(Unit(game,side,id).Cell!=start,"Kein Weitermarsch · "+order);
        }

        var platoon=Course(side);
        int guide=Place(platoon,side,new(12,6),Kind.Infantry);
        int squad=Place(platoon,side,start);
        Place(platoon,side.Other(),new(10,9),Kind.Pioneer);
        Check(platoon.Enlist(side,[guide,squad])==null &&
            platoon.DirectPlatoon(side,1,Mission.Position,end)==null,"Zugauftrag");
        Step(platoon,side);
        var member=Unit(platoon,side,squad);
        Check(member.Cell==start && member.LastAttack==1 && member.Station!=null &&
            platoon.Observe(side).Platoons[0].Order?.Goal==end,"Feindkontakt im Zug");

        var march=Course(side);
        int walker=Place(march,side,start);
        int sniper=Place(march,side.Other(),new(10,10),Kind.Sniper);
        march.Order(side.Other(),[sniper],OrderKind.Hold);
        march.Command(side,[walker],end);
        Step(march,side,4);
        var hit=Unit(march,side,walker);
        Check(hit.Health<hit.Stats.Health && hit.Cell==new Cell(12,6) && hit.Target==end &&
            !hit.Firing(march.Tick),"Gegner außerhalb der Waffenreichweite verfolgt");

        var retreat=Course(side);
        int withdrawing=Place(retreat,side,start);
        Place(retreat,side.Other(),new(10,7),Kind.Nest);
        retreat.Order(side,[withdrawing],OrderKind.Retreat);
        Step(retreat,side);
        var leaving=Unit(retreat,side,withdrawing);
        Check(leaving.Cell!=start && leaving.LastAttack==1 && leaving.Assignment?.Kind==OrderKind.Retreat,
            "Rückzug muss unter Feuer weiterlaufen");

        var shells=Course(side);
        int troop=Place(shells,side,start);
        int gun=Place(shells,side.Other(),new(13,0),Kind.Field);
        shells.Command(side,[troop],end);
        Check(shells.Command(side.Other(),[gun],new(13,6))==null,"Artillerieauftrag");
        Step(shells,side,10);
        var shelled=Unit(shells,side,troop);
        Check(shelled.Health<shelled.Stats.Health && shelled.Cell==new Cell(14,6) && shelled.Target==end &&
            !shelled.Firing(shells.Tick),"Artillerietreffer unterbricht Marsch");
    }
}
