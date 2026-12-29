using Redoubt;

internal static class JournalChecks
{
    private static void Require(bool ok,string detail)
    {
        if (!ok) throw new Exception("Zugbuch · "+detail);
    }

    private static JournalRun Play(JournalReport? checkpoint,OrderKind? command)
    {
        var session=new Session(()=>Battle.JournalBattle(checkpoint),Side.Blue,Difficulty.Normal);
        var game=session.Match;
        var run=game.Journal!;
        Require(game.Campaign==null && Battle.PlacementError(session.View,Kind.Barracks,new(6,17))!=null,"Feste Einheit");
        void Send()
        {
            if (command==null || session.View.Platoons.Length==0) return;
            var own=session.View.Own.Where(p=>run.Member(p.Id) is { Relief:false }).Select(p=>p.Id).ToArray();
            if (own.Length>0) session.Order(own,command.Value,zone:1);
        }
        Send();
        while (!session.Ended && game.Tick<=run.Limit*Battle.TicksPerSecond)
        {
            session.Step();
            if (run.Delayed && game.Tick==JournalRun.JoinAt) Send();
        }
        var result=run.Report ?? throw new Exception("Auftrag ohne Ergebnis");
        Console.WriteLine($"ZUGBUCH {(run.Defending ? 2 : 1)} · {command} · {result.Result} · {game.Tick} · "+
            string.Join(" ",result.Units.Select(p=>$"{p.Mark}={p.Health}/{p.Tours}")));
        return run;
    }

    internal static void Run()
    {
        int[] strength=[0,1,34,35,69,70,139,140];
        var mixed=SerreJournal.Finish(SerreJournal.Roster(null),false,false,i=>strength[i]);
        Require(mixed.Units.Select(p=>p.Condition).SequenceEqual([
            JournalCondition.Lost,JournalCondition.WoundedOut,JournalCondition.WoundedOut,
            JournalCondition.WoundedReady,JournalCondition.WoundedReady,
            JournalCondition.Healthy,JournalCondition.Healthy,JournalCondition.Healthy]) &&
            mixed.ReadyCount==5 && mixed.Saved==7 && mixed.Lost==1,
            "Kennungen nach Viertel- und Halbgrenze vor der Erholung");
        foreach (var side in Enum.GetValues<Side>())
        {
            var game=Battle.JournalBattle(mixed,player:side);
            var team=game.Journal!;
            Require(team.Ids.Keys.Order().SequenceEqual([20,21,22]) &&
                game.Observe(side).Members(1).Select(p=>p.Id).ToHashSet().SetEquals(team.Ids.Values),
                "Ablösung als erster Zug vor dem Folgeeinsatz");
            for (int tick=0;tick<JournalRun.JoinAt;tick++) game.Advance();
            Require(team.Ids.Keys.Order().SequenceEqual([4,5,6,7,8,20,21,22]) &&
                team.Team.Single(p=>p.Number==4).Health==70 && game.Observe(side).Members(2).Count()==5,
                "T04 und T05 kehren verwundet im zweiten Zug zurück");
        }
        foreach (var side in Enum.GetValues<Side>())
        foreach (int fit in new[]{5,6})
        {
            var report=SerreJournal.Finish(SerreJournal.Roster(null),true,false,i=>i<fit ? 35 : 34);
            var defence=Battle.JournalBattle(report,player:side);
            var run=defence.Journal!;
            Require(report.ReadyCount==fit && report.NeedsRelief==(fit==5),"Viertelstärke und Ablösung");
            for (int tick=0;tick<=12*Battle.TicksPerSecond;tick++)
            {
                if (tick>0) defence.Advance();
                int[] expected=fit==6 ? [1,2,3,4,5,6] : tick<48 ? [20,21,22] : [1,2,3,4,5,20,21,22];
                Require(defence.Tick==tick && run.Ids.Keys.Order().SequenceEqual(expected),
                    $"Folgeaufstellung · {side} · {fit} bereit · Schritt {tick}");
            }
        }
        var legacy=SerreJournal.Decode("""{"Version":1,"Attack":[0,0,140,140,140,140,140,140,140],"Defence":[1,85,140,140,140,140,140,140,140,140,140,140]}""");
        Require(legacy?.Attack?.NeedsRelief==true && legacy.Defence?.Saved==11 &&
            SerreJournal.Decode(legacy.Encode())?.Encode()==legacy.Encode(),"Zugbuch v1 übernehmen");
        Require(legacy!.Attack!.Units.Count(p=>p.Condition==JournalCondition.Healthy)==7 &&
            legacy.Attack.Units[0].Condition==JournalCondition.Lost &&
            SerreJournal.Roster(legacy.Attack).Any(p=>p.Number==9),"Alte Ablösung trotz sieben gesunder Trupps");
        var empty=new SerreJournal();
        var attack=Play(null,OrderKind.Capture);
        var retreat=Play(null,OrderKind.Retreat);
        var failed=Play(null,null);
        var saved=empty.Record(attack);
        var intact=empty.Record(retreat);
        Require(retreat.Report is { Withdrawn:true,NeedsRelief:false } && failed.Report is { Won:false },"Abbruch und Zeitlimit");
        Require(attack.Report is { Won:true },"Angriff auf B");
        Require(Play(intact.Attack,OrderKind.Capture).Report!.Won,"Verteidigung mit Reserve");
        Require(Play(saved.Attack,OrderKind.Capture).Report!.Won,"Verteidigung nach verlustreichem Angriff");
        Require(Play(failed.Report,OrderKind.Capture).Report!.Won,"Verteidigung nach Zeitablauf");
        var reduced=SerreJournal.Finish(SerreJournal.Roster(null),false,false,i=>i switch { 1=>55, 2=>18, 3=>140, _=>0 });
        var next=Play(reduced,OrderKind.Capture);
        Require(next.Delayed && next.Report!.Won && next.Team.Count(p=>p.Relief)==3 &&
            next.Team.All(p=>p.Role==Kind.Infantry) && next.Team.Single(p=>p.Number==2).Tours==1 &&
            !next.Team.Any(p=>p.Number==3),"Ablösung, Rückkehrer und Führung");
        var total=SerreJournal.Finish(SerreJournal.Roster(null),false,false,_=>0);
        Require(Play(total,OrderKind.Capture).Report!.Won,"Lösbar nach Totalausfall");
        var after=new SerreJournal(reduced).Record(next);
        var json=after.Encode();
        Require(SerreJournal.Decode(json)?.Encode()==json && after.Record(next).Encode()==json &&
            saved.Record(attack).Encode()==saved.Encode(),"Speichern, Laden und Wiederholung");
        var restart=new Session(()=>Battle.JournalBattle(reduced),Side.Blue,Difficulty.Normal);
        restart.Step();
        Require(after.Record(restart.Match.Journal!)==after,"Abbruch");
        restart.Restart();
        Require(restart.Match.Tick==0 && restart.Match.Journal!.Team.SequenceEqual(next.Team) &&
            restart.Match.Journal.Report==null && after.Record(retreat).Defence==null,"Neustart ohne doppelte Anrechnung");
        Require(SerreJournal.Decode("{")==null && SerreJournal.Decode("{\"Version\":1,\"Attack\":[1,-1]}")==null &&
            SerreJournal.Decode("{\"Version\":3}")==null,"Defekte Spielstände");
        Console.WriteLine("ZUGBUCH OK");
    }
}
