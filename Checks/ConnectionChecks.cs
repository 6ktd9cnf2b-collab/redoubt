using Redoubt;

internal static class ConnectionChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Verbindung · "+message);
    }

    private static void Until(Battle game,int tick)
    {
        while (game.Tick<tick && !game.Finished) game.Advance();
        Check(game.Tick==tick,"Spieluhr");
    }

    private static void Build(Battle game,Side side,bool repair)
    {
        var before=game.Observe(side);
        var work=SupplyLine.Preview(before)!;
        Check(work.Repair==repair && work.Seconds==(repair ? 6 : 12) && work.Cost==(repair ? 10 : 30) &&
            work.Sites.Length==(repair ? 1 : 3) && work.Sites.All(c=>!before.Cover(c)),"Bauplan");
        Check(game.Dig(side,work)==null && before.Supply-game.Observe(side).Supply==work.Cost &&
            game.Dig(side,work)!=null,"Einmalige Kosten");
        int end=game.Tick+work.Seconds*Battle.TicksPerSecond;
        Until(game,end-1);
        Check(game.Observe(side).Connection is { Open:false,Work:not null },"Noch in Arbeit");
        game.Advance();
        var after=game.Observe(side);
        Check(after.Connection is { Open:true,Work:null,Detour:false } && work.Sites.All(after.Cover) &&
            work.Sites.All(c=>!before.Cover(c)),"Offene Verbindung und alte Sicht");
    }

    private static void Trial(Side side,string route)
    {
        var game=Battle.ConnectionDrill();
        BattleView View() => game.Observe(side);
        Check(View().DeliveryBlocked && View().Ammunition==24 && game.InterruptLine(side)!=null,"Ausgangspunkt");
        Build(game,side,false);
        Check(View().DeliverySeconds==18,"Regeltermin");
        if (route!="frei") Check(game.InterruptLine(side)==null && View().DeliveryBlocked,"Einsturz");
        if (route=="Umleitung")
        {
            var bypass=SupplyLine.Bypass(View());
            Check(bypass is {Length:>6} && bypass[^1]==SupplyLine.Front && !bypass.Any(View().Breaches.Contains) &&
                game.Reroute(side)==null && View().DeliverySeconds==28,"Umleitung");
        }
        var gun=View().Own.Single(p=>p.Kind==Kind.Field);
        Check(game.Command(side,[gun.Id],gun.Cell with { Y=10 })==null,"Feuerbefehl");
        game.Advance();
        Check(View().Ammunition==22 && game.Command(side,[gun.Id],null)==null,"Vorrat bleibt nutzbar");
        Until(game,60);
        var snapshot=View();
        Check(route=="frei" ? snapshot.Connection?.Report is { Observed:60,Received:60 } :
            snapshot.Connection is { MessageOnWay:true,Report:null },"Meldung nach 15 s");
        Until(game,91);
        if (route!="frei") Check(View().Connection?.Report==null,"Verfrühte Meldung");
        game.Advance();
        var report=View().Connection!.Report!;
        Check(report.Observed==60 && report.Received==(route=="frei" ? 60 : 92) && report.Troops==0,
            "Zeitstempel der Meldung");
        if (route=="Reparatur") Build(game,side,true);
        Until(game,119);
        Check(View().Ammunition==22 && View().AmmunitionDelivery==8,"Vor Lieferung");
        game.Advance();
        int at30=View().Ammunition;
        Check(at30==(route is "frei" or "Reparatur" ? 30 : 22),"Lieferung nach 30 s");
        if (route=="unterbrochen")
        {
            Until(game,160);
            Check(View().Ammunition==22 && View().DeliveryBlocked,"Lieferung wartet");
            Build(game,side,true);
        }
        else Until(game,160);
        Check(View().Ammunition==30 && View().Connection?.Due==240 &&
            game.Observe(side.Other()).Ammunition==24,"Genau eine Lieferung, getrennte Konten");
        Console.WriteLine($"VERBINDUNG {side} {route} · 30 s {at30}, {game.Tick/4} s {View().Ammunition} · Meldung {report.Observed/4}/{report.Received/4} s");
    }

    internal static void Run()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            foreach (var route in new[]{"frei","unterbrochen","Umleitung","Reparatur"}) Trial(side,route);
            var shell=Battle.ConnectionDrill();
            Build(shell,side,false);
            var gun=shell.Observe(side).Own.Single(p=>p.Kind==Kind.Field);
            var hit=SupplyLine.Route(side).ElementAt(3);
            Check(shell.Command(side,[gun.Id],hit)==null,"Beschuss");
            shell.Advance();
            Check(shell.Command(side,[gun.Id],null)==null,"Feuer einstellen");
            Until(shell,60);
            Check(shell.Observe(side).Breaches.Contains(hit) && shell.Observe(side).DeliveryBlocked,
                "Granate unterbricht den ausgebauten Graben");
            Until(shell,148);
            Check(shell.Reroute(side)==null && shell.Observe(side).DeliverySeconds==10,"Späte Umleitung");
            Until(shell,187);
            Check(shell.Observe(side).Ammunition==22,"Laufzeit auf dem Umweg");
            shell.Advance();
            var arrived=shell.Observe(side);
            // A pioneer can take cover in B after the artillery warning.
            Check(arrived.Ammunition==30+arrived.Control.Count(owner=>owner==side),"Wartende Lieferung mit Zonenbonus");
            var session=new Session(()=>Battle.ConnectionDrill(),side,Difficulty.Normal);
            var game=session.Match;
            var plan=SupplyLine.Preview(session.View)!;
            var detour=SupplyLine.Bypass(session.View)!;
            game.Add(side.Other(),Kind.Medic,new(41,10),0);
            Check(!session.View.Contacts.Any(p=>p.Kind==Kind.Medic) &&
                SupplyLine.Preview(session.View)!.Sites.SequenceEqual(plan.Sites) &&
                SupplyLine.Bypass(session.View)!.SequenceEqual(detour),"Keine Fernaufklärung");
            Check(game.Dig(side,plan)==null,"Beginn");
            session.Select([plan.Crew],false);
            Check(session.Command(SupplyLine.Front)=="Auftrag bestätigt" && session.SwitchSide() &&
                session.View.Connection?.Work==null,"Befehl und F3");
            Until(game,60);
            var view=game.Observe(side);
            Check(view.Connection is { Open:false,Work:null,Report:null } &&
                view.Own.Single(p=>p.Id==plan.Crew).Cell==SupplyLine.Front && game.Dig(side,plan)!=null,
                "Befehl hat Vorrang, veralteter Plan abgewiesen");
            Until(game,92);
            Check(game.Observe(side).Connection?.Report?.Troops==1,"Verstärkung bei B");
            var reference=new Battle(Somme.SerreSections,1916,BattleRules.FreePractice with { UnlimitedSupply=false },[]);
            Until(reference,120);
            Check(reference.Observe(side).Ammunition==32 && reference.Observe(side).Connection==null,"Grundregel");
        }
    }
}
