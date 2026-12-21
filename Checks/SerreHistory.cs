using Redoubt;

internal static class SerreHistoryChecks
{
    private static readonly CampaignMission Stage=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Serre · "+message);
    }

    private static Piece[] Sight(Side defender,int zone,int range,int count,bool reverse=false)
    {
        var at=Stage.Map.Zones[zone].Cell;
        int direction=Math.Sign(Stage.Map.Base(defender.Other()).X-at.X)*(reverse ? -1 : 1);
        return Enumerable.Range(0,count).Select(i=>new Piece(1000+i,defender.Other(),Kind.Infantry,
            new(at.X+direction*range,at.Y+i-1),140)).ToArray();
    }

    internal static void Run(Side side)
    {
        Evidence(side);
        IdenticalView(side);
        Profiles(side);
        foreach (bool feint in new[]{false,true})
        {
            var ordinary=Replay(side,feint,false);
            var memory=Replay(side,feint,true);
            Check(ordinary.Start==memory.Start && ordinary.Post!=memory.Post,
                "gleiche Ausgangslage vor dem Vorziehen der Reserve");
            if (feint)
                Check(memory.FalseAlarms==0 && memory.Covered && ordinary.Covered,"Finte und Flankenwechsel");
            else
                Check(memory.Response<ordinary.Response && memory.Arrival<=Battle.CaptureTicks &&
                    ordinary.Arrival<=Battle.CaptureTicks,
                    "wiederholter Angriff ohne rechtzeitige Reaktion");
            Check(memory.Reversals==0 && ordinary.Reversals==0,"kurzer Rückwechsel");
        }
    }

    private static void Evidence(Side side)
    {
        var view=Stage.Create(side.Other(),1916).Observe(side);
        foreach (int zone in new[]{0,1,2})
        {
            var observer=new SerreObserver();
            var history=new SerreHistory();
            SerrePush? See(int tick,Piece[] contacts)
            {
                observer.Observe(view with { Tick=tick, Contacts=contacts });
                return history.Observe(observer.Last!,side);
            }
            See(0,Sight(side,zone,6,3));
            See(4,Sight(side,zone,5,4));
            See(8,[]);
            See(12,Sight(side,zone,4,3));
            See(16,Sight(side,zone,3,3));
            Check(history.Last(zone)==null && See(48,[])==null &&
                history.Last(zone) is { Peak:4,Start:4,Last:16 },"kurze Lücke innerhalb eines Angriffs");
            See(52,Sight(side,zone,6,3,true));
            See(56,Sight(side,zone,5,3,true));
            Check(See(88,[])==null,"andere Richtung");
            See(92,Sight(side,zone,6,3,true));
            See(96,Sight(side,zone,5,3,true));
            Check(See(128,[]) is { Start:96,Peak:3 } p && p.Zone==zone,"zwei abgeschlossene Vorstöße");
            if (zone==1)
            {
                Check(See(96+SerreHistory.Expectation,[])!=null &&
                    See(100+SerreHistory.Expectation,[])==null,"Erwartung verblasst");
            }
            else Check(See(132,Sight(side,zone==0 ? 2 : 0,5,3))==null &&
                See(136,[])==null,"frischer Flankenwechsel");
        }
    }

    // Keep own positions, current contacts and clock fixed. Only the
    // observed approach in the first wave or an unseen destination differs.
    private static void IdenticalView(Side side)
    {
        var view=Stage.Create(side.Other(),1916).Observe(side);
        IReadOnlyList<SerreOrder> Decide(bool first,int hidden,int remaining=500)
        {
            var planner=new SerrePlanner();
            foreach (int start in first ? new[]{0,48} : new[]{48})
            {
                foreach (int elapsed in new[]{0,4,36})
                {
                    var contacts=elapsed==36 ? [] : Sight(side,1,6-elapsed/4,3);
                    var sight=view with { Tick=start+elapsed, Contacts=contacts.Select(p=>
                        p with { Target=view.Map.Zones[hidden].Cell }).ToArray() };
                    planner.Orders(sight,Difficulty.Schwer,0,1200-sight.Tick);
                }
            }
            return planner.Orders(view with { Tick=88, Contacts=Sight(side,1,6,2) },
                Difficulty.Schwer,0,remaining);
        }

        var repeated=Decide(true,0);
        Check(repeated.Count(o=>o.Zone==1)==2 && Decide(false,0).Count(o=>o.Zone==1)==1 &&
            repeated.SequenceEqual(Decide(true,2)),"Vorgeschichte, verborgene Ziele und frischer Planer");
        Check(Decide(true,0,170).SequenceEqual(Decide(false,0,170)),"Restzeit geht vor Erwartung");
    }

    private static void Profiles(Side side)
    {
        var view=Stage.Create(side.Other(),1916).Observe(side);
        int Guards(Difficulty difficulty,int seen,bool taking=false) =>
            new SerrePlanner().Orders(view with { Contacts=Sight(side,1,5,seen),
                Captures=[default,taking ? new(side.Other(),10,false) : default,default] },
                difficulty,0,1200).Count(o=>o.Zone==1);
        Check(Guards(Difficulty.Leicht,3,true)==1 && Guards(Difficulty.Normal,3,true)==2 &&
            Guards(Difficulty.Normal,3)==1 && Guards(Difficulty.Schwer,3)==2,"Profile bei gleicher Sicht");
        var late=view with { Contacts=Sight(side,1,5,2) };
        Check(new SerrePlanner().Orders(late,Difficulty.Schwer,0,170).Count(o=>o.Zone==1)==2 &&
            new SerrePlanner().Orders(late,Difficulty.Schwer,0,500).Count(o=>o.Zone==1)==1,
            "letzte mögliche Angriffswelle");
    }

    private sealed record Result(string Start,Cell Post,int? Response,int? Arrival,int FalseAlarms,int Reversals,bool Covered);

    // Supply identical controlled sight reports to the two planners. No
    // extra troops enter the match. The unmodified formations actually move.
    private static Result Replay(Side side,bool feint,bool remember)
    {
        var game=Stage.Create(side.Other(),1916);
        var planner=new SerrePlanner(remember);
        const int third=276;
        int? response=null,arrival=null,extra=null,reserve=null;
        Cell post=default;
        HashSet<int> arriving=[];
        int alarms=0,reversals=0,flank=-1;
        string start="";
        bool covered=false;
        Dictionary<int,(string Last,string? Previous,int Since)> roles=[];
        for (int tick=0;tick<=third+48;tick++)
        {
            var view=game.Observe(side);
            if (tick%4==0)
            {
                if (tick==224)
                {
                    start=string.Join(' ',view.Own.Select(p=>$"{p.Id}{p.Cell}"));
                    flank=view.Platoons.Any(g=>g.Order?.Zone==0) ? 2 : 0;
                }
                if (tick==third)
                {
                    var column=view.Platoons.Single(g=>g.Order?.Task==Mission.Position);
                    reserve=column.Number;
                    post=column.Order!.Goal;
                    arriving=view.Members(reserve.Value).Where(p=>!view.Map.Zones[1].Contains(p.Cell))
                        .Select(p=>p.Id).ToHashSet();
                }
                int age=tick>=180 ? tick-180 : tick-100;
                Piece[] contacts=tick>=third ? feint ?
                    tick==third ? Sight(side,1,6,1) : Sight(side,flank,4,4) :
                    tick<third+8 ? Sight(side,1,6,2) : Sight(side,1,5,4) :
                    age is >=0 and <=12 ? Sight(side,1,6-age/4,4) : [];
                var orders=planner.Orders(view with { Contacts=contacts },Difficulty.Schwer,0,1200-tick);
                foreach (var order in orders)
                {
                    Check(order.Squad==null && game.DirectPlatoon(side,order.Number,order.Task,order.Goal,zone:order.Zone)==null,
                        "Vergleichsauftrag abgelehnt");
                    string role=order.Zone<0 ? $"R{order.Goal}" : order.Zone.ToString();
                    if (roles.TryGetValue(order.Number,out var old) && old.Previous==role &&
                        old.Last!=role && tick-old.Since<=SerreObserver.Lifetime) reversals++;
                    roles[order.Number]=(role,old.Last,tick);
                    if (tick>=third && order.Zone==1)
                    {
                        if (feint) alarms++;
                        if (order.Number==reserve) response??=tick-third;
                    }
                }
                if (tick>third && view.Platoons.Any(g=>g.Order?.Zone==flank)) covered=true;
            }
            if (!feint && tick>=third)
                foreach (var p in view.Members(reserve!.Value))
                    if (p.Kind.Captures() && p.Ready(tick) && !p.Underground(tick) && view.Map.Zones[1].Contains(p.Cell))
                    {
                        arrival??=tick-third;
                        if (response!=null && arriving.Contains(p.Id)) extra??=tick-third;
                    }
            game.Advance();
        }
        Console.WriteLine($"SERRE Spieler {side.Other()} · Finte {feint} · Vorgeschichte {remember} · Posten {post} · "+
            $"Reaktion {response} · vor Ort {arrival} · neu {extra} · Fehlalarm {alarms} · Rückwechsel {reversals} · Flanke {covered}");
        return new(start,post,response,arrival,alarms,reversals,covered);
    }
}
