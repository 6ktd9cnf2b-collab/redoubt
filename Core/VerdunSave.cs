using System.Collections.Immutable;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Redoubt;

public sealed record VerdunCamera(float X,float Z,float Zoom,float Yaw,bool Overhead,bool Free,int Sector,
    bool Tactical=false,bool Slow=false);
public sealed record VerdunSlot(Side Side,Difficulty Level,int Tick,DateTimeOffset Saved,VerdunCamera Camera);

// Only bounded integer draws are used in this scenario. Advance the seeded
// streams without depending on the runtime's private Random representation.
internal sealed class CountedStream(int seed) : Random
{
    private readonly Random source=new(seed);
    internal int Draws { get; private set; }
    public override int Next(int limit) { Draws++; return source.Next(limit); }
    public override int Next(int min,int max) { Draws++; return source.Next(min,max); }
    internal void Seek(int count)
    {
        if (count<Draws || count>100_000_000) throw new InvalidDataException();
        for (;Draws<count;Draws++) source.Next();
    }
}

public sealed partial class Battle
{
    // At most the initial deployments and one insertion and deletion per
    // replacement. Reproduce vacant dictionary slots as well as iteration
    // order, since simultaneous actions can tie on distance.
    private readonly List<int>? allocation;
    private CountedStream[] Streams => [..new[]{incidents,medicalRoll,coverRoll,movingRoll,
        bayonetRoll,ambushRoll,visualRoll,grenadeRoll,lineRoll,scatter}.Cast<CountedStream>()];

    internal sealed record Staff(int Reserves,int Losses,int Due,int Stock,int Ammo,Autonomy Level,
        Platoon[] Groups,bool[] Alt,int[] Closed,int Focus,int Sent,int Switched,int? Dispatch,
        int? Relief,Cell Home,Assessment Memory,int[] Changed,string[] Messages);
    internal sealed record State(int Seed,int Tick,int Next,int Group,int Fire,int Blast,
        Piece[] Units,int[] Slots,int[] Draws,Staff[] Sides,Side?[] Owners,CaptureState[] Captures,
        int Changes,ImmutableArray<ChangeOfControl> Recent,int[] Hits,Cell[] Ruins,Cell[] Breaches,
        Cell[] Craters,KeyValuePair<Cell,int>[] Bunkers,Impact[] Impacts,Explosion[] Explosions,
        Toss[] Throws,Shell[] Shells,Wait[] Queue,ulong Check,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] RuleState? Variants=null);
    internal sealed record Wait(int Id,Cell Next,int Since);
    internal sealed record RuleState(MatchOptions Options,int Rounds,Shell[] External,
        int WeatherDraws,Conditions Weather,Conditions NextWeather,int ChangeAt,
        PostStateData[] Posts,Cell[] Obstacles,KeyValuePair<int,Suppression>[] Pressure,
        KeyValuePair<int,bool>[] Contacts,KeyValuePair<Cell,Wreck>[] Wrecks);
    internal sealed record PostStateData(Cell Cell,int Health,int Guard,int Since);

    private RuleState? SnapshotRules()
    {
        if (Options==default) return null;
        PostStateData SavePost(HousePost post)
        {
            bool held=occupants.TryGetValue(post.Cell,out var seat);
            return new(post.Cell,houses[post.Cell],held ? seat.Id : -1,seat.Since);
        }
        return new(Options,batteryOutside?.Rounds ?? 0,[..external],forecastRoll?.Draws ?? 0,
            conditions,nextConditions,changeAt,[..posts.Select(SavePost)],
            [..obstacles.Keys.OrderBy(c=>c.Y).ThenBy(c=>c.X)],pressure==null ? [] : [..pressure.OrderBy(p=>p.Key)],
            [..medicalContacts.OrderBy(p=>p.Key)],[..wrecks]);
    }

    private void RestoreRules(RuleState data)
    {
        // Configure has already drawn the first round and weather interval.
        // Only advance the independent generators. In-flight shells retain
        // the state of their target when they were scheduled.
        if (data.Rounds<(batteryOutside?.Rounds ?? 0) || data.Rounds>1L+((long)Tick+WarningTicks)/(TicksPerSecond/2) ||
            batteryOutside==null && (data.Rounds!=0 || data.External.Length!=0) ||
            data.WeatherDraws>1+Tick/(20*TicksPerSecond) ||
            (forecastRoll==null ? data.WeatherDraws!=0 || data.ChangeAt!=0 : data.ChangeAt<=Tick) ||
            !Enum.IsDefined(data.Weather) || !Enum.IsDefined(data.NextWeather) ||
            !data.Posts.Select(p=>p.Cell).SequenceEqual(posts.Select(p=>p.Cell)) ||
            data.Obstacles.Any(c=>!obstacles.ContainsKey(c)))
            throw new InvalidDataException();
        if (batteryOutside!=null)
            while (batteryOutside.Rounds<data.Rounds) nextExternal=batteryOutside.Next();
        external.AddRange(data.External);
        forecastRoll?.Seek(data.WeatherDraws);
        conditions=data.Weather;
        nextConditions=data.NextWeather;
        changeAt=data.ChangeAt;
        foreach (var post in data.Posts)
        {
            if (post.Health is <0 or >Buildings.HouseHealth) throw new InvalidDataException();
            houses[post.Cell]=post.Health;
            if (post.Guard>=0) occupants.Add(post.Cell,(post.Guard,post.Since));
        }
        obstacles=obstacles.RemoveRange(obstacles.Keys.Except(data.Obstacles));
        foreach (var (id,value) in data.Pressure) pressure!.Add(id,value);
        foreach (var (id,ignored) in data.Contacts) medicalContacts.Add(id,ignored);
        foreach (var (cell,wreck) in data.Wrecks) wrecks.Add(cell,wreck);
    }

    internal State Snapshot()
    {
        Staff SideState(int i)
        {
            var f=fronts![i];
            return new(replacements[i],fallen[i],due[i],supply[i],ammunition[i],defaults[i],
                [..platoons[i].Values.OrderBy(g=>g.Number)],f.Alternate,[..f.ClosedUntil.Cast<int>()],f.Focus,f.Sent,
                f.Switched,f.Dispatch,f.Relief,f.Home,f.Plan.Last,
                [..f.Report.Sectors.Select(s=>s.Changed)],[..f.Report.Sectors.Select(s=>s.Message)]);
        }
        static Cell[] Ordered(IEnumerable<Cell> cells)=>[..cells.OrderBy(c=>c.Y).ThenBy(c=>c.X)];
        return new(Seed,Tick,nextId,nextPlatoonId,fireGroup,explosionId,[..pieces.Values],[..allocation!],
            [..Streams.Select(s=>s.Draws)],[SideState(0),SideState(1)],control,captures,changes,recent,
            workHits,Ordered(board.RuinedWorks),Ordered(breaches),Ordered(shellCraters),[..bunkerHits],
            [..impacts],[..explosions],[..throws],[..incoming],
            [..queue.Select(p=>new Wait(p.Key,p.Value.Next,p.Value.Since))],Checksum(),SnapshotRules());
    }

    internal void Restore(State state)
    {
        if (state.Sides.Length!=2 || state.Draws.Length!=Streams.Length || state.Owners.Length!=7 ||
            state.Hits.Length!=7 || state.Captures.Length!=7 || state.Units.Length>110 ||
            state.Slots.Length>4000 || state.Units.Any(p=>!Map.Board.Contains(p.Cell) ||
            !Enum.IsDefined(p.Side) || !Map.Allows(p.Side,p.Kind) && !Options.Needs(p.Kind))) throw new InvalidDataException();
        Tick=state.Tick;
        nextId=state.Next;
        nextPlatoonId=state.Group;
        fireGroup=state.Fire;
        explosionId=state.Blast;
        changes=state.Changes;
        recent=state.Recent;
        state.Owners.CopyTo(control,0);
        state.Captures.CopyTo(captures,0);
        state.Hits.CopyTo(workHits,0);
        breaches.UnionWith(state.Breaches);
        var craters=shellCraters=state.Craters.ToImmutableHashSet();
        var map=Map;
        var ruins=state.Ruins.ToImmutableHashSet();
        if (state.Variants is { } variants)
        {
            RestoreRules(variants);
            RefreshBoard(ruins);
        }
        else board=map.Board.Reprice(craters,(a,b)=>map.TravelTicks(a,b,craters),ruins);
        foreach (var hit in state.Bunkers) bunkerHits.Add(hit.Key,hit.Value);
        impacts.AddRange(state.Impacts);
        incoming.AddRange(state.Shells);
        explosions.AddRange(state.Explosions);
        throws.AddRange(state.Throws);
        UpdateHaze();
        foreach (var entry in state.Queue) queue.Add(entry.Id,(entry.Next,entry.Since));
        foreach (var (stream,count) in Streams.Zip(state.Draws)) stream.Seek(count);
        allocation!.Clear();
        allocation.AddRange(state.Slots);
        pieces.Clear();
        foreach (int id in allocation)
        {
            if (id>=0) pieces.Add(id,null!);
            else if (!pieces.Remove(~id)) throw new InvalidDataException();
        }
        if (!pieces.Keys.SequenceEqual(state.Units.Select(p=>p.Id))) throw new InvalidDataException();
        foreach (var p in state.Units)
            pieces[p.Id]=p with {Stats=Map.Info(p.Kind),SightGround=new(Map,board)};
        for (int i=0;i<2;i++)
        {
            var s=state.Sides[i];
            var f=fronts![i];
            replacements[i]=s.Reserves;
            fallen[i]=s.Losses;
            due[i]=s.Due;
            supply[i]=s.Stock;
            ammunition[i]=s.Ammo;
            defaults[i]=s.Level;
            platoons[i].Clear();
            foreach (var g in s.Groups) platoons[i].Add(g.Number,g);
            s.Alt.CopyTo(f.Alternate,0);
            for (int k=0;k<14;k++) f.ClosedUntil[k/2,k%2]=s.Closed[k];
            f.Focus=s.Focus;
            f.Sent=s.Sent;
            f.Switched=s.Switched;
            f.Dispatch=s.Dispatch;
            f.Home=s.Home;
            f.Plan.Last=s.Memory;
            RefreshFront((Side)i);
            // An order may have superseded the relief since the last tick.
            // Rebuilding the roads must not run the next cancellation early.
            f.Relief=s.Relief;
            f.Report=f.Report with { Relief=s.Relief, Sectors=[..f.Report.Sectors.Select((sector,z)=>
                sector with {Changed=s.Changed[z],Message=s.Messages[z]})] };
        }
        if (Checksum()!=state.Check) throw new InvalidDataException();
    }

    internal static void SaveContract(JsonTypeInfo info)
    {
        if (info.Kind!=JsonTypeInfoKind.Object || info.Type.Assembly!=typeof(Battle).Assembly) return;
        // Only state, never derived descriptions, terrain or scene objects.
        foreach (var p in info.Properties.ToArray())
            if (p.Set==null || info.Type==typeof(Piece) && p.Name==nameof(Piece.Stats))
                info.Properties.Remove(p);
        foreach (var p in info.Type.GetProperties(BindingFlags.Instance|BindingFlags.NonPublic))
        {
            if (p.SetMethod?.IsAssembly!=true || p.Name==nameof(Piece.SightGround)) continue;
            var field=info.CreateJsonPropertyInfo(p.PropertyType,p.Name);
            field.Get=p.GetValue;
            field.Set=p.SetValue;
            info.Properties.Add(field);
        }
        if (info.Type!=typeof(Assignment)) return;
        info.PolymorphismOptions=new();
        Type[] orders=[typeof(MarchOrder),typeof(TrenchOrder),typeof(SecuredPosition),typeof(ShelterOrder),
            typeof(RetreatToPost),typeof(AmbushOrder),typeof(AfterAmbush),typeof(GunMove),
            typeof(PlatoonAttack),typeof(PlatoonPause),typeof(FireOrder),typeof(PassageWork)];
        foreach (var type in orders) info.PolymorphismOptions.DerivedTypes.Add(new(type,type.Name));
    }
}

public sealed partial class Session
{
    private const int OriginalVersion=1, VariantVersion=2, PlanVersion=3;
    public const int AutoInterval=15*60*Battle.TicksPerSecond;
    private sealed record FileState(int Version,VerdunSlot Slot,Battle.State World,int[] Selection,
        bool Planning,StepOrder[] Drafts,StepOrder[] Followups,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] FieldMoment[]? History=null);
    private static readonly JsonSerializerOptions fileOptions=new()
    {
        TypeInfoResolver=new DefaultJsonTypeInfoResolver().WithAddedModifier(Battle.SaveContract),
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,RespectRequiredConstructorParameters=true,
        MaxDepth=32
    };

    public byte[] SaveVerdun(VerdunCamera camera,DateTimeOffset now)
    {
        if (Network!=null || !Match.Map.IsVerdun || Ended || Match.Rules!=BattleRules.Regular)
            throw new InvalidOperationException("Nur im Verdun-Einzelspiel verfügbar");
        var slot=new VerdunSlot(Player,Difficulty,Match.Tick,now,camera);
        int version=Match.Options==default ? OriginalVersion : VariantVersion;
        var state=Match.Snapshot();
        if (History.Moments.Count>0 || drafts.Concat(followups).Any(s=>s.Timed!=null) || state.Sides.Any(s=>s.Groups.Any(g=>g.Order?.Course!=null)))
            version=PlanVersion;
        var data=new FileState(version,slot,state,[..Selection],Planning,[..drafts],[..followups],
            History.Moments.Count>0 ? [..History.Moments] : null);
        var bytes=JsonSerializer.SerializeToUtf8Bytes(data,fileOptions);
        return [..SHA256.HashData(bytes),..bytes];
    }

    public static Session LoadVerdun(ReadOnlySpan<byte> bytes,out VerdunSlot slot)
    {
        const int prefix=SHA256.HashSizeInBytes;
        try
        {
            if (bytes.Length<=prefix || bytes.Length>16_777_216 ||
                !SHA256.HashData(bytes[prefix..]).AsSpan().SequenceEqual(bytes[..prefix]))
                throw new InvalidDataException("Spielstand beschädigt");
            using var json=JsonDocument.Parse(bytes[prefix..].ToArray());
            if (json.RootElement.GetProperty("Version").GetInt32() is not (OriginalVersion or VariantVersion or PlanVersion))
                throw new InvalidDataException("Andere Spielstandversion");
            var file=json.Deserialize<FileState>(fileOptions) ?? throw new InvalidDataException();
            slot=file.Slot;
            var camera=slot.Camera;
            if (slot.Tick!=file.World.Tick || slot.Tick<0 || !Enum.IsDefined(slot.Side) ||
                !Enum.IsDefined(slot.Level) || camera.Sector is <0 or >6 ||
                !float.IsFinite(camera.Yaw) || !float.IsFinite(camera.X) || !float.IsFinite(camera.Z) ||
                !(camera.Zoom>0 && camera.Zoom<1000) || file.Drafts.Length+file.Followups.Length>PlanLimit)
                throw new InvalidDataException();
            int seed=file.World.Seed;
            var options=file.World.Variants?.Options ?? default;
            if (file.Version==OriginalVersion && file.World.Variants!=null ||
                file.Version==VariantVersion && options==default || !options.Valid(false))
                throw new InvalidDataException();
            foreach (var group in file.World.Sides.SelectMany(s=>s.Groups))
                if (group.Order?.Course is {} course && (file.Version!=PlanVersion || course.Length<2 ||
                    course[^1]!=group.Order.Goal || course.Any(c=>!Verdun.Map.Board.Contains(c))))
                    throw new InvalidDataException();
            var result=new Session(()=>new Battle(Verdun.Map,seed).Configure(options),slot.Side,slot.Level);
            result.Match.Restore(file.World);
            result.Match.Paused=true;
            result.Planning=file.Planning;
            foreach (var step in file.Drafts.Concat(file.Followups))
                if (step.Timed is {} d && (file.Version!=PlanVersion || d.Rolling || d.Due<slot.Tick ||
                    d.Due-slot.Tick>60*Battle.TicksPerSecond || !Verdun.Map.Board.Contains(d.Goal) ||
                    step.Side!=slot.Side || d.Duration<0 || d.Cost<0 || d.Number is <0 or >Platoon.PerSide ||
                    step.Command.Point!=d.Goal || step.Command.Action!=PlayerAction.Order ||
                    d.Strength<=0 || d.Course.IsDefault || (d.Fire ? d.Course.Length!=0 || step.Command.Ids.Length!=d.Strength :
                    d.Course.Length<2 || d.Course[^1]!=d.Goal || d.Course.Any(c=>!Verdun.Map.Board.Contains(c)))))
                    throw new InvalidDataException();
            if (file.History is {} saved)
            {
                if (file.Version!=PlanVersion || saved.Length>FieldLog.Limit ||
                    saved.Any(m=>m==null || !m.Valid(file.Slot.Tick) || m.Owners.Length!=Verdun.Map.Zones.Count))
                    throw new InvalidDataException();
                result.History.Restore(saved);
            }
            result.drafts.AddRange(file.Drafts);
            result.followups.AddRange(file.Followups);
            if (file.Selection.Any(id=>!result.View.Own.Any(p=>p.Id==id))) throw new InvalidDataException();
            result.Selection.UnionWith(file.Selection);
            return result;
        }
        catch (Exception e) when (e is not InvalidDataException and not OutOfMemoryException)
        {
            throw new InvalidDataException("Spielstand unlesbar",e);
        }
    }
}
