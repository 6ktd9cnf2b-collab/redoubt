using System.Reflection;
using Redoubt;

internal static class SerreSeries
{
    private static readonly CampaignMission Stage = CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
    private static readonly string Revision = typeof(Battle).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[^1];

    private record Trial(string Plan, int Seed, Side Player, int Interval);
    private record Result(Trial Trial, int?[] Orders, string[] Rejected, int[] Changes, string History,
        int Longest, int Losses, int Tick, string Outcome, int Stars)
    {
        internal string Row => FormattableString.Invariant(
            $"{Revision},{Trial.Plan},{Trial.Seed},{Trial.Player},{Trial.Interval},{Orders[0]},{Orders[1]},{Orders[2]},{Rejected.Length},{Changes[0]},{Changes[1]},{Changes[2]},{History},{Longest},{Losses},{Tick},{Tick*Session.StepSeconds:0.##},{Outcome},{Stars}");
    }

    internal static void Run()
    {
        var trials = from plan in new[] { "BBB", "ABC" }
                     from interval in new[] { 1, 2, 3, 5, 8 }
                     from side in Enum.GetValues<Side>()
                     from seed in Enumerable.Range(1916,20)
                     select new Trial(plan,seed,side,interval);
        var rows=trials.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(Play).ToArray();
        Console.WriteLine("Stand,Plan,Startwert,Spielerseite,AbstandSekunden,Befehl1Takt,Befehl2Takt,Befehl3Takt,"+
            "Abgelehnt,WechselA,WechselB,WechselC,Besitzfolge,LaengsterBesitzBTakte,Verluste,Endtakt,Spielsekunden,Ergebnis,Sterne");
        foreach (var row in rows)
        {
            Console.WriteLine(row.Row);
            foreach (var error in row.Rejected) Console.Error.WriteLine($"{row.Trial} · {error}");
        }
        foreach (var group in rows.GroupBy(r=>r.Trial.Plan))
        {
            int errors=group.Sum(r=>r.Rejected.Length), open=group.Count(r=>r.Outcome=="offen");
            Console.Error.WriteLine($"{group.Key} · {group.Count(r=>r.Outcome=="Sieg")}/{group.Count()} Siege · "+
                $"{group.Count(r=>r.Stars==3)} mit drei Sternen · {errors} abgelehnte Befehle · {open} offen");
            if (errors>0 || open>0) Environment.ExitCode=1;
        }
    }

    // Keep a small replay in the normal test suite without fixing a win rate.
    internal static void CheckReplay()
    {
        foreach (var trial in new[] { new Trial("BBB",1926,Side.Blue,8), new Trial("ABC",1916,Side.Gold,2) })
        {
            var row=Play(trial);
            if (row.Outcome=="offen" || row.Rejected.Length>0 ||
                !row.Orders.SequenceEqual(Enumerable.Range(1,3).Select(i=>(int?)(i*trial.Interval*Battle.TicksPerSecond))) ||
                row.Row!=Play(trial).Row)
                throw new InvalidOperationException($"Serre · Wiederholung oder Befehlstakt · {trial}");
        }
    }

    private static Result Play(Trial trial)
    {
        var session=new Session(()=>Stage.Create(trial.Player,trial.Seed),trial.Player,Difficulty.Schwer);
        var battle=session.Match;
        var campaign=battle.Campaign!;
        battle.SetAutonomy(trial.Player,Autonomy.Support);
        var view=session.View;
        var start=view.Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToHashSet();
        if (start.Count!=36 || view.Platoons.Length!=3 || view.DefaultAutonomy!=Autonomy.Support ||
            view.Platoons.Any(p=>p.Tactic!=MarchTactic.Flexible || p.Leader==null))
            throw new InvalidOperationException($"Serre · Aufstellung prüfen · {trial}");

        int?[] orders=new int?[3];
        List<string> rejected=[], history=[];
        int[] changes=new int[3];
        int longest=0;
        int interval=trial.Interval*Battle.TicksPerSecond;
        while (!session.Ended && view.Tick<Stage.Limit*Battle.TicksPerSecond)
        {
            int number=view.Tick/interval;
            if (number is >=1 and <=3 && view.Tick%interval==0)
            {
                int zone=trial.Plan[number-1]-'A';
                var group=view.Platoons.SingleOrDefault(g=>g.Number==number);
                string feedback="Zug fehlt";
                if (group?.Leader is int guide)
                {
                    session.Select(view.Members(number).Select(p=>p.Id),false);
                    feedback=session.Order(session.Selection,OrderKind.Capture,zone);
                    if (session.View.Platoons.Single(g=>g.Number==number).Order is
                        { Task:Mission.Capture } order && order.Zone==zone && feedback==$"{number}. Zug · {order.Label}")
                        orders[number-1]=view.Tick;
                }
                if (orders[number-1]==null) rejected.Add($"Takt {view.Tick} · Zug {number} · {feedback}");
            }

            var before=view;
            session.Step();
            view=session.View;
            if (view.Tick==before.Tick) break;
            longest=Math.Max(longest,campaign.Held);
            for (int i=0;i<changes.Length;i++)
                if (view.Control[i]!=before.Control[i])
                {
                    if (before.Control[i]!=null) changes[i]++;
                    history.Add($"{view.Tick}:{(char)('A'+i)}={view.Control[i]}");
                }
        }
        int losses=start.Count-view.Own.Count(p=>start.Contains(p.Id));
        return new(trial,orders,[..rejected],changes,string.Join(' ',history),longest,losses,view.Tick,
            view.Finished ? view.Outcome : "offen",campaign.Stars);
    }
}
