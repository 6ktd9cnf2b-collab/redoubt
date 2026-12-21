using Redoubt;

// Reproduce the paired field trials without changing normal play or its random streams.
internal static class PozieresComparison
{
    private static readonly Scenario Map=Somme.TrenchMaps[1];
    private static readonly Side[] sides=Enum.GetValues<Side>();

    internal static void Run()
    {
        foreach (var side in sides)
        {
            var start=new Battle(Map).Configure(new(Facilities:true)).Observe(side);
            foreach (var post in start.Facilities)
            {
                var walks=start.Own.Where(p=>p.Kind.Captures())
                    .Select(p=>Battle.PreviewWalk(start,p,post.Cell)).OfType<TravelPreview>().ToArray();
                Console.WriteLine($"{side} {post.Name} · {walks.Min(w=>w.Ticks)} Takte ab Aufstellung");
            }
            foreach (var tactic in Enum.GetValues<MarchTactic>())
                foreach (bool flank in new[]{false,true}) Attack(side,tactic,flank);
            foreach (bool sectors in new[]{false,true})
                for (int count=0;count<=2;count++) Crossing(side,sectors,count);
        }
        foreach (int seed in Enumerable.Range(1916,6))
            foreach (bool active in new[]{false,true}) Match(seed,active);
    }

    private static Battle Field(Side side,bool sectors)
    {
        var battle=new Battle(Map,1916,BattleRules.FreePractice,Map.Starts.Where(p=>p.Kind==Kind.HQ))
            .Configure(new(Sectors:sectors,Passages:true));
        foreach (var team in sides) battle.SetAutonomy(team,Autonomy.Manual);
        battle.Add(side.Other(),Kind.Nest,new(39,26),0);
        return battle;
    }

    private static void Attack(Side side,MarchTactic tactic,bool flank)
    {
        var game=Field(side,true);
        int dx=side==Side.Blue ? -1 : 1;
        var enemy=side.Other();
        var nest=game.Observe(enemy).Own.Single(p=>p.Kind==Kind.Nest);
        if (flank) game.Add(side,Kind.Infantry,new(39+dx*4,26),0);
        Cell goal=new(39,25);
        var cells=Map.Board.Cells().Where(c=>Map.Board.Open(c) && !Map.Board.Trenches.Contains(c) &&
            (flank ? c.Y is 23 or 24 && Math.Abs(c.X-39)<=2 :
            (c.X-39)*dx>=5 && (c.X-39)*dx<=9 && Math.Abs(c.Y-26)<=2))
            .OrderBy(c=>c.Distance(flank ? new(39,23) : new(39+dx*6,26))).Take(8).ToArray();
        for (int i=0;i<cells.Length;i++) game.Add(side,i==0 ? Kind.Officer : Kind.Infantry,cells[i],0);
        var attackers=game.Observe(side).Own.Where(p=>p.Kind.GroundTroop()).ToArray();
        if (game.Enlist(side,attackers.TakeLast(cells.Length).Select(p=>p.Id))!=null ||
            game.SetTactic(side,1,tactic)!=null || game.DirectPlatoon(side,1,Mission.Position,goal)!=null)
            throw new Exception("Aufstellung");
        int slowed=0,turns=0,arrived=0;
        var facing=nest.Mount!.Facing;
        int remaining=attackers.Length;
        while (game.Tick<160)
        {
            game.Advance();
            var own=game.OwnState(side).Own.Where(p=>p.Kind.GroundTroop()).ToArray();
            remaining=own.Length;
            slowed+=own.Count(p=>game.Pressure(p).Slowed);
            if (game.OwnState(enemy).Own.FirstOrDefault(p=>p.Id==nest.Id)?.Mount is { } mount && mount.Facing!=facing)
            {
                turns++;
                facing=mount.Facing;
            }
            if (own.Any(p=>p.Cell==goal)) { arrived=game.Tick; break; }
        }
        Console.WriteLine($"MG {side} {tactic} {(flank ? "Flanke" : "Front")} · {arrived} Takte · "+
            $"{attackers.Length-remaining} Ausfälle · {slowed} Drucktakte · {turns} Schwenks");
    }

    private static void Crossing(Side side,bool sectors,int count)
    {
        var game=Field(side,sectors);
        // Northward counterattack for Gold, southward approach for Blue.
        int from=side==Side.Blue ? 21 : 23,to=44-from;
        for (int i=0;i<count;i++)
        {
            game.Add(side,Kind.Pioneer,new(39+i,from),0);
            if (game.OpenPassage(side,[game.Observe(side).Own.Last().Id],new(39+i,22))!=null)
                throw new Exception("Arbeitsplatz");
        }
        while (game.Tick<32 && game.OwnState(side).Own.Any(p=>p.Assignment is PassageWork)) game.Advance();
        foreach (var pioneer in game.OwnState(side).Own.Where(p=>p.Kind==Kind.Pioneer).ToArray())
            game.Command(side,[pioneer.Id],new(pioneer.Cell.X==39 ? 37 : 42,from));
        game.Add(side,Kind.Infantry,new(39,from+(from-22)),0);
        var squad=game.Observe(side).Own.Last();
        int start=game.Tick;
        if (game.Command(side,[squad.Id],new(39,to))!=null) throw new Exception("Durchgang");
        while (game.Tick<start+120 && game.OwnState(side).Own.Any(p=>p.Id==squad.Id && p.Cell!=new Cell(39,to)))
            game.Advance();
        var troop=game.OwnState(side).Own.FirstOrDefault(p=>p.Id==squad.Id);
        Console.WriteLine($"Garten {side} MG-Sektor {sectors} {count} offen · {start} Arbeit + {game.Tick-start} Marsch · "+
            $"{troop?.Cell} · {squad.Health-(troop?.Health ?? 0)} LP Verlust");
    }

    private static void Match(int seed,bool active)
    {
        var game=new Battle(Map,seed).Configure(new(Facilities:active));
        var posts=new Battle(Map,seed).Configure(new(Facilities:true)).Observe(Side.Blue).Facilities;
        var held=new int[2,3];
        var occupied=new int[2,3];
        var previous=new int[]{Battle.StartingAmmunition,Battle.StartingAmmunition};
        var bonus=new int[2];
        var sight=new int[2];
        var aid=new int[2];
        while (!game.Finished && game.Tick<3600)
        {
            foreach (var side in sides) BattlePlanner.Play(game,side,Difficulty.Normal);
            game.Advance();
            foreach (var side in sides)
            {
                var view=game.Observe(side);
                int i=(int)side;
                foreach (var site in posts)
                    if (view.Own.Any(p=>p.Garrisoned && p.Cell==site.Cell && p.Kind.Captures()))
                        occupied[i,(int)site.Function]++;
                foreach (var post in view.Facilities.Where(f=>f.Side==side && f.Active))
                {
                    held[i,(int)post.Function]++;
                    if (post.Function==Facility.Depot && game.Tick%Battle.DeliveryTicks==0 && !game.Finished)
                    {
                        int spent=view.Own.Where(p=>p.Kind.Artillery() && p.LastAttack==game.Tick).Sum(p=>p.Stats.AmmunitionCost);
                        int normal=previous[i]-spent+Battle.AmmunitionDelivery(side,view.Control);
                        bonus[i]+=Math.Clamp(view.Ammunition-normal,0,2);
                    }
                    if (post.Function==Facility.Lookout && view.Occupant(post.Cell) is { } guard)
                    {
                        var ordinary=view with { Own=[..view.Own.Select(p=>p.Id==guard.Id ? p with { Lookout=false } : p)] };
                        if (view.Contacts.Any(t=>t.Kind!=Kind.HQ && !ordinary.SeesAnyTile(t))) sight[i]++;
                    }
                    if (post.Function==Facility.Hospital && view.Own.Any(p=>p.Treating!=null && p.Cell.Within(post.Cell,3) &&
                        view.Own.Any(t=>t.Id==p.Treating && t.Cell.Within(post.Cell,3) && t.Cell.Within(p.Cell,1))))
                        aid[i]++;
                }
                previous[i]=view.Ammunition;
            }
        }
        string Report(int i) => $"{occupied[i,0]}/{occupied[i,1]}/{occupied[i,2]} · {held[i,0]}/{held[i,1]}/{held[i,2]} · {sight[i]}/{bonus[i]}/{aid[i]}";
        Console.WriteLine($"Partie {seed} {active} · {game.Tick} · {game.Observe(Side.Blue).Outcome} · {Report(0)} · {Report(1)}");
    }
}
