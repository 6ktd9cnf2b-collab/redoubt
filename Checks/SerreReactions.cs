using Redoubt;

// The recorder reads both perspectives. Only the opponent's own observation
// reaches the planner, and the intervention times never depend on the trace.
internal static class SerreReactions
{
    private enum Mode { Übung, Kampagne, Frei }
    private const int Seed=1916;

    internal static void Run(string? weights)
    {
        TargetEvaluator? model=weights==null ? null : SelfPlay.LoadEvaluator(weights,null,out _);
        Console.WriteLine("Modus,Spieler,Stufe,Startwert,Zielwahl,Auswertungen,Sicht,Einnahmeversuch,ErsteÄnderung,Wechsel,KurzZurück,Reserve,Befehle,Weg,Lage");
        foreach (var mode in Enum.GetValues<Mode>())
        foreach (var player in Enum.GetValues<Side>())
        {
            BattleView? baseline=null;
            foreach (var level in Enum.GetValues<Difficulty>())
            foreach (bool enabled in model==null ? new[]{false} : new[]{false,true})
            {
                var first=Trial(mode,player,level,enabled ? model : null,ref baseline);
                var replay=Trial(mode,player,level,enabled ? model : null,ref baseline);
                if (first!=replay) throw new Exception($"Wiederholung {first} / {replay}");
                Console.WriteLine(first.Row);
            }
        }
    }

    private static (string Row,ulong State) Trial(Mode mode,Side player,Difficulty level,
        TargetEvaluator? model,ref BattleView? baseline)
    {
        var computer=player.Other();
        var game=mode switch
        {
            Mode.Übung => Battle.Coordinated(player,Seed),
            Mode.Kampagne => SerreTrial.Stage.Create(player,Seed),
            _ => new Battle(Somme.SerreSections,Seed)
        };
        game.SetAutonomy(player,Autonomy.Support);
        var view=game.Observe(computer);
        baseline??=view;
        string label=$"{mode},{player},{level},{Seed},"+(model==null ? "klassisch" : "Modell");
        if (!view.Own.SequenceEqual(baseline.Own) || !view.Contacts.SequenceEqual(baseline.Contacts) ||
            view.Income!=baseline.Income || view.Supply!=baseline.Supply || view.Ammunition!=baseline.Ammunition)
            throw new Exception(label+" · andere Startbedingungen");
        int calls=0;
        if (model!=null) game.SetTargetEvaluator(computer,choice=>{ calls++; return model(choice); });
        var free=game.Observe(player).Own.Where(p=>p.Kind.Captures()).Select(p=>p.Id).ToArray();
        int? seen=null,claim=null,reaction=null,reserve=mode==Mode.Übung ? view.Platoons[1].Identity : null;
        int changes=0,returns=0;
        List<string> orders=[],path=[],signals=[];
        Dictionary<string,(string Last,string? Before,int Since)> roles=[];
        Cell? last=null;
        while (!game.Finished && game.Tick<240)
        {
            int tick=game.Tick;
            void Send(int number,int zone)
            {
                var own=game.Observe(player);
                var goal=own.Map.Zones[zone].Cell;
                if (mode==Mode.Frei)
                {
                    if (game.Command(player,[free[number-1]],goal) is string reason) throw new Exception(label+reason);
                }
                else
                {
                    string result=game.Order(player,own.Members(number).Select(p=>p.Id),OrderKind.Capture,zone);
                    if (game.Observe(player).Platoons.Single(p=>p.Number==number).Order?.Zone!=zone)
                        throw new Exception($"{label} · Schritt {tick} · {result}");
                }
            }
            if (tick==0) Send(1,0);
            if (tick==64) Send(1,1);
            if (tick==68) Send(2,1);
            if (tick==72 && mode!=Mode.Übung) Send(3,1);
            view=game.Observe(computer);
            if (view.Contacts.Any(p=>p.Kind.Captures())) seen??=tick;
            if (view.Captures.Any(c=>c.Claimant==player || c.Contested)) claim??=tick;
            int previous=orders.Count;
            var before=view;
            BattlePlanner.Play(game,computer,level);
            view=game.Observe(computer);
            if (mode==Mode.Frei)
            {
                int sites=view.Own.Where(p=>!before.Own.Any(o=>o.Id==p.Id)).Sum(p=>p.Stats.Cost);
                int training=view.Training.Where(row=>row.Value.ReadyAt!=null &&
                    before.Training.GetValueOrDefault(row.Key)?.ReadyAt==null).Sum(row=>row.Value.Batches[0].Stats.Cost);
                if (before.Supply-view.Supply!=sites+training)
                    throw new Exception($"{label} · Schritt {tick} · Kosten {before.Supply-view.Supply} statt {sites+training}");
            }
            void Trace(string id,string role)
            {
                if (roles.TryGetValue(id,out var old))
                {
                    if (old.Last==role) return;
                    if (seen!=null || claim!=null) reaction??=tick;
                    changes++;
                    if (old.Before==role && tick-old.Since<=SerreObserver.Lifetime) returns++;
                }
                roles[id]=(role,old.Last,tick);
                orders.Add($"{tick}:{id}{role}");
            }
            foreach (var g in view.Platoons)
            {
                if (g.Order is not {} job) continue;
                if (job.Task==Mission.Position) reserve??=g.Identity;
                Trace($"Z{g.Identity}",job.Zone<0 ? $"R{job.Goal.X}/{job.Goal.Y}" : ((char)('A'+job.Zone)).ToString());
            }
            if (mode==Mode.Frei)
                foreach (var p in view.Own.Where(p=>p.PlatoonNumber==null && p.Duty?.Kind==DutyKind.Zone))
                    Trace($"T{p.Id}",((char)('A'+p.Duty!.Zone)).ToString());
            if (previous!=orders.Count)
            {
                string Spot(int i)
                {
                    var c=view.Captures[i];
                    return c.Contested ? "*" : c.Claimant==player ? $"+{c.Ticks}" : c.Claimant==computer ?
                        $"-{c.Ticks}" : view.Control[i]==player ? "S" : view.Control[i]==computer ? "K" : ".";
                }
                signals.Add($"{tick}:{view.Contacts.Count(p=>p.Kind.Captures())}/{Spot(0)}/{Spot(1)}/{Spot(2)}");
            }
            if (reserve!=null && view.Platoons.FirstOrDefault(g=>g.Identity==reserve)?.Leader is int leader)
            {
                var here=view.Own.Single(p=>p.Id==leader).Cell;
                if (here!=last) path.Add($"{tick}:{here.X}/{here.Y}");
                last=here;
            }
            game.Advance();
        }
        if (seen==null || roles.Count==0 || mode==Mode.Frei && model!=null && calls==0)
            throw new Exception(label+" · Vergleich unvollständig");
        return ($"{label},{calls},{seen},{claim},{reaction},{changes},{returns},{reserve},"+
            $"{string.Join(' ',orders)},{string.Join(' ',path)},{string.Join(' ',signals)}",game.Checksum());
    }
}
