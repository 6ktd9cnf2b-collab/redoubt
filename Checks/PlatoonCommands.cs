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

    private static void SupportSeparatedSquads(Side side)
    {
        var flat=new Relief(0,1,new float[2,2]);
        Cell front=new(14,9), threat=new(17,9);
        foreach (var command in new[]{"F","Rechtsklick","Sammeln","Marsch"})
        foreach (var level in Enum.GetValues<Autonomy>())
        {
            var game=Field(hollow:flat);
            var session=new Session(()=>game,side,Difficulty.Normal);
            int lead=Add(game,Kind.Infantry,front,side);
            int left=Add(game,Kind.Infantry,new(6,7),side);
            int right=Add(game,Kind.Infantry,new(6,11),side);
            int patrol=Add(game,Kind.Infantry,new(4,14),side);
            int[] team=[lead,left,right,patrol];
            int enemy=Add(game,Kind.Infantry,threat,side.Other());
            string label=$"Getrennter Zug · {side} · {command} · {level}";
            Piece Unit(int id)=>session.View.Own.Single(p=>p.Id==id);
            Require(game.Enlist(side,team)==null && Unit(lead).Sees(threat,0) &&
                !Unit(left).Sees(threat,0) && !Unit(right).Sees(threat,0),label+" · nur Spitze sieht Gegner");
            game.SetAutonomy(side,level,team);
            game.Order(side,[patrol],OrderKind.Patrol,point:new(4,14),end:new(7,14));
            session.Select(team,false);
            if (command=="F") session.Order(team,OrderKind.Attack);
            if (command=="Rechtsklick") session.Command(threat);
            if (command=="Marsch") session.Order(team,OrderKind.Advance,point:front);
            var order=session.View.Platoons.Single().Order;
            if (command is "F" or "Rechtsklick")
            {
                Require(order?.Task==Mission.Attack && Unit(left).Assignment?.ReferenceId==enemy &&
                    Unit(right).Assignment?.ReferenceId==enemy,label+" · Angriff erreicht Nachzügler nicht");
                session.Order(team,OrderKind.Stop);
                Step(game,3);
                Require(session.Release()==3 && Unit(left).Assignment?.ReferenceId==enemy &&
                    Unit(right).Assignment?.ReferenceId==enemy,label+" · nach Halt fortsetzen");
            }
            session.Select([],false);
            Step(game,5);
            Require(Unit(lead).Firing(game.Tick) && Unit(left).Cell.X>6 && Unit(right).Cell.X>6 &&
                Unit(left).LastAttack<0 && Unit(right).LastAttack<0,label+" · Nachrücken ohne Blindfeuer");
            Step(game,30);
            Require(Unit(left).LastAttack>0 && Unit(right).LastAttack>0 &&
                Unit(patrol).Assignment?.Kind==OrderKind.Patrol,label+" · gemeinsames Feuer und Einzelauftrag");
            if (command is "Sammeln" or "Marsch")
                Require(session.View.Platoons.Single().Order==order,label+" · Zugauftrag ersetzt");
        }

        var woods=Field(terrain:rows=>rows[9][15]='T',hollow:flat);
        int scout=Add(woods,Kind.Infantry,new(17,6),side);
        int sniper=Add(woods,Kind.Sniper,new(12,9),side);
        Add(woods,Kind.Infantry,threat,side.Other());
        Piece Shooter()=>woods.Observe(side).Own.Single(p=>p.Id==sniper);
        Require(woods.Enlist(side,[scout,sniper])==null && !Shooter().Sees(threat,0) &&
            Shooter().Stats.Reaches(Shooter().Cell,threat) &&
            woods.Order(side,[sniper],OrderKind.Attack)=="Kein sichtbarer Gegner erreichbar",
            "Einzelangriff hinter einem Baum");
        woods.Order(side,[scout,sniper],OrderKind.Attack);
        Step(woods,20);
        Require(Shooter().LastAttack>0 && Shooter().Sees(threat,woods.Tick),
            "Scharfschütze in Reichweite sucht keine freie Schusslinie");

        var field=Field(hollow:flat);
        int first=Add(field,Kind.Infantry,new(6,7),side);
        int second=Add(field,Kind.Infantry,new(6,11),side);
        int point=Add(field,Kind.Infantry,front,side);
        Add(field,Kind.Infantry,threat,side.Other());
        int[] group=[first,second,point];
        Piece Rear()=>field.Observe(side).Own.Single(p=>p.Id==first);
        Require(field.Enlist(side,[first,second])==null && field.Enlist(side,[point])==null &&
            field.Observe(side).Contacts.Any(p=>p.Cell==threat) &&
            field.DirectPlatoon(side,1,Mission.Attack)!=null,"Fremder Zug meldet Kontakt");
        Step(field,4);
        Require(Rear().Cell.X==6,"Fremder Kontakt zieht den Zug ab");
        Require(field.Disband(side,2)==null && field.Enlist(side,group)==null,"Spitze dem Zug zuordnen");
        field.Order(side,[point],OrderKind.Hold);
        Step(field,4);
        Require(Rear().Cell.X>6 && field.Observe(side).Own.Single(p=>p.Id==point).Cell==front,
            "Angegriffenen Einzelposten unterstützen, ohne ihn abzuziehen");
        foreach (var command in new[]{OrderKind.Stop,OrderKind.Hold})
        {
            field.Order(side,group,command);
            var here=Rear().Cell;
            Step(field,5);
            Require(Rear().Cell==here,"Nachrücken trotz "+command);
            if (command==OrderKind.Stop) Require(field.Release(side,group)==2,"Zug ohne Einzelposten freigeben");
        }
        Require(field.DirectPlatoon(side,1,Mission.Attack)==null && Rear().Assignment is PlatoonAttack &&
            field.Detach(side,1,[point])==null,"Einzigen Beobachter aus dem angreifenden Zug lösen");
        Step(field,3);
        Require(field.Observe(side).Contacts.Any(p=>p.Cell==threat) &&
            field.Observe(side).Platoons.Single().Order?.Task==Mission.Hold && Rear().Target==null,
            "Zug verfolgt den Kontakt eines ausgeschiedenen Beobachters");

        var plain=Field();
        int back=Add(plain,Kind.Infantry,new(6,7),side);
        int ahead=Add(plain,Kind.Infantry,front,side);
        int target=Add(plain,Kind.Infantry,threat,side.Other());
        Add(plain,Kind.Infantry,new(6,3),side);
        int other=Add(plain,Kind.Infantry,new(6,1),side.Other());
        Require(plain.Enlist(side,[back,ahead])==null && plain.Observe(side).Contacts.Any(p=>p.Id==other) &&
            plain.DirectPlatoon(side,1,Mission.Attack)==null &&
            plain.Observe(side).Members(1).All(p=>p.Assignment?.ReferenceId==target),
            "F zieht den hinteren Trupp zu einem näheren Kontakt außerhalb des Zugs");
    }

    private static void AidAfterRecall(Side side,bool interrupt)
    {
        var map=Somme.Pozieres;
        var game=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
        int x=side==Blue ? 23 : 52;
        int guide=Add(game,Kind.Infantry,new(x,4),side);
        int medic=Add(game,Kind.Medic,new(x,5),side);
        Require(game.Enlist(side,[guide,medic])==null && game.DirectPlatoon(side,1,Mission.Retreat)==null,
            "Rückzug zum Sanitätsposten");
        Step(game,125);
        Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
        var post=Unit(medic).Cell;
        Require(Unit(medic) is { SupportingRetreat:true,Automatic.Trench:true,Target:null },"Sanitätsposten");
        Cell Behind(int dx,int dy)=>new(post.X+(side==Blue ? -dx : dx),post.Y+dy);
        int safe=Add(game,Kind.Infantry,Behind(2,0),side,136);
        int severe=Add(game,Kind.Infantry,Behind(3,-2),side,110);
        int mg=Add(game,Kind.Nest,Behind(6,-2),side.Other());
        game.Order(side,[safe,severe],OrderKind.Stop);
        bool treated=false;
        for (int i=1;i<=180;i++)
        {
            if (i==24) Require(game.Dismantle(side.Other(),mg)==null,"Feuerbereich freigeben");
            game.Advance();
            var view=game.Observe(side);
            var helper=Unit(medic);
            string label=$"Pozières 1916 {side} · Schritt {game.Tick} · Sanitäter {helper.Cell}";
            if (helper.Treating!=null)
            {
                var reserved=new HashSet<Cell>();
                Battle.ReservePlaces(helper,reserved);
                Require(reserved.Contains(post) && !view.Own.Any(p=>p.Id!=medic && p.Cell==post),label+" · Posten");
            }
            if (i<24)
            {
                var gun=view.Contacts.Single(p=>p.Id==mg);
                Require(!gun.Threatens(helper.Cell) && Board.Cardinal(Unit(severe).Cell).All(gun.Threatens) &&
                    helper.Treating!=severe && (i!=1 || helper.Treating==safe),label+" · bekannter Feuerbereich");
                continue;
            }
            if (helper.Treating!=severe) continue;
            Require(Unit(safe).Health==140,label+" · erster Patient");
            if (!Unit(severe).ReceivingAid(helper,game.Tick)) continue;
            treated=true;
            if (!interrupt) continue;
            int health=Unit(severe).Health;
            game.Order(side,[medic],OrderKind.Stop);
            Step(game,16);
            Require(Unit(medic) is { Halted:true,Treating:null } && Unit(medic).Cell==helper.Cell &&
                Unit(severe).Health==health,label+" · S unterbricht Hilfe");
            return;
        }
        Require(treated && !interrupt && Unit(severe).Health==140 && Unit(medic).Cell==post &&
            Unit(medic) is { Treating:null,Automatic.MedicPost:null },"Versorgung und Rückkehr");
    }

    private static void AidOnContact(Side side)
    {
        foreach (var level in Enum.GetValues<Autonomy>())
        foreach (bool march in new[]{false,true})
        {
            var game=Field(hollow:new Relief(0,1,new float[2,2]));
            Cell front=new(14,9),enemy=new(17,9);
            int guide=Add(game,Kind.Infantry,new(6,8),side);
            int medic=Add(game,Kind.Medic,new(5,9),side);
            int busy=Add(game,Kind.Medic,new(4,13),side);
            int lead=Add(game,Kind.Infantry,front,side);
            int[] team=[guide,medic,busy,lead];
            string label=$"Sanitäter bei Kontakt · {side} · {level} · {(march ? "Marsch" : "Sammeln")}";
            Piece Unit(int id)=>game.Observe(side).Own.Single(p=>p.Id==id);
            Platoon Group()=>game.Observe(side).Platoons.Single();
            Require(game.Enlist(side,team)==null && Group().Leader==guide,label);
            game.SetAutonomy(side,level,team);
            if (march) Require(game.DirectPlatoon(side,1,Mission.Position,new(8,7))==null,label+" · Marschziel");
            game.Order(side,[busy],OrderKind.Patrol,point:new(4,13),end:new(7,13));
            game.Order(side,[lead],OrderKind.Hold);
            var order=Group().Order;
            Add(game,Kind.Infantry,enemy,side.Other());
            Require(!Unit(medic).Sees(enemy,0) && !Unit(guide).Sees(enemy,0),label+" · nur Spitze sieht Gegner");
            game.Advance();
            Require(Unit(medic).Station is Cell post && post.Within(front,2) && Unit(medic).Target==null,
                label+" · kein Sanitätsplatz am angegriffenen Posten");
            bool healed=false;
            for (int i=0;i<30;i++)
            {
                int health=Unit(lead).Health;
                game.Advance();
                var helper=Unit(medic);
                Require(!helper.Cell.Within(enemy,3) && helper.LastAttack<0 && Group().Order==order,
                    label+" · Feuerbereich oder Auftragswechsel");
                if (Unit(lead).Health>health && helper.Cell.Within(front,1)) healed=true;
            }
            Require(healed && Unit(lead).Cell==front && Unit(busy).Assignment?.Kind==OrderKind.Patrol,
                label+" · Versorgung oder Einzelauftrag");
        }
    }

    private static void AidContactEnds(Side side)
    {
        var game=Field(hollow:new Relief(0,1,new float[2,2]));
        Cell front=new(14,9),enemy=new(19,9);
        int guide=Add(game,Kind.Infantry,new(5,7),side);
        int medic=Add(game,Kind.Medic,new(5,9),side);
        int lead=Add(game,Kind.Infantry,front,side);
        int opponent=Add(game,Kind.Infantry,enemy,side.Other());
        int[] team=[guide,medic,lead];
        Piece Helper()=>game.Observe(side).Own.Single(p=>p.Id==medic);
        bool AtFront()=>Helper().Station is Cell post && post.Within(front,2);
        Require(game.Enlist(side,[guide,medic])==null && game.Enlist(side,[lead])==null,
            "Zwei getrennte Züge");
        game.Advance();
        Require(game.Observe(side).Contacts.Any(p=>p.Id==opponent) && !AtFront(),
            "Fremder Zug zieht Sanitäter ab");
        Require(game.Disband(side,2)==null && game.Enlist(side,team)==null,"Beobachter aufnehmen");
        game.Advance();
        Require(AtFront() && Helper().Treating==null,"Sanitäter wartet auf erste Verwundung");
        Require(game.Detach(side,1,[lead])==null,"Beobachter aus dem Zug lösen");
        game.Advance();
        Require(!AtFront() && game.Observe(side).Contacts.Any(p=>p.Id==opponent),
            "Sanitäter verfolgt ausgeschiedenen Beobachter");
        Require(game.Enlist(side,team)==null,"Beobachter wieder aufnehmen");
        foreach (var command in new[]{OrderKind.Stop,OrderKind.Hold})
        {
            game.Order(side,[medic],command);
            var here=Helper().Cell;
            Step(game,4);
            Require(Helper().Cell==here && !AtFront(),"Sanitäter missachtet "+command);
            Require(game.Release(side,[medic])==1,"Sanitäter freigeben");
        }

        var rear=Field(hollow:new Relief(0,1,new float[2,2]));
        int ahead=Add(rear,Kind.Infantry,new(14,9),side);
        int trailing=Add(rear,Kind.Medic,new(5,9),side);
        Add(rear,Kind.Infantry,new(1,9),side.Other());
        Require(rear.Enlist(side,[ahead,trailing])==null &&
            rear.DirectPlatoon(side,1,Mission.Position,new(22,9))==null,"Marsch mit Sanitäter am Schluss");
        Step(rear,4);
        Require(rear.Observe(side).Own.Single(p=>p.Id==trailing).Cell.X>5,
            "Ein Sanitäter bleibt wegen seiner eigenen Sichtung zurück");
    }

    private static void AidOnAttack(Side side)
    {
        foreach (var level in Enum.GetValues<Autonomy>())
        foreach (bool targeted in new[]{false,true})
        {
            var game=Field(hollow:new Relief(0,1,new float[2,2]));
            var session=new Session(()=>game,side,Difficulty.Normal);
            Cell enemy=new(17,9);
            int rifle=Add(game,Kind.Infantry,new(14,9),side);
            int medic=Add(game,Kind.Medic,new(5,9),side);
            int busy=Add(game,Kind.Medic,new(4,13),side);
            int outside=Add(game,Kind.Infantry,new(5,8),side,30);
            int[] team=[rifle,medic,busy];
            string label=$"Sanitätsdienst · {side} · {level} · {(targeted ? "Rechtsklick" : "F")}";
            Piece Unit(int id)=>session.View.Own.Single(p=>p.Id==id);
            Require(game.Enlist(side,team)==null,label);
            game.SetAutonomy(side,level,team);
            game.Order(side,[busy],OrderKind.Patrol,point:new(4,13),end:new(7,13));
            session.Select(team,false);
            Add(game,Kind.Infantry,enemy,side.Other());
            if (targeted) session.Command(enemy);
            else session.Order(team,OrderKind.Attack);
            Step(game,4);
            var here=Unit(medic).Cell;
            Require(here.X>5 && Unit(medic).Target==null && Unit(medic).Assignment==null && Unit(outside).Health==30,
                label+" · Sanitäter bleibt zurück oder hat ein Angriffsziel");
            session.Order(team,OrderKind.Stop);
            Step(game,3);
            Require(Unit(medic).Cell==here && session.Release()==2,label+" · Halt und Freigabe");
            session.Select([],false);
            bool healed=false;
            for (int i=0;i<24;i++)
            {
                int health=Unit(rifle).Health;
                game.Advance();
                var helper=Unit(medic);
                Require(!helper.Cell.Within(enemy,3) && helper.LastAttack<0,label+" · im gegnerischen Feuerbereich");
                if (Unit(rifle).Health>health && helper.Cell.Within(Unit(rifle).Cell,1)) healed=true;
            }
            Require(healed && Unit(busy).Assignment?.Kind==OrderKind.Patrol,label+" · Versorgung oder Einzelpatrouille");
            game.Order(side,team,OrderKind.Hold);
            here=Unit(medic).Cell;
            Step(game,4);
            Require(Unit(medic).Cell==here,label+" · Stellung verlassen");
        }

        var march=Field();
        int lead=Add(march,Kind.Infantry,new(8,9),side);
        int follower=Add(march,Kind.Medic,new(6,9),side);
        Add(march,Kind.Balloon,new(17,5),side);
        int target=Add(march,Kind.Sandbags,new(22,9),side.Other());
        Piece Squad(int id)=>march.Observe(side).Own.Single(p=>p.Id==id);
        Require(march.Enlist(side,[lead,follower])==null && march.DirectPlatoon(side,1,Mission.Attack)==null,
            "Sanitäter beim Anmarsch");
        Step(march,30);
        Require(Squad(lead).Health==Squad(lead).Stats.Health && Squad(follower).Cell.X>12 &&
            Squad(follower).Cell.Within(Squad(lead).Cell,Battle.AidRadius),"Sanitäter wartet auf erste Verwundung");
        Require(march.Dismantle(side.Other(),target)==null,"Angriffsziel entfernen");
        Step(march,3);
        var post=Squad(follower).Cell;
        Step(march,10);
        Require(march.Observe(side).Platoons.Single().Order?.Task==Mission.Hold &&
            Squad(follower).Cell==post,"Sanitäter läuft nach Kontaktverlust weiter");
    }

    private static void AidPosts(Side side)
    {
        foreach (bool defended in new[]{false,true})
        {
            var game=Field();
            Cell front=new(14,9),enemy=new(17,9);
            int one=Add(game,Kind.Medic,new(5,8),side);
            int two=Add(game,Kind.Medic,new(5,10),side);
            int lead=Add(game,Kind.Infantry,front,side,defended ? null : 70);
            int[] team=defended ? [one,two,lead] : [one,two,lead,Add(game,Kind.Infantry,new(14,10),side,70)];
            Add(game,defended ? Kind.Nest : Kind.Sandbags,enemy,side.Other());
            Require(game.Enlist(side,team)==null && game.DirectPlatoon(side,1,Mission.Attack)==null,
                "Zugangriff mit zwei Sanitätern");
            Piece[] Medics()=>game.Observe(side).Members(1).Where(p=>p.Kind==Kind.Medic).ToArray();
            for (int i=0;i<28;i++)
            {
                game.Advance();
                if (defended) Require(Medics().All(p=>!p.Cell.Within(enemy,4)),"Sanitäter läuft ins MG-Feuer");
            }
            var helpers=Medics();
            Require(helpers.Length==2 && helpers[0].Cell!=helpers[1].Cell && helpers.All(p=>p.Cell.Within(front,2)),
                "Sanitäter erreichen keine getrennten Plätze nahe der Spitze");
            if (!defended) Require(game.Observe(side).Members(1).Where(p=>p.Kind==Kind.Infantry).All(p=>p.Health>70),
                "Beide Verwundete an der Spitze versorgen");
        }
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
