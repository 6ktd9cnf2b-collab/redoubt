using Redoubt;

internal static class DuelChecks
{
    private static void Require(bool ok,string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Ungültiges Paket angenommen");
    }

    internal static void Run()
    {
        var settings=new DuelSettings(1,DuelMode.Front,Side.Gold);
        Require(settings.Encode().SequenceEqual(new byte[]{25,1,2,1,0,0,0}),"Format der Einladung");
        Reject(()=>DuelSettings.Decode([22,1,2,1,0,0,0]));
        Reject(()=>DuelSettings.Decode([3,1,2,1]));
        Reject(()=>DuelSettings.Decode([4,1,2,1,4,3,2,1]));
        Require(DuelSettings.Decode(settings.Encode())==settings,"Spielauswahl");
        for (int i=0;i<DuelSettings.Length;i++)
        {
            var broken=settings.Encode();
            broken[i]=255;
            Reject(()=>DuelSettings.Decode(broken));
        }
        foreach (string value in new[]{"","localhost","https://example.org","127.1","0","0.0.0.0","255.255.255.255","::","ff02::1"})
            Require(!DuelLink.ValidAddress(value),"IP-Filter");
        Require(DuelLink.ValidAddress("192.0.2.1") && DuelLink.ValidAddress("2001:db8::1"),"IPv4 und IPv6");
        Protocol(settings);
        Commitments(settings);
        Timing();
        CheckOwnership(settings);
        CheckRelease(settings);
        CheckPlatoonSupport(new(6,DuelMode.Verdun,Side.Blue),14);
        CheckPlatoonSupport(new(0,DuelMode.Headquarters,Side.Blue),24);
        CheckPlatoonSupport(new(0,DuelMode.Headquarters,Side.Blue),24,attack:false);
        CheckLimits(settings);
        CheckTrainingEdits(settings);
        Consolidate(settings);
        CheckMaps();
        CheckNimyWork();
    }

    private static void CheckPlatoonSupport(DuelSettings settings,int front,bool attack=true)
    {
        bool withMedic=settings.Map.Allows(Side.Blue,Kind.Medic);
        var a=new Duel(settings,Side.Blue,1916);
        var b=new Duel(settings,Side.Gold,1916);
        foreach (var link in new[]{a,b})
        {
            var game=link.Session.Match;
            game.Add(Side.Blue,Kind.Infantry,new(front,9),0);
            game.Add(Side.Blue,Kind.Infantry,new(front-8,9),0);
            if (withMedic) game.Add(Side.Blue,Kind.Medic,new(front-9,8),0);
            game.Add(Side.Gold,Kind.Infantry,new(front+3,9),0);
        }
        var team=a.Session.View.Own.Select(p=>p.Id).Order().TakeLast(withMedic ? 3 : 2).ToArray();
        int enemy=b.Session.View.Own.Max(p=>p.Id);
        Piece Rear()=>a.Session.View.Own.Single(p=>p.Id==team[1]);
        Require(a.Session.Submit(new(PlayerAction.Enlist,Units:team))==null,"Zug im Duell bilden");
        b.Session.Order([enemy],OrderKind.Hold);
        bool aided=false;
        for (int tick=0;tick<32;tick++)
        {
            if (tick==4)
            {
                Require(Rear().Cell.X>front-8 && Rear().LastAttack<0,"Automatisch nachrücken im Duell");
                if (attack) a.Session.Order(team,OrderKind.Attack);
            }
            byte[] blue=a.Seal(),gold=b.Seal();
            a.Complete(gold[2..]);
            b.Complete(blue[2..]);
            if (attack && tick==4) Require(Rear().Assignment?.ReferenceId==enemy,"Zugangriff im Duell");
            if (!attack) Require(Battle.SelectedPlatoon(a.Session.View,team.ToHashSet()) is { Order:null },"Unbefohlener Zugangriff im Duell");
            if (withMedic)
            {
                var medic=a.Session.View.Own.Single(p=>p.Id==team[2]);
                if (medic.Treating==team[0] && medic.Cell.Within(new(front,9),1)) aided=true;
            }
            Require(a.Session.Match.Checksum()==b.Session.Match.Checksum(),"Nachrücken im Gleichschritt");
        }
        Require(Rear().LastAttack>0,"Gemeinsames Feuer im Duell");
        if (withMedic) Require(aided,"Sanitäter erreicht die Zugspitze im Duell");
    }

    private static void CheckMaps()
    {
        Scenario[] sites=[Somme.Beaumont,Somme.Pozieres,Somme.LaBoisselle,Somme.Longueval,Somme.Serre,Uschok.Map,Verdun.Map,Nimy.Map];
        Require(Practice.Maps.SequenceEqual(sites),"Ortsnummern der Einladung");
        Require(DuelSettings.Modes(7).Select(m=>(int)m).SequenceEqual([7,8,9,10]),"Nimy · feste Kennungen der Spielarten");
        Reject(()=>new DuelSettings(-1,DuelMode.Front,Side.Blue).Encode());
        Reject(()=>new DuelSettings(256,DuelMode.Headquarters,Side.Blue).Encode());
        Reject(()=>DuelSettings.Decode([DuelSettings.Version,6,0,0,0,0,0]));
        Reject(()=>DuelSettings.Decode([8,0,0,0,1,1,7]));
        Require(DuelSettings.Decode([25,0,0,0,4,3,7]).Options==new MatchOptions(Intensity.Extreme,Intensity.High,true,true,true),
            "Extremer Beschuss und intensives Wetter");
        Require(DuelSettings.Decode([25,0,0,0,5,1,7]).Options.Artillery==Intensity.Drumfire,"Trommelfeuer");
        Reject(()=>DuelSettings.Decode([19,0,0,0,4,1,7]));
        Reject(()=>DuelSettings.Decode([20,0,0,0,4,1,7]));
        Reject(()=>DuelSettings.Decode([21,0,0,0,4,1,7]));
        Reject(()=>DuelSettings.Decode([25,0,0,0,6,1,7]));
        Reject(()=>DuelSettings.Decode([25,0,0,0,1,4,7]));
        Reject(()=>DuelSettings.Decode([25,0,0,0,1,1,8]));
        Reject(()=>DuelSettings.Decode([4,1,2,1]));
        for (int i=0;i<sites.Length;i++)
        foreach (var mode in Enum.GetValues<DuelMode>())
        {
            bool valid=mode switch
            {
                DuelMode.Headquarters=>i<5,
                DuelMode.Trenches or DuelMode.Front=>i is 0 or 1 or 4,
                DuelMode.Verdun=>i==6,
                DuelMode.PassAttack or DuelMode.Supply or DuelMode.Withdrawal=>i==5,
                _=>i==7
            };
            foreach (var host in Enum.GetValues<Side>())
            {
                var offer=new DuelSettings(i,mode,host);
                byte[] bytes=[i switch { 6=>23, 7=>24, _=>(byte)25 },(byte)i,(byte)mode,(byte)host,0,0,0];
                if (!valid)
                {
                    Reject(()=>offer.Encode());
                    Reject(()=>DuelSettings.Decode(bytes));
                    continue;
                }
                Require(offer.Encode().SequenceEqual(bytes) && DuelSettings.Decode(bytes)==offer,"Angebot "+offer);
                foreach (byte incompatible in new byte[]{23,24,25}.Where(v=>v!=bytes[0]))
                    Reject(()=>DuelSettings.Decode([incompatible,..bytes[1..]]));
                var expected=mode is DuelMode.Trenches or DuelMode.Front ?
                    i==4 ? Somme.SerreSections : Somme.TrenchMaps[i] : sites[i];
                Require(offer.Map==expected,"Gelände "+offer);
                if (expected.IsVerdun)
                {
                    Require(DuelSettings.Decode([DuelSettings.Version,6,6,0,1,0,0]).Options==new MatchOptions(Intensity.Low),"Beschuss in Verdun");
                    Reject(()=>(offer with { Options=new(Trial:true) }).Encode());
                    var a=new Duel(offer,host,1916);
                    var b=new Duel(offer,host.Other(),1916);
                    foreach (var link in new[]{a,b})
                    {
                        var s=link.Session;
                        // Identical external battery on each peer. Only orders
                        // and the usual check values travel over the wire.
                        s.Match.ScheduleImpact(host,expected.Zones[0].Cell,7);
                        s.Match.ScheduleImpact(host,expected.Board.Cells().First(c=>expected.Terrain(c)=='p'),8);
                        for (int shot=0;shot<12;shot++) s.Match.ScheduleImpact(host,Verdun.Forts[0].Center,9+shot);
                        Require(!s.Match.Rules.Computer && s.View.VerdunStatus!=null,"Verdun im Duell");
                        s.Order(s.View.Members(1).Select(p=>p.Id).ToArray(),OrderKind.Capture,6);
                        Require(s.Submit(new(PlayerAction.Relieve,2,1))==null &&
                            s.Submit(new(PlayerAction.SupportSector,2))==null,"Verdun-Befehle im Duell");
                    }
                    for (int tick=0;tick<120;tick++)
                    {
                        byte[] first=a.Seal(), second=b.Seal();
                        a.Complete(second[2..]);
                        b.Complete(first[2..]);
                        Require(a.Session.Match.Checksum()==b.Session.Match.Checksum(),"Verdun nicht synchron");
                    }
                    var firstView=a.Session.View;
                    var secondView=b.Session.View;
                    Require(firstView.ShellCraters.Count>0 && firstView.Breaches.Contains(expected.Zones[0].Cell) &&
                        firstView.Board.RuinedWorks.Contains(Verdun.Forts[0].Center) &&
                        firstView.ShellCraters.SetEquals(secondView.ShellCraters) &&
                        firstView.Breaches.SetEquals(secondView.Breaches) &&
                        firstView.Board.RuinedWorks.SetEquals(secondView.Board.RuinedWorks),"Beschussfolgen im Duell");
                }
                else if (expected.IsNimy)
                {
                    Reject(()=>(offer with { Options=new(Weather:Intensity.Low) }).Encode());
                    for (int j=4;j<=6;j++)
                    {
                        var changed=bytes.ToArray();
                        changed[j]=1;
                        Reject(()=>DuelSettings.Decode(changed));
                    }
                    ReplayNimy(offer);
                }
                else if (expected.IsWinter) ReplayWinter(offer);
                else if (host==Side.Blue) Replay(offer);
            }
        }
    }

    private static void NimyStep(Duel blue,Duel gold)
    {
        byte[] left=blue.Seal(), right=gold.Seal();
        blue.Complete(right[2..]);
        gold.Complete(left[2..]);
        Require(blue.Session.Match.Checksum()==gold.Session.Match.Checksum(),"Nimy nicht synchron");
    }

    private static void ReplayNimy(DuelSettings settings)
    {
        var blue=new Duel(settings,Side.Blue,1914);
        var gold=new Duel(settings,Side.Gold,1914);
        var mission=settings.Mission;
        Require(mission==(settings.Mode==DuelMode.Bridges ? null : CampaignMission.NimyChapters[(int)settings.Mode-8]),
            "Nimy · Spielart und Auftrag");
        foreach (var s in new[]{blue.Session,gold.Session})
        {
            NimyBattleChecks.StartingPlatoons(s.View);
            Require(!s.Match.Rules.Computer && !s.SwitchSide() && s.View.BridgeBattle==(mission==null) &&
                s.Match.Campaign?.Mission==mission && s.View.Bridges[2].Open==(settings.Mode==DuelMode.MonsRetreat),
                "Nimy · Startaufstellung und Seitenbindung");
            Require(s.Submit(new(PlayerAction.Tactic,2,(int)MarchTactic.Objective))==null,"Nimy · Taktik vormerken");
        }
        NimyStep(blue,gold);
        foreach (var s in new[]{blue.Session,gold.Session})
            Require(s.View.Platoons[1].Tactic==MarchTactic.Objective && s.View.Platoons[0].Tactic==MarchTactic.Flexible,
                "Nimy · Taktik beider Seiten");

        // Give the host the initiative, switching sides between replays.
        bool british=settings.Host==Side.Blue;
        var active=british ? blue.Session : gold.Session;
        if (settings.Mode==DuelMode.MonsRetreat)
        {
            if (british) active.Order(active.Match.Campaign!.ConvoyIds,OrderKind.Retreat);
        }
        else
        {
            if (!british) blue.Session.RetreatAll();
            foreach (var group in active.View.Platoons)
            {
                int zone=group.Number==3 && settings.Mode==DuelMode.Bridgehead ? 3 : group.Number-1;
                active.Order(active.View.Members(group.Number).Select(p=>p.Id),OrderKind.Capture,zone);
            }
            Require(active.Submit(new(PlayerAction.Autonomy,1+(int)Autonomy.Independent))==null,
                "Nimy · Selbstständig");
        }
        int limit=(mission?.Limit ?? 2*Battle.VictoryScore)*Battle.TicksPerSecond;
        while (!active.Ended && active.Match.Tick<limit) NimyStep(blue,gold);
        Require(blue.Session.Ended && gold.Session.Ended && active.View.Outcome=="Sieg" &&
            (british ? gold : blue).Session.View.Outcome=="Niederlage" &&
            (blue.Session.Match.Campaign?.Stars ?? 0)==0 && (gold.Session.Match.Campaign?.Stars ?? 0)==0,
            $"Nimy · {settings.Mode} · {settings.Host} · {active.View.Outcome} {active.Match.Campaign?.Result}");
        Console.WriteLine($"1 gegen 1 · Nimy {settings.Mode} · {settings.Host} · {active.Match.Tick} Schritte");
    }

    private static void CheckNimyWork()
    {
        var settings=new DuelSettings(7,DuelMode.Bridges,Side.Gold);
        var blue=new Duel(settings,Side.Blue,1914);
        var gold=new Duel(settings,Side.Gold,1914);
        var deck=new Cell(Nimy.RoadX,Nimy.CanalY);
        PlayerCommand Job(Duel actor,BridgeAction action) =>
            new(PlayerAction.Bridge,(int)action,2,actor.Session.View.Own.Where(p=>p.Kind.Captures()).Select(p=>p.Id).ToArray());
        void Work(Duel actor,BridgeAction action,Func<BridgeState,bool> complete)
        {
            var order=Job(actor,action);
            Require(actor.Session.Submit(order)==null,"Nimy · "+action);
            // The input buffer belongs to the caller, even during an exchange.
            Array.Clear(order.Ids);
            for (int i=0;i<80;i++)
            {
                NimyStep(blue,gold);
                var a=blue.Session.View;
                var b=gold.Session.View;
                Require(a.Bridges[2].OpenFraction==b.Bridges[2].OpenFraction &&
                    a.Board.Open(deck)==a.Bridges[2].Open && b.Board.Open(deck)==a.Board.Open(deck),
                    "Nimy · Deck und Wegfindung");
                if (complete(a.Bridges[2]) && complete(b.Bridges[2])) return;
            }
            throw new InvalidOperationException($"Nimy · {action} blieb unvollständig");
        }
        Require(blue.Session.Submit(Job(gold,BridgeAction.Open))!=null,"Fremde Pioniere");
        // Same unit, destination and start tick. A different action must
        // change the checksum before either job modifies the crossing.
        var opening=Battle.TwoPlayers(settings,1914);
        var charging=Battle.TwoPlayers(settings,1914);
        int crew=gold.Session.View.Own.Single(p=>p.Kind==Kind.Pioneer && p.Cell.X==Nimy.RoadX).Id;
        Require(opening.WorkBridge(Side.Gold,crew,2,BridgeAction.Open) &&
            charging.WorkBridge(Side.Gold,crew,2,BridgeAction.Prepare) &&
            opening.Checksum()!=charging.Checksum(),"Pionierarbeit fehlt in der Prüfsumme");
        Work(gold,BridgeAction.Open,b=>b.Open);
        Work(blue,BridgeAction.Prepare,b=>b.Charge==Side.Blue);
        Work(gold,BridgeAction.Disarm,b=>!b.Prepared);
        Work(gold,BridgeAction.Prepare,b=>b.Charge==Side.Gold);
        Work(gold,BridgeAction.Detonate,b=>b.Destroyed);
        Work(blue,BridgeAction.Repair,b=>b.Open && !b.Destroyed);
        Work(blue,BridgeAction.Close,b=>!b.Open);
        Require(blue.Session.History.Moments.Count==0 && gold.Session.History.Moments.Count==0,
            "Duell führt keinen lokalen Rückblick");
    }

    private static void ReplayWinter(DuelSettings settings)
    {
        var a=new Duel(settings,Side.Blue,1915);
        var b=new Duel(settings,Side.Gold,1915);
        var left=a.Session;
        var right=b.Session;
        var run=left.Match.Campaign!;
        var mission=run.Mission;
        Require(mission==settings.Mission && mission==CampaignMission.Winter[(int)settings.Mode-3] &&
            !left.Match.Rules.Computer && !left.Match.Rules.Score && !left.SwitchSide(),"Winterregeln");
        foreach (var session in new[]{left,right})
            Require(session.View.Platoons is [{ Number:1,Tactic:MarchTactic.Flexible }] &&
                session.View.Own.All(p=>p.PlatoonNumber==(p.Kind==Kind.Infantry && !run.ConvoyIds.Contains(p.Id) ? 1 : (int?)null)),
                "Winterduell · Sicherung und Kolonne");
        // Exercise both outcomes. With the defenders drawn away, route the
        // Austrian column using only commands available to a network player.
        bool advance=settings.Host==Side.Blue;
        if (advance)
        {
            int x=40;
            foreach (var unit in right.View.Own.Where(p=>p.Kind.GroundTroop()))
                right.Submit(new(PlayerAction.Target,Units:[unit.Id],Point:new(x++,6)));
            if (mission.Id==Chapter.PassAttack)
                left.Order([left.View.Own.First(p=>p.Kind==Kind.Infantry).Id],OrderKind.Capture,1);
            else if (mission.Id==Chapter.Withdrawal)
                left.Order(run.ConvoyIds,OrderKind.Retreat);
        }
        int next=0;
        while (!left.Ended && left.Match.Tick<mission.Limit*Battle.TicksPerSecond)
        {
            if (advance && mission.Id==Chapter.Supply && next<=2 &&
                (next==0 || run.ConvoyIds.All(id=>run.Waypoint(id)!=mission.Map.Zones[next-1])))
            {
                if (next<2) left.Order(run.ConvoyIds,OrderKind.Capture,next);
                else left.Submit(new(PlayerAction.Target,Units:[..run.ConvoyIds],Point:Uschok.Sianki.Cell));
                next++;
            }
            byte[] blue=a.Seal(), gold=b.Seal();
            a.Complete(gold[2..]);
            b.Complete(blue[2..]);
            Require(left.Match.Checksum()==right.Match.Checksum(),"Winter nicht synchron");
        }
        Require(left.Ended && right.Ended && left.View.Outcome==(advance ? "Sieg" : "Niederlage") &&
            right.View.Outcome==(advance ? "Niederlage" : "Sieg") && run.Stars==0 && right.Match.Campaign!.Stars==0,
            $"Winterduell {settings} · {run.Result}");
        Console.WriteLine($"1 gegen 1 · Uschok-Pass {mission.Name} · {settings.Host} · {run.Result}");
    }

    private static void Commitments(DuelSettings settings)
    {
        var offer=DuelCommitment.Offer(settings,new byte[32]);
        byte[] blue=[..Enumerable.Range(0,32).Select(i=>(byte)i)];
        byte[] gold=[..Enumerable.Range(32,32).Select(i=>(byte)i)];
        var first=DuelCommitment.Seed(offer,Side.Blue,blue);
        var second=DuelCommitment.Seed(offer,Side.Gold,gold);
        var game=DuelCommitment.Start(offer,Side.Blue,blue,gold,second);
        Require(Convert.ToHexString(first)=="DB9B3C1C867722BCD351803C4E7274B007BA8E6A2FECBF29994C14904EFA516F" &&
            Convert.ToHexString(game)=="A20DAD7C8777CB579A1B57EF01D0EE13490ED9ED1908140FBC39919049A38131" &&
            game.SequenceEqual(DuelCommitment.Start(offer,Side.Gold,gold,blue,first)),"Gemeinsamer Start");
        Reject(()=>DuelCommitment.Start(offer,Side.Blue,blue,blue,first));
        Reject(()=>DuelCommitment.Start(offer,Side.Gold,gold,gold,first));
        var changed=DuelCommitment.Offer(settings with { Location=0 },new byte[32]);
        Reject(()=>DuelCommitment.Start(changed,Side.Blue,blue,gold,second));
        Reject(()=>DuelCommitment.Start(DuelCommitment.Offer(settings,blue),Side.Blue,blue,gold,second));

        var salt=blue[..16];
        var idle=DuelFrame.Encode(1,0,[])[2..];
        var digest=DuelCommitment.Step(game,Side.Gold,salt,idle);
        Require(Convert.ToHexString(digest)=="50EF3B7EAC143700B5BE624CE5A6A40FB06024C5B17C8517C0D4596E432D4522",
            "Verbindlicher Leerlauf");
        DuelCommitment.Verify(game,Side.Gold,salt,idle,digest);
        Reject(()=>DuelCommitment.Verify(game,Side.Blue,salt,idle,digest));
        Reject(()=>DuelCommitment.Verify(game,Side.Gold,blue[16..],idle,digest));
        Reject(()=>DuelCommitment.Verify(game,Side.Gold,salt,DuelFrame.Encode(2,0,[])[2..],digest));
        Reject(()=>DuelCommitment.Verify(game,Side.Gold,salt,DuelFrame.Encode(1,0,[new(PlayerAction.Retreat)])[2..],digest));
        var another=DuelCommitment.Start(offer,Side.Blue,gold,gold,second);
        Reject(()=>DuelCommitment.Verify(another,Side.Gold,salt,idle,digest));
    }

    private static void Timing()
    {
        var timing=new DuelTiming(TimeProvider.System);
        for (int i=0;i<6;i++) timing.Record(TimeSpan.FromSeconds(1.25));
        Require(timing.Slow && timing.StepLimit==TimeSpan.FromSeconds(6.25),"Warnung und Restzeit");
        for (int i=0;i<113;i++) timing.Record(TimeSpan.FromSeconds(.25));
        Require(timing.Slow,"Verzögerung gilt bis zum 120. Schritt");
        timing.Record(TimeSpan.FromSeconds(.25));
        Require(!timing.Slow && timing.StepLimit==TimeSpan.FromSeconds(7.25),"Nur ältester Schritt verfällt");
        for (int i=0;i<5;i++) timing.Record(TimeSpan.Zero);
        Require(!timing.Slow && timing.StepLimit==TimeSpan.FromSeconds(10),"Alte Wartezeiten verfallen");
        for (int i=0;i<11;i++) timing.Record(TimeSpan.FromSeconds(1.25));
        try { timing.Record(TimeSpan.FromSeconds(1.25)); }
        catch (TimeoutException) { return; }
        throw new InvalidOperationException("Gesamte Wartezeit überschritten");
    }

    private static void Protocol(DuelSettings settings)
    {
        var map=settings.Map;
        PlayerCommand[] actions=[
            new(PlayerAction.Target,Units:[1,150],Point:new(5,6)),
            new(PlayerAction.Order,(int)OrderKind.FireLine,Units:[2],Point:new(5,6),End:new(7,8)),
            new(PlayerAction.Assist,(int)Kind.Medic,Units:[2],Point:new(3,4)),
            new(PlayerAction.Retreat), new(PlayerAction.CeaseFire), new(PlayerAction.Release,Units:[1]),
            new(PlayerAction.Dismantle,Units:[2]), new(PlayerAction.Build,(int)Kind.Factory,Point:new(4,3)),
            new(PlayerAction.Line,(int)Kind.Wire,Point:new(1,2),End:new(2,2)),
            new(PlayerAction.Posture,(int)Posture.Prone,Units:[3]), new(PlayerAction.Bayonet,1,Units:[3]),
            new(PlayerAction.Autonomy,4),
            new(PlayerAction.Train,(int)Kind.Medic,10,[1]), PlayerCommand.Recruit(1,Kind.Infantry,12),
            new(PlayerAction.Cancel,3,1,[2]),
            new(PlayerAction.Plan,2,Units:[2],Plan:new([Kind.Medic,Kind.Pioneer],true)),
            new(PlayerAction.Enlist,Units:[2,3]), new(PlayerAction.Detach,1,Units:[2,3]),
            new(PlayerAction.Defend,1), new(PlayerAction.Tactic,1,3),
            new(PlayerAction.Recall,1),
            new(PlayerAction.Reinforce,1), new(PlayerAction.Disband,1),
            new(PlayerAction.AimNest,Units:[1],Point:new(5,6)), new(PlayerAction.OpenPassage,Units:[1],Point:new(2,2)),
            new(PlayerAction.Rejoin,Units:[2]), new(PlayerAction.Consolidate),
            new(PlayerAction.RefillBattery,2), new(PlayerAction.MergeBatteries,Units:[2,3])
        ];
        PlayerCommand[] verdun=[new(PlayerAction.SupportSector,2),new(PlayerAction.Divert,3),
            new(PlayerAction.Relieve,1,6),new(PlayerAction.CancelRelief)];
        var bridge=new PlayerCommand(PlayerAction.Bridge,(int)BridgeAction.Open,2,[1]);
        Require(actions.Concat(verdun).Append(bridge).Select(c=>c.Action).SequenceEqual(Enum.GetValues<PlayerAction>()),"Befehl fehlt");
        foreach (var bad in new[]{bridge with { Value=255 },bridge with { Option=3 },bridge with { Units=[] },
            bridge with { Point=new(1,2) },bridge with { Units=[1,1] }})
            Reject(()=>DuelFrame.Decode(DuelFrame.Encode(1,0,[bad])[2..],1,0,Nimy.Map));
        byte[] reference=[13,0,1,0,0,0,64,0,0,2,1,150,1,5,6];
        Require(DuelFrame.Encode(1,0,[actions[0]]).SequenceEqual(reference),"Plattformunabhängiges Befehlsformat");
        var jobs=Enum.GetValues<BridgeAction>().Select(action=>bridge with { Value=(int)action });
        foreach (var c in actions.Concat(verdun).Concat(jobs))
        {
            var frame=DuelFrame.Encode(0,123,[c]);
            var scenario=c.Action==PlayerAction.Bridge ? Nimy.Map : verdun.Contains(c) ? Verdun.Map : map;
            if (scenario!=map) Reject(()=>DuelFrame.Decode(frame[2..],0,123,map));
            var copy=DuelFrame.Decode(frame[2..],0,123,scenario);
            Require(DuelFrame.Encode(0,123,copy).SequenceEqual(frame),"Befehl "+c.Action);
            for (int i=2;i<frame.Length;i++)
                if (i!=14) Reject(()=>DuelFrame.Decode(frame[2..i],0,123,scenario));
        }
        Reject(()=>DuelFrame.Decode(reference[2..],2,0,map));
        Reject(()=>DuelFrame.Decode(new byte[DuelFrame.MaxBytes+1],0,0,map));
        Reject(()=>DuelFrame.Decode([1,0,0,0,0,0,0,1,255,255,255,255,255],1,0,map));
        Reject(()=>DuelFrame.Decode(DuelFrame.Encode(1,0,Enumerable.Repeat(actions[3],9).ToArray())[2..],1,0,map));
        var large=new PlayerCommand(PlayerAction.Target,Units:[..Enumerable.Range(0,DuelFrame.MaxUnits+1)]);
        Require(large.Valid(map) && !DuelFrame.Fits(large),"Empfängerlimit gilt nur für das Paketformat");
        PlayerCommand[] invalid=[
            new(PlayerAction.Consolidate,1), new(PlayerAction.Consolidate,Units:[1]),
            new(PlayerAction.Reinforce,1,1),
            new((PlayerAction)62), new(PlayerAction.Target,Units:[1,1]), new(PlayerAction.Defend,1,Point:new(1,1)),
            new(PlayerAction.Target,Units:[-1]), new(PlayerAction.Build,(int)Kind.HQ,Point:new(1,2)),
            new(PlayerAction.Order,255,Units:[0]), new(PlayerAction.Order,(int)OrderKind.Capture,4,[2]),
            new(PlayerAction.Line,(int)Kind.Wire,Point:new(1,2),End:new(255,255)),
            new(PlayerAction.Autonomy,99), new(PlayerAction.Train,0,255,[1]),
            new(PlayerAction.Train,(int)Kind.Infantry,1,[1]), new(PlayerAction.Train,(int)Kind.Sniper,5,[1]),
            new(PlayerAction.Train,(int)Kind.Flame,10,[1]), new((PlayerAction)16,1,Units:[1]),
            new(PlayerAction.Plan,Units:[2],Plan:new([Kind.HQ])),
            new(PlayerAction.Plan,Units:[2],Plan:new([..Enumerable.Repeat(Kind.Medic,13)])),
            large
        ];
        foreach (var command in invalid)
            Reject(()=>DuelFrame.Decode(DuelFrame.Encode(1,0,[command])[2..],1,0,map));
        var random=new Random(1916);
        for (int i=0;i<2000;i++)
        {
            byte[] data=new byte[random.Next(5,200)];
            random.NextBytes(data);
            data[0]=1; data[1]=data[2]=data[3]=0;
            try { DuelFrame.Decode(data,1,0,map); }
            catch (InvalidDataException) { }
        }
        long idle=Enumerable.Range(0,240).Sum(t=>DuelFrame.Encode(t,0,[]).Length)*2;
        long active=Enumerable.Range(0,240).Sum(t=>DuelFrame.Encode(t,0,t%4==0 ? [actions[0]] : []).Length)*2;
        int extra=480*(DuelCommitment.Size+DuelCommitment.SaltSize);
        Require(idle+extra==26160 && active+extra==27240,"Datenbudget");
        Console.WriteLine($"1 gegen 1 · 60 s beide Richtungen · Leerlauf {idle+extra} B · je 1 Zielbefehl/s {active+extra} B");
    }

    private static void CheckOwnership(DuelSettings settings)
    {
        var duel=new Duel(settings,Side.Gold,1916);
        var session=duel.Session;
        var match=session.Match;
        Require(!match.Rules.Computer && !session.SwitchSide(),"Seitenbindung");
        session.Step();
        Require(match.Tick==0,"Einseitiger Spielschritt");
        for (int i=0;i<DuelFrame.MaxCommands;i++)
            Require(session.Submit(new(PlayerAction.Autonomy,2))==null,"Befehlsbudget");
        Require(session.Submit(new(PlayerAction.Retreat))!=null,"Befehlsflut");
        duel.Seal();
        ulong before=match.Checksum();
        int id=session.View.Own.First(p=>p.Kind==Kind.Infantry).Id;
        var forged=DuelFrame.Encode(0,before,[new(PlayerAction.Autonomy,4),new(PlayerAction.Dismantle,Units:[id])]);
        Reject(()=>duel.Complete(forged[2..]));
        Reject(()=>duel.Complete(DuelFrame.Encode(0,before+1,[])[2..]));
        Require(match.Checksum()==before && match.Tick==0,"Teilweise ausgeführtes Paket");
        var turn=DuelFrame.Encode(0,before,[]);
        duel.Complete(turn[2..]);
        duel.Seal();
        Reject(()=>duel.Complete(turn[2..]));
        Require(match.Tick==1,"Wiederholtes Paket");
    }

    private static void CheckRelease(DuelSettings settings)
    {
        var duel=new Duel(settings,Side.Gold,1916);
        var session=duel.Session;
        var game=session.Match;
        int id=session.View.Own.First(p=>p.Kind==Kind.Infantry).Id;
        game.Order(session.Player,[id],OrderKind.Stop);
        session.Select([id],false);
        bool Halted() => session.View.Own.Single(p=>p.Id==id).Halted;
        Require(Halted(),"Trupp vor der Freigabe anhalten");
        ulong before=game.Checksum();
        session.Release();
        session.Select([],false);
        duel.Seal();
        Require(game.Checksum()==before,"Freigabe wartet auf den gemeinsamen Schritt");
        duel.Complete(DuelFrame.Encode(0,before,[])[2..]);
        Require(!Halted() && session.Selection.Count==0,"Freigabe behält den ursprünglichen Empfänger");
    }

    private static void CheckLimits(DuelSettings settings)
    {
        var battle=Battle.TwoPlayers(settings,1916);
        var side=Side.Blue;
        battle.Add(side,Kind.Barracks,new(1,2),0);
        int id=battle.Observe(side).Own.Single(p=>p.Kind==Kind.Barracks).Id;
        Require(battle.Train(side,id,Kind.Pioneer,177)==null,"Warteschlange");
        var plan=new PlatoonPlan([..Enumerable.Repeat(Kind.Infantry,12)]);
        Require(battle.CheckCapacity(side,new(PlayerAction.Plan,Units:[id],Plan:plan))==null &&
            battle.PlanPlatoon(side,id,plan)==null,"Zwölf Trupps am Einheitenlimit");
        Require(battle.CheckCapacity(side,new(PlayerAction.Plan,Units:[id],Plan:plan))!=null &&
            battle.CheckCapacity(side,new(PlayerAction.Train,(int)Kind.Pioneer,1,[id]))!=null,"Ausbildungslimit");
    }

    private static void Consolidate(DuelSettings settings)
    {
        var left=new Duel(settings,Side.Blue,1916);
        var right=new Duel(settings,Side.Gold,1916);
        foreach (var duel in new[]{left,right})
        {
            var game=duel.Session.Match;
            foreach (var side in Enum.GetValues<Side>())
            {
                Require(game.Disband(side,1)==null,"Startzug für drei Prüfzüge auflösen");
                var view=game.Observe(side);
                var cells=view.Board.Cells().Where(c=>view.Board.Open(c) && !view.Own.Any(p=>p.Cell==c))
                    .OrderBy(c=>c.Distance(view.Map.Base(side))).Take(12).ToArray();
                int at=0;
                foreach (int count in new[]{2,3,7})
                {
                    var ids=new List<int>();
                    for (int i=0;i<count;i++)
                    {
                        game.Add(side,Kind.Infantry,cells[at++],0);
                        ids.Add(game.Observe(side).Own.Max(p=>p.Id));
                    }
                    Require(game.Enlist(side,ids)==null,"Züge im Duell bilden");
                }
            }
            Require(duel.Session.Submit(new(PlayerAction.Consolidate))==null,"Automatik vormerken");
        }
        byte[] blue=left.Seal(),gold=right.Seal();
        left.Complete(gold[2..]);
        right.Complete(blue[2..]);
        Require(left.Session.Match.Checksum()==right.Session.Match.Checksum() &&
            new[]{left,right}.All(d=>d.Session.View.Members(3).Count()==12 &&
                d.Feedback?.Contains("1+2 → 3")==true),"Zusammenlegung im Gleichschritt");
    }

    private static void CheckTrainingEdits(DuelSettings settings)
    {
        var duel=new Duel(settings,Side.Blue,1916);
        var session=duel.Session;
        var battle=session.Match;
        var site=settings.Map.Board.Cells().First(c=>Battle.PlacementError(session.View,Kind.Barracks,c)==null);
        battle.Add(Side.Blue,Kind.Barracks,site,0);
        int id=session.View.Own.Single(p=>p.Kind==Kind.Barracks).Id;
        var plan=new PlatoonPlan([Kind.Pioneer]);
        Require(battle.Train(Side.Blue,id,Kind.Pioneer)==null &&
            battle.Train(Side.Blue,id,Kind.Medic)==null &&
            battle.PlanPlatoon(Side.Blue,id,new([Kind.Infantry]))==null &&
            battle.PlanPlatoon(Side.Blue,id,plan)==null,"Ausbildung vorbereiten");
        void Complete() => duel.Complete(DuelFrame.Encode(battle.Tick,battle.Checksum(),[])[2..]);
        int due=session.View.Training[id].ReadyAt!.Value;
        while (battle.Tick<due-1) { duel.Seal(); Complete(); }
        duel.Seal();
        var cancel=new PlayerCommand(PlayerAction.Cancel,Units:[id]);
        Require(session.Submit(cancel)==null,"Stornierung während der Übertragung");
        Complete();
        Require(session.View.Training[id].Current==Kind.Medic,"Erster Auftrag abgeschlossen");
        duel.Seal(); Complete();
        Require(session.View.Training[id].Current==Kind.Medic,"Nachgerückter Auftrag storniert");
        Require(session.Submit(cancel)==null &&
            session.Submit(new(PlayerAction.Plan,2,Units:[id],Plan:new([Kind.Medic])))==null,"Planänderung");
        duel.Seal(); Complete();
        var remaining=session.View.Training[id].Batches;
        Require(remaining.Length==2 && remaining[0].Plan?.Roster.Single()==Kind.Infantry && remaining[1].Plan==plan,
            "Planänderung traf den falschen Zugplan");
    }

    private static void Replay(DuelSettings settings)
    {
        var blue=new Duel(settings,Side.Blue,1916);
        var gold=new Duel(settings,Side.Gold,1916);
        var map=settings.Map;
        var left=blue.Session;
        var right=gold.Session;
        foreach (var session in new[]{left,right})
            Require(session.View.Platoons is [{ Number:1,Tactic:MarchTactic.Flexible }] &&
                session.View.Members(1).Count()==3,"Startzug im Duell");
        var site=Battle.AirfieldNearHQ(left.View)!.Value;
        var school=map.Board.Cells().First(c=>Battle.PlacementError(right.View,Kind.Barracks,c)==null);
        for (int tick=0;tick<240;tick++)
        {
            if (tick==0)
            {
                left.Submit(new(PlayerAction.Build,(int)Kind.Airfield,Point:site));
                right.Submit(new(PlayerAction.Build,(int)Kind.Barracks,Point:school));
                foreach (var s in new[]{left,right})
                {
                    s.Select(s.View.Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id),false);
                    s.Order(s.Selection,OrderKind.Capture,1);
                    s.Selection.Clear();
                }
            }
            if (tick==36)
            {
                left.Submit(new(PlayerAction.Build,(int)Kind.Biplane,Point:site));
                int id=right.View.Own.Single(p=>p.Kind==Kind.Barracks).Id;
                right.Submit(new(PlayerAction.Plan,Units:[id],Plan:new([Kind.Infantry,Kind.Medic])));
            }
            if (tick==80)
            {
                left.Select([left.View.Own.Single(p=>p.Kind==Kind.Biplane).Id],false);
                left.Command(map.Zones[0].Cell);
                right.Submit(new(PlayerAction.Autonomy,4));
            }
            if (tick==170) right.RetreatAll();
            byte[] a=blue.Seal(), b=gold.Seal();
            blue.Complete(b[2..]);
            gold.Complete(a[2..]);
            Require(left.Match.Checksum()==right.Match.Checksum(),"Unterschiedliche Simulation");
        }
        Require(left.Match.Tick==240 && right.View.Members(2).Any(),"Ausbildung im Gleichschritt");
        // The same reference states must hold across OS, language and CPU.
        ulong[][] reference=[
            [0xCB27EEE63AB1E9CC,0xC640B278CDBAAA19,0x60EDDC0F54A27FE7],
            [0xC7B517E8A725600C,0x19DC758A88FE5CB5,0x624AD0FD6F6EE447],
            [0x11B56A5EF5EB7A70], [0x402936DEF226C10D],
            [0xD8F926FC43846AFA,0x7B569E689598BF0C,0xD2399BB5AB0A37AB]
        ];
        Console.WriteLine($"1 gegen 1 · {map.Name} {settings.Mode} · {left.Match.Checksum():X16}");
        Require(left.Match.Checksum()==reference[settings.Location][(int)settings.Mode],"Referenzzustand im Duell");
        if (map==Somme.Pozieres)
        {
            var members=right.View.Members(2).ToArray();
            Require(members.Length>1 && members.All(p=>p.Withdrawing),"Zug nach dem Gesamtrückzug");
            right.Select(members.Select(p=>p.Id),false);
            right.Command(new(46,16));
            byte[] a=blue.Seal(), b=gold.Seal();
            blue.Complete(b[2..]);
            gold.Complete(a[2..]);
            Require(right.View.Members(2).All(p=>!p.Withdrawing) &&
                left.Match.Observe(Side.Gold).Members(2).SequenceEqual(right.View.Members(2)) &&
                left.Match.Checksum()==right.Match.Checksum(),"Abmarsch nach Rückzug im Duell");
        }
    }
}
