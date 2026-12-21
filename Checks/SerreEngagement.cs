using Redoubt;

// Replay the same player commands against both revisions. Only the test
// runner observes the two sides. The planner gets its own BattleView.
internal static class SerreEngagement
{
    private enum Case { Früh, Verzögert, Finte, Sperre, Führung }
    private sealed class Move(SerreOrder order)
    {
        internal SerreOrder Order => order;
        internal int? Arrival { get; private set; }

        internal void Observe(BattleView view)
        {
            if (Arrival!=null) return;
            bool Arrived(Piece p) => p.Kind.Captures() && p.Ready(view.Tick) && !p.Underground(view.Tick) &&
                (order.Task==Mission.Capture ? view.Map.Zones[order.Zone].Contains(p.Cell) :
                    p.Kind==Kind.Officer && p.Cell==order.Goal);
            if (view.Own.Any(p=>(order.Squad!=null ? p.Id==order.Squad : p.PlatoonNumber==order.Number) &&
                Arrived(p))) Arrival=view.Tick;
        }
    }

    internal static void Run()
    {
        Console.WriteLine("Spielerseite,Lage,Startwert,Takt,Zug,Ziel,Grund,Erwartet,Ankunft,AusfallSpitze,BesitzB,Endtakt,Ergebnis,Sterne");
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
        var officers=view.Platoons.ToDictionary(g=>g.Number,g=>g.Leader!.Value);
        if (test==Case.Sperre)
        {
            // Isolate the middle column with visible, fixed obstacles in this fixture only.
            var at=view.Own.Single(p=>p.Id==officers[2]).Cell;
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
        Dictionary<(int Group,int? Squad),Move> active=[];
        int? leader=null, lost=null;
        game.Campaign!.RecordSerreOrder=order=>
        {
            if (leader==null && order.Zone==1 && order.Squad==null) leader=officers[order.Number];
            var move=new Move(order);
            move.Observe(view);
            active[(order.Number,order.Squad)]=move;
            log.Add(move);
        };
        List<string> changes=[];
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
            if (leader!=null && lost==null && !view.Own.Any(p=>p.Id==leader)) lost=view.Tick;
            foreach (var activeMove in active.Values) activeMove.Observe(view);
        }
        if (!session.Ended || leader==null || test==Case.Führung && lost==null ||
            test==Case.Sperre && log.Any(m=>m.Order.Number==2 && m.Order.Zone==1))
            throw new InvalidOperationException($"Vergleichslage prüfen · {test} · {player}");
        foreach (var move in log)
        {
            var order=move.Order;
            string goal=order.Task==Mission.Capture ? ((char)('A'+order.Zone)).ToString() :
                $"Reserve {order.Goal.X}/{order.Goal.Y}";
            string unit=order.Squad is int id ? $"Trupp {id}" : order.Number.ToString();
            Console.WriteLine($"{player},{test},{seed},{order.Tick},{unit},{goal},{order.Reason},"+
                $"{order.Tick+order.Travel},{move.Arrival},{lost},{string.Join(' ',changes)},{view.Tick},{session.View.Outcome},{game.Campaign!.Stars}");
        }
    }
}
