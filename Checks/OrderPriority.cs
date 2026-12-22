using Redoubt;

internal static partial class PlatoonChecks
{
    private static void MixedOrders(Side side)
    {
        var game=Field();
        int leader=Add(game,Kind.Infantry,new(10,9),side);
        int soldier=Add(game,Kind.Infantry,new(7,9),side);
        int medic=Add(game,Kind.Medic,new(9,8),side);
        int gun=Add(game,Kind.Field,new(5,9),side);
        int plane=Add(game,Kind.Biplane,new(4,4),side);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Platoon Group()=>game.Observe(side).Platoons.Single();
        var goal=new Cell(11,7);
        Require(game.Enlist(side,[leader,soldier,medic])==null && game.Command(side,[plane],goal)==null &&
            game.Command(side,[gun],goal)==null,"Gemischte Auswahl vorbereiten");
        game.Order(side,[soldier],OrderKind.Hold);
        game.Order(side,[leader,soldier,medic,gun],OrderKind.Advance,point:goal);
        Require(Group().Order?.Task==Mission.Position && Unit(leader).Target==null,"Geschütz ändert Zugmarsch");
        int[] all=[leader,soldier,medic,gun,plane];
        game.Order(side,all,OrderKind.Patrol,point:goal,end:new(18,9));
        Require(Group().Order?.Task==Mission.Patrol && Unit(soldier).CanFollowPlatoon,"Patrouille löst Stellung");
        game.Order(side,all,OrderKind.Capture,0);
        Require(Group().Order?.Task==Mission.Capture && Unit(plane).Target==goal,"Einnahme stört Flugauftrag");
        game.Order(side,all,OrderKind.Retreat);
        Require(Group().Order?.Task==Mission.Retreat && Unit(medic).Assignment?.Kind==OrderKind.Retreat &&
            Unit(soldier).Withdrawing && Unit(gun).Assignment is FireOrder &&
            Unit(plane).Target==null,"Rückzug übergeht Zugbindung, Feuerauftrag oder Rückflug");
        game.Order(side,[leader,medic,gun],OrderKind.Advance,point:goal);
        Require(Unit(medic).Assignment is MarchOrder && Unit(leader).Assignment is MarchOrder &&
            Unit(soldier).Withdrawing,"Teilauswahl erteilt Zugauftrag");
    }

    private static void LocalRepair(Side side)
    {
        var game=Field();
        game.SetAutonomy(side,Autonomy.Support);
        int leader=Add(game,Kind.Infantry,new(10,9),side);
        int pioneer=Add(game,Kind.Pioneer,new(7,9),side);
        int nest=Add(game,Kind.Nest,new(5,9),side,10);
        Piece Crew()=>game.Observe(side).Own.Single(p=>p.Id==pioneer);
        Require(game.Enlist(side,[leader,pioneer])==null &&
            game.DirectPlatoon(side,1,Mission.Defend,new(10,9))==null,"Örtliche Verteidigung vorbereiten");
        game.Advance();
        Require(Crew().Repairing==nest,"Keine Reparatur am Posten");
        int attacker=Add(game,Kind.Nest,new(7,8),side.Other());
        game.Advance();
        Require(Crew().Repairing==null && Crew().LastAttack==game.Tick,
            "Automatische Reparatur verdrängt Verteidigung des Postens");
        Require(game.Dismantle(side.Other(),attacker)==null,"Gegnerisches MG-Nest abbauen");
        game.Advance();
        Require(Crew().Repairing==nest,"Nach dem Gefecht fehlt die örtliche Reparatur");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Advance,point:new(23,9));
        Step(game,18);
        Require(Crew().Repairing==null && Crew().Cell.X>7 && Crew().Station!=null,
            "Automatische Reparatur hält Pionier beim Abmarsch zurück");
    }

    private static void RetreatPriority(Side side)
    {
        var game=Field();
        game.SetAutonomy(side,Autonomy.Support);
        int leader=Add(game,Kind.Infantry,new(10,9),side);
        int pioneer=Add(game,Kind.Pioneer,new(7,9),side);
        int repair=Add(game,Kind.Pioneer,new(13,9),side);
        int warned=Add(game,Kind.Infantry,new(10,6),side);
        int held=Add(game,Kind.Infantry,new(10,12),side);
        int halted=Add(game,Kind.Medic,new(7,12),side);
        int patrol=Add(game,Kind.Sniper,new(13,12),side);
        int post=Add(game,Kind.Nest,new(5,9),side,100);
        var site=new Cell(14,9);
        int manual=Add(game,Kind.Nest,site,side,100);
        int gun=Add(game,Kind.Field,new(16,6),side.Other());
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Require(game.Enlist(side,[leader,pioneer,repair,warned,held,halted,patrol])==null &&
            game.DirectPlatoon(side,1,Mission.Defend,Unit(leader).Cell)==null &&
            game.Command(side,[repair],site)==null && game.Command(side.Other(),[gun],Unit(warned).Cell)==null,
            "Verteidigung mit Reparatur und Beschuss");
        game.Order(side,[held],OrderKind.Hold);
        game.Order(side,[halted],OrderKind.Stop);
        game.Order(side,[patrol],OrderKind.Patrol,point:new(13,12),end:new(18,12));
        game.Advance();
        Require(Unit(pioneer).Repairing==post && Unit(repair).RepairOrder==manual &&
            Unit(warned).Response is { Shell:true },"Örtliche Reaktionen vor dem Rückzug");
        int warning=Unit(warned).WarningUntil;
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Retreat);
        Require(Unit(pioneer) is { Repairing:null, Assignment.Kind:OrderKind.Retreat } &&
            Unit(warned) is { Response:null, Assignment.Kind:OrderKind.Retreat } &&
            Unit(warned).WarningUntil==warning,"Automatik verhindert Zugrückzug");
        Require(Unit(repair).RepairOrder==manual && Unit(held).Withdrawing &&
            Unit(halted).Withdrawing && Unit(patrol).Assignment?.Kind==OrderKind.Patrol,
            "Rückzug verdrängt Einzelauftrag");
    }

    private static void SerreCover()
    {
        // First platoon east of the craters at the German HQ, Serre.
        var map=Somme.SerreSections;
        Cell origin=new(77,20);
        Cell[] cells=[origin,new(75,16),new(77,17),new(79,18),new(74,18),new(81,20),new(72,20),
            new(74,20),new(79,21),new(74,22),new(76,22),new(75,24),new(77,24)];
        Kind[] roster=[Kind.Infantry,Kind.Infantry,Kind.Infantry,Kind.Infantry,Kind.Infantry,
            Kind.Infantry,Kind.Flame,Kind.Flame,Kind.Sniper,Kind.Sniper,Kind.Pioneer,Kind.Medic];
        foreach (var level in Enum.GetValues<Autonomy>())
        {
            var game=new Battle(map,1916,BattleRules.FreePractice,map.Starts.Where(s=>s.Kind==Kind.HQ));
            game.SetAutonomy(Blue,level);
            var ids=roster.Select((kind,i)=>Add(game,kind,cells[i])).ToArray();
            Require(game.Enlist(Blue,ids)==null,"Vollständiger Zug bei Serre");
            var session=new Session(()=>game,Blue,Difficulty.Normal);
            session.Select(ids,false);
            Require(session.Command(origin)=="1. Zug · Position","Position beim gegnerischen HQ");
            game.Advance();
            Require(session.Order(session.Selection,OrderKind.Cover)=="1. Zug · Deckung","Deckung als Zugauftrag");
            Piece[] Team()=>session.View.Members(1).OrderBy(p=>p.Id).ToArray();
            Require(Team().Select(p=>p.Station).Distinct().Count()==12 && Team().All(p=>p.Station!=null),
                "Deckungsziele nicht eindeutig reserviert");
            Step(game,100);
            var view=session.View;
            var posts=Team().Select(p=>p.Cell).ToArray();
            Require(posts.Distinct().Count()==12 && posts.All(view.Shelter) &&
                view.Platoons.Single().Status(view)=="Deckung · 12/12",
                $"Serre · {level} · {posts.Count(view.Shelter)}/12 in Deckung");
            for (int tick=100;tick<280;tick++)
            {
                game.Advance();
                Require(Team().Select(p=>p.Cell).SequenceEqual(posts),$"Serre · {level} · Deckung verlassen bei {game.Tick}");
            }
            Require(session.Command(origin)=="1. Zug · Position","Deckung durch neue Position ersetzen");
            Step(game,100);
            Require(Team()[0].Cell==origin,"Nach Deckung zum HQ marschieren");
            if (level!=Autonomy.Support) continue;
            session.Order(ids,OrderKind.Retreat);
            Step(game,550);
            var line=Team().Select(p=>p.Cell).ToArray();
            Require(Team().All(p=>p.Automatic?.AfterRetreat==true),"Serre · Rückzug abgeschlossen");
            foreach (var posture in new[]{Posture.Kneel,Posture.Prone,Posture.Auto})
            {
                game.SetPosture(Blue,ids,posture);
                Step(game,60);
                Require(Team().Select(p=>p.Cell).SequenceEqual(line) && Team().All(p=>
                    p.Preference==posture && p.Automatic?.AfterRetreat==true && session.View.Shelter(p.Cell)),
                    $"Serre · {posture} löst Rückzug auf");
            }
            Require(session.Release()==12,"Rückzug nicht mehr freigebbar");
        }
    }

    private static void CoverPriority(Side side)
    {
        var empty=Field();
        int guide=Add(empty,Kind.Infantry,new(10,9),side);
        int squad=Add(empty,Kind.Infantry,new(12,9),side);
        Require(empty.Enlist(side,[guide,squad])==null &&
            empty.DirectPlatoon(side,1,Mission.Position,new(22,9))==null &&
            empty.Order(side,[guide,squad],OrderKind.Cover)=="Keine freie Deckung erreichbar" &&
            empty.Observe(side).Platoons.Single().Order?.Task==Mission.Position,
            "Erfolglose Deckungssuche löscht den Zugauftrag");

        var game=Field(terrain:rows=>{ rows[9][9]='O'; rows[9][15]='O'; rows[12][15]='O'; rows[5][10]='#'; });
        int leader=Add(game,Kind.Infantry,new(9,9),side);
        int held=Add(game,Kind.Infantry,new(11,9),side);
        int halted=Add(game,Kind.Sniper,new(12,9),side);
        int guard=Add(game,Kind.Infantry,new(10,6),side);
        int medic=Add(game,Kind.Medic,new(15,9),side);
        int gun=Add(game,Kind.Field,new(5,9),side);
        int patient=Add(game,Kind.Infantry,new(12,8),side,30);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        int[] ids=[leader,held,halted,guard,medic];
        Require(game.Enlist(side,ids)==null && game.DirectPlatoon(side,1,Mission.Patrol,new(12,7),new(22,7))==null &&
            game.Command(side,[guard],new(10,5),occupy:true)==null,"Patrouille und Hausbesatzung");
        game.Order(side,[held,halted],OrderKind.Cover);
        Require(game.Observe(side).Platoons.Single().Order?.Task==Mission.Patrol &&
            Unit(held).Assignment?.Kind==OrderKind.Cover,"Teilauswahl ersetzt Patrouille");
        game.Order(side,[held],OrderKind.Hold);
        game.Order(side,[halted],OrderKind.Stop);
        game.Order(side,[patient],OrderKind.Hold);
        game.SetAutonomy(side,Autonomy.Support);
        var before=Unit(gun);
        Require(game.Order(side,[..ids,gun],OrderKind.Cover)=="1. Zug · Deckung" &&
            Unit(held).CanFollowPlatoon && Unit(halted).CanFollowPlatoon,"Zug und Geschütz");
        game.Order(side,[held],OrderKind.Hold);
        game.Order(side,[halted],OrderKind.Stop);
        Step(game,24);
        Require(Unit(held).CanRelease && Unit(halted).Halted && Unit(guard).BoundToHouse &&
            Unit(leader).Cell==new Cell(9,9) && Unit(medic).Cell==new Cell(15,9) && Unit(gun)==before,
            "Deckung verdrängt Einzelauftrag oder Sanitäter verlässt seinen Platz");
        int neighbour=Add(game,Kind.Infantry,new(16,9),side,30);
        game.Order(side,[neighbour],OrderKind.Hold);
        game.Advance();
        Require(Unit(medic).Treating==neighbour && Unit(neighbour).Health>30 && Unit(patient).Health==30,
            "Sanitäter in Deckung versorgt nur benachbarte Verwundete");
        Require(game.Release(side,ids)==2,"Freigabe hebt Zugdeckung auf");
        Step(game,45);
        var view=game.Observe(side);
        Require(view.Platoons.Single().Status(view)=="Deckung · 3/4" &&
            view.Members(1).Count(p=>p.Cell==new Cell(15,12))==1,"Freier Deckungsplatz oder Wartender fehlt");
        int posted=view.Members(1).Single(p=>p.Cell==new Cell(15,12)).Id;
        int waiting=posted==held ? halted : held;
        Require(game.Command(side,[posted],new(20,12))==null,"Deckungsplatz räumen");
        Step(game,60);
        Require(Unit(waiting).Cell==new Cell(15,12),"Frei gewordene Deckung nicht nachbesetzt");
    }

    private static void OccupiedCover(Side side)
    {
        var game=Field(terrain:rows=>{ rows[9][12]='O'; rows[9][5]='O'; rows[14][10]='O'; });
        int leader=Add(game,Kind.Infantry,new(10,9),side);
        int soldier=Add(game,Kind.Infantry,new(10,14),side);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        Require(game.Enlist(side,[leader,soldier])==null &&
            game.DirectPlatoon(side,1,Mission.Cover)==null && Unit(leader).Station==new Cell(12,9),
            "Nächste Deckung nicht reserviert");
        int guard=Add(game,Kind.Infantry,new(12,9),side);
        game.Order(side,[guard],OrderKind.Hold);
        Step(game,35);
        Require(Unit(leader).Cell==new Cell(5,9) && Unit(soldier).Cell==new Cell(10,14) &&
            Unit(guard).Cell==new Cell(12,9),"Verlorenen Platz ersetzen und belegte Deckung halten");
    }

    private static void TemporaryCover(Side side)
    {
        var house=Field(terrain:rows=>rows[9][10]='#');
        int command=Add(house,Kind.Infantry,new(10,10),side);
        int guard=Add(house,Kind.Infantry,new(13,10),side);
        Require(house.Enlist(side,[command,guard])==null &&
            house.Command(side,[command],new(10,9),occupy:true)==null &&
            house.DirectPlatoon(side,1,Mission.Position,new(23,10))==null && house.Observe(side).Own.Single(p=>p.Id==command).HasHouseOrder,"Persönlichen Einzug übergangen");
        house.Order(side,[command],OrderKind.Cover);
        Require(house.DirectPlatoon(side,1,Mission.Position,new(23,10))==null,
            "Deckungssuche des Zugs verhindert neuen Zugauftrag");

        foreach (bool guide in new[]{false,true})
        foreach (bool shell in new[]{false,true})
        {
            var game=Field(terrain:rows=>rows[9][10]='#');
            game.SetAutonomy(side,Autonomy.Protection);
            int leader=Add(game,Kind.Infantry,new(guide ? 10 : 13,10),side);
            int soldier=Add(game,Kind.Infantry,new(guide ? 13 : 10,10),side);
            int id=guide ? leader : soldier;
            Piece Unit()=>game.Observe(side).Own.Single(p=>p.Id==id);
            Require(game.Enlist(side,[leader,soldier])==null,"Zug für Deckung");
            if (shell)
            {
                int gun=Add(game,Kind.Field,new(4,10),side.Other());
                Require(game.Command(side.Other(),[gun],Unit().Cell)==null,"Beschuss bei Haus");
                game.Advance();
                game.Dismantle(side.Other(),gun);
            }
            else game.Order(side,[id],OrderKind.Cover);
            game.Advance();
            Require(Unit().Garrisoned,"Haus nicht als Deckung genutzt");
            var goal=new Cell(23,10);
            Require(game.DirectPlatoon(side,1,Mission.Position,goal)==null,"Zugauftrag nach Deckung abgewiesen");
            Step(game,100);
            Require(!Unit().Garrisoned && Unit().Cell.Within(goal,Platoon.Radius),
                $"Haus blockiert Anschluss · {side} · Zug {guide} · Beschuss {shell}");
        }
    }
}
