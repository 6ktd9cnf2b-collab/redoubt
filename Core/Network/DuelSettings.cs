using System.Collections.Immutable;

namespace Redoubt;

// Stable wire values. Locations follow Practice.Maps (append only).
public enum DuelMode
{
    Headquarters, Trenches, Front, PassAttack, Supply, Withdrawal, Verdun,
    Bridges, FirstContact, Bridgehead, MonsRetreat
}

// The offer contains only choices the host is entitled to make.
public sealed record DuelSettings(int Location,DuelMode Mode,Side Host)
{
    public MatchOptions Options { get; init; }
    internal const int Length=7;
    internal const byte Version=23;
    // Reject peers with a different opening before consent. Verdun and
    // Nimy already use their respective starting formations.
    private byte OfferVersion => Practice.Maps[Location] switch
    {
        { IsVerdun:true } => Version,
        { IsNimy:true } => 24,
        _ => 25
    };
    private static readonly ImmutableArray<DuelMode> headquarters=[DuelMode.Headquarters];
    private static readonly ImmutableArray<DuelMode> sections=[DuelMode.Headquarters,DuelMode.Trenches,DuelMode.Front];
    private static readonly ImmutableArray<DuelMode> winter=[DuelMode.PassAttack,DuelMode.Supply,DuelMode.Withdrawal];
    private static readonly ImmutableArray<DuelMode> nimy=
        [DuelMode.Bridges,DuelMode.FirstContact,DuelMode.Bridgehead,DuelMode.MonsRetreat];

    public static ImmutableArray<DuelMode> Modes(int location)
    {
        if (location<0 || location>=Practice.Maps.Count) return [];
        var site=Practice.Maps[location];
        if (site.IsVerdun) return [DuelMode.Verdun];
        if (site.IsWinter) return winter;
        if (site.IsNimy) return nimy;
        return Practice.Variants(site).Count>1 ? sections : headquarters;
    }

    public static CampaignMission? MissionFor(DuelMode mode) => mode switch
    {
        DuelMode.PassAttack => CampaignMission.Winter.Single(m=>m.Id==Chapter.PassAttack),
        DuelMode.Supply => CampaignMission.Winter.Single(m=>m.Id==Chapter.Supply),
        DuelMode.Withdrawal => CampaignMission.Winter.Single(m=>m.Id==Chapter.Withdrawal),
        DuelMode.FirstContact => CampaignMission.NimyChapters.Single(m=>m.Id==Chapter.FirstContact),
        DuelMode.Bridgehead => CampaignMission.NimyChapters.Single(m=>m.Id==Chapter.Bridgehead),
        DuelMode.MonsRetreat => CampaignMission.NimyChapters.Single(m=>m.Id==Chapter.MonsRetreat),
        _ => null
    };

    public CampaignMission? Mission => MissionFor(Mode);
    public Scenario Map
    {
        get
        {
            Validate();
            var site=Practice.Maps[Location];
            return Mode is DuelMode.Trenches or DuelMode.Front ? Practice.Variants(site)[1] : site;
        }
    }

    internal void Validate()
    {
        if (!Modes(Location).Contains(Mode) || !Enum.IsDefined(Host) || !Options.Valid(false) ||
            Practice.Maps[Location].IsNimy && Options!=default)
            throw new InvalidDataException();
    }

    internal byte[] Encode()
    {
        Validate();
        return [OfferVersion,(byte)Location,(byte)Mode,(byte)Host,(byte)Options.Artillery,(byte)Options.Weather,Options.Flags];
    }

    internal static DuelSettings Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length!=Length) throw new InvalidDataException();
        byte flags=data[6];
        if (flags>7) throw new InvalidDataException();
        var settings=new DuelSettings(data[1],(DuelMode)data[2],(Side)data[3])
        {
            Options=new((Intensity)data[4],(Intensity)data[5],(flags&1)!=0,(flags&2)!=0,(flags&4)!=0)
        };
        settings.Validate();
        if (data[0]!=settings.OfferVersion) throw new InvalidDataException();
        return settings;
    }
}

public sealed partial class Battle
{
    internal static Battle TwoPlayers(DuelSettings settings,int seed)
    {
        var map=settings.Map;
        if (settings.Mode==DuelMode.Bridges) return CreateNimyBattle(seed,computer:false);
        var mission=settings.Mission;
        var rules=BattleRules.Regular with { Computer=false, Score=mission==null };
        var starts=mission is { IsNimy:true } ? mission.NimyStarts() : mission?.WinterStarts() ?? map.Starts;
        var battle=new Battle(map,seed,rules,starts);
        if (map.IsVerdun) battle.DeployVerdun();
        if (settings.Mode==DuelMode.Front) battle.front=new();
        // Both machines simulate the same column. Only the HUD changes sides.
        if (mission!=null) battle.BeginCampaign(mission,Side.Blue,duel:true);
        foreach (var side in Enum.GetValues<Side>()) battle.FormStartingPlatoon(side);
        return battle.Configure(settings.Options);
    }
}
