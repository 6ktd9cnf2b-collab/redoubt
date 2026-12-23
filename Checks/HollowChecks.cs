using Redoubt;

internal static class HollowChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Mulde · "+message);
    }

    internal static void Run()
    {
        Sight();
        foreach (var side in Enum.GetValues<Side>())
        foreach (bool? way in new bool?[]{false,true,null})
        foreach (bool contact in new[]{false,true})
        {
            var game=contact ? Battle.HollowDrill(side) :
                new Battle(Somme.SerreHollow,1916,true,[new(side,HollowRoute.Start,Kind.Medic)]);
            var view=game.Observe(side);
            var plan=(way is bool via ? HollowRoute.Preview(view,via) : HollowRoute.Choose(view))!;
            Check(game.SendRunner(side,way)==null,"Start");
            var runner=view.Own.Single(p=>p.Kind==Kind.Medic);
            int? first=null;
            List<Cell> path=[];
            while (runner.Cell!=HollowRoute.Goal && game.Tick<200)
            {
                game.Advance();
                var moved=game.Observe(side).Own.Single(p=>p.Id==runner.Id);
                if (runner.Cell!=moved.Cell) path.Add(moved.Cell);
                runner=moved;
                if (game.Observe(side.Other()).Contacts.Any(p=>p.Id==runner.Id)) first??=game.Tick;
            }
            int expected=plan.Sheltered ? 82 : 31;
            Check(game.Tick==expected && plan.Walk.Ticks==game.Tick && path.SequenceEqual(plan.Walk.Path),
                "Prognose und Marsch");
            Check(first==(contact ? plan.Sheltered ? 60 : 4 : (int?)null) &&
                plan.Exposed==(plan.Sheltered ? 4 : 9),"Sichtkontakt und einsehbare Felder");
            Check(plan.Sheltered==(way ?? true) && runner.Fatigue==0 && !view.Whiteout &&
                view.Tracks.Count==0 && runner.Assignment==null,"Wegwahl ohne Winterregeln");
            Console.WriteLine($"MULDE {side} {(way==null ? "KI" : "Wahl")} {(plan.Sheltered ? "Mulde" : "Hang")} · "+
                $"Sicht ab {first?.ToString() ?? "–"} · Plan/Ist {plan.Walk.Ticks}/{game.Tick} · offen {plan.Exposed}");
        }
    }

    private static void Sight()
    {
        var map=Somme.SerreHollow;
        foreach (var c in map.Board.Cells())
            Check(map.SightHeight(c)==(int)MathF.Round(100*map.Grade(c.X,c.Y)),
                "Geländehöhe für Marsch und Sicht");
        Cell west=new(20,16),east=new(24,16);
        var game=new Battle(map,1916,true,[new(Side.Blue,east,Kind.Sniper),new(Side.Gold,west,Kind.Infantry)]);
        BattleView View()=>game.Observe(Side.Blue);
        var ground=View();
        var sniper=ground.Own.Single();
        var mask=new bool[map.Board.Width*map.Board.Height];
        ground.FillVisibility(mask);
        Check(!ground.Visible(west) && !game.Observe(Side.Gold).Visible(east) && ground.Contacts.Length==0 &&
            map.Board.Cells().All(c=>mask[c.Y*map.Board.Width+c.X]==ground.Visible(c)),"Sichtmaske und Gegenhang");
        Cell low=new(21,16),high=new(22,16);
        Check(map.TravelTicks(low,high)>map.TravelTicks(high,low) && map.TravelTicks(high,low)>3 &&
            Somme.Serre.TravelTicks(low,high)==3 && map.Grade(22,16)>Somme.Serre.Grade(22,16),"Steigung nur im Versuch");
        game.Add(Side.Blue,Kind.Heavy,new(35,16),0);
        var gun=View().Own.Single(p=>p.Kind==Kind.Heavy);
        game.Order(Side.Blue,[gun.Id],OrderKind.Attack);
        Check(View().Own.All(p=>p.Assignment==null),"Kein Fernziel ohne Aufklärung");
        game.Add(Side.Blue,Kind.Balloon,new(28,16),0);
        Check(View().Contacts.Length==1 && View().Visible(west) && !ground.Visible(west),"Erhöhte Sicht");
        game.Order(Side.Blue,[sniper.Id],OrderKind.Attack);
        game.Order(Side.Blue,[gun.Id],OrderKind.Attack);
        game.Advance();
        Check(View().Own.Single(p=>p.Id==sniper.Id) is { Assignment:null,LastAttack:<0 } &&
            View().Own.Single(p=>p.Id==gun.Id).LastAim==west,"Indirektes Feuer über den Hang, kein Direktschuss");
        var flat=new Relief(0,1,new float[2,2]);
        var village=new Scenario("Sichtprobe","Test","Haus und Baum","A","B",
            ["HAAA......","..#....*..","..T....*..","......DDDQ"],null,hollow:flat);
        Cell left=new(1,1),right=new(3,1),house=new(2,1);
        var intact=new HollowSight(village,village.Board);
        var rubble=intact with { Board=village.Board.WithoutWalls([house]) };
        Check(intact.Clear(left,house) && !intact.Clear(left,right) && rubble.Clear(left,right) &&
            !rubble.Clear(new(1,2),new(3,2)),"Haus, Ruine und Gehölz");
        var march=Battle.HollowDrill(Side.Blue);
        var route=HollowRoute.Choose(march.Observe(Side.Blue))!;
        march.Add(Side.Gold,Kind.Medic,HollowRoute.Turn,0);
        var hidden=march.Observe(Side.Blue);
        Check(!hidden.Visible(HollowRoute.Turn) && HollowRoute.Choose(hidden)!.Walk.Path.SequenceEqual(route.Walk.Path),
            "Verdeckter Gegner verändert die Vorschau nicht");
        int id=hidden.Own.Single(p=>p.Kind==Kind.Medic).Id;
        Check(march.SendRunner(Side.Blue,true)==null && march.Command(Side.Blue,[id],null)==null,"Halt");
        march.Advance();
        Check(march.Observe(Side.Blue).Own.Single(p=>p.Id==id) is { Assignment:null,Target:null },
            "Kein Folgeauftrag nach Halt");
    }
}
