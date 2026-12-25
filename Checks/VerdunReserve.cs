using System.Diagnostics;
using Redoubt;

internal static class VerdunReserve
{
    internal static void Run(int row,string directory)
    {
        var fields=File.ReadLines("docs/Verdun-251.csv").ElementAt(row).Split(',');
        int seed=int.Parse(fields[0]);
        var side=Enum.Parse<Side>(fields[1]);
        var orders=Enum.Parse<Difficulty>(fields[2]);
        var game=new Session(()=>new Battle(Verdun.Map,seed),side,Difficulty.Normal);
        var trial=new VerdunTrial();
        string file=Path.Combine(directory,$"reserve-{row}.sav");
        if (!File.Exists(file))
        {
            for (int third=1;third<=3;third++)
            {
                using var stats=new SimulationProfile();
                var preview=new SimulationProfile.Counter();
                while (game.Match.Tick<40*third*VerdunTrial.Minute && !game.Ended)
                {
                    trial.Step(game,orders);
                    if (game.Match.Tick%600==0)
                    {
                        var v=game.View;
                        if (v.Platoons.FirstOrDefault(g=>g.Leader!=null) is {} group)
                            using (preview.Measure()) Battle.Compare(v,group.Number,v.Map.Zones[2].Cell);
                    }
                }
                if (game.Ended) throw new Exception("Ende vor Minute 120");
                long memory=GC.GetTotalMemory(true);
                long rss=Process.GetCurrentProcess().WorkingSet64;
                long start=Stopwatch.GetTimestamp();
                var snapshot=game.History.Moments.ToArray();
                double open=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                Console.WriteLine(FormattableString.Invariant($"profile,{row},{third},{memory},{rss},{snapshot.Length},{open:F4},{preview.Calls},{preview.Milliseconds:F3},{stats.Decisions.Calls},{stats.Decisions.Milliseconds:F3},{stats.Events.Calls},{stats.Events.Milliseconds:F3}"));
            }
            File.WriteAllBytes(file,VerdunSaveChecks.Bytes(game));
        }
        var state=File.ReadAllBytes(file);
        var v0=Session.LoadVerdun(state,out _).View;
        // The healthiest available group can either reinforce a contested
        // sector or secure another friendly supply line. Only use our view.
        var candidates=from g in v0.Platoons
                       where g.Leader!=null && v0.Own.Any(p=>p.Id==g.Leader && p.CanTakeMission)
                       let num=v0.Members(g.Number).Count(p=>p.CanFollowPlatoon)
                       orderby num descending,g.Number
                       select g;
        foreach (var group in candidates)
        {
            var zones=Enumerable.Range(0,7).Where(i=>Battle.Compare(v0,group.Number,v0.Map.Zones[i].Cell)!=null)
                .OrderByDescending(i=>v0.Captures[i].Contested)
                .ThenByDescending(i=>v0.Contacts.Count(p=>p.Cell.Within(v0.Map.Zones[i].Cell,12))).ToArray();
            if (zones.Length<2) continue;
            int first=zones[0];
            int second=zones.Skip(1).OrderByDescending(i=>v0.Control[i]==side)
                .ThenByDescending(i=>v0.FrontReport!.Sectors[i].Fighting).First();
            foreach (int zone in new[]{first,second})
            {
                var branch=Session.LoadVerdun(state,out var slot);
                if (slot.Tick!=120*VerdunTrial.Minute || !branch.BeginPlan()) throw new Exception("Ladepunkt");
                branch.Select(branch.View.Members(group.Number).Select(p=>p.Id),false);
                if (branch.PlanMarch(v0.Map.Zones[zone].Cell,false,0) is string message) throw new Exception(message);
                branch.FinishPlan(true);
                int changes=0,cut=0,quiet=0,longest=0,none=0,idle=0;
                var prev=v0;
                while (!branch.Ended && branch.Match.Tick<slot.Tick+2*VerdunTrial.Minute)
                {
                    branch.Step();
                    var v=branch.View;
                    if (v.Tick==slot.Tick+1 && branch.PlanFeedback?.Contains("marschiert")!=true)
                        throw new Exception(branch.PlanFeedback);
                    int n=v.Control.Where((owner,i)=>owner!=prev.Control[i]).Count();
                    changes+=n;
                    if (v.DeliveryBlocked) cut++;
                    bool same=n==0 && v.VerdunStatus!.Losses==prev.VerdunStatus!.Losses &&
                        v.VerdunStatus.Reserves==prev.VerdunStatus.Reserves && v.DeliveryBlocked==prev.DeliveryBlocked;
                    quiet=same ? quiet+1 : 0;
                    longest=Math.Max(longest,quiet);
                    bool choice=v.Captures.Any(c=>c.Contested) || v.DeliveryBlocked ||
                        v.FrontReport!.Sectors.Any(s=>s.Fighting) || v.Contacts.Any(p=>p.Kind.Captures());
                    idle=choice ? 0 : idle+1;
                    none=Math.Max(none,idle);
                    prev=v;
                }
                var status=prev.VerdunStatus!;
                Console.WriteLine(FormattableString.Invariant($"branch,{row},{seed},{side},{group.Number},{(char)('A'+zone)},{changes},{status.Losses-v0.VerdunStatus!.Losses},{v0.VerdunStatus.Reserves-status.Reserves},{cut/4d},{longest/4d},{none/4d},{prev.Control.Count(c=>c==side)}"));
            }
            return;
        }
        throw new Exception("Kein erreichbares Paar");
    }
}
