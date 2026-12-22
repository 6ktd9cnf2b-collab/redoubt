using Redoubt;

internal static class ExplosionChecks
{
    private const Side Blue = Side.Blue, Gold = Side.Gold;
    private static readonly Cell Center = new(14,8);

    // Keep the first two impacts centred in the damage and collapse fixtures.
    // Separate tests exercise unfiltered scatter with ordinary seeds.
    private static readonly int Centered = Enumerable.Range(0,20000).First(seed =>
    {
        var random = new Random(seed ^ 0x564f);
        return Enumerable.Range(0,4).All(_=>random.Next(5)==2);
    });
    internal static Battle Aligned(this Scenario map) => new(map,Centered);

    private static void Land(Battle game)
    {
        for(int i=0;i<=Battle.WarningTicks;i++) game.Advance();
    }

    private static Scenario Field(bool trench=true)
    {
        string[] rows = Enumerable.Repeat(new string('.',32),18).ToArray();
        rows[0] = "HAAA........................DDDQ";
        rows[2] = "........*............*..........";
        if (trench) rows[8] = "..............L.................";
        return new Scenario("Test","1916","Rauch","Blau","Gold",rows);
    }

    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new Exception("Explosion · "+detail);
    }

    private static int Place(Battle game, Side side, Kind kind, Cell cell)
    {
        game.Add(side,kind,cell,0);
        return game.Observe(side).Own.Single(p=>p.Cell==cell).Id;
    }

    private static void Jet(Side side)
    {
        var game=Field(false).Create();
        int shooter=Place(game,side,Kind.Flame,new(12,8));
        int target=Place(game,side.Other(),Kind.Pioneer,Center);
        for (int x=13;x<=15;x++)
        for (int y=7;y<=9;y++)
            if (new Cell(x,y)!=Center) Place(game,x==15 ? side.Other() : side,Kind.Medic,new(x,y));
        int outside=Place(game,side,Kind.Medic,new(14,10));
        Require(game.Command(side,[shooter],Center)==null,"Flammenwerferziel");
        game.Advance();
        var soldiers=game.Observe(side).Own.Concat(game.Observe(side.Other()).Own).ToArray();
        int Damage(int id) => soldiers.Single(p=>p.Id==id).Stats.Health-soldiers.Single(p=>p.Id==id).Health;
        Require(Damage(target)==38 && Damage(outside)==0 &&
            soldiers.Count(p=>p.Kind==Kind.Medic && Damage(p.Id)==19)==8,"Flammenstrahl mit Eigenbeschuss");

        var close=Field(false).Create();
        int actor=Place(close,side,Kind.Flame,new(13,8));
        int factory=Place(close,side.Other(),Kind.Factory,Center);
        close.Advance();
        Require(close.Observe(side).Own.Single(p=>p.Id==actor).Health==Kind.Flame.Info().Health &&
            close.Observe(side.Other()).Own.Single(p=>p.Id==factory).Health==Kind.Factory.Info().Health-76,
            "Schütze geschützt und mehrfeldriges Hauptziel nur einmal getroffen");

        foreach (bool ordered in new[]{false,true})
        {
            var choice=Field(false).Create();
            var near=new Cell(13,8);
            int sniper=Place(choice,side,Kind.Sniper,new(12,8));
            Place(choice,side.Other(),Kind.Pioneer,near);
            var flame=new Cell(16,8);
            Place(choice,side.Other(),Kind.Flame,flame);
            if (ordered) Require(choice.Command(side,[sniper],near)==null,"Festes Ziel");
            choice.Advance();
            Require(choice.Observe(side).Impacts.Any(i=>i.Kind==Kind.Sniper && i.At==(ordered ? near : flame)),
                "Flammenwerfer vorrangig bei freier Zielwahl, ausdrücklichen Befehl beachten");
        }
    }

    private static void PersistentCraters(Side side)
    {
        var map=Field(false);
        var game=map.Create();
        BattleView View()=>game.Observe(side);
        var next=new Cell(14,9);
        int post=Place(game,side,Kind.Field,new(14,4));
        Place(game,side,Kind.Barracks,new(16,8));
        var before=View();
        Require(Battle.PlacementError(before,Kind.Nest,Center)==null &&
            game.Command(side,[post],Center)==null,"Offener Bauplatz");
        game.Advance();
        game.StopBarrage(side);
        Require(!View().Crater(Center),"Kein Trichter vor dem Einschlag");
        for (int t=0;t<Battle.WarningTicks;t++) game.Advance();
        var hit=View();
        Require(hit.ShellCraters.SetEquals([Center]) && hit.Cover(Center) &&
            game.Observe(side.Other()).Crater(Center) && !before.Crater(Center) &&
            !map.Create().Observe(side).Crater(Center),"Ein Trichter je Einschlag nur in dieser Partie");
        Require(hit.TravelTicks(Center,next)==before.TravelTicks(Center,next)+Scenario.CraterExitTicks &&
            hit.TravelTicks(next,Center)==before.TravelTicks(next,Center) &&
            Math.Abs(before.Ground(Center)-hit.Ground(Center)-Scenario.CraterDepth)<.0001f &&
            game.Build(side,Kind.Nest,Center)!=null,"Trichterhöhe, Ausstieg und Bauverbot");
        Require(Battle.GunRoute(before,new(14,4),Center)!=null && Battle.GunRoute(hit,new(14,4),Center)==null,
            "Neue Trichter sperren Geschützfahrten");
        for (int t=0;t<=Explosion.Lifetime*Battle.TicksPerSecond;t++) game.Advance();
        Require(View().Explosions.Count==0 && View().Crater(Center),"Trichter nach Abzug des Rauchs");
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        int man=Place(game,side.Other(),Kind.Infantry,Center);
        Require(game.Command(side,[post],Center)==null,"Nachbeschuss");
        Land(game);
        Require(game.Observe(side.Other()).Own.Single(p=>p.Id==man).Health==Kind.Infantry.Info().Health-24 &&
            View().ShellCraters.Count==1,"Deckung beim nächsten Treffer");
        var scatter=map.Create();
        post=Place(scatter,side,Kind.Heavy,new(3,8));
        Require(scatter.Command(side,[post],Center)==null,"Schwere Artillerie");
        scatter.Advance();
        var at=scatter.Observe(side).Incoming.Single().Impact.At;
        for (int i=0;i<Battle.WarningTicks;i++) scatter.Advance();
        Require(scatter.Observe(side).ShellCraters.SetEquals([at]),"Trichter am tatsächlichen Einschlagort");
    }

    private static void InfantryEffect(Side side,Kind? gun)
    {
        var map=Field(false);
        var options=new MatchOptions(Artillery:Intensity.Low);
        int seed=gun!=null ? Centered : Enumerable.Range(0,100).First(s=>
            new OffMapBattery(map,s,options).Next().At.Y is >=5 and <=12);
        var shot=new OffMapBattery(map,seed,options).Next();
        var at=gun==null ? shot.At : Center;
        var game=new Battle(map,seed,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Manual);
        Cell Offset(int x,int y) => new(at.X+x,at.Y+y);
        Piece Squad(int id) => game.Observe(side).Own.Single(p=>p.Id==id);
        int direct=Place(game,side,Kind.Infantry,at);
        int near=Place(game,side,Kind.Infantry,Offset(1,1));
        int march=Place(game,side,Kind.Infantry,Offset(2,2));
        int rifle=Place(game,side,Kind.Infantry,Offset(2,-2));
        int safe=Place(game,side,Kind.Infantry,Offset(3,3));
        int sheltered=Place(game,side,Kind.Infantry,Offset(2,0));
        Place(game,side,Kind.Sandbags,Offset(4,0));
        if (gun is Kind kind)
        {
            int post=Place(game,side,kind,Offset(kind==Kind.Heavy ? -10 : -4,0));
            Require(game.Command(side,[post],at)==null,"Einzelschuss");
            game.Advance();
            game.StopBarrage(side);
            for (int i=0;i<Battle.WarningTicks;i++) game.Advance();
        }
        else
        {
            game.Configure(options);
            while (game.Tick<shot.Tick) game.Advance();
        }
        string source=$"{side} {gun?.ToString() ?? "Zufall"}";
        Require(game.Enlist(side,[direct,near])==null,"Testzug");
        var hit=game.Observe(side);
        Require(Squad(direct).Health==46 && Squad(near).Health==93 && Squad(march).Health==133 &&
            Squad(rifle).Health==133 && Squad(safe).Health==140 && !Squad(safe).UnderArtilleryFire(game.Tick) &&
            Squad(sheltered).Health==(gun==Kind.Heavy ? 135 : 140) &&
            !Squad(sheltered).UnderArtilleryFire(game.Tick),"Trefferringe und Deckung "+source);
        var group=hit.Platoons.Single();
        Require(group.CombatPercent(hit.Own)==49 && group.CombatPercent([Squad(near)])==33,
            "Kampfkraft mit Verwundungen und fehlendem Platz "+source);
        var goal=Offset(5,2);
        Require(Battle.PreviewWalk(hit,Squad(march),goal)?.Ticks==9 &&
            game.Command(side,[march],goal)==null,"Verzögerter Marsch "+source);
        Place(game,side.Other(),Kind.Nest,Offset(5,-2));
        for (int t=1;t<=9;t++)
        {
            game.Advance();
            Require(Squad(march).UnderArtilleryFire(game.Tick)==(t<=8) &&
                (Squad(march).Cell==goal)==(t==9),"Dauer und Ankunft "+source);
            Require(Squad(rifle).LastAttack==hit.Tick+(t==9 ? 9 : 1),"Schussabstand "+source);
        }
    }

    public static void Check()
    {
        foreach (var side in new[]{Blue,Gold})
        {
            Jet(side);
            PersistentCraters(side);
            foreach (var gun in new Kind?[]{null,Kind.Light,Kind.Field,Kind.Heavy})
                InfantryEffect(side,gun);
        }
        var map = Field();
        var variants = new HashSet<int>();
        for (int seed=0;seed<32;seed++)
        {
            int Sample()
            {
                var match = new Battle(map,seed);
                int post = Place(match,Blue,Kind.Field,new(14,4));
                Place(match,Gold,Kind.Barracks,new(14,9));
                Require(match.Command(Blue,[post],Center)==null,"Test für Explosionsvarianten");
                Land(match);
                var hit = match.Observe(Blue).Explosions.Single();
                Require(hit==match.Observe(Gold).Explosions.Single(),"Verschiedene Varianten bei Seitenwechsel");
                return hit.Variant;
            }
            int variant = Sample();
            Require(variant==Sample(),"Nicht reproduzierbare Explosionsvariante");
            variants.Add(variant);
        }
        Require(variants.SetEquals([0,1,2,3]),"Nicht alle vier Explosionsvarianten erreichbar");
        foreach (var (kind,width) in new[]{(Kind.Light,2),(Kind.Field,3),(Kind.Heavy,4)})
        foreach (int dir in new[]{1,-1})
        {
            var game = map.Aligned();
            int id = Place(game,Blue,kind,new(14-(kind==Kind.Heavy ? 10 : 4)*dir,8-3*dir));
            for (int x=11;x<=17;x++)
            for (int y=5;y<=11;y++)
                Place(game,(x+y)%2==0 ? Blue : Gold,Kind.Barracks,new(x,y));
            Require(game.Command(Blue,[id],Center)==null,"Graben als Ziel");
            Land(game);
            var view = game.Observe(Blue);
            var hits = view.Own.Concat(game.Observe(Gold).Own)
                .Where(p=>p.Kind==Kind.Barracks && p.Health<p.Stats.Health).ToArray();
            int low = dir>0 ? -(width-1)/2 : -width/2;
            Require(hits.Length==width*width && hits.Select(p=>p.Side).Distinct().Count()==2 &&
                hits.All(p=>p.Health==p.Stats.Health-(p.Cell==Center ? (kind==Kind.Heavy ? 2 : 1)*kind.Info().Power : kind.Info().Power/2) &&
                    p.Cell.X-14>=low && p.Cell.X-14<low+width &&
                    p.Cell.Y-8>=low && p.Cell.Y-8<low+width),$"{kind} {dir} Fläche");
            Require(view.Explosions.Single().Width==width,"Rauchgröße");
        }
        foreach (var side in new[]{Blue,Gold})
        {
            var game = map.Create();
            int post = Place(game,side,Kind.Field,new(14,4));
            int a = Place(game,side,Kind.Infantry,new(12,8));
            int b = Place(game,side.Other(),Kind.Infantry,new(15,8));
            bool Contact(Side viewer,int id) => game.Observe(viewer).Contacts.Any(p=>p.Id==id);
            Require(Contact(side,b) && Contact(side.Other(),a),"Sicht vorher");
            game.Command(side,[post],Center);
            game.Advance();
            game.Dismantle(side,post);
            for(int i=0;i<Battle.WarningTicks;i++) game.Advance();
            Require(game.Observe(side).Breaches.Contains(Center) && !game.Observe(side).Crater(Center),
                "Graben bricht ein und bleibt ohne Trichter");
            var cloud = game.Observe(side).Explosions.Single();
            Require(!Contact(side,b) && !Contact(side.Other(),a) &&
                cloud.X(2)>cloud.X(0) && cloud.Radius(2)>cloud.Radius(0) &&
                cloud.Opacity(2)<cloud.Opacity(0),"Wind und Sichtschutz");
            int observer = Place(game,side,Kind.Light,new(13,8));
            int supply = game.Observe(side).Supply;
            Require(!Contact(side,b) && game.Build(side,Kind.Nest,new(15,8))==Battle.OccupiedSite &&
                game.Observe(side).Supply==supply,"Bau auf verdecktem Trupp");
            game.Dismantle(side,observer);
            for (int i=0;i<10;i++)
            {
                game.Advance();
                Require(game.Observe(side).Impacts.Length==0,"Ziel durch dichten Rauch erfasst");
            }
            for (int i=10;i<Explosion.Lifetime*Battle.TicksPerSecond;i++) game.Advance();
            Require(Contact(side,b) && Contact(side.Other(),a) &&
                game.Observe(side).Explosions.Count==0,"Rauch verzogen");
        }

        map = Field(false);
        int bursts=0;
        for (int seed=0;seed<100;seed++)
        {
            var game = new Battle(map,seed);
            var at = new Cell(14,10);
            Place(game,Gold,Kind.Flame,at);
            Place(game,Gold,Kind.Barracks,new(15,10));
            Place(game,Blue,Kind.Barracks,new(14,11));
            Place(game,Blue,Kind.Barracks,new(13,10));
            Place(game,Blue,Kind.Balloon,new(11,6));
            for (int y=7;y<=12;y++)
                game.Command(Blue,[Place(game,Blue,Kind.Field,new(10,y))],new(14,10));
            game.Advance();
            var initial = game.Observe(Blue).Impacts;
            for(int i=0;i<Battle.WarningTicks;i++) game.Advance();
            var view = game.Observe(Blue);
            Require(!game.Observe(Gold).Own.Any(p=>p.Cell==at),"Verlust");
            int extra = view.Explosions.Count(e=>e.Kind==Kind.Flame);
            Require(extra<=1,"Mehrfache Explosion");
            bursts+=extra;
            foreach (var p in view.Own.Concat(game.Observe(Gold).Own).Where(p=>p.Kind==Kind.Barracks))
            {
                int shell = view.Explosions.Count(e=>e.Kind==Kind.Field && e.Contains(p.Cell));
                int direct = initial.Count(e=>!e.Destroyed && e.Kind==Kind.Flame && e.At==p.Cell);
                int splash=initial.Count(e=>!e.Destroyed && e.Kind==Kind.Flame && e.At!=p.Cell &&
                    Math.Abs(e.At.X-p.Cell.X)<=1 && Math.Abs(e.At.Y-p.Cell.Y)<=1);
                Require(p.Stats.Health-p.Health==direct*2*Kind.Flame.Info().Power+splash*Kind.Flame.Info().Power/2+
                    shell*(Kind.Field.Info().Power/2)+
                    (p.Cell.X>=14 ? extra*40 : 0),"Flächenschaden bei Verlust");
            }
        }
        Require(bursts is >=75 and <=85,$"Auslösung {bursts}/100");
        // Two overlapping splashes leave the second squad with 40 HP.
        // Only the first loss can trigger its death in this tick.
        bool cascade = false;
        for (int seed=0;seed<20;seed++)
        {
            var game = new Battle(map,seed);
            Place(game,Gold,Kind.Flame,new(14,10));
            Place(game,Gold,Kind.Flame,new(15,10));
            Place(game,Blue,Kind.Balloon,new(11,6));
            for (int y=7;y<=8;y++) game.Command(Blue,[Place(game,Blue,Kind.Field,new(10,y))],new(14,10));
            Land(game);
            var view = game.Observe(Blue);
            var losses = view.Explosions.Where(e=>e.Kind==Kind.Flame).ToArray();
            Require(losses.Length<=2 && losses.Select(e=>e.At).Distinct().Count()==losses.Length &&
                (losses.Length==0)==game.Observe(Gold).Own.Any(p=>p.Cell==new Cell(15,10)),
                "Kettenreaktion oder doppelter Verlust");
            cascade |= losses.Length==2;
        }
        Require(cascade,"Keine Kettenreaktion");
        var siege = map.Create();
        int depot = Place(siege,Blue,Kind.Barracks,new(13,8));
        siege.Train(Blue,depot,Kind.Pioneer,5);
        Place(siege,Gold,Kind.Balloon,new(17,8));
        for (int y=5;y<=11;y++)
        for (int x=18;x<=19;x++) siege.Command(Gold,[Place(siege,Gold,Kind.Field,new(x,y))],new(13,8));
        Land(siege);
        var end = siege.Observe(Blue);
        Require(end.Training.Count==0 && end.Ruin(new(13,8)) && end.Own.All(p=>p.Id!=depot),
            "Auftrag der zerstörten Kaserne");
        Console.WriteLine($"Flächenschaden, Verluste ({bursts}/100), Sicht und Rauch bestanden.");
    }
}
