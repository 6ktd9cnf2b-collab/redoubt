using Redoubt;

internal static partial class AttackChecks
{
    private record Plan(string Name,int? Fire,int? Reserve);
    private record Opening(int Seed,Side Side,Difficulty Level,Plan Plan);

    internal static void Series()
    {
        int[] seeds=[..Enumerable.Range(1916,9),5072891,5072892,5072893];
        Plan[] plans=[new("Allein",null,null),new("Feuer",3,null),new("Reserve",null,12),new("Direkt",3,12),
            new("Mulde",3,12),new("Finte",3,12),new("Reserve36",3,36),new("Feuer14",14,12)];
        var cases=from seed in seeds
                  from side in Enum.GetValues<Side>()
                  from level in Enum.GetValues<Difficulty>()
                  from plan in plans
                  select new Opening(seed,side,level,plan);
        Console.WriteLine("Stand,Startwert,Spieler,Stufe,Plan,FeuerSek,ReserveSek,WechselTakt,Befehle,Sieg,Takte,"+
            "Einnahme,Besitz,Risiko,Verluste,Bereit,Sofort,Wache,ReserveKIbeiA,Prüfsumme");
        foreach (var row in cases.AsParallel().AsOrdered().WithDegreeOfParallelism(8).Select(Play))
            Console.WriteLine(row);
    }

    private static void Advance(Session s)
    {
        int before=s.Match.Tick;
        s.Step();
        Require(s.Match.Tick==before+1 && s.Match.Tick<=s.Match.Campaign!.Mission.Limit*Battle.TicksPerSecond,
            $"Zeitablauf · {s.Match.Seed} {s.Player} {s.Difficulty} · Schritt {before}");
    }

    private static void Command(Session s,int number,bool retreat=false)
    {
        Choose(s,number);
        var message=s.Order(s.Selection,retreat ? OrderKind.Retreat : OrderKind.Capture,retreat ? null : 1);
        var order=s.View.Platoons.FirstOrDefault(g=>g.Number==number)?.Order;
        Require((retreat ? order?.Task==Mission.Retreat : order is {Task:Mission.Capture,Zone:1}) &&
            message==$"{number}. Zug · {order!.Label}",
            $"{s.Match.Seed} {s.Player} {s.Difficulty} · Schritt {s.Match.Tick} · Zug {number} · {message}");
    }

    // Unlike the short reference, issue every timed order during the initial pause.
    private static string Play(Opening test)
    {
        var (seed,side,level,plan)=test;
        var s=Start(side,seed,level);
        bool feint=plan.Name=="Finte";
        int? change=feint ? 81 : null;
        Require(s.View.DefaultAutonomy==Autonomy.Support && s.BeginPlan(),$"Start · {test}");
        void Accept(string? problem) => Require(problem==null,$"{test} · {problem}");
        Choose(s,1);
        Accept(s.PlanMarch(s.View.Map.Zones[feint ? 0 : 1].Cell,plan.Name=="Mulde",0));
        if (plan.Fire is int fire) Accept(s.PlanFire(B(s),fire,true));
        if (plan.Reserve is int reserve)
        {
            Choose(s,2);
            Accept(s.PlanMarch(B(s),false,reserve));
        }
        s.FinishPlan(true);

        int? captured=null,flank=null;
        int risk=0,commands=0,held=0,longest=0;
        while (!s.Ended)
        {
            int t=s.Match.Tick;
            Advance(s);
            var view=s.View;
            string? expected=t==0 ? "Zug 1 marschiert" :
                t==plan.Fire*Battle.TicksPerSecond ? "Feuerwalze beginnt" :
                t==plan.Reserve*Battle.TicksPerSecond ? "Zug 2 marschiert" : null;
            if (expected!=null || s.PlanFeedback!=null)
            {
                Require(expected!=null && s.PlanFeedback==expected,$"{test} · Schritt {t} · {s.PlanFeedback} statt {expected}");
                commands++;
            }
            if (view.Tick==change) { Command(s,1); commands++; }
            bool danger=view.Own.Any(view.OwnBlastRisk);
            if (danger) risk++;
            Require((s.Danger(view,s.ScheduleFor(view),null)==FireDanger.Incoming)==danger,
                $"Einschlag · {test} · Schritt {view.Tick}");
            // Observe the response only for the report. It never feeds back into the script.
            if (flank==null && s.Match.Observe(side.Other()).Platoons.Any(g=>g.Number==2 && g.Order?.Zone==0))
                flank=view.Tick;
            if (view.Control[1]==side) captured??=view.Tick;
            held=view.Control[1]==side ? held+1 : 0;
            longest=Math.Max(longest,held);
        }
        var report=s.Match.Journal!.Report!;
        var next=Battle.JournalBattle(report,SerreJournal.Front,side);
        int ready=report.Units.Count(p=>p.Available);
        int now=next.Journal!.Team.Count(p=>!p.Replacement && next.Journal.Ids.ContainsKey(p.Number));
        int guards=next.Journal.Team.Count(p=>p.Relief && next.Journal.Ids.ContainsKey(p.Number));
        Require(commands==1+(plan.Fire!=null ? 1 : 0)+(plan.Reserve!=null ? 1 : 0)+(feint ? 1 : 0) &&
            longest==s.Match.Campaign!.Serre!.Longest && report.Units.Length==8 &&
            now==(report.NeedsRelief ? 0 : ready) && guards==(report.NeedsRelief ? 3 : 0),$"Bilanz · {test}");
        return $"{CheckBuild.Revision},{seed},{side},{level},{plan.Name},{plan.Fire},{plan.Reserve},{change},"+
            $"{commands},{(report.Won ? 1 : 0)},{s.Match.Tick},{captured},{longest},{risk},{report.Lost},"+
            $"{ready},{now},{guards},{flank},{s.Match.Checksum():X16}";
    }

    internal static void Recovery()
    {
        var stage=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
        const int seed=1916;
        Console.WriteLine("Stand,Startwert,Spieler,Stufe,Verzweigung,Lage,Rest,Stärke,Soll,Ablösen,Hilfe,Befehle,"+
            "Einnahme,Besitz,Überlebt,Zug1,Ersatzwert,Gekauft,Ende,Ergebnis,Grund,Prüfsumme");
        foreach (var side in Enum.GetValues<Side>())
        {
            ulong? state=null;
            foreach (bool support in new[]{false,true})
            foreach (bool relieve in new[]{false,true})
            {
                var s=new Session(()=>stage.Create(side,seed),side,Difficulty.Normal);
                var start=s.View.Own.Where(p=>p.Kind.GroundTroop()).ToArray();
                int fork=side==Side.Blue ? 223 : 207;
                int limit=stage.Limit*Battle.TicksPerSecond;
                while (s.Match.Tick<100) Advance(s);
                Command(s,1);
                while (s.Match.Tick<fork) Advance(s);
                var v=s.View;
                var g=v.Platoons.Single(p=>p.Number==1);
                int strength=v.Members(1).Count();
                state??=s.Match.Checksum();
                Require(s.Match.Checksum()==state && v.Control[1]==side.Other() && g.Leader!=null &&
                    strength>0 && 2*strength<=g.Strength.Length && start.Length==36 &&
                    v.Members(1).Any(p=>p.CanStartMission && p.Kind.Captures()) &&
                    v.Members(2).Count(p=>p.CanStartMission)==12 && v.Members(3).Count(p=>p.CanStartMission)==12,
                    $"Aufholversuch · {seed} {side} · Schritt {fork}");
                Command(s,1,relieve);
                if (relieve) Command(s,2);
                if (support) Command(s,3);
                int? capture=null;
                while (!s.Ended)
                {
                    Advance(s);
                    if (s.View.Control[1]==side) capture??=s.Match.Tick;
                }
                var end=s.View;
                var run=s.Match.Campaign!;
                var progress=run.Serre!;
                var live=end.Own.Select(p=>p.Id).ToHashSet();
                var losses=start.Where(p=>!live.Contains(p.Id)).ToArray();
                int saved=start.Count(p=>p.PlatoonNumber==1 && live.Contains(p.Id));
                Require(progress.Recruited==0 && progress.Losses(end).Lost==losses.Length &&
                    run.DecisionTick==end.Tick && (run.Winner==side ? run.Held==CampaignRun.SerreHoldTicks : end.Tick==limit),
                    $"Entscheidung · {seed} {side} · Schritt {end.Tick}");
                string reason=run.Winner==side ? "B gehalten" : "Frist";
                string orders=$"100:1B {fork}:"+(relieve ? "1T 2B" : "1B")+(support ? " 3B" : "");
                Console.WriteLine($"{CheckBuild.Revision},{seed},{side},{s.Difficulty},{fork},{state:X16},{limit-fork},"+
                    $"{strength},{g.Strength.Length},{(relieve ? 1 : 0)},{(support ? 1 : 0)},{orders},{capture},"+
                    $"{progress.Longest},{start.Length-losses.Length},{saved},{losses.Sum(p=>p.Stats.Cost)},"+
                    $"{progress.Recruited},{end.Tick},{end.Outcome},{reason},{s.Match.Checksum():X16}");
            }
        }
    }
}
