using Redoubt;
using static LandscapeSample;
using static Redoubt.Motif;
using static Redoubt.GroundCover;

internal static class LandscapeChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    internal static void Run()
    {
        Serre();
        var bare=Example(Scenery.Empty);
        var map=Example(Sample);
        var studio=Example(Showcase);
        var exercise=studio.WithObjectives((1,[3,3,3]),(2,[8,8,8]),(1,[19,19,19]));
        Check(exercise.Landscape.Active(exercise).Count()==studio.Landscape.Items.Length+1,"Abweichende Variante");
        var other=Example(Sample with { Items=[Label("Hof",13,2),..Sample.Items] });
        Check(!bare.Landscape.Active(bare).Any() && map.Landscape.Active(map).Count()==3 &&
            !Practice.Maps.Contains(map),"Katalog oder Grundprofil");
        Check(!Sample.Items[1].Cells().Contains(new(5,2)) && Sample.Items[1].Cells().Count()==3,"Tor");
        Check(new[]{new Cell(13,2),new(12,2),new(11,3),new(11,4),new(12,4),new(8,6),new(2,3)}
            .All(c=>!Scenery.Free(map,c)) && Scenery.Free(map,new(6,1)),"Zugänge, Leitern, Ziele und freie Fläche");
        foreach (var m in Sample.Items)
        foreach (var c in m.Cells())
            Check(m.Seed(c)==other.Landscape.Items.Single(v=>v.Id==m.Id).Seed(c),"Streuung");
        Check(map.Board.Cells().All(c=>map.Slope(c.X,c.Y)==(0f,0f,0f)),"Ebene");
        foreach (var site in Practice.Maps.Append(Somme.SerreHollow))
        foreach (var c in site.Board.Cells())
        {
            var (h,e,s)=site.Slope(c.X,c.Y);
            Check(float.IsFinite(h+e+s) && Math.Abs(h-(site.Grade(c.X,c.Y)-
                Scenario.ValleyDepth*site.ValleyWeight(c.X,c.Y)))<.0001f,"Profil oder doppelte Absenkung");
        }
        Check(Somme.SerreHollow.SurfaceHeight(22,16)>Somme.Serre.SurfaceHeight(22,16) &&
            Somme.SerreSections.SurfaceHeight(22,16)==Somme.Serre.SurfaceHeight(22,16),"Übungskante");
        foreach (float chalk in new[]{-.01f,1.01f,float.NaN})
        {
            try { Example(Sample with { ChalkExposure=chalk }); }
            catch (ArgumentException e) when (e.Message.Contains("Geländeprofil")) { continue; }
            throw new InvalidOperationException($"Ungültiger Kreideanteil zugelassen {chalk}");
        }
        var a=new Battle(bare,1916);
        var b=new Battle(map,1916);
        foreach (var side in Enum.GetValues<Side>())
        {
            var ids=a.Observe(side).Own.Where(p=>p.Kind!=Kind.HQ).Select(p=>p.Id).ToArray();
            Check(a.Command(side,ids,new(8,6))==null && b.Command(side,ids,new(8,6))==null,"Anmarsch");
        }
        for (int tick=0;tick<120;tick++)
        {
            a.Advance();
            b.Advance();
            foreach (var side in Enum.GetValues<Side>())
            {
                var x=a.Observe(side);
                var y=b.Observe(side);
                Check(x.Own.Select(u=>(u.Id,u.Cell,u.Health,u.Target)).SequenceEqual(y.Own.Select(u=>(u.Id,u.Cell,u.Health,u.Target))) &&
                    x.Contacts.Select(p=>p.Id).SequenceEqual(y.Contacts.Select(p=>p.Id)) &&
                    map.Board.Cells().All(c=>x.Visible(c)==y.Visible(c)),"Simulationsablauf");
            }
        }
        foreach (var invalid in new[]{
            Area("Test",Pasture,3,3,2,6), Area("Test",Plough,1,1,5,4), Group("Test",Tree,new Cell(26,3)),
            Group("Test",Tree,new Cell(6,1)), Group("Test",(GroundCover)999,new Cell(1,1)),
            Area("Test",Pasture,2,2,3,3) with { Crown=Canopy.Tall },
            Line("Test",Hedge,new Cell(3,3)), Group("Test",Tree), Area("Test",Grove,4,6,6,6) with { Density=float.NaN },
            Line("Test",Margin,new(0,0),new(1,1)) with { Gaps=[new(0,1)] }})
        {
            try { Example(Sample with { Items=[..Sample.Items,invalid] }); }
            catch (ArgumentException e) when (e.Message.Contains("Test") && e.Message.Contains("Hof")) { continue; }
            throw new InvalidOperationException($"Ungültiger Eintrag zugelassen {invalid}");
        }
        try
        {
            Example(Sample with { Items=[Group("Telefon",Telephone,new Cell(12,3)),Group("Kiste",Cases,new Cell(12,3))] });
            throw new InvalidOperationException("Telefon und Kiste belegen dieselbe Stelle");
        }
        catch (ArgumentException e) when (e.Message.Contains("Kiste") && e.Message.Contains("Telefon")) { }
        foreach (var trench in new[]{Somme.Serre,Somme.SerreSections,Somme.SerreConnection,Somme.TrenchMaps[1]})
        foreach (var item in trench.Landscape.Active(trench))
        {
            if (item.Kind is not (Cases or Telephone or Scope or Niche)) continue;
            foreach (var site in item.Cells())
                Check(trench.Board.Trenches.Contains(site) && !trench.Bunkers.Contains(site) &&
                    !trench.Board.Ladders.Contains(site) && trench.Board.TrenchLinks(site).Count()==2,
                    $"{trench.Name} · {item.Id} · Grabeneinbau an {site}");
        }
        foreach (var site in Practice.Maps)
        foreach (var variant in Practice.Variants(site))
            Check(site.Landscape==variant.Landscape,"Kartenvariante "+site.Name);
        foreach (var s in new[]{Somme.SerreHollow,Somme.SerreConnection,Somme.SerreSections.JournalMap(true)})
            Check(s.Landscape==Somme.Serre.Landscape,"Übungsvariante");
        Console.WriteLine("Kartenprofile, Freiflächen und unveränderter Gefechtsverlauf geprüft");
    }

    // Same battlefield and orders, one with no scenery at all. Fight for
    // B while the uncontested flank scores, so the test reaches a result.
    private static void Serre()
    {
        var map=Somme.SerreSections;
        var woods=map.Landscape.Items.Where(p=>p.Kind==Grove).ToArray();
        Check(woods.Select(p=>p.Crown).Distinct().Count()==4 &&
            woods.All(p=>p.Gaps.Length>0 && p.Cells().Any(c=>map.Terrain(c)=='T')),"Vier Gehölze fehlen");
        var rows=Enumerable.Range(0,map.Board.Height).Select(y=>
            new string(Enumerable.Range(0,map.Board.Width).Select(x=>map.Terrain(new(x,y))).ToArray())).ToArray();
        var bare=new Scenario(map.Name,map.Date,map.Introduction,map.AlliedUnit,map.GermanUnit,
            rows,[..map.Zones]) { Profile=map.Profile };
        var cells=map.Board.Cells().ToArray();
        var sides=Enum.GetValues<Side>();
        foreach (var flank in sides)
        {
            Deployment[] starts=[..map.Starts.Where(p=>p.Kind==Kind.HQ),new(flank,map.Zones[0].Cell,Kind.Infantry),
                new(flank,map.Zones[2].Cell,Kind.Infantry),
                new(Side.Blue,new(37,19),Kind.Infantry),new(Side.Gold,new(46,19),Kind.Infantry)];
            var a=new Battle(bare,1916,BattleRules.Regular,starts);
            var b=new Battle(map,1916,BattleRules.Regular,starts);
            foreach (var battle in new[]{a,b})
            foreach (var side in sides)
            {
                var soldier=battle.Observe(side).Own.Single(p=>p.Kind==Kind.Infantry && p.Cell.Y==19);
                Check(battle.Command(side,[soldier.Id],map.Zones[1].Cell)==null,"B nicht erreichbar");
            }
            int hits=0,moves=0;
            var before=new bool[cells.Length];
            var after=new bool[cells.Length];
            while (!a.Finished && a.Tick<1400)
            {
                a.Advance();
                b.Advance();
                foreach (var side in sides)
                {
                    var x=a.Observe(side);
                    var y=b.Observe(side);
                    x.FillVisibility(before);
                    y.FillVisibility(after);
                    Check(x.Tick==y.Tick && before.AsSpan().SequenceEqual(after) &&
                        x.Own.Select(p=>(p.Id,p.Cell,p.Health,p.Target)).SequenceEqual(
                            y.Own.Select(p=>(p.Id,p.Cell,p.Health,p.Target))) &&
                        x.Contacts.Select(p=>p.Id).SequenceEqual(y.Contacts.Select(p=>p.Id)) &&
                        x.Impacts.SequenceEqual(y.Impacts) && x.Score==y.Score && x.Outcome==y.Outcome &&
                        x.Finished==y.Finished && x.Control.SequenceEqual(y.Control),
                        $"Serre, abweichendes Gefecht bei {side} in Schritt {x.Tick}");
                    if (x.Tick==1 || x.Impacts.Length!=0)
                        Check(cells.All(c=>x.Cover(c)==y.Cover(c) && x.Board.Open(c)==y.Board.Open(c)),"Deckung oder Weg");
                    hits+=x.Impacts.Length;
                    if (x.Own.Any(p=>p.MoveAt>x.Tick)) moves++;
                }
            }
            Check(hits>0 && moves>0 && a.Finished && b.Finished && b.Observe(flank).Outcome=="Sieg",
                $"Serre · Gegenprobe unvollständig bei {flank} nach {a.Tick} Schritten");
        }
    }
}
