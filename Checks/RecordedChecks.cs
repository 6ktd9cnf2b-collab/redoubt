using Redoubt;
using Edit=Redoubt.RecordedBattle.Edit;

internal static class RecordedChecks
{
    private static void Equal(RecordedBattle a,RecordedBattle b)
    {
        if (a.Planning!=b.Planning || a.Paused!=b.Paused || !a.Selection.SequenceEqual(b.Selection))
            throw new Exception("Abweichende Befehlsplanung");
        foreach (var side in Enum.GetValues<Side>())
        {
            var x=a.Inspect(side);
            var y=b.Inspect(side);
            static string Snapshot(BattleView v) => System.Text.Json.JsonSerializer.Serialize(new
            {
                v.Tick,v.Supply,v.Ammunition,v.Control,v.Captures,v.VerdunStatus,v.FrontReport,v.Assessment,v.Breaches,v.Board.RuinedWorks,v.Outcome,
                v.Own,v.Contacts,v.Platoons,v.Impacts,v.Incoming,v.Explosions,
                v.Training,v.Lines,houses=v.Houses.ToArray(),wrecks=v.Wrecks.ToArray(),
                craters=v.ShellCraters.OrderBy(c=>c.Y).ThenBy(c=>c.X)
            });
            if (Snapshot(x)!=Snapshot(y)) throw new Exception($"Spielstand weicht ab {side} {x.Tick}");
        }
    }

    private static byte[] WithRules(byte[] data,int rules)
    {
        var payload=System.Text.Json.Nodes.JsonNode.Parse(data.AsSpan(32))!;
        payload["Rules"]=rules;
        var other=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(payload);
        return [..System.Security.Cryptography.SHA256.HashData(other),..other];
    }

    private static void CheckRules(byte[] data,int current,int oldest)
    {
        var payload=System.Text.Json.Nodes.JsonNode.Parse(data.AsSpan(32))!;
        if (payload["Rules"]!.GetValue<int>()!=current) throw new Exception("Unerwartete Regelversion");
        Invalid(WithRules(data,oldest-1));
        Invalid(WithRules(data,current+1));
    }

    private static void SharedRoute(Side side)
    {
        var game=new RecordedBattle(RecordedBattle.Site.Verdun,side,Difficulty.Normal,1916);
        var view=game.View;
        int[] ids=[..view.Members(1).Concat(view.Members(2)).Select(p=>p.Id)];
        var goal=view.Map.Zones[2].Cell;
        game.Send(Edit.Append,new(PlayerAction.Target,Units:ids,Point:goal));
        game.Send(Edit.Command,new(PlayerAction.Disband,2));
        var old=RecordedBattle.Load(WithRules(game.SaveGame(),3));
        game.Step();
        old.Step();
        if (game.View.Platoons.Single(p=>p.Number==1).Order?.Goal!=goal ||
            old.View.Platoons.Single(p=>p.Number==1).Order!=null)
            throw new Exception("Gemeinsames Folgeziel nach Auflösung eines Zugs");
        foreach (var run in new[]{game,old})
        {
            var copy=RecordedBattle.Load(run.SaveGame());
            Equal(run,copy);
            for (int i=0;i<16;i++) { run.Step(); copy.Step(); }
            Equal(run,copy);
        }
    }

    private static void MarchFromPosts(Side side)
    {
        var game=new RecordedBattle(RecordedBattle.Site.Verdun,side,Difficulty.Normal,1916);
        var ids=game.View.Members(1).Select(p=>p.Id).ToArray();
        foreach (int id in ids) game.Send(Edit.Command,new(PlayerAction.Order,(int)OrderKind.Hold,Units:[id]));
        var goal=game.View.Map.Zones[0].Cell;
        game.Send(Edit.Append,new(PlayerAction.Order,(int)OrderKind.Advance,Units:ids,Point:goal));
        var data=game.SaveGame();
        foreach (int rules in new[]{3,4,5,6,7,8,9})
        {
            var run=RecordedBattle.Load(WithRules(data,rules));
            run.Step();
            if ((run.View.Platoons.Single(p=>p.Number==1).Order?.Goal==goal)!=(rules>=5) ||
                run.View.LegacyTrenches!=(rules<6))
                throw new Exception($"Wegpunkt nach Einzelposten mit Regelversion {rules}");
            var saved=run.SaveGame();
            if (!saved.SequenceEqual(WithRules(saved,rules))) throw new Exception("Regelversion beim Speichern geändert");
            Equal(run,RecordedBattle.Load(saved));
        }
    }

    private static void UndoBlockedMarch(Side side)
    {
        var current=new RecordedBattle(RecordedBattle.Site.Verdun,side,Difficulty.Normal,1916);
        var previous=RecordedBattle.Load(WithRules(current.SaveGame(),6));
        foreach (var run in new[]{current,previous})
        {
            var ids=run.View.Members(1).Select(p=>p.Id).ToArray();
            var goal=run.View.Map.Zones[2].Cell;
            run.Send(Edit.BeginPlan);
            run.Send(Edit.Command,new(PlayerAction.Order,(int)OrderKind.Advance,Units:ids,Point:goal));
            run.Send(Edit.Command,new(PlayerAction.Order,(int)OrderKind.Advance,Units:ids,Point:run.View.Map.Base(side)));
            run.Send(Edit.Undo);
            run.Send(Edit.Apply);
            if ((run.View.Platoons.Single(p=>p.Number==1).Order?.Goal==goal)!=(run==previous))
                throw new Exception("Abgelehnter Marsch beim Rückgängigmachen");
            Equal(run,RecordedBattle.Load(run.SaveGame()));
        }
    }

    private static void UndoBlockedSupply(Side side)
    {
        var current=new RecordedBattle(RecordedBattle.Site.Verdun,side,Difficulty.Normal,244);
        var previous=RecordedBattle.Load(WithRules(current.SaveGame(),8));
        foreach (var run in new[]{current,previous})
        {
            int blocked=run.View.FrontReport!.Sectors.First(s=>!s.Alternative).Zone;
            run.Send(Edit.BeginPlan);
            run.Send(Edit.Command,new(PlayerAction.SupportSector,3));
            var error=run.Send(Edit.Command,new(PlayerAction.Divert,blocked));
            run.Send(Edit.Undo);
            run.Send(Edit.Apply);
            if ((run.View.FrontReport!.Focus==3)!=(run==previous) || (error==null)!=(run==previous))
                throw new Exception("Abgelehnte Umleitung beim Rückgängigmachen");
            Equal(run,RecordedBattle.Load(run.SaveGame()));
        }
    }

    private static void Invalid(byte[] data)
    {
        try { RecordedBattle.Load(data); }
        catch (InvalidDataException) { return; }
        throw new Exception("Ungültigen Spielstand angenommen");
    }

    internal static void Run()
    {
        bool capturing=false;
        foreach (var side in Enum.GetValues<Side>())
        {
            SharedRoute(side);
            UndoBlockedMarch(side);
            UndoBlockedSupply(side);
            MarchFromPosts(side);
            var original=new RecordedBattle(RecordedBattle.Site.Verdun,side,Difficulty.Normal,236);
            var view=original.View;
            var ids=view.Members(3).Select(p=>p.Id).ToArray();
            original.Send(Edit.BeginPlan);
            original.Send(Edit.Command,new(PlayerAction.SupportSector,3));
            if (side==Side.Blue) original.Send(Edit.Command,new(PlayerAction.Divert,3));
            original.Send(Edit.Command,new(PlayerAction.Relieve,4,3));
            original.Send(Edit.Command,new(PlayerAction.Order,(int)OrderKind.Capture,3,ids));
            original.Send(Edit.Append,new(PlayerAction.Order,(int)OrderKind.Capture,2,ids));
            var copy=RecordedBattle.Load(original.SaveGame());
            Equal(original,copy);
            foreach (var run in new[]{original,copy})
            {
                run.Send(Edit.Apply);
                run.Send(Edit.Command,new(PlayerAction.Order,(int)OrderKind.Barrage,
                    Units:view.Batteries.Single().Guns.Select(p=>p.Id).ToArray(),Point:view.Map.Zones[2].Cell));
            }
            if (original.View.FrontReport is not {Focus:3,Dispatch:3,Relief:not null} front ||
                front.Line.Detour!=(side==Side.Blue)) throw new Exception("Nachschubauftrag fehlt");
            bool flight=false;
            for (int i=0;i<400 && !original.View.Finished;i++)
            {
                original.Step();
                copy.Step();
                if (!flight && original.View.Incoming.Length>0)
                {
                    flight=true;
                    copy=RecordedBattle.Load(copy.SaveGame());
                }
                if (!capturing && original.View.Captures.Any(c=>c.Ticks>0))
                {
                    capturing=true;
                    copy=RecordedBattle.Load(copy.SaveGame());
                    Equal(original,copy);
                }
                if (i==Battle.WaveInterval) copy=RecordedBattle.Load(copy.SaveGame());
                if (i%37==0) Equal(original,copy);
            }
            if (!flight) throw new Exception("Kein Geschoss im Flug");
            if (side==Side.Gold)
            {
                original.Send(Edit.Command,new(PlayerAction.Order,(int)OrderKind.Barrage,
                    Units:original.View.Batteries.Single().Guns.Select(p=>p.Id).ToArray(),Point:Verdun.Forts[1].Center));
                for (int i=0;i<500 && original.View.FrontReport!.Sectors[1].Damage!=Condition.Ruin;i++)
                    original.Step();
                if (original.View.FrontReport!.Sectors[1].Damage!=Condition.Ruin)
                    throw new Exception("Thiaumont steht noch");
                copy=RecordedBattle.Load(original.SaveGame());
            }
            Equal(original,copy);
            byte[] data=original.SaveGame();
            CheckRules(data,9,3);
            Invalid(data[..^1]);
            data[^2]^=1;
            Invalid(data);
            Equal(original,copy);
        }
        if (!capturing) throw new Exception("Keine laufende Einnahme beim Laden");
        var serre=new RecordedBattle(RecordedBattle.Site.Serre,Side.Blue,Difficulty.Schwer,238);
        CheckRules(serre.SaveGame(),9,4);
        foreach (var map in new[]{RecordedBattle.Site.Beaumont,RecordedBattle.Site.Pozieres})
        foreach (var side in Enum.GetValues<Side>())
        {
            var current=new RecordedBattle(map,side,Difficulty.Schwer,238);
            var data=current.SaveGame();
            CheckRules(data,12,4);
            Opening(current,side,12);
            Opening(RecordedBattle.Load(WithRules(data,11)),side,11);
            Opening(RecordedBattle.Load(WithRules(data,10)),side,10);
            Opening(RecordedBattle.Load(WithRules(data,9)),side,9);
        }
        Console.WriteLine("SPIELSTÄNDE OK");
    }

    private static void Opening(RecordedBattle game,Side side,int rules)
    {
        var site=game.View.Board.Cells().First(c=>Battle.PlacementError(game.View,Kind.Barracks,c)==null);
        if (game.Send(Edit.Command,new(PlayerAction.Build,(int)Kind.Barracks,Point:site))!=null)
            throw new Exception("Kaserne fehlt");
        for (int i=0;i<Kind.Barracks.Info().BuildTicks;i++) game.Step();
        int school=game.View.Own.Single(p=>p.Kind==Kind.Barracks).Id;
        if (game.Send(Edit.Command,new(PlayerAction.Train,(int)Kind.Pioneer,1,[school]))!=null)
            throw new Exception("Pionier fehlt");
        var ready=RecordedBattle.Load(game.SaveGame());
        game.Step();
        ready.Step();
        Equal(game,ready);
        var opponent=game.Inspect(side.Other());
        var order=opponent.Training.Values.Single().Batches[0].Plan;
        if (order?.Roster.Length!=(rules>=10 ? 12 : 1))
            throw new Exception($"Falsche Eröffnung mit Regelversion {rules}");
        if (!opponent.Map.IsPozieres && rules>=10)
        {
            int snipers=rules<12 ? 4 : 0;
            if (order.Roster.Count(k=>k==Kind.Sniper)!=snipers ||
                order.Roster.Count(k=>k==Kind.Infantry)!=12-snipers)
                throw new Exception($"Falscher erster Zug in Beaumont-Hamel mit Regelversion {rules}");
        }
        if (opponent.Map.IsPozieres && opponent.Side==Side.Gold && rules is 10 or 11)
        {
            var start=new Battle(opponent.Map).Observe(opponent.Side);
            var focus=start.Map.Zones[rules==10 ? 1 : 0].Cell;
            if (opponent.Own.Single(p=>p.Kind==Kind.Barracks).Cell!=BattlePlanner.BuildingSite(start,Kind.Barracks,focus))
                throw new Exception($"Kasernenstandort mit Regelversion {rules}");
        }
        game.Send(Edit.Pause);
        var saved=game.SaveGame();
        if (!saved.SequenceEqual(WithRules(saved,rules))) throw new Exception("Regelversion beim Speichern geändert");
        if (rules==9)
            for (int version=4;version<9;version++) Equal(game,RecordedBattle.Load(WithRules(saved,version)));
        var again=RecordedBattle.Load(saved);
        Equal(game,again);
        game.Send(Edit.Resume);
        again.Send(Edit.Resume);
        for (int i=0;i<5000 && !game.View.Finished;i++) { game.Step(); again.Step(); }
        if (!game.View.Finished) throw new Exception("Testpartie nicht beendet");
        Equal(game,again);
    }
}
