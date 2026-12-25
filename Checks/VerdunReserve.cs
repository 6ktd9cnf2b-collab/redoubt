using System.Diagnostics;
using Redoubt;

internal static class VerdunReserve
{
    // Keep the older four-signal measure for comparisons. Also check for
    // visible specialists, shots and warning markers in the player's view.
    private sealed class QuietPhase
    {
        private BattleView? start,best;
        private int moving,moves;
        private ulong initial,checkpoint;
        internal int Length { get; private set; }

        internal void Observe(Session s,BattleView previous,BattleView v,bool signal)
        {
            if (signal || v.Contacts.Any(p=>p.Kind!=Kind.HQ) || v.Impacts.Length!=0 ||
                v.Incoming.Any() || v.Throws.Count!=0 || v.Explosions.Count!=0)
            {
                start=null;
                moving=0;
                return;
            }
            if (start==null)
            {
                initial=s.Match.Checksum();
                start=v;
            }
            if (v.Own.Any(p=>previous.Own.Any(q=>q.Id==p.Id && q.Cell!=p.Cell))) moving++;
            int duration=v.Tick-start.Tick+1;
            if (duration<=Length) return;
            Length=duration;
            moves=moving;
            checkpoint=initial;
            best=start;
        }

        internal string Choices(Func<Session> replay,int end,int initialLosses)
        {
            if (best is not {} v) return ",,,,,,,,,";
            var routes=from g in v.Platoons
                       where v.Members(g.Number).Any(p=>p.Id==g.Leader && p.CanStartMission)
                       from i in Enumerable.Range(0,v.Control.Length)
                       let route=Battle.Compare(v,g.Number,v.Map.Zones[i].Cell)?.Direct
                       where route!=null
                       select new { Group=g,Zone=i,route.Ticks,Order=$"{g.Number}{(char)('A'+i)}" };
            var options=routes.ToArray();
            var owners=v.Control.Select(c=>c==null ? '-' : c==v.Side ? '+' : 'x');
            var focus=v.FrontReport!.Line;
            var line=$"{v.Tick},{v.Tick+Length-1},{moves},{string.Concat(owners)},{(char)('A'+focus.Zone)},"+
                string.Join(' ',options.Select(r=>$"{r.Order}:{r.Ticks}"));
            // Replay separately so that the intervention cannot shorten the measured interval.
            var alternative=options.Where(r=>v.Control[r.Zone]==v.Side.Other() &&
                r.Group.Order?.Goal!=v.Map.Zones[r.Zone].Cell).MinBy(r=>r.Ticks);
            if (alternative==null || v.Tick==end) return line+",,,,";
            var other=replay();
            Until(other,v.Tick,true);
            if (other.Match.Checksum()!=checkpoint) throw new Exception($"Wiedergabe · Schritt {v.Tick}");
            March(other,alternative.Group.Number,alternative.Zone);
            Until(other,end,true);
            var result=other.View;
            return $"{line},{alternative.Order},{result.Control.Count(c=>c==v.Side)},"+
                $"{result.VerdunStatus!.Losses-initialLosses},{other.Match.Checksum():X16}";
        }
    }

    private static void March(Session s,int number,int zone)
    {
        if (!s.BeginPlan()) throw new Exception("Planung");
        var view=s.View;
        s.Select(view.Members(number).Select(p=>p.Id),false);
        if (s.PlanMarch(view.Map.Zones[zone].Cell,false,0) is string message) throw new Exception(message);
        s.FinishPlan(true);
    }

    private static void Until(Session s,int tick,bool expectMarch)
    {
        while (s.Match.Tick<tick)
        {
            int before=s.Match.Tick;
            s.Step();
            if (s.Match.Tick!=before+1) throw new Exception($"Stillstand · Schritt {before}");
            if (expectMarch ? s.PlanFeedback?.Contains("marschiert")!=true : s.PlanFeedback!=null)
                throw new Exception($"Marsch · Schritt {before} · {s.PlanFeedback}");
            expectMarch=false;
        }
    }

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
        var saved=Session.LoadVerdun(state,out var point);
        if (saved.Match.Seed!=seed || point.Side!=side || point.Level!=Difficulty.Normal ||
            point.Tick!=120*VerdunTrial.Minute) throw new Exception($"Ladepunkt · Reihe {row}");
        var v0=saved.View;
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
            Console.WriteLine("window,Stand,Reihe,Startwert,Spieler,Stufe,Gegner,Lage,Start,Zug,Ziel,Ende,Wechsel,Ausfälle,"+
                "Nachschub,Sperre,Ruhig,OhneSignal,Eigene,Pause,Von,Bis,Bewegung,Besitz,Fokus,Wege,"+
                "Option,EigeneOption,AusfälleOption,PrüfsummeOption,Prüfsumme");
            foreach (int zone in new[]{first,second})
            {
                ulong checksum=saved.Match.Checksum();
                Session Replay()
                {
                    var copy=Session.LoadVerdun(state,out _);
                    if (copy.Match.Checksum()!=checksum) throw new Exception("Ladepunkt");
                    March(copy,group.Number,zone);
                    return copy;
                }
                var branch=Replay();
                int changes=0,cut=0,quiet=0,longest=0,none=0,idle=0;
                var prev=v0;
                var phase=new QuietPhase();
                while (branch.Match.Tick<point.Tick+2*VerdunTrial.Minute)
                {
                    Until(branch,prev.Tick+1,prev.Tick==point.Tick);
                    var v=branch.View;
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
                    phase.Observe(branch,prev,v,choice);
                    prev=v;
                }
                var status=prev.VerdunStatus!;
                var previous=v0.VerdunStatus!;
                int lost=status.Losses-previous.Losses,spent=previous.Reserves-status.Reserves,owned=prev.Control.Count(c=>c==side);
                Console.WriteLine(FormattableString.Invariant($"branch,{row},{seed},{side},{group.Number},{(char)('A'+zone)},{changes},{lost},{spent},{cut/4d},{longest/4d},{none/4d},{owned}"));
                Console.WriteLine($"window,{CheckBuild.Revision},{row},{seed},{side},{orders},{branch.Difficulty},{checksum:X16},"+
                    $"{point.Tick},{group.Number},{(char)('A'+zone)},{prev.Tick},{changes},{lost},{spent},{cut},"+
                    $"{longest},{none},{owned},{phase.Length},{phase.Choices(Replay,prev.Tick,previous.Losses)},{branch.Match.Checksum():X16}");
            }
            return;
        }
        throw new Exception("Kein erreichbares Paar");
    }
}
