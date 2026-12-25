using System;
using System.Collections.Generic;
using System.Linq;
using Redoubt;

// Shared by the console and the macOS export. The recorder observes both
// perspectives only after a step. No log or AI view enters the input script.
internal static class SerreTrial
{
    internal static readonly CampaignMission Stage=CampaignMission.All.Single(m=>m.Id==Chapter.Serre);
    internal static void Require(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Serre · "+message);
    }

    internal static void Boundaries(Side player,Action<BattleView,CampaignRun>? inspect=null)
    {
        // Real movement and capture ticks without the changing computer
        // opening. Each sentry waits one cell outside a different end of B.
        var b=Stage.Map.Zones[1];
        foreach (string test in new[]{"Umkämpft","Leer","Abbruch","Wechsel","Gleichstand","Frist","Zu spät"})
        {
            var game=Stage.Create(player,1926);
            var session=new Session(()=>game,player,Difficulty.Normal);
            bool TooLate()=>session.Opportunity(session.View)?.Contains("reicht nicht mehr")==true;
            var run=game.Campaign!;
            var ledger=run.Serre!;
            Action<bool> Sentry(Side side,Cell target)
            {
                game.SetAutonomy(side,Autonomy.Manual);
                var near=target with { X=target.X+(side==Side.Blue ? -1 : 1) };
                var unit=game.Observe(side).Own.Where(p=>p.Kind==Kind.Infantry).MinBy(p=>p.Cell.Distance(near))!;
                Require(game.Disband(side,unit.PlatoonNumber!.Value)==null,"Testzug lösen");
                void Move(bool enter) => Require(game.Command(side,[unit.Id],enter ? target : near)==null,"Testmarsch");
                Move(false);
                return Move;
            }
            var own=Sentry(player,b.Section[0]);
            var rival=Sentry(player.Other(),b.Section[^1]);
            void Until(int tick)
            {
                while (!game.Finished && game.Tick<tick) game.Advance();
                Require(game.Tick==tick,$"{test} · Takt {tick}");
                inspect?.Invoke(game.Observe(player),run);
            }
            if (test=="Umkämpft")
            {
                Until(1060);
                own(true);
                rival(true);
                Until(1061);
                Require(session.View.Captures[1].Contested && TooLate() &&
                    session.Opportunity(session.View)!.Contains("Einnahme und"),
                    $"Schritt 1061 {player} · {session.Opportunity(session.View)}");
                continue;
            }
            bool limit=test is "Frist" or "Zu spät";
            int first=limit ? 1081+(test=="Zu spät" ? 1 : 0) : 615;
            Until(first-Battle.CaptureTicks);
            own(true);
            if (limit)
            {
                Until(1080);
                Require(session.View.Captures[1].Ticks==(first==1081 ? 39 : 38) && TooLate()==(first==1082),
                    $"Schritt 1080 {player} · {test} · {session.Opportunity(session.View)}");
            }
            Until(first);
            Require(ledger.Owner==player && ledger.ChangedAt==first && run.Held==1,"erster Haltetakt");
            if (limit)
            {
                Require(TooLate()==(first==1082) && session.Opportunity(session.View)?.Contains("Einnahme")==false,
                    "Zeit nach der Übernahme · "+test);
                Until(1200);
                Require(game.Finished && run.Held==1200-first+1 && run.Stars==(first==1081 ? 1 : 0),"Frist");
            }
            else
            {
                bool challenged=test is "Abbruch" or "Wechsel";
                if (challenged)
                {
                    Until(621);
                    rival(true);
                    Until(636);
                    Require(game.Observe(player).Captures[1].Contested && run.Held==22,"Gegenwehr");
                }
                else Until(636);
                own(false);
                Until(637);
                Require(!game.Observe(player).Own.Any(p=>p.Kind.Captures() && b.Contains(p.Cell)) &&
                    run.Held==23,"Haltezeit bei Leerstand");
                if (test=="Gleichstand")
                {
                    Until(694);
                    rival(true);
                    Until(733);
                    Require(run.Held==119 && game.Observe(player).Captures[1].Ticks==39,"beide Uhren vor Ablauf");
                    Until(734);
                    Require(!game.Finished && ledger.Owner==player.Other() && ledger.Longest==119 &&
                        run.Held==0,"Besitzwechsel vor Siegprüfung");
                }
                if (challenged)
                {
                    Until(651);
                    Require(game.Observe(player).Captures[1]==new CaptureState(player.Other(),15,false)
                        && run.Held==37,"laufende Rückeroberung");
                    if (test=="Abbruch")
                    {
                        rival(false);
                        Until(652);
                        Require(game.Observe(player).Captures[1]==default && run.Held==38,"abgebrochene Einnahme");
                    }
                    else
                    {
                        Until(675);
                        Require(run.Held==61 && game.Observe(player).Captures[1].Ticks==39,"vor Wechsel");
                        Until(676);
                        Require(ledger.Owner==player.Other() && ledger.ChangedAt==676 && run.Held==0 &&
                            ledger.Longest==61,"vollendete Rückeroberung");
                    }
                }
                bool lost=test is "Wechsel" or "Gleichstand";
                Until(lost ? 1200 : 734);
                Require(game.Finished && run.Stars==(lost ? 0 : 1),"Entscheidung "+test);
            }
            Require(ledger.InitialCount==36 && ledger.Losses(game.Observe(player)).Lost==0,
                "Zugauflösung ist kein Verlust");
        }
    }

    internal static void Individual(Session session)
    {
        var group=session.View.Platoons[0];
        var unit=session.View.Members(group.Number).First(p=>p.Kind==Kind.Infantry);
        var free=session.View.Members(group.Number).Last(p=>p.Kind==Kind.Infantry);
        Require(session.Match.Detach(session.Player,group.Number,[free.Id])==null,"eigener freier Trupp");
        session.Select(session.View.Members(group.Number).Select(p=>p.Id),false);
        session.Order(session.Selection,OrderKind.Capture,1);
        Require(session.Match.Command(session.Player,[unit.Id],null)==null,"Einzelhalt");
        for (int i=0;i<16;i++) session.Step();
        var current=session.View;
        var held=current.Own.Single(p=>p.Id==unit.Id);
        Require(held.Halted && held.Cell==unit.Cell && current.Platoons.All(p=>
            p.Number==group.Number ? p.Order?.Zone==1 : p.Order==null),"Einzelhalt und eigene Züge");
        Require((current.Own.Single(p=>p.Id==free.Id).Duty!=null)==
            (current.DefaultAutonomy==Autonomy.Independent),"freie Zielwahl nur auf Stufe 4");
    }

    internal static string Play(Session session,bool attack,Action advance,Action<int>? click=null)
    {
        var battle=session.Match;
        var player=session.Player;
        var ledger=battle.Campaign!.Serre!;
        var start=session.View.Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToHashSet();
        Require(battle.Tick==0 && battle.Seed==1916 && start.Count==36 && ledger.InitialCount==36 &&
            ledger.ChangedAt==null && ledger.Longest==0 && ledger.Recruited==0,"Start oder Neustart");
        List<string> commands=[],control=[],orders=[];
        Dictionary<int,PlatoonOrder> last=[];
        var owners=session.View.Control;
        if (attack)
        {
            foreach (var group in session.View.Platoons.OrderBy(p=>p.Number))
            {
                session.Select(session.View.Members(group.Number).Select(p=>p.Id),false);
                if (click==null) session.Order(session.Selection,OrderKind.Capture,1);
                else click(1);
                Require(session.View.Platoons.Single(p=>p.Number==group.Number).Order is
                    { Task:Mission.Capture,Zone:1 },"Auftrag für B");
                commands.Add($"0:{group.Number}B");
            }
        }
        while (!session.Ended && battle.Tick<1200)
        {
            int tick=battle.Tick;
            advance();
            Require(battle.Tick==tick+1,"Simulationsschritt");
            var now=session.View.Control;
            for (int i=0;i<now.Length;i++)
                if (now[i]!=owners[i]) control.Add($"{battle.Tick}:{(char)('A'+i)}={now[i]}");
            owners=now;
            if (tick%4!=0) continue;
            foreach (var group in battle.Observe(player.Other()).Platoons)
            {
                if (group.Order is not { } job) { last.Remove(group.Number); continue; }
                if (last.GetValueOrDefault(group.Number)==job) continue;
                last[group.Number]=job;
                var goal=job.Task==Mission.Position ? $"R{job.Goal.X}/{job.Goal.Y}" : ((char)('A'+job.Zone)).ToString();
                orders.Add($"{tick}:{group.Number}{goal}");
            }
        }
        var end=session.View;
        var losses=ledger.Losses(end);
        Require(end.Finished && orders.Count>0 && losses.Lost==36-end.Own.Count(p=>start.Contains(p.Id)) &&
            ledger.Recruited-losses.LostRecruits==end.Own.Count(p=>p.Kind.GroundTroop() && !start.Contains(p.Id)),
            "Ergebnis und Verlustkonten");
        return $"SERRE-LAUF {player},{session.Difficulty},{end.DefaultAutonomy},{string.Join(' ',commands)},"+
            $"{string.Join(' ',orders)},{string.Join(' ',control)},{end.Tick},{end.Outcome},{battle.Campaign.Stars},"+
            $"{ledger.Longest},{losses.Lost},{ledger.Recruited},{losses.LostRecruits}";
    }

    internal static void Reference(Action<string> log)
    {
        foreach (var player in Enum.GetValues<Side>())
        {
            Boundaries(player);
            foreach (var level in Enum.GetValues<Difficulty>())
            {
                var session=new Session(()=>Stage.Create(player,1916),player,level);
                log(Play(session,true,session.Step));
                session.Restart();
                log(Play(session,false,session.Step));
            }
        }
    }
}
