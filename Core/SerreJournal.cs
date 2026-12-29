using System.Collections.Immutable;
using System.Text.Json;

namespace Redoubt;

public enum JournalCondition { Healthy, WoundedReady, WoundedOut, Lost }

// A number belongs to a fictional squad, never to a battle's
// transient Piece.Id. Store only completed results. Rebuild the next roster
// from that immutable checkpoint, even on a restart or after loading a save.
public sealed record JournalUnit(int Number,Kind Role,int Health,int Tours=0)
{
    public bool Lost => Health==0;
    public bool Wounded => !Lost && Health*2<Role.Info().Health;
    public bool Available => Health*4>=Role.Info().Health;
    // Report the condition at the end of the tour, before Roster adds recovery.
    public JournalCondition Condition => Lost ? JournalCondition.Lost :
        !Available ? JournalCondition.WoundedOut : Wounded ? JournalCondition.WoundedReady : JournalCondition.Healthy;
    public bool Relief => Number>=20;
    public bool Replacement => Number>8;
    public string Mark => "T"+Number.ToString("00");
}

public sealed record JournalReport(bool Won,bool Withdrawn,ImmutableArray<JournalUnit> Units)
{
    public ImmutableArray<FieldMoment> Moments { get; init; }=[];
    public int Saved => Units.Count(p=>!p.Lost);
    public int Lost => Units.Length-Saved;
    // A completed v1 attack must still reconstruct its original defence roster.
    internal bool LegacyRelief { get; init; }
    public const int MinimumReady=6;
    public int ReadyCount => Units.Count(p=>p.Available);
    public bool NeedsRelief => LegacyRelief || ReadyCount<MinimumReady;
    public string Result => Won ? "Auftrag erfüllt" : Withdrawn ? "Zurückgezogen" : "Auftrag verfehlt";

    // Older reports may have no observations. Distinguish that case from
    // a completed attempt in which B was never held.
    public (bool Known,int? Tick) FirstCaptureB(Side side)
    {
        if (Moments.Length<2 || Moments[0].Tick!=0 || Moments[^1].Tick==0) return default;
        // Earlier versions could drop an entire capture and keep only a
        // recapture. A short log never went through automatic thinning.
        bool possibleExtract=Moments.Length>=FieldLog.ShortestExtract;
        int? first=null;
        int previous=0;
        foreach (var m in Moments)
        {
            if (m.Owners.Length<2 || m.Tick<previous) return default;
            if (first==null && m.Owners[1]==side)
            {
                // Older timelines could drop the capture but retain a later
                // observation of B already held by the attacker.
                if (possibleExtract && !m.Event.Contains(FieldMoment.FirstB,StringComparison.Ordinal) ||
                    m.Tick>previous+1 && !m.Event.Contains(FieldMoment.Capture(1),StringComparison.Ordinal))
                    return default;
                first=m.Tick;
            }
            previous=m.Tick;
        }
        if (first==null && (possibleExtract || Moments.Length==2 && previous>1) &&
            !Moments[^1].Event.Contains(FieldMoment.MissedB,StringComparison.Ordinal)) return default;
        return first==0 || Won && first==null ? default : (true,first);
    }
}

public sealed record SerreJournal(JournalReport? Attack=null,JournalReport? Defence=null)
{
    public static readonly Scenario Approach=Somme.SerreSections.JournalMap(false);
    public static readonly Scenario Front=Somme.SerreSections.JournalMap(true);

    public static ImmutableArray<JournalUnit> Roster(JournalReport? previous)
    {
        JournalUnit Fresh(int number,Kind kind=Kind.Infantry) => new(number,kind,kind.Info().Health);
        if (previous==null) return [..Enumerable.Range(1,8).Select(i=>Fresh(i))];
        var team=previous.Units.Where(p=>p.Available).Select(p=>p with
            { Health=Math.Min(p.Role.Info().Health,p.Health+p.Role.Info().Health/4) }).ToList();
        if (previous.LegacyRelief) team.Insert(0,Fresh(9));
        for (int n=10;team.Count<5;n++) team.Add(Fresh(n));
        if (previous.NeedsRelief) team.AddRange([Fresh(20),Fresh(21),Fresh(22)]);
        return [..team];
    }

    // Only the matching checkpoint can replace its outcome. Replaying I
    // starts a new pair, replaying II never mutates the losses of I.
    public SerreJournal Record(JournalRun run)
    {
        if (run.Report is not { } report) return this;
        if (run.Previous==null) return new(report);
        return run.Previous==Attack ? this with { Defence=report } : this;
    }

    public const int FileLimit=2_097_152;
    public string Encode()
    {
        bool history=Attack?.Moments.Length>0 || Defence?.Moments.Length>0;
        return JsonSerializer.Serialize(new Save(history ? 3 : 2,Pack(Attack),Pack(Defence),Attack?.LegacyRelief==true,
            history ? Attack?.Moments.ToArray() : null,history ? Defence?.Moments.ToArray() : null));
    }
    private sealed record Save(int Version,int[]? Attack,int[]? Defence,bool LegacyRelief=false,
        FieldMoment[]? First=null,FieldMoment[]? Second=null);
    private static int[]? Pack(JournalReport? result) => result==null ? null :
        [result.Won ? 1 : result.Withdrawn ? 2 : 0,..result.Units.Select(p=>p.Health)];

    public static SerreJournal? Decode(string text)
    {
        if (text.Length>FileLimit) return null;
        try
        {
            if (JsonSerializer.Deserialize<Save>(text) is not { Version:1 or 2 or 3 } data) return null;
            bool Valid(FieldMoment[]? frames) => frames==null || frames.Length<=FieldLog.Limit &&
                frames.All(m=>m!=null && m.Valid(300*Battle.TicksPerSecond));
            if (data.Version==3 && (data.Attack==null || data.First==null || !Valid(data.First) ||
                !Valid(data.Second) || data.Second!=null && data.Defence==null)) return null;
            if (data.Attack==null) return data.Defence==null ? new() : null;
            var first=Read(data.Attack,null,data.Version==1);
            if (first==null) return null;
            if (data.Version==1 ? !first.Units[0].Available : data.LegacyRelief)
            {
                if (first.Units[0].Available) return null;
                first=first with { LegacyRelief=true };
            }
            if (data.Version==3) first=first with { Moments=[..data.First!] };
            if (data.Defence==null) return new(first);
            return Read(data.Defence,first,data.Version==1) is { } second ?
                new(first,data.Version==3 && data.Second!=null ? second with { Moments=[..data.Second] } : second) : null;
        }
        catch (JsonException) { return null; }
    }

    private static JournalReport? Read(int[] data,JournalReport? previous,bool legacy)
    {
        var roster=Roster(previous);
        // F01/F09 used a maximum of 85. Preserve the fraction of health
        // and the old threshold for availability in both saved reports.
        if (legacy && data.Length>1)
        {
            if (data[1] is <0 or >85) return null;
            data[1]=Math.Min(roster[0].Health,data[1]*Kind.Infantry.Info().Health/85);
        }
        if (data.Length!=roster.Length+1 || data[0] is <0 or >2 || previous!=null && data[0]==2 ||
            roster.Where((p,i)=>data[i+1]<0 || data[i+1]>p.Health).Any()) return null;
        return Finish(roster,data[0]==1,data[0]==2,i=>data[i+1]);
    }

    internal static JournalReport Finish(ImmutableArray<JournalUnit> roster,bool won,bool withdrawn,Func<int,int> health) =>
        new(won,withdrawn,[..roster.Select((p,i)=>p with { Health=health(i), Tours=p.Tours+1 })]);
}

public sealed class JournalRun(JournalReport? previous)
{
    internal Side Side { get; init; }=Side.Blue;
    public JournalReport? Previous { get; }=previous;
    public ImmutableArray<JournalUnit> Team { get; }=SerreJournal.Roster(previous);
    public bool Defending => Previous!=null;
    public bool Delayed => Previous?.NeedsRelief==true;
    public const int JoinAt=12*Battle.TicksPerSecond;
    public const int HoldTicks=30*Battle.TicksPerSecond;
    public int Held { get; internal set; }
    public int Limit => Defending ? 80 : 90;
    public JournalReport? Report { get; internal set; }
    internal Dictionary<int,int> Ids { get; }=[];
    public JournalUnit? Member(int id) => Team.FirstOrDefault(p=>Ids.TryGetValue(p.Number,out int local) && local==id);
}

public sealed partial class Battle
{
    public JournalRun? Journal { get; private init; }

    public static Battle JournalBattle(JournalReport? previous=null,Scenario? terrain=null,Side player=Side.Blue)
    {
        var map=terrain ?? (previous==null ? SerreJournal.Approach : SerreJournal.Front);
        var b=map.Zones[1].Cell;
        var run=new JournalRun(previous) { Side=player };
        var game=new Battle(map,1916,new BattleRules(false,false,false,false),map.Starts.Where(p=>p.Kind==Kind.HQ))
            { Journal=run };
        game.SetAutonomy(player.Other(),Autonomy.Manual);
        if (!run.Defending)
        {
            game.SendJournalTeam(run,new(b.X-16,b.Y));
            foreach (int i in new[]{1,3,5}) game.Add(player.Other(),Kind.Infantry,map.Zones[1].Section[i],0);
        }
        else
        {
            if (run.Delayed)
            {
                foreach (var guard in run.Team.Where(p=>p.Relief))
                    game.SendJournalUnit(run,guard,map.Zones[1].Section[1+2*(guard.Number-20)]);
                game.FormStartingPlatoon(player);
            }
            else game.SendJournalTeam(run,map.IsSerre ? new(16,19) : b);
            game.JournalWave(0,3);
        }
        game.UpdateControl();
        return game;
    }

    private void SendJournalUnit(JournalRun run,JournalUnit entry,Cell at)
    {
        run.Ids.Add(entry.Number,nextId);
        Add(run.Side,entry.Role,at,Tick,entry.Health);
    }

    private void SendJournalTeam(JournalRun run,Cell start)
    {
        int first=nextId;
        var occupied=pieces.Values.OccupiedCells();
        using var sites=Nearby(start,6).Where(p=>board.Open(p) && !occupied.Contains(p))
            .OrderBy(p=>run.Defending && !Map.IsSerre && !run.Delayed && !Map.Zones[1].Contains(p))
            .ThenBy(p=>p.Distance(start)).ThenBy(p=>p.Y).ThenBy(p=>p.X).GetEnumerator();
        foreach (var item in run.Team.Where(p=>!p.Relief))
        {
            if (!sites.MoveNext()) throw new InvalidOperationException("Aufstellung am Graben");
            SendJournalUnit(run,item,sites.Current);
        }
        if (Enlist(run.Side,Enumerable.Range(first,nextId-first)) is string error)
            throw new InvalidOperationException(error);
    }

    private void JournalWave(int offset,int count)
    {
        var b=Map.Zones[1].Cell;
        var origin=new Cell((Map.IsSerre ? 30 : b.X+17)+offset,b.Y);
        int first=nextId;
        var occupied=pieces.Values.OccupiedCells();
        foreach (var cell in Nearby(origin,5).Where(c=>board.Open(c) && !occupied.Contains(c))
            .OrderBy(c=>c.Distance(origin)).Take(count))
            Add(Journal!.Side.Other(),Kind.Infantry,cell,Tick);
        Order(Journal!.Side.Other(),Enumerable.Range(first,nextId-first),OrderKind.Capture,1);
    }

    private void UpdateJournal(JournalRun run)
    {
        if (Watch!=null)
        {
            run.Held=Campaign!.Held;
            if (Finished) run.Report=SerreJournal.Finish(run.Team,winner==run.Side,false,
                i=>pieces.GetValueOrDefault(run.Ids[run.Team[i].Number])?.Health ?? 0);
            return;
        }
        if (run.Delayed && Tick==JournalRun.JoinAt)
        {
            var b=Map.Zones[1].Cell;
            SendJournalTeam(run,Map.IsSerre ? new(12,19) : new(b.X-5,b.Y));
        }
        if (run.Defending && Tick==20*TicksPerSecond) JournalWave(-1,3);
        // The journal follows its named team, including any late relief.
        var live=run.Ids.Values.Where(pieces.ContainsKey).Select(id=>pieces[id]).ToArray();
        bool retired=!run.Defending && live.Length>0 && live.All(p=>p.Automatic?.AfterRetreat==true);
        bool onPost=control[1]==run.Side && live.Any(p=>p.Kind.Captures() && !p.Underground(Tick) && Map.Zones[1].Contains(p.Cell));
        run.Held=onPost ? run.Held+1 : 0;
        bool success=run.Defending ? run.Held>=JournalRun.HoldTicks : control[1]==run.Side;
        bool gone=live.Length==0 && (!run.Delayed || Tick>=JournalRun.JoinAt);
        if (!success && !retired && !gone && Tick<run.Limit*TicksPerSecond) return;
        Finished=true;
        winner=success ? run.Side : run.Side.Other();
        run.Report=SerreJournal.Finish(run.Team,success,!success && retired,
            i=>pieces.GetValueOrDefault(run.Ids[run.Team[i].Number])?.Health ?? 0);
    }
}
