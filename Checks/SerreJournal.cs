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
            session.Order(session.View.Members(1).Select(p=>p.Id),command.Value,zone:1);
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
