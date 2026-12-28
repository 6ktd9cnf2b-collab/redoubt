using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Redoubt;

// A local single-player session with an exclusive input channel. Replaying
// inputs in their original tick and order also reconstructs private AI state,
// seeded random streams, shots in flight and outstanding work. Do not expose
// the mutable Session or allow asynchronous target evaluators on this path.
public sealed class RecordedBattle
{
    public enum Site { Verdun, Beaumont, Pozieres, Serre }
    public enum Edit { Command, Append, BeginPlan, Undo, Apply, Discard, Pause, Resume }
    private sealed record Input(int Tick,Edit Edit,PlayerCommand? Command);
    private sealed record Save(int Format,int Rules,Site Site,Side Side,Difficulty Level,int Seed,
        int Tick,Input[] Inputs,int[] Selection);
    private const int Format=1;
    private const int OpeningRules=12;
    private static int Rules(Site map) => map is Site.Beaumont or Site.Pozieres ? OpeningRules : 9;
    private static int ReplacementRules(Site map) => map==Site.Verdun ? 8 : 9;
    private static int DraftRules(Site map) => map==Site.Verdun ? 7 : 8;
    private static int TrenchRules(Site map) => map==Site.Verdun ? 6 : 7;
    private static int TrafficRules(Site map) => map==Site.Verdun ? 5 : 6;
    private static int OldestRules(Site map) => map==Site.Verdun ? 3 : 4;
    private static readonly JsonSerializerOptions options=new()
    {
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true, MaxDepth=12
    };
    private readonly Site site;
    private readonly int rules;
    private readonly Session session;
    private readonly List<Input> history=[];
    public BattleView View => session.View;
    public bool Paused => session.Match.Paused;
    public bool Planning => session.Planning;
    public IReadOnlyList<int> Selection => session.Selection.ToArray();
    internal BattleView Inspect(Side side) => session.Match.Observe(side);

    public RecordedBattle(Site site,Side player,Difficulty difficulty,int seed)
        : this(site,player,difficulty,seed,Rules(site)) { }

    private RecordedBattle(Site site,Side player,Difficulty difficulty,int seed,int rules)
    {
        if (!Enum.IsDefined(player) || !Enum.IsDefined(difficulty))
            throw new ArgumentOutOfRangeException();
        this.site=site;
        this.rules=rules;
        var map=site switch
        {
            Site.Verdun=>Verdun.Map, Site.Beaumont=>Somme.TrenchMaps[0],
            Site.Pozieres=>Somme.TrenchMaps[1], Site.Serre=>Somme.SerreSections,
            _=>throw new ArgumentOutOfRangeException(nameof(site))
        };
        session=new(()=>new Battle(map,seed)
            {
                LegacyMovement=rules<TrafficRules(site), LegacyTrenches=rules<TrenchRules(site),
                LegacyReplacements=rules<ReplacementRules(site), UseOpenings=rules>=10,
                Openings=rules switch
                {
                    10=>OpeningSet.Original,
                    11=>OpeningSet.Fixed,
                    _=>OpeningSet.Varied
                }
            },player,difficulty)
            { LegacyRoutes=rules==OldestRules(site), LegacyDrafts=rules<DraftRules(site),
              LegacySupplyDrafts=site==Site.Verdun && rules<9 };
    }

    public void Step() => session.Step();
    public void Select(IEnumerable<int> ids) => session.Select(ids,false);

    public string? Send(Edit edit,PlayerCommand? command=null)
    {
        bool needsCommand=edit is Edit.Command or Edit.Append;
        if (session.Ended || !Enum.IsDefined(edit) || needsCommand!=(command!=null) ||
            command!=null && (!DuelFrame.Fits(command) || !session.Match.Accepts(session.Player,command)) ||
            edit==Edit.Append && command?.Action is not (PlayerAction.Target or PlayerAction.Order))
            throw new InvalidDataException("Ungültige Eingabe im Gefechtsverlauf");
        if (command!=null)
        {
            command=command with { Units=command.Units?.ToArray() };
            session.Select(command.Ids,false);
        }
        history.Add(new(session.Match.Tick,edit,command));
        switch (edit)
        {
            case Edit.BeginPlan: session.BeginPlan(); break;
            case Edit.Undo: session.UndoDraft(); break;
            case Edit.Apply: case Edit.Discard: session.FinishPlan(edit==Edit.Apply); break;
            case Edit.Pause: case Edit.Resume:
                if (!session.Planning) session.Match.Paused=edit==Edit.Pause;
                break;
            case Edit.Command: return session.Submit(command!);
            case Edit.Append: return session.Execute(command!,append:true);
        }
        return null;
    }

    public byte[] SaveGame()
    {
        var save=new Save(Format,rules,site,session.Player,session.Difficulty,session.Match.Seed,
            session.Match.Tick,[..history],[..session.Selection]);
        var payload=JsonSerializer.SerializeToUtf8Bytes(save,options);
        return [..SHA256.HashData(payload),..payload];
    }

    public static RecordedBattle Load(ReadOnlySpan<byte> data,CancellationToken cancel=default)
    {
        const int prefix=SHA256.HashSizeInBytes;
        if (data.Length<=prefix || !SHA256.HashData(data[prefix..]).AsSpan().SequenceEqual(data[..prefix]))
            throw new InvalidDataException("Beschädigter Spielstand");
        Save? save;
        try { save=JsonSerializer.Deserialize<Save>(data[prefix..],options); }
        catch (JsonException ex) { throw new InvalidDataException("Ungültiges Speicherformat",ex); }
        if (save==null || save.Format!=Format || save.Rules<OldestRules(save.Site) || save.Rules>Rules(save.Site) ||
            !Enum.IsDefined(save.Site) || !Enum.IsDefined(save.Side) || !Enum.IsDefined(save.Level) ||
            save.Inputs==null || save.Selection==null || save.Tick<0)
            throw new InvalidDataException("Unpassender Spielstand");
        var restored=new RecordedBattle(save.Site,save.Side,save.Level,save.Seed,save.Rules);
        void Until(int tick)
        {
            if (tick<restored.session.Match.Tick || tick>save.Tick)
                throw new InvalidDataException("Ungültige Schrittfolge");
            while (restored.session.Match.Tick<tick)
            {
                cancel.ThrowIfCancellationRequested();
                if (restored.session.Ended || restored.Paused)
                    throw new InvalidDataException("Spielzeit steht still");
                restored.Step();
            }
        }
        foreach (var input in save.Inputs)
        {
            cancel.ThrowIfCancellationRequested();
            if (input==null) throw new InvalidDataException("Fehlende Eingabe");
            Until(input.Tick);
            restored.Send(input.Edit,input.Command);
        }
        Until(save.Tick);
        restored.Select(save.Selection);
        if (!restored.session.Selection.SetEquals(save.Selection))
            throw new InvalidDataException("Ungültige Auswahl");
        return restored;
    }
}
