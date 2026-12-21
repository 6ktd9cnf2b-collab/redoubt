using Redoubt;

// Replay the same player commands against both revisions. Only the test
// runner observes the two sides. The planner gets its own BattleView.
internal static class SerreEngagement
{
    private enum Case { Früh, Verzögert, Finte, Sperre, Führung }
    private sealed record Move(int Tick,int Group,PlatoonOrder Order,string Reason,int Estimate)
    {
        internal int? Arrival;
    }

    internal static void Run()
    {
        Console.WriteLine("Spielerseite,Lage,Startwert,Takt,Zug,Ziel,Grund,Erwartet,Ankunft,Ausfall2,BesitzB,Endtakt,Ergebnis,Sterne");
        foreach (var side in Enum.GetValues<Side>())
        foreach (var test in Enum.GetValues<Case>())
            Play(side,test);
    }

    private static void Play(Side player,Case test)
    {
        var mission=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
        var computer=player.Other();
        int seed=test==Case.Führung ? 1917 : 1916;
        var session=new Session(()=>mission.Create(player,seed),player,Difficulty.Schwer);
        var game=session.Match;
        var view=game.Observe(computer);
        int leader=view.Platoons[1].Leader!.Value;
        if (test==Case.Sperre)
        {
            // Isolate the middle column with visible, fixed obstacles in this fixture only.
            var at=view.Own.Single(p=>p.Id==leader).Cell;
            foreach (var c in view.Board.Cells().Where(c=>view.Board.Open(c) &&
                Math.Max(Math.Abs(c.X-at.X),Math.Abs(c.Y-at.Y))==5))
            {
                if (view.Own.Any(p=>p.Occupies(c))) throw new InvalidOperationException($"Sperre bei {c} belegt");
                game.Add(computer,Kind.Wire,c,0);
            }
            view=game.Observe(computer);
        }
        (int Tick,int Group,int Zone)[] script=test switch
        {
            Case.Verzögert => [(4,1,0),(88,2,1),(96,3,1)],
            Case.Finte => [(4,1,0),(80,1,1),(84,2,1),(88,3,1)],
            Case.Führung => [(0,1,1),(0,2,1),(0,3,1)],
            _ => [(4,1,1),(8,2,1),(12,3,1)]
        };
        List<Move> log=[];
        List<string> changes=[];
        int? lost=null;
        while (!session.Ended && view.Tick<mission.Limit*Battle.TicksPerSecond)
        {
            foreach (var (tick,number,zone) in script)
            {
                if (view.Tick!=tick) continue;
                var platoon=session.View.Platoons.Single(p=>p.Number==number);
                string result=session.Order([platoon.Leader!.Value],OrderKind.Capture,zone);
                if (session.View.Platoons.Single(p=>p.Number==number).Order?.Zone!=zone)
                    throw new InvalidOperationException($"{test} · {player} · {tick} · {result}");
            }
            var before=view;
            session.Step();
            view=game.Observe(computer);
            if (before.Control[1]!=view.Control[1]) changes.Add($"{view.Tick}:{view.Control[1]}");
            if (lost==null && !view.Own.Any(p=>p.Id==leader)) lost=view.Tick;
            foreach (var group in view.Platoons)
            {
                var old=before.Platoons.FirstOrDefault(g=>g.Number==group.Number);
                if (group.Order is not { } order) continue;
                if (order!=old?.Order && old?.Leader is int id)
                {
                    var officer=before.Own.Single(p=>p.Id==id);
                    var path=PlanningRoutes.For(before).Route(officer,order.Goal)!;
                    int entry=Array.FindIndex(path,before.Map.Zones[order.Zone].Contains);
                    int eta=before.Tick+Battle.ArrivalTicks(before,officer,entry<0 ? path : path[..(entry+1)]);
                    log.Add(new(before.Tick,group.Number,order,"Zugnummer",eta));
                }
                var move=log.LastOrDefault(m=>m.Group==group.Number);
                if (move is { Arrival:null } && view.Members(group.Number).Any(p=>p.Kind.Captures() &&
                    p.Ready(view.Tick) && !p.Underground(view.Tick) && (order.Task==Mission.Capture
                        ? view.Map.Zones[order.Zone].Contains(p.Cell) : p.Id==group.Leader && p.Cell==order.Goal)))
                    move.Arrival=view.Tick;
            }
        }
        if (!session.Ended) throw new InvalidOperationException($"Offen · {test} · {player}");
        foreach (var move in log)
        {
            var order=move.Order;
            string goal=order.Task==Mission.Capture ? ((char)('A'+order.Zone)).ToString() :
                $"Reserve {order.Goal.X}/{order.Goal.Y}";
            Console.WriteLine($"{player},{test},{seed},{move.Tick},{move.Group},{goal},{move.Reason},"+
                $"{move.Estimate},{move.Arrival},{lost},{string.Join(' ',changes)},{view.Tick},{session.View.Outcome},{game.Campaign!.Stars}");
        }
    }
}
