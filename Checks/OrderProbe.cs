using Redoubt;

// Only the test driver exchanges the order of the two planners.
// Compare both observations after both calls. Neither planner sees this trace.
internal static class OrderProbe
{
    private static Battle Start(int seed) => new Battle(Somme.Beaumont,seed).Configure(new(Sectors:true));

    private static void Plan(Battle game,Side first)
    {
        BattlePlanner.Play(game,first,Difficulty.Schwer);
        BattlePlanner.Play(game,first.Other(),Difficulty.Schwer);
    }

    private readonly record struct Result(string Outcome,int Tick)
    {
        public override string ToString() => $"{Outcome}/{Tick}";
    }

    private static Result Play(int seed,Side first,int swap=0)
    {
        var game=Start(seed);
        while (!game.Finished && game.Tick<14400)
        {
            Plan(game,game.Tick+1==swap ? first.Other() : first);
            game.Advance();
        }
        if (!game.Finished) throw new InvalidOperationException($"Offene Partie {game.Seed}");
        return new(game.Observe(Side.Blue).Outcome,game.Tick);
    }

    private static BattleView[] Both(Battle g) => [g.Observe(Side.Blue),g.Observe(Side.Gold)];
    private static string Point(Cell cell) => $"{cell.X}:{cell.Y}";
    private static string Join(IEnumerable<string> fields) => string.Join(" ",fields.Order(StringComparer.Ordinal));

    private static string Grenades(BattleView[] views) => Join(views.SelectMany(v=>v.Throws)
        .Where(t=>t.Impact.Born==views[0].Tick+Toss.FlightTicks).Distinct().Select(t=>$"{Point(t.From)}>{Point(t.Impact.At)}"));

    private static string[] Strength(BattleView[] views) => views.SelectMany(v=>v.Own)
        .Select(p=>$"{p.Side}-{p.Kind}-{p.Health}").Order(StringComparer.Ordinal).ToArray();
    private static string Units(BattleView[] views) => Join(views.SelectMany(v=>v.Own)
        .Select(p=>$"{p.Side}-{p.Kind}-{Point(p.Cell)}-{p.Health}"));
    private static string Barracks(BattleView[] views) => Join(views.SelectMany(v=>v.Own)
        .Where(p=>p.Kind==Kind.Barracks).Select(p=>$"{p.Side}-{Point(p.Cell)}#{p.Id}"));

    private static string Commands(BattleView[] before,BattleView[] after)
    {
        IEnumerable<string> Changed(BattleView prior,BattleView view)
        {
            foreach (var unit in view.Own)
            {
                var old=prior.Own.FirstOrDefault(p=>p.Id==unit.Id);
                if (old==null || old.Target==unit.Target && old.Assignment==unit.Assignment && old.Duty==unit.Duty)
                    continue;
                string goal=unit.Target is Cell end ? Point(end) : "-";
                yield return $"{view.Side}-{unit.Kind}@{Point(unit.Cell)}>{goal}-{unit.Assignment?.Kind}-{unit.Duty?.Zone}";
            }
            foreach (var group in view.Platoons)
            {
                var order=group.Order;
                if (prior.Platoons.FirstOrDefault(g=>g.Number==group.Number)?.Order==order) continue;
                string goal=order==null ? "-" : Point(order.Goal);
                yield return $"{view.Side}-Z{group.Number}>{goal}-{order?.Task}";
            }
        }
        return Join(before.Zip(after,Changed).SelectMany(items=>items));
    }

    private static string Shots(BattleView[] views) => Join(views.SelectMany(v=>v.Impacts)
        .Where(i=>i.Victim!=null && !i.Destroyed && i.From!=i.At).Distinct().Select(i=>$"{i.Kind}@{Point(i.From)}>{Point(i.At)}-{i.Victim}"));

    private sealed class Difference
    {
        public int Step { get; private set; }
        private string detail="";

        public void Compare(int step,string a,string b)
        {
            if (Step!=0 || a==b) return;
            Step=step;
            string[] left=a.Split(' '),right=b.Split(' ');
            detail=$"{Join(left.Except(right))}/{Join(right.Except(left))}";
        }

        public override string ToString() => $"{Step},{detail}";
    }

    private static bool Due(BattleView[] views,int step,bool preparation) =>
        views.All(v=>v.Training.Values.Any(t=>t.ReadyAt==step && t.Batches[0].CanPlan==preparation));

    private static string Trace(int seed)
    {
        var a=Start(seed);
        var b=Start(seed);
        var va=Both(a);
        var vb=Both(b);
        int formation=0,deployment=0;
        Difference purchase=new(),march=new(),toss=new(),shot=new(),hit=new();
        while (!a.Finished && !b.Finished && a.Tick<14400)
        {
            int step=a.Tick+1;
            Plan(a,Side.Blue);
            Plan(b,Side.Gold);
            if (march.Step==0 || purchase.Step==0)
            {
                var pa=Both(a);
                var pb=Both(b);
                purchase.Compare(step,Barracks(pa),Barracks(pb));
                march.Compare(step,Commands(va,pa),Commands(vb,pb));
            }
            if (formation==0 && Due(va,step,true) && Due(vb,step,true)) formation=step;
            if (deployment==0 && Due(va,step,false) && Due(vb,step,false)) deployment=step;
            a.Advance();
            b.Advance();
            if (purchase.Step==0 && a.Checksum()!=b.Checksum())
                throw new InvalidOperationException($"Abweichung vor dem Kasernenbau bei {seed}, Schritt {step}");
            va=Both(a);
            vb=Both(b);
            if (toss.Step==0) toss.Compare(step,Grenades(va),Grenades(vb));
            if (shot.Step==0) shot.Compare(step,Shots(va),Shots(vb));
            // A different position or allocation of IDs alone is not a casualty.
            if (hit.Step==0 && !Strength(va).SequenceEqual(Strength(vb)))
                hit.Compare(step,Units(va),Units(vb));
            if (hit.Step!=0 && march.Step!=0 && toss.Step!=0 && shot.Step!=0 && deployment!=0) break;
        }
        if (purchase.Step==0 || formation==0 || deployment==0 || hit.Step==0 || march.Step==0)
            throw new InvalidOperationException($"Unvollständige Spur bei {seed}");
        return $"{purchase},{formation},{deployment},{march},{toss},{shot},{hit},"+
            $"{Play(seed,Side.Blue,purchase.Step)},{Play(seed,Side.Gold,purchase.Step)}";
    }

    internal static void Run()
    {
        Console.WriteLine("Start,Blau_zuerst,Gold_zuerst,Kauf,Kasernen,Aufstellung,Ausbildung,Befehl,Auftraege,"+
            "Wurf,Flug,Schuss,Treffer,Staerke,Trupp,Nur_Kauf_getauscht,Ausser_Kauf_getauscht");
        var seeds=from start in new[]{1200018,1300018} from i in Enumerable.Range(0,100) select start+20*(i/2)+i%2;
        foreach (var row in seeds.AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(seed=>
        {
            var a=Play(seed,Side.Blue);
            var b=Play(seed,Side.Gold);
            return $"{seed},{a},{b},"+(a.Outcome==b.Outcome ? new string(',',13) : Trace(seed));
        })) Console.WriteLine(row);
    }
}
