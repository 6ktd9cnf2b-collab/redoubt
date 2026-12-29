namespace Redoubt;

public sealed partial record CampaignMission
{
    public static IReadOnlyList<CampaignMission> NimyChapters => Mons.List;
    private static Zone MonsRoad => Mons.Road;

    private static class Mons
    {
        internal static readonly IReadOnlyList<CampaignMission> List =
        [
            new(Chapter.FirstContact,Nimy.Map,"Halte zwei Brückenköpfe 12 s am Stück.",120,60,"Am Ende die Bahnbrücke B halten"),
            new(Chapter.Bridgehead,Nimy.Map,"Unterbrich den deutschen Nachschub nach D.",180,80,"Am Ende zwei Brückenköpfe halten"),
            new(Chapter.MonsRetreat,Nimy.Map,"Rette drei von vier R nach Mons. Sichere D.",150,40,"Alle vier Rückzügler am Leben halten")
        ];
        internal static readonly Zone Road=new(Nimy.Exit)
        {
            Section=[.. from x in Enumerable.Range(Nimy.Exit.X-1,3)
                        from y in Enumerable.Range(Nimy.Exit.Y-1,3) select new Cell(x,y)]
        };
    }

    internal static readonly Cell[] RearColumn=[new(12,27),new(14,28),new(35,27),new(36,28)];

    // Distinct start lines make each crossing useful in a different phase.
    // The waves are game-scale groups, not battalion headcounts.
    internal IEnumerable<Deployment> NimyStarts()
    {
        foreach (var hq in Map.Starts.Where(p=>p.Kind==Kind.HQ)) yield return hq;
        Cell[] blue=Id switch
        {
            Chapter.FirstContact=>[new(16,36),new(16,35),new(36,35),new(39,35),new(53,34),new(54,34),new(38,35)],
            Chapter.Bridgehead=>[new(11,26),new(38,26),new(59,29),new(61,29),new(53,34),new(58,35),new(62,35),new(59,34),new(38,28)],
            Chapter.MonsRetreat=>[..RearColumn,new(40,27),new(45,34),new(54,35),new(59,33),new(61,34),new(62,35),new(58,35)],
            _=>throw new InvalidOperationException()
        };
        Cell[] gold=Id switch
        {
            Chapter.FirstContact=>[new(12,15),new(11,15),new(37,14),new(38,14),new(36,15),new(59,16),new(61,15)],
            Chapter.Bridgehead=>[new(11,15),new(12,16),new(13,15),new(36,15),new(37,14),new(38,15),
                new(58,16),new(59,16),new(60,15),new(61,15),new(60,14)],
            Chapter.MonsRetreat=>[new(12,17),new(13,17),new(36,16),new(37,17),new(38,16),
                new(59,17),new(60,18),new(61,18),new(62,17),new(60,16)],
            _=>throw new InvalidOperationException()
        };
        foreach (var at in blue) yield return new(Side.Blue,at,Kind.Infantry);
        foreach (var at in gold) yield return new(Side.Gold,at,Kind.Infantry);
        yield return new(Side.Blue,Id==Chapter.FirstContact ? new(52,35) : new(39,25),Kind.Pioneer);
        yield return new(Side.Gold,new(60,17),Kind.Pioneer);
        if (Id==Chapter.FirstContact) yield break;
        yield return new(Side.Blue,new(58,26),Kind.Pioneer);
        yield return new(Side.Gold,new(37,16),Kind.Pioneer);
        yield return new(Side.Blue,new(34,26),Kind.Nest);
        yield return new(Side.Blue,new(41,26),Kind.Nest);
    }
}

public sealed partial class Battle
{
    private void PrepareNimy(Chapter? chapter)
    {
        // Number platoons west to east on both banks. Keep engineers free
        // for independent work, including while their infantry is moving.
        var lanes=Enumerable.Range(0,crossings.Length);
        foreach (var side in Enum.GetValues<Side>())
        {
            var infantry=pieces.Values.Where(p=>p.Side==side && p.Kind==Kind.Infantry)
                .ToLookup(p=>lanes.MinBy(i=>Math.Abs(p.Cell.X-Nimy.Axis(i))),p=>p.Id);
            foreach (int lane in lanes)
                if (Enlist(side,infantry[lane]) is string error)
                    throw new InvalidOperationException(error);
        }
        if (chapter is null or Chapter.FirstContact) return;
        initialMist=chapter==Chapter.Bridgehead ? .5f : 0;
        AdjustMist();
        Array.Fill(control,Side.Blue);
        if (chapter==Chapter.MonsRetreat) OpenRoadBridge();
    }
}

public sealed partial class CampaignRun
{
    private Side? leading;
    private bool lostCrossroads;
    public int OpenLinks { get; private set; }

    public string NimyStatus(Side observer) => Mission.Id switch
    {
        Chapter.FirstContact=>leading==null ? "A / B / C   ·   Keine Mehrheit" :
            $"{(leading==observer ? "Du" : "Gegner")}   ·   Mehrheit {Held*Session.StepSeconds:0.##} / 12 s",
        Chapter.Bridgehead=>$"Deutsche Wege {OpenLinks}   ·   D {Held*Session.StepSeconds:0.##} / 20 s",
        _=>$"In Mons {Arrivals} von 4   ·   Ausfälle {Lost}"
    };

    private void RegisterNimy(IEnumerable<Piece> units)
    {
        NextHint=Mission.Tip(Player);
        if (Mission.Id!=Chapter.MonsRetreat) return;
        foreach (var p in units.Where(p=>p.Side==Side.Blue && p.Kind==Kind.Infantry))
        {
            if (CampaignMission.RearColumn.Contains(p.Cell)) convoy.Add(p.Id);
            else guards.Add(p.Id);
        }
        Waiting=convoy.Count;
    }

    // Neutral ground and the first tick of a takeover both break the link.
    // Keeping one of two bridges open is sufficient, even when changing routes.
    internal static bool Secured(Side?[] owners,CaptureState[] captures,int index,Side side) =>
        owners[index]==side && captures[index] is { Claimant:null,Contested:false };

    internal bool EvaluateNimy(int tick,Side?[] control,CaptureState[] captures,
        IReadOnlyList<BridgeState> bridges,IEnumerable<Piece> units)
    {
        if (DecisionTick!=null) return true;
        bool timeout=tick>=Mission.Limit*Battle.TicksPerSecond;
        bool blue=Player==Side.Blue;
        bool fast=tick<=Mission.Fast*Battle.TicksPerSecond;
        int british=0,german=0;
        OpenLinks=0;
        for (int i=0;i<3;i++)
        {
            if (Secured(control,captures,i,Side.Blue)) british++;
            if (!Secured(control,captures,i,Side.Gold)) continue;
            german++;
            if (bridges[i].Open) OpenLinks++;
        }
        string reason;
        switch (Mission.Id)
        {
            case Chapter.FirstContact:
                Side? majority=british>=2 ? Side.Blue : german>=2 ? Side.Gold : null;
                Held=majority==null ? 0 : leading==majority ? Held+1 : 1;
                leading=majority;
                if (Held<12*Battle.TicksPerSecond && !timeout) return false;
                Winner=majority ?? (german>british ? Side.Gold : Side.Blue);
                reason=Held>=12*Battle.TicksPerSecond ? "Zwei Brückenköpfe 12 s gesichert" :
                    german==british ? "Gleichstand am Kanal. Großbritannien hält die Linie." : "Mehr Brückenköpfe bei Fristende";
                Fast=fast;
                Bonus=Secured(control,captures,blue ? 1 : 2,Player);
                break;
            case Chapter.Bridgehead:
                lostCrossroads|=control[3]==Side.Gold;
                bool connected=OpenLinks>0 && Secured(control,captures,3,Side.Gold);
                Held=connected ? Held+1 : 0;
                bool breach=Held>=20*Battle.TicksPerSecond;
                if (!breach && !timeout && units.Any(p=>p.Side==Side.Gold && p.Kind.Captures())) return false;
                Winner=breach ? Side.Gold : Side.Blue;
                reason=breach ? "Kreuzung D mit Verbindung zum Nordufer gehalten" :
                    timeout ? "Der deutsche Durchbruch blieb aus" : "Keine deutschen Bodentrupps mehr";
                Fast=blue ? !lostCrossroads : fast;
                Bonus=blue ? british>=2 : OpenLinks>=2;
                break;
            case Chapter.MonsRetreat:
                AdvanceColumn(units);
                bool cut=control[3]==Side.Gold;
                bool saved=!cut && Arrivals>=3;
                if (!saved && !cut && Lost<2 && !timeout) return false;
                Winner=saved ? Side.Blue : Side.Gold;
                reason=cut ? "Kreuzung D abgeschnitten" : saved ? $"{Arrivals} Trupps in Mons" :
                    Lost>=2 ? "Zwei Rückzügler ausgefallen" : "Rückzugsfrist abgelaufen";
                Fast=fast;
                Bonus=blue ? Lost==0 : Arrivals<=1;
                break;
            default: throw new InvalidOperationException();
        }
        DecisionTick=tick;
        Result=$"{tick*Session.StepSeconds:0.##} s   ·   {reason}";
        Stars=!Duel && Player==Winner ? 1+(Fast ? 1 : 0)+(Bonus ? 1 : 0) : 0;
        return true;
    }
}
