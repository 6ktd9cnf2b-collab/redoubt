using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Redoubt;

// Only the game thread touches Battle. At most one sealed turn can be in
// flight. New input waits in a separate, bounded list for the following turn.
public sealed class Duel
{
    private readonly List<PlayerCommand> pending=[];
    private readonly Session[] actors;
    private readonly Battle battle;
    private PlayerCommand[]? sent;
    private ulong checksum;
    private Task<byte[]>? exchange;
    public Session Session { get; }
    public string? Feedback { get; private set; }

    internal Duel(DuelSettings settings,Side player,int seed)
    {
        battle=Battle.TwoPlayers(settings,seed);
        Session=new(()=>battle,player,Difficulty.Normal) { Network=this };
        actors=[new(()=>battle,Side.Blue,Difficulty.Normal),new(()=>battle,Side.Gold,Difficulty.Normal)];
    }

    internal string? Queue(PlayerCommand input)
    {
        if (battle.Finished || battle.Paused) return "Partie angehalten";
        if (!DuelFrame.Fits(input) || !battle.Accepts(Session.Player,input))
            return "Ungültiger Auftrag oder Auswahl zu groß";
        if (pending.Count>=DuelFrame.MaxCommands || pending.Sum(c=>c.Ids.Length)+input.Ids.Length>DuelFrame.MaxUnits)
            return "Zu viele Befehle in diesem Schritt";
        pending.Add(input with { Units=[..input.Ids] });
        return null;
    }

    internal byte[] Seal()
    {
        if (sent!=null || battle.Finished) throw new InvalidOperationException();
        // Units selected during the preceding exchange may since have fallen.
        sent=[..pending.Where(c=>battle.Owns(Session.Player,c.Ids))];
        pending.Clear();
        checksum=battle.Tick%DuelFrame.Interval==0 ? battle.Checksum() : 0;
        return DuelFrame.Encode(battle.Tick,checksum,sent);
    }

    internal void Complete(byte[] payload)
    {
        if (sent==null) throw new InvalidOperationException();
        var remote=DuelFrame.Decode(payload,battle.Tick,checksum,battle.Map);
        var other=Session.Player.Other();
        // Validate the entire packet before executing even the first command.
        if (remote.Any(c=>!battle.Owns(other,c.Ids))) throw new InvalidDataException();
        // A queue position is meaningful only in the immutable line the player
        // saw. Earlier commands or a graduation during I/O can shift the slots.
        var lines=new Dictionary<int,TrainingLine?>();
        foreach (var command in sent.Concat(remote).Concat(pending))
            if (command.EditedQueue is int id) lines[id]=battle.TrainingAt(id);
        bool Stale(PlayerCommand command) => command.EditedQueue is int id &&
            !ReferenceEquals(lines[id],battle.TrainingAt(id));
        const string changed="Ausbildungsauftrag geändert. Bitte erneut auswählen.";
        Feedback=null;
        foreach (var actor in actors)
        {
            bool local=actor.Player==Session.Player;
            foreach (var input in local ? sent : remote)
            {
                string? result=Stale(input) ? changed : battle.CheckCapacity(actor.Player,input) ?? actor.Execute(input);
                if (local && result!=null) Feedback=result;
            }
        }
        sent=null;
        Session.AdvanceTurn();
        if (pending.RemoveAll(Stale)>0) Feedback=changed;
    }

    // Poll from the main thread, never wait on it for network I/O.
    public bool TryStep(DuelLink link)
    {
        exchange??=link.ExchangeAsync(Seal());
        if (!exchange.IsCompleted) return false;
        var payload=exchange.GetAwaiter().GetResult();
        exchange=null;
        Complete(payload);
        return true;
    }

    public async Task ConfirmResultAsync(DuelLink link)
    {
        if (!battle.Finished) throw new InvalidOperationException();
        byte[] end=new byte[14];
        BinaryPrimitives.WriteUInt16LittleEndian(end,12);
        BinaryPrimitives.WriteInt32LittleEndian(end.AsSpan(2),~battle.Tick);
        BinaryPrimitives.WriteUInt64LittleEndian(end.AsSpan(6),battle.Checksum());
        var other=await link.ExchangeAsync(end).ConfigureAwait(false);
        if (!other.AsSpan().SequenceEqual(end.AsSpan(2))) throw new InvalidDataException();
    }
}

public sealed partial class Battle
{
    internal TrainingLine? TrainingAt(int id) => training.GetValueOrDefault(id);

    // Include reservations, especially the follow-up orders placed when
    // the barracks finish preparation. A stalled queue must stay bounded too.
    internal string? CheckCapacity(Side side,PlayerCommand input)
    {
        if (input.Action==PlayerAction.Line || input.Action==PlayerAction.Build && (Kind)input.Value!=Kind.Biplane)
        {
            int length=input.Action==PlayerAction.Line ? input.Point!.Value.Distance(input.End!.Value)+1 : 1;
            int sites=pieces.Values.Count(p=>p.Side==side && !p.Kind.Mobile())+
                lines[(int)side].Sum(l=>l.Cells.Length-l.Next);
            return sites+length>DuelFrame.MaxUnits ? "Baulimit im Netzwerkspiel erreicht" : null;
        }
        int added=input.Action switch
        {
            PlayerAction.Build => 1,
            PlayerAction.Train => input.Option*(((Kind)input.Value).Artillery() ? Battery.Size((Kind)input.Value) : 1),
            PlayerAction.RefillBattery => Observe(side).Batteries.FirstOrDefault(b=>b.Number==input.Value)?.Missing ?? 0,
            PlayerAction.Recruit => input.RecruitCount,
            PlayerAction.Plan => input.Plan!.Roster.Length,
            PlayerAction.Reinforce => platoons[(int)side].TryGetValue(input.Value,out var group) ?
                Observe(side).Missing(group).Sum(b=>b.Count) : 0,
            _ => 0
        };
        if (added==0) return null;
        long reserved=pieces.Values.Count(p=>p.Side==side && p.Kind.Mobile())+
            training.Where(pair=>pieces[pair.Key].Side==side).Sum(pair=>pair.Value.Reserved);
        if (input.Action==PlayerAction.Plan && input.Value!=0 &&
            training.TryGetValue(input.Ids[0],out var line) && input.Value<=line.Batches.Length)
            reserved-=line.Batches[input.Value-1].Plan?.Roster.Length ?? 0;
        return reserved+added>DuelFrame.MaxUnits ? "Einheitenlimit im Netzwerkspiel erreicht" : null;
    }

    // Diagnostic only. Do not rely on a peer reporting an honest digest.
    // Hash integer simulation data in explicit order, never runtime hash
    // codes, localized strings, rendering positions or native float bytes.
    internal ulong Checksum()
    {
        using var buffer=new MemoryStream();
        using var w=new BinaryWriter(buffer);
        void CellValue(Cell? cell) { w.Write(cell?.X ?? -1); w.Write(cell?.Y ?? -1); }
        w.Write(Seed); w.Write(Tick); w.Write(nextId); w.Write(nextPlatoonId); w.Write(Finished); w.Write((int?)winner ?? -1);
        w.Write(Map.Board.Width); w.Write(Map.Board.Height);
        if (Options!=default)
        {
            w.Write((byte)Options.Artillery); w.Write((byte)Options.Weather); w.Write(Options.Flags);
            w.Write((int)conditions); w.Write(changeAt);
            w.Write((int)nextConditions);
            w.Write(external.Count);
            foreach (var shot in external) { CellValue(shot.From); CellValue(shot.Impact.At); w.Write(shot.Impact.Born); }
            foreach (var post in posts)
            {
                CellValue(post.Cell);
                var state=PostState(post);
                w.Write((int?)state.Side ?? -1); w.Write(state.Progress);
            }
            w.Write(obstacles.Count);
            foreach (var site in obstacles.Keys.OrderBy(c=>c.X).ThenBy(c=>c.Y)) CellValue(site);
        }
        if (Map.IsNimy)
        {
            // Hash the authoritative state, never a side's filtered view of
            // bridge work or the interpolated rotation of the span.
            foreach (var span in crossings)
            {
                w.Write(span.Open); w.Write(span.Destroyed); w.Write((int?)span.Charge ?? -1);
                w.Write(span.ClosedAt ?? -1);
            }
        }
        if (Campaign is { } run && (run.Mission.IsWinter || run.Mission.IsNimy))
        {
            w.Write((int)run.Mission.Id); w.Write(run.Held); w.Write(run.Arrivals); w.Write(run.Lost);
            foreach (int id in run.ConvoyIds.Order()) CellValue(run.Waypoint(id)?.Cell);
        }
        if (fronts!=null)
        {
            foreach (int hits in workHits) w.Write(hits);
            for (int i=0;i<2;i++)
            {
                var line=fronts[i];
                w.Write(replacements[i]); w.Write(fallen[i]); w.Write(due[i]);
                w.Write(line.Focus); w.Write(line.Sent); w.Write(line.Switched);
                w.Write(line.Dispatch ?? -1); w.Write(line.Relief ?? -1); CellValue(line.Home);
                foreach (bool alt in line.Alternate) w.Write(alt);
                foreach (int until in line.ClosedUntil) w.Write(until);
            }
        }
        w.Write(front?.Round ?? 0); w.Write(front?.Elapsed ?? 0);
        for (int i=0;i<control.Length;i++)
        {
            w.Write((int?)control[i] ?? -1); w.Write((int?)captures[i].Claimant ?? -1);
            w.Write(captures[i].Ticks); w.Write(captures[i].Contested);
        }
        foreach (var side in new[]{Side.Blue,Side.Gold})
        {
            int i=(int)side;
            w.Write(supply[i]); w.Write(ammunition[i]); w.Write((int)defaults[i]);
            foreach (int score in points[i]) w.Write(score);
            w.Write(front?.Held(side) ?? 0); w.Write(front?.Wins(side) ?? 0);
            foreach (var group in platoons[i].Values.OrderBy(g=>g.Number))
            {
                w.Write(group.Number); w.Write(group.Identity); w.Write(group.Leader ?? -1);
                w.Write((int)group.Tactic); w.Write((int?)group.Order?.Task ?? -1); CellValue(group.Order?.Goal);
                foreach (var kind in group.Strength) w.Write((byte)kind);
            }
            foreach (var line in lines[i])
            {
                w.Write((int)line.Kind); w.Write(line.Next);
                foreach (var cell in line.Cells) CellValue(cell);
            }
        }
        foreach (var p in pieces.Values.OrderBy(p=>p.Id))
        {
            w.Write(p.Id); w.Write((int)p.Side); w.Write((int)p.Kind); CellValue(p.Cell);
            w.Write(p.Health); w.Write(p.ReadyAt); CellValue(p.Target); w.Write(p.MoveAt); w.Write(p.FireAt);
            if (p.Kind.Artillery())
            {
                w.Write(p.BatteryNumber);
                w.Write(p.Assignment is GunMove { Joining:true });
            }
            if (p.Assignment is FireOrder fire)
            {
                w.Write((int)fire.Mode); w.Write(fire.Group); w.Write(fire.Count); w.Write(fire.Index); w.Write(fire.Scheduled);
                w.Write(fire.Requested.Length);
                foreach (var cell in fire.Requested) CellValue(cell);
            }
            w.Write(p.ArtilleryUntil); w.Write(p.LastAttack); w.Write(p.PassingContact); w.Write(p.HoldingCover); w.Write(p.PlatoonNumber ?? -1); w.Write((int?)p.Assignment?.Kind ?? -1);
            w.Write(p.Assignment?.ReferenceId ?? -1); w.Write(p.Halted); w.Write((int)p.Preference);
            w.Write((int?)p.Override ?? -1); w.Write(p.ManualBayonet); w.Write(p.Garrisoned);
            w.Write((int?)p.Flight?.Phase ?? -1);
            if (p.Mount is { } mount)
            {
                CellValue(mount.Facing); CellValue(mount.TurningTo); w.Write(mount.ReadyAt); w.Write(mount.Fixed);
            }
            if (Options.Sectors) { w.Write(Pressure(p).Level); w.Write(Pressure(p).LastFire); }
            if (p.Assignment is PassageWork work)
            {
                CellValue(work.Site); CellValue(work.Workplace); w.Write(work.Started ?? -1); w.Write(work.WireId ?? -1);
            }
            if (p.Assignment is BridgeWork bridge)
            {
                w.Write(bridge.Index); w.Write((int)bridge.Action); CellValue(bridge.Workplace);
                w.Write(bridge.Crew); w.Write(bridge.Started ?? -1);
            }
            if (Map.IsWinter) { w.Write(p.Fatigue); w.Write(p.Carrier); w.Write(p.Packed); }
        }
        foreach (var (id,line) in training.OrderBy(pair=>pair.Key))
        {
            w.Write(id); w.Write(line.ReadyAt ?? -1); w.Write(line.ActivePlatoon ?? -1);
            foreach (var batch in line.Batches)
            {
                w.Write((int)batch.Kind); w.Write(batch.Count); w.Write(batch.PlatoonNumber ?? -1);
                w.Write(batch.NewSlots);
                if (batch.Kind.Artillery()) w.Write(batch.BatteryNumber);
                w.Write(batch.Plan?.TakeFree ?? false);
                if (batch.Plan!=null) foreach (var kind in batch.Plan.Roster) w.Write((byte)kind);
            }
        }
        foreach (var (cell,hp) in houses.OrderBy(pair=>pair.Key.Y).ThenBy(pair=>pair.Key.X))
        { CellValue(cell); w.Write(hp); }
        foreach (var cell in breaches.OrderBy(c=>c.Y).ThenBy(c=>c.X)) CellValue(cell);
        w.Write(shellCraters.Count);
        foreach (var cell in shellCraters.OrderBy(c=>c.Y).ThenBy(c=>c.X)) CellValue(cell);
        foreach (var shot in incoming) { CellValue(shot.From); CellValue(shot.Impact.At); w.Write(shot.Impact.Born); }
        return BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData(buffer.GetBuffer().AsSpan(0,(int)buffer.Length)));
    }
}
