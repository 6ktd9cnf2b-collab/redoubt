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
                v.Tick,v.Supply,v.Ammunition,v.Control,v.Captures,v.VerdunStatus,v.Outcome,
                v.Own,v.Contacts,v.Platoons,v.Impacts,v.Incoming,v.Explosions,
                v.Training,v.Lines,houses=v.Houses.ToArray(),wrecks=v.Wrecks.ToArray(),
                craters=v.ShellCraters.OrderBy(c=>c.Y).ThenBy(c=>c.X)
            });
            if (Snapshot(x)!=Snapshot(y)) throw new Exception($"Spielstand weicht ab {side} {x.Tick}");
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
            var original=new RecordedBattle(RecordedBattle.Site.Verdun,side,Difficulty.Normal,236);
            var view=original.View;
            var ids=view.Members(3).Select(p=>p.Id).ToArray();
            original.Send(Edit.BeginPlan);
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
            Equal(original,copy);
            byte[] data=original.SaveGame();
            var payload=System.Text.Json.Nodes.JsonNode.Parse(data.AsSpan(32))!;
            payload["Rules"]=2;
            var other=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(payload);
            Invalid([..System.Security.Cryptography.SHA256.HashData(other),..other]);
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
        var again=RecordedBattle.Load(old.SaveGame());
        Equal(old,again);
        old.Send(Edit.Resume);
        again.Send(Edit.Resume);
        for (int i=0;i<5000 && !old.View.Finished;i++) { old.Step(); again.Step(); }
        if (!old.View.Finished) throw new Exception("Testpartie nicht beendet");
        Equal(old,again);
        Console.WriteLine("SPIELSTÄNDE OK");
    }
}
