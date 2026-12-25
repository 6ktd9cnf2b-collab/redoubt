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

    private static void CheckRules(byte[] data,int current)
    {
        var payload=System.Text.Json.Nodes.JsonNode.Parse(data.AsSpan(32))!;
        if (payload["Rules"]!.GetValue<int>()!=current) throw new Exception("Unerwartete Regelversion");
        Invalid(WithRules(data,current-6));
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
        foreach (int rules in new[]{3,4,5,6,7,8})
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
            CheckRules(data,8);
            Invalid(data[..^1]);
            data[^2]^=1;
            Invalid(data);
            Equal(original,copy);
        }
        if (!capturing) throw new Exception("Keine laufende Einnahme beim Laden");
        var old=new RecordedBattle(RecordedBattle.Site.Beaumont,Side.Blue,Difficulty.Schwer,238);
        var site=old.View.Board.Cells().First(c=>Battle.PlacementError(old.View,Kind.Barracks,c)==null);
        if (old.Send(Edit.Command,new(PlayerAction.Build,(int)Kind.Barracks,Point:site))!=null)
            throw new Exception("Kaserne fehlt");
        for (int i=0;i<Kind.Barracks.Info().BuildTicks;i++) old.Step();
        int school=old.View.Own.Single(p=>p.Kind==Kind.Barracks).Id;
        if (old.Send(Edit.Command,new(PlayerAction.Train,(int)Kind.Pioneer,1,[school]))!=null)
            throw new Exception("Pionier fehlt");
        old.Step();
        old.Send(Edit.Pause);
        var saved=old.SaveGame();
        CheckRules(saved,9);
        Equal(old,RecordedBattle.Load(WithRules(saved,8)));
        Equal(old,RecordedBattle.Load(WithRules(saved,7)));
        Equal(old,RecordedBattle.Load(WithRules(saved,6)));
        Equal(old,RecordedBattle.Load(WithRules(saved,5)));
        Equal(old,RecordedBattle.Load(WithRules(saved,4)));
        var again=RecordedBattle.Load(saved);
        Equal(old,again);
        old.Send(Edit.Resume);
        again.Send(Edit.Resume);
        for (int i=0;i<5000 && !old.View.Finished;i++) { old.Step(); again.Step(); }
        if (!old.View.Finished) throw new Exception("Testpartie nicht beendet");
        Equal(old,again);
        Console.WriteLine("SPIELSTÄNDE OK");
    }
}
