using System.Reflection;
using Redoubt;

// Keep the build stamp here so serre.py can still compile this file alone.
internal static class CheckBuild
{
    internal static readonly string Revision=typeof(Battle).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[^1];
}

// This runner also compiles against the pre-adaptation Core. Only Play's
// observer records the computer's orders. Player scripts receive its public
// opponent view through Session, never the computer's orders or sightings.
internal static class SerreBalance
{
    private static readonly CampaignMission Stage=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
    // Pinned versions before #221 commanded each column through one additional officer.
    private static readonly bool Officers=Enum.IsDefined(typeof(Kind),"Officer");
    private record Trial(int Seed,Side Side,Difficulty Level,string Plan,int Interval);

    internal static void Run(string series,Func<Platoon,int> key)
    {
        int[] seeds=series switch
        {
            "probe" => [1916,1917,1924,1931],
            "referenz" => [..Enumerable.Range(1916,20)],
            "abschluss" => [..Enumerable.Range(0,10).SelectMany(i=>new[]{1840018+20*i,1840019+20*i})],
            _ => throw new ArgumentException("Serie probe, referenz oder abschluss wählen")
        };
        Difficulty[] levels=series=="referenz" ? [Difficulty.Schwer] : Enum.GetValues<Difficulty>();
        string[] plans=series=="referenz" ? ["BBB"] : ["BBB","ABC","Sofort","Reserve","Flanke","Konter"];
        var trials=from seed in seeds
                   from side in Enum.GetValues<Side>()
                   from level in levels
                   from plan in plans
                   from interval in (plan=="BBB" ? new[]{1,2,3,5,8} : new[]{0})
                   select new Trial(seed,side,level,plan,interval);
        Console.WriteLine("Stand,Startwert,Spieler,Stufe,Plan,Abstand,Sieg,Sterne,Takte,Verluste,KIWechsel,KurzZurueck,OhneSchutz,Befehle,KIPlan,BesitzB,SpielerInB,KIInB");
        int count=0;
        foreach (var row in trials.AsParallel().AsOrdered().WithDegreeOfParallelism(8).Select(t=>Play(t,key)))
        {
            Console.WriteLine(row);
            if (++count%100==0) Console.Error.WriteLine($"{series} · {count} Partien");
        }
    }

    private static string Play(Trial trial,Func<Platoon,int> key)
    {
        var player=trial.Side;
        var session=new Session(()=>Stage.Create(player,trial.Seed),player,trial.Level);
        var game=session.Match;
        game.SetAutonomy(player,Autonomy.Support);
        var view=session.View;
        var start=view.Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToHashSet();
        if (start.Count!=(Officers ? 39 : 36) || view.Platoons.Length!=3 || view.DefaultAutonomy!=Autonomy.Support ||
            view.Platoons.Any(p=>p.Tactic!=MarchTactic.Flexible || p.Leader==null))
            throw new InvalidOperationException($"Aufstellung · {trial}");
        List<string> orders=[],log=[],control=[];
        Dictionary<int,(string Last,string? Previous,int Since)> roles=[];
        int? entered=null,opponentEntered=null;
        int changed=0,returns=0,exposed=0;
        bool responded=false,unopposed=false;
        void Send(int number,int zone)
        {
            var leader=view.Platoons.Single(p=>p.Number==number).Leader;
            if (leader==null) throw new InvalidOperationException($"Zug fehlt · {trial} · {number}");
            session.Select(Officers ? [leader.Value] : view.Members(number).Select(p=>p.Id),false);
            string feedback=session.Order(session.Selection,OrderKind.Capture,zone);
            var order=session.View.Platoons.Single(p=>p.Number==number).Order;
            if (order?.Zone!=zone || order.Task!=Mission.Capture || feedback!=$"{number}. Zug · {order.Label}")
                throw new InvalidOperationException($"Befehl · {trial} · {number} · {feedback}");
            orders.Add($"{view.Tick}:{number}{(char)('A'+zone)}");
        }

        while (!session.Ended && view.Tick<Stage.Limit*Battle.TicksPerSecond)
        {
            int t=view.Tick;
            switch (trial.Plan)
            {
                case "BBB":
                    for (int i=1;i<=3;i++)
                        if (t==i*trial.Interval*Battle.TicksPerSecond) Send(i,1);
                    break;
                case "ABC":
                    if (t is 4 or 8 or 12) Send(t/4,t/4-1);
                    break;
                case "Sofort":
                    if (t==0) { Send(1,1); Send(2,1); Send(3,1); }
                    break;
                case "Reserve":
                    if (t==0) { Send(1,1); Send(2,1); }
                    if (t==64) Send(3,1);
                    break;
                case "Flanke":
                    if (t==0) { Send(1,0); Send(2,1); Send(3,1); }
                    if (t==64) Send(1,1);
                    break;
                case "Konter":
                    if (t==0) { Send(1,1); Send(2,1); }
                    // Only release the third platoon once our vanguard has
                    // reached B and the player can see resistance.
                    if (entered!=null && !responded && (view.Captures[1].Claimant==player.Other() ||
                        view.Captures[1].Contested || view.Contacts.Count(p=>p.Kind.Captures() &&
                        p.Cell.Within(view.Map.Zones[1].Cell,6))>=2))
                    {
                        Send(3,1);
                        responded=true;
                    }
                    break;
            }

            var before=view;
            session.Step();
            view=session.View;
            if (view.Tick==t) throw new InvalidOperationException($"Stillstand · {trial}");
            // A first entry always starts a claim or contests the trench.
            // These are public signals even before the first takeover.
            var capture=view.Captures[1];
            if (capture.Contested || capture.Claimant==player) entered??=view.Tick;
            if (capture.Contested || capture.Claimant==player.Other()) opponentEntered??=view.Tick;
            if (view.Control[1]!=before.Control[1]) control.Add($"{view.Tick}:{view.Control[1]}");
            if (game.Campaign!.SerreReport(player.Other()) is not { } report || report.Tick!=t) continue;
            var ai=game.Observe(player.Other());
            var b=report.Sections[1];
            foreach (var group in ai.Platoons)
            {
                if (group.Order is not { } job) continue;
                string role=job.Zone<0 ? $"R{job.Goal.X}/{job.Goal.Y}" : ((char)('A'+job.Zone)).ToString();
                int id=key(group);
                if (roles.TryGetValue(id,out var old))
                {
                    if (role==old.Last) continue;
                    changed++;
                    if (role==old.Previous && t-old.Since<=8*Battle.TicksPerSecond) returns++;
                }
                roles[id]=(role,old.Last,t);
                log.Add($"{t}:{id}{role}:{b.Visible}/{b.Pressure}/{b.Capture.Ticks}");
            }
            bool gap=b.Capture.Claimant==player && !ai.Platoons.Any(g=>g.Leader!=null && g.Order?.Zone==1)
                && !ai.Own.Any(p=>p.Kind.Captures() && (p.Duty?.Zone==1 || ai.Map.Zones[1].Contains(p.Cell)));
            if (gap && !unopposed) exposed++;
            unopposed=gap;
        }
        if (!view.Finished) throw new InvalidOperationException($"Offene Partie · {trial}");
        int losses=start.Count-view.Own.Count(p=>start.Contains(p.Id));
        return $"{CheckBuild.Revision},{trial.Seed},{player},{trial.Level},{trial.Plan},{trial.Interval},"+
            $"{(view.Outcome=="Sieg" ? 1 : 0)},{game.Campaign!.Stars},{view.Tick},{losses},{changed},{returns},{exposed},"+
            $"{string.Join(' ',orders)},{string.Join(' ',log)},{string.Join(' ',control)},{entered},{opponentEntered}";
    }
}
