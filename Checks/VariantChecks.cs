using Redoubt;

internal static class VariantChecks
{
    private static readonly MatchOptions All=new(Intensity.High,Intensity.High,true,true,true);
    private static readonly Side[] Armies=[Side.Blue,Side.Gold];

    private static void Check(bool ok,string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private static void Layout(Battle battle)
    {
        var map=battle.Map;
        var view=battle.Observe(Side.Blue);
        var occupied=Armies.SelectMany(s=>battle.Observe(s).Own).OccupiedCells();
        Check(view.Options==All && view.Facilities.Count==3 && view.Obstacles.Count==3,map.Name+" Regeln");
        foreach (var c in view.Facilities.Select(f=>f.Cell).Concat(view.Obstacles.Keys))
        {
            Check(!occupied.Contains(c) && !map.Zones.Any(z=>z.Contains(c)) && !map.RoughGround.Contains(c) &&
                !view.Board.Open(c) && (map.Terrain(c)=='.' || map.Terrain(c)=='#' && view.StandingHouse(c)),
                $"{map.Name} Standort {c} · {map.Terrain(c)}");
            Check(Board.Cardinal(c).Any(view.Board.Open),$"{map.Name} Zugang {c}");
        }
        foreach (var side in Armies)
        {
            var start=map.Base(side);
            foreach (var zone in map.Zones)
                Check(zone.Sites().Any(c=>view.Board.Route(start,c)!=null),$"{map.Name} Ziel {zone.Cell}");
            foreach (var post in view.Facilities)
                Check(view.Board.Route(start,post.Cell,enterHouse:true)!=null,$"{map.Name} Haus {post.Cell}");
            foreach (var site in view.Obstacles.Keys)
                Check(Board.Cardinal(site).Any(c=>view.Board.Route(start,c)!=null),$"{map.Name} Arbeit {site}");
            var own=battle.Observe(side).Own;
            Check(own.Where(p=>p.Kind==Kind.Nest).All(p=>p.Mount!=null),map.Name+" MG");
            if (map.IsWinter || map.IsJournal)
                foreach (var kind in new[]{Kind.Medic,Kind.Pioneer,Kind.Nest})
                    Check(own.Any(p=>p.Kind==kind),$"{map.Name} {side} {kind}");
        }
    }

    internal static void Run()
    {
        foreach (var e in FieldExercises.All)
        {
            var site=e.Site;
            Layout(new Battle(e.Sections).Configure(All));
            Layout(Battle.FrontMatch(e.Sections,1916).Configure(All));
            var options=All with { Artillery=Intensity.Off,Trial=true };
            foreach (var map in Practice.Variants(site))
            {
                Layout(new Battle(map).Configure(All));
                for (int i=0;i<(map.IsWinter ? 3 : 1);i++)
                {
                    Layout(Practice.Create(map,1916,i).Configure(All));
                    var trial=Practice.Create(map,1916,i).Configure(options);
                    var view=trial.Observe(Side.Blue);
                    foreach (var c in new[]{map.Sites.Trial,map.Sites.Companion})
                        Check(view.Board.Open(c) && map.Terrain(c)=='.' && !map.RoughGround.Contains(c) &&
                            !map.Zones.Any(z=>z.Contains(c)) && view.Own.Count(p=>p.Cell==c)==1,
                            $"{map.Name} Probeschuss {c}");
                    for (int step=0;step<80;step++) trial.Advance();
                    Check(trial.Observe(Side.Blue).Explosions.Any(p=>p.Origin==Side.Blue && p.At==map.Sites.Trial),
                        map.Name+" Einschlag nach 20 s");
                }
            }
            foreach (var army in Armies)
            {
                var rolling=Battle.RailwayHollow(army,terrain:e.Sections).Configure(All);
                Layout(rolling);
                var fire=new RollingFire(army,20,false,false) { Target=e.Sections.Zones[1].Cell };
                Check(rolling.StartRolling(fire)==null,site.Name+" Feuerwalze");
                var fold=Battle.HollowDrill(army,terrain:e.Hollow).Configure(All);
                Layout(fold);
                Check(HollowRoute.Preview(fold.Observe(army),false)!=null && fold.SendRunner(army,true)==null,
                    site.Name+" Meldeweg");
                var connection=Battle.ConnectionDrill(terrain:e.Connection).Configure(All);
                Layout(connection);
                var view=connection.Observe(army);
                Check(SupplyLine.Preview(view)!=null && SupplyLine.Bypass(view)!=null,site.Name+" Verbindung");
                foreach (bool fixedPlan in new[]{true,false})
                    Layout(e.Contest.Create(army,1916,fixedPlan).Configure(All));
            }
            var journal=Battle.JournalBattle(terrain:e.Attack).Configure(All);
            Layout(journal);
            journal.Order(Side.Blue,journal.Observe(Side.Blue).Members(1).Select(p=>p.Id),OrderKind.Retreat);
            while (!journal.Finished && journal.Tick<90*Battle.TicksPerSecond) journal.Advance();
            Check(journal.Journal!.Report is { Withdrawn:true } report &&
                report.Units.Length==SerreJournal.Roster(null).Length,site.Name+" Rückzug ohne Zusatztrupps");
            Layout(Battle.JournalBattle(new(true,false,SerreJournal.Roster(null)),e.Defence).Configure(All));
            Network(Practice.Maps.ToList().IndexOf(site));
            Orders(e);
            Sites(e.Site);
            Check(new Battle(site).Observe(Side.Blue).Board==site.Board &&
                site.Board.Open(site.Sites.Wire),site.Name+" unveränderte Grundkarte");
            Console.WriteLine($"Regeln · {site.Name} · Gefecht, Übung, Zugbuch und Duell");
        }

        foreach (var mission in CampaignMission.All.Concat(CampaignMission.Winter))
        foreach (var side in Armies)
        {
            var session=new Session(()=>mission.Create(side,1916).Configure(All),side,Difficulty.Normal);
            Layout(session.Match);
            for (int i=0;i<32 && !session.Ended;i++) session.Step();
            session.Restart();
            Check(session.Match.Campaign?.Mission==mission && session.View.Options==All,mission.Name+" Neustart");
        }
        foreach (var entry in LessonBook.Entries)
        foreach (var mode in Enum.GetValues<LessonMode>())
        foreach (var army in Armies)
        {
            int seed=mode==LessonMode.Challenge ? LessonBook.FirstVariant : LessonBook.ReferenceSeed;
            var lesson=LessonBook.Open(new(entry.Id,entry.Version,army,seed,mode));
            if (mode==LessonMode.Challenge)
                for (int n=0;n<40;n++)
                {
                    var next=LessonBook.Open(lesson.Start with { Seed=seed+n });
                    var s=next.Map.Sites;
                    foreach (var c in new[]{s.Lookout,s.Depot,s.Hospital,s.Wire,s.Wall,s.Link})
                        Check(next.Plan?.First!=c && next.Plan?.Second!=c && next.Units.All(p=>p.Cell!=c),
                            $"{entry.Id} {army} Startwert {seed+n} · {c}");
                }
            var changed=lesson with { Options=All };
            var session=new Session(changed);
            Check(lesson.RecordKey!=changed.RecordKey,entry.Id+" Bestzeiten");
            Layout(session.Match);
            if (changed.Plan is {} plan)
                foreach (var at in new Cell?[]{plan.First,plan.Second}.OfType<Cell>())
                    Check(!session.View.Obstacles.ContainsKey(at) &&
                        !session.View.Facilities.Any(p=>p.Cell==at),$"{entry.Id} Ziel {at}");
            session.Step();
            session.Restart();
            Check(session.Match.Options==All,entry.Id+" Neustart");
        }
        WinterConditions();
        Console.WriteLine("VARIANTEN OK · alle Feldzüge und Aufgaben");
    }

    private static void Sites(Scenario map)
    {
        foreach (var side in Armies)
        {
            var game=new Battle(map,1916,BattleRules.FreePractice,map.Starts.Where(p=>p.Kind==Kind.HQ))
                .Configure(new(Weather:Intensity.High,Facilities:true,Passages:true));
            var before=game.Observe(side);
            var occupied=Armies.SelectMany(s=>game.Observe(s).Own).OccupiedCells();
            Cell Beside(Cell at)
            {
                var cell=Board.Cardinal(at).First(c=>before.Board.Open(c) && !before.Board.Trenches.Contains(c)
                    && !occupied.Contains(c));
                occupied.Add(cell);
                return cell;
            }
            foreach (var post in before.Facilities)
            {
                game.Add(side,Kind.Infantry,Beside(post.Cell),0);
                Check(game.Command(side,[game.Observe(side).Own.Last().Id],post.Cell,occupy:true)==null,
                    $"{map.Name} {side} {post.Name}");
            }
            foreach (var site in before.Obstacles.Keys)
            {
                game.Add(side,Kind.Pioneer,Beside(site),0);
                Check(game.OpenPassage(side,[game.Observe(side).Own.Last().Id],site)==null,
                    $"{map.Name} {side} {site}");
            }
            for (int i=0;i<36;i++) game.Advance();
            var after=game.Observe(side);
            Check(after.Facilities.All(p=>p.Side==side && p.Active) &&
                after.Obstacles.Count==0 && before.Obstacles.Keys.All(after.Board.Open) &&
                after.Shelter(map.Sites.Link) && !before.Board.Open(map.Sites.Link),
                $"{map.Name} {side} Besetzung und Durchbrüche");
        }
    }

    private static void Orders(FieldExercises e)
    {
        foreach (var side in Armies)
        foreach (var tactic in Enum.GetValues<MarchTactic>())
        {
            var match=e.Contest.Create(side,1916).Configure(All);
            var view=match.Observe(side);
            var crew=view.Members(1).Single(p=>p.Kind==Kind.Pioneer);
            var site=e.Site.Sites.Link;
            string test=$"{e.Key} · {side} · {tactic}";
            Check(match.SetTactic(side,1,tactic)==null &&
                match.OpenPassage(side,[crew.Id],site)==null &&
                match.DirectPlatoon(side,1,Mission.Capture,zone:1)==null,test+" Start");
            for (int i=0;i<8;i++) match.Advance();
            var after=match.Observe(side);
            Check(after.Members(1).Single(p=>p.Id==crew.Id).Assignment is PassageWork work && work.Site==site &&
                after.Platoons.Single(p=>p.Number==1).Tactic==tactic,test+" Einzelauftrag vor Zugauftrag");
        }

        // The target stays outside the gun's and the HQ's vision. Neither
        // missing contacts nor the absence of a local trench cancels fire.
        var map=e.Site;
        var game=new Battle(map,1916,BattleRules.FreePractice,map.Starts.Where(p=>p.Kind==Kind.HQ)).Configure(All);
        game.Add(Side.Blue,map.IsWinter ? Kind.Light : Kind.Field,map.IsWinter ? new(14,25) : map.Sites.Trial,0);
        var start=game.Observe(Side.Blue);
        var gun=start.Own.Single(p=>p.Kind.Artillery());
        var aim=map.Board.Cells().First(c=>Battle.CanBombard(gun,map,c) && !start.Visible(c) && start.Board.Open(c));
        game.Order(Side.Blue,[gun.Id],OrderKind.Barrage,point:aim);
        for (int i=0;i<=gun.Stats.Cooldown;i++) game.Advance();
        var end=game.Observe(Side.Blue);
        Check(end.Ammunition==Battle.StartingAmmunition-2*gun.Stats.AmmunitionCost &&
            end.Own.Single(p=>p.Id==gun.Id) is { Assignment:FireOrder } firing && firing.LastAim==aim,
            e.Key+" verdecktes Dauerfeuer");
    }

    private static void WinterConditions()
    {
        var map=Uschok.Map;
        var mission=CampaignMission.Winter.Single(m=>m.Id==Chapter.Supply);
        foreach (var (options,kind) in new (MatchOptions,Kind)[]
            { (new(Passages:true),Kind.Pioneer), (new(Facilities:true),Kind.Medic), (new(Sectors:true),Kind.Nest) })
        {
            var match=mission.Create(Side.Blue,1916).Configure(options);
            var team=match.Observe(Side.Blue).Own;
            Check(team.Count(p=>p.Kind==kind)==1 &&
                team.Length==mission.WinterStarts().Count(p=>p.Side==Side.Blue)+1 &&
                team.Where(p=>p.Carrier).Select(p=>p.Id).ToHashSet().SetEquals(match.Campaign!.ConvoyIds),
                $"Feste Aufstellung · nur {kind} ergänzen und Kolonne erhalten");
        }
        var game=Practice.Create(map,1916).Configure(new(Weather:Intensity.High));
        while (game.Tick<160 && game.Observe(Side.Blue).Weather!=Conditions.Fog) game.Advance();
        var fog=game.Observe(Side.Blue);
        Check(fog.Weather==Conditions.Fog && fog.Own.All(unit=>map.Board.Cells()
            .Where(c=>unit.Sees(c,fog.Tick)).All(c=>unit.Nearest(c).Within(c,fog.Whiteout ? 2 : 3))),
            "Sichtgrenze am Pass");
        while (game.Tick<400 && game.Observe(Side.Blue).Weather!=Conditions.Rain) game.Advance();
        var rain=game.Observe(Side.Blue);
        var unit=rain.Own.First(p=>p.Kind==Kind.Infantry);
        var path=Board.Cardinal(unit.Cell).First(c=>map.Terrain(c)=='.' && !rain.Own.Any(p=>p.Cell==c));
        Check(rain.Weather==Conditions.Rain && rain.TravelTicks(unit.Cell,path)==fog.TravelTicks(unit.Cell,path)+1 &&
            rain.TravelTicks(new(34,17),new(35,17))==fog.TravelTicks(new(34,17),new(35,17)),
            "Regen im Tiefschnee und auf der Passstraße");
        Check(game.Command(Side.Blue,[unit.Id],path)==null,"Winterschritt");
        game.Advance();
        var moved=game.Observe(Side.Blue).Own.Single(p=>p.Id==unit.Id);
        Check(moved.Cell==path && moved.MoveAt==game.Tick+rain.TravelTicks(unit.Cell,path),"Schritt im Regen");
    }

    private static void Network(int location)
    {
        foreach (var mode in DuelSettings.Modes(location))
        {
            var offer=new DuelSettings(location,mode,Side.Gold) { Options=All };
            var remote=DuelSettings.Decode(offer.Encode());
            Check(offer==remote,mode+" Einladung");
            var first=new Duel(offer,Side.Blue,1916);
            var second=new Duel(remote,Side.Gold,1916);
            Layout(first.Session.Match);
            if (offer.Map.IsWinter)
            {
                var pioneer=first.Session.View.Own.Single(p=>p.Kind==Kind.Pioneer);
                var nest=second.Session.View.Own.Single(p=>p.Kind==Kind.Nest);
                Check(first.Queue(new(PlayerAction.OpenPassage,Units:[pioneer.Id],Point:offer.Map.Sites.Link))==null &&
                    second.Queue(new(PlayerAction.AimNest,Units:[nest.Id],Point:offer.Map.Sites.Wire))==null,
                    mode+" Zusatzbefehle");
            }
            for (int i=0;i<128;i++)
            {
                var a=first.Seal();
                first.Complete(second.Seal()[2..]);
                second.Complete(a[2..]);
                if (i==0 && offer.Map.IsWinter)
                    Check(first.Session.View.Own.Any(p=>p.Assignment is PassageWork) &&
                        second.Session.View.Own.Any(p=>p.Mount is { Fixed:true }),mode+" Aufträge übernommen");
            }
            Check(first.Session.Match.Checksum()==second.Session.Match.Checksum() &&
                first.Session.View.Weather==second.Session.View.Weather,$"{offer.Map.Name} {mode} Gleichlauf");
        }
    }
}
