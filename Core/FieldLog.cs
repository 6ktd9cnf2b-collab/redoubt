using System.Collections.Immutable;

namespace Redoubt;

// A frozen, deliberately small projection. Neither a Battle nor a replay
// cursor is needed to open it. Contacts have no ids or orders.
public sealed record FieldMoment(int Tick,string Event,ImmutableArray<Cell> Own,ImmutableArray<Cell> Contacts,
    ImmutableArray<Cell> Course,ImmutableArray<Side?> Owners,int Ammo,bool Blocked)
{
    // Only the local campaign uses these overlays. Keep the shared
    // field log in Verdun save files and journal reports unchanged.
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<BridgeState> Bridges { get; init; }=[];
    [System.Text.Json.Serialization.JsonIgnore]
    internal int MonsArrivals { get; init; }

    internal static string Capture(int zone) => $"{(char)('A'+zone)} erobert";
    internal static readonly string FirstB=Capture(1)+" (erstmals)";
    internal const string MissedB="B nicht eingenommen";

    public bool KeyAfter(FieldMoment? previous) => previous==null ||
        Event.StartsWith("Planwechsel",StringComparison.Ordinal) || Event.Contains("Ausfall",StringComparison.Ordinal) ||
        !Owners.SequenceEqual(previous.Owners) || Blocked!=previous.Blocked ||
        MonsArrivals!=previous.MonsArrivals || Bridges.Count>0 && !Bridges.SequenceEqual(previous.Bridges) ||
        Own.Length!=previous.Own.Length || Contacts.Length>0 && previous.Contacts.Length==0;

    internal bool Valid(int tick) => Tick>=0 && Tick<=tick && Event is { Length:>0 and <=240 } &&
        Own is { IsDefault:false,Length:<=256 } && Contacts is { IsDefault:false,Length:<=256 } &&
        Course is { IsDefault:false,Length:<=256 } && Owners is { IsDefault:false,Length:<=16 };
}

public sealed class FieldLog
{
    internal const int Limit=128;
    private const int Batch=32;
    internal const int ShortestExtract=Limit-Batch+1;
    private readonly List<FieldMoment> moments=[];
    public int TroopLosses { get; private set; }
    public IReadOnlyList<FieldMoment> Moments => moments;
    internal void Restore(IEnumerable<FieldMoment> saved) => moments.AddRange(saved);

    // Keep the opening, a sample of the older decisions and the recent
    // action. Prefer to thin routine waypoints over changes of ownership.
    internal void Record(BattleView view,string? change=null)
    {
        using var elapsed=SimulationProfile.Current?.Events.Measure();
        var last=moments.LastOrDefault();
        var own=view.Own;
        int now=view.Tick;
        // A plan can be confirmed several times at the same simulation tick.
        int lost=last!=null && now>last.Tick ?
            view.Impacts.Count(i=>i.Loss==view.Side && i.Victim is Kind kind && kind.GroundTroop()) : 0;
        TroopLosses+=lost;
        int contacts=view.Contacts.Count(p=>p.Kind!=Kind.HQ);
        // Avoid initializing the Somme maps during a Verdun simulation step.
        bool attack=view.Map.IsHollow && view.Map==Battle.AttackGround ||
            view.Map.IsJournal && view.Map==SerreJournal.Approach;
        int FirstB() => moments.FindIndex(m=>m.Owners[1]==view.Side);
        if (last==null) change=(change ?? "Aufstellung")+(contacts>0 ? " · Kontakt" : "");
        if (last!=null)
        {
            void Note(string label) => change=change==null ? label : change+" · "+label;
            // The archive keeps at most 240 characters of combined feedback.
            void Lead(string label) => change=change==null ? label : label+" · "+change;
            for (int i=0;i<view.Control.Length;i++)
                if (last.Owners[i]!=view.Control[i])
                {
                    if (attack && i==1 && view.Control[i]==view.Side && FirstB()<0) Lead(FieldMoment.FirstB);
                    else if (view.Control[i]==view.Side) Note(FieldMoment.Capture(i));
                    else Note($"{(char)('A'+i)} "+(view.Control[i]==null ? "neutral" : "verloren"));
                }
            if (last.Blocked!=view.DeliveryBlocked) Note(view.DeliveryBlocked ? "Nachschub unterbrochen" : "Nachschub frei");
            if (contacts>last.Contacts.Length) Note($"Kontakt · {contacts} sichtbar");
            else if (contacts==0 && last.Contacts.Length>0) Note("Sicht verloren");
            for (int i=0;i<view.Bridges.Count;i++)
            {
                var before=last.Bridges[i];
                var nowAt=view.Bridges[i];
                if (before.Open!=nowAt.Open || before.Destroyed!=nowAt.Destroyed) Note($"{Nimy.Name(i)} · {nowAt.Status}");
                else if (before.Prepared!=nowAt.Prepared)
                    Note($"{Nimy.Name(i)} · {(nowAt.Prepared ? "Ladung" : "entschärft")}");
            }
            int evacuated=view.MonsArrivals-last.MonsArrivals;
            if (evacuated>0) Note($"In Mons · {view.MonsArrivals} von 4");
            if (lost>0 || own.Length+(view.Side==Side.Blue ? evacuated : 0)<last.Own.Length) Note("Ausfall");
            if (own.Length>last.Own.Length) Note("Verstärkung");
            if (now>last.Tick && view.FiringGuns().Any()) Note("Feuer");
            if (view.Finished)
            {
                Note(view.Outcome);
                if (attack && view.Control[1]!=view.Side && FirstB()<0) Lead(FieldMoment.MissedB);
            }
            if (change==null)
            {
                if (now-last.Tick<2*Battle.TicksPerSecond) return;
                if (contacts==last.Contacts.Length &&
                    own.Select(p=>p.Cell).SequenceEqual(last.Own)) return;
                change="Weg";
                if (view.Map.IsHollow && view.Map==Battle.AttackGround)
                {
                    int north=view.Contacts.Count(p=>p.Kind.Captures() && p.Cell.Y<14);
                    if (north>0) change+=$" · {north} im Norden";
                    else if (view.Captures[1].Contested) change+=" · B umkämpft";
                    else if (view.Control[1]==view.Side) change+=" · B halten";
                }
            }
        }
        if (moments.Count==Limit)
        {
            // Keep the first view and the last 32 untouched. Classify before
            // removing anything so adjacent events retain their context.
            // In the Serre attack a later recapture must never replace the
            // first capture in the comparison between two attempts.
            int firstB=attack ? FirstB() : -1;
            var drop=Enumerable.Range(1,Limit-Batch-1).Where(i=>i!=firstB).OrderBy(i=>moments[i].KeyAfter(moments[i-1]) ? 2 :
                moments[i].Event.StartsWith("Weg",StringComparison.Ordinal) ? 0 : 1)
                .Take(Batch).OrderDescending().ToArray();
            foreach (int i in drop) moments.RemoveAt(i);
        }
        var route=view.Platoons.SelectMany(g=>g.Order?.Course ?? []).Take(256);
        moments.Add(new(now,change is {Length:>240} ? change[..240] : change!,
            [..own.Take(256).Select(p=>p.Cell)],[..view.Contacts.Where(p=>p.Kind!=Kind.HQ).Take(256).Select(p=>p.Cell)],
            [..route],[..view.Control],view.Ammunition,view.DeliveryBlocked)
            { Bridges=view.Bridges, MonsArrivals=view.MonsArrivals });
    }
}

public sealed partial class Session
{
    public FieldLog History { get; private set; }=new();

    private static string PlanRecipients(BattleView view,StepOrder step)
    {
        var command=step.Command;
        if (command.Action is PlayerAction.Defend or PlayerAction.Relieve) return $"Zug {command.Value}";
        if (command.Action==PlayerAction.CancelRelief)
            return view.FrontReport?.Relief is int id && view.Platoons.FirstOrDefault(g=>g.Identity==id) is {} group
                ? $"Zug {group.Number}" : "Reserve";
        if (command.Action is PlayerAction.Divert or PlayerAction.SupportSector) return "Nachschub";
        if (command.Action==PlayerAction.Retreat) return "Alle Bodentrupps";
        if (command.Action==PlayerAction.CeaseFire && command.Value==0) return "Alle Geschütze";
        var ids=command.Ids.ToHashSet();
        var names=view.Platoons.Where(g=>step.Formations.Contains(g.Identity)).Select(g=>$"Zug {g.Number}").ToList();
        names.AddRange(view.Batteries.Where(b=>b.Guns.Any(p=>ids.Contains(p.Id))).Select(b=>b.Key));
        foreach (var group in view.Own.Where(p=>p.BatteryNumber==0 && ids.Contains(p.Id) &&
            (command.Action!=PlayerAction.CeaseFire || p.Kind.Artillery())).GroupBy(p=>p.Name))
            names.Add(group.Count()==1 ? $"{group.Key} {group.First().Cell}" : $"{group.Count()} × {group.Key}");
        return names.Count switch
        {
            0 => "Empfänger fehlt",
            <=3 => string.Join(" + ",names),
            _ => $"{string.Join(" + ",names.Take(3))} + {names.Count-3} weitere"
        };
    }

    // Keep each order with its own response. The slot for the live message
    // combines several orders and is cleared by the next simulation step.
    private string PlanEntry(BattleView before,StepOrder step,string? result)
    {
        if (step.Timed is {} timed) return DispatchLabel(before,timed)+(timed.Cancelled ? " gestrichen" :
            $" +{(timed.Due-before.Tick)*StepSeconds:0.##} s → {timed.Goal}");
        var c=step.Command;
        string action=c.Action switch
        {
            PlayerAction.Target => step.Intent switch
            {
                TargetAction.Move or TargetAction.Position => "Marsch", TargetAction.Relocate => "Verlegen",
                TargetAction.Attack => "Angriff", TargetAction.Storm => "Grabenangriff",
                TargetAction.Occupy => "Gebäude besetzen", TargetAction.Wait => "Warteplatz",
                TargetAction.Shelter or TargetAction.Entrench => "Deckung", TargetAction.Recall => "Rückflug",
                TargetAction.Treat => "Versorgen", TargetAction.Repair => "Reparatur",
                TargetAction.Barrage => "Trommelfeuer", _ => "Halt"
            },
            PlayerAction.Order when (OrderKind)c.Value==OrderKind.Capture =>
                c.Option==0 ? "Nächste Zone einnehmen" : $"Einnahme {(char)('A'+c.Option-1)}",
            PlayerAction.Order => OrderName(c),
            PlayerAction.Assist => (Kind)c.Value==Kind.Medic ? "Versorgen" : "Reparatur",
            PlayerAction.CeaseFire => "Feuerstopp", PlayerAction.Retreat => "Rückzug",
            PlayerAction.Release => "Freigabe", PlayerAction.Rejoin => "Zum Zug",
            PlayerAction.Posture => "Haltung "+((Posture)c.Value).Label(),
            PlayerAction.Bayonet => c.Value==1 ? "Bajonett aufpflanzen" : "Bajonett automatisch",
            PlayerAction.Bridge => $"{Nimy.Name(c.Option)} · {BridgeWork.Label((BridgeAction)c.Value)}",
            PlayerAction.Defend => "Verteidigen", PlayerAction.OpenPassage => "Durchgang öffnen",
            PlayerAction.AimNest => c.Point==null ? "Feuersektor aufheben" : "Feuersektor",
            PlayerAction.SupportSector => $"Sektor {(char)('A'+c.Value)} unterstützen",
            PlayerAction.Divert => $"Für Sektor {(char)('A'+c.Value)} umleiten",
            PlayerAction.Relieve => $"Ablösung in Sektor {(char)('A'+c.Option)}",
            PlayerAction.CancelRelief => "Ablösung stoppen", _ => "Auftrag"
        };
        string target=c.Point is Cell point ? $" → {point}"+(c.End is Cell end ? $" – {end}" : "") : "";
        string line=$"{PlanRecipients(before,step)} · {action}{target}";
        if (step.Append) return "Folge · "+line;
        if (string.IsNullOrEmpty(result)) return line;
        var ids=step.Recipients(before).ToHashSet();
        if (ids.Count>0 && View.ChangedRecipients(before,ids).Count()==ids.Count) return line;
        return line+" · "+result;
    }

    public string? Opportunity(BattleView v)
    {
        if (v.Side!=Player || Network!=null || Ended || v.Map.Zones.Count<2) return null;
        static int Seconds(int ticks) => (Math.Max(0,ticks)+Battle.TicksPerSecond-1)/Battle.TicksPerSecond;
        if (v.Connection is {Open:false} link)
        {
            if (link.Work!=null) return $"B · Pioniere noch {Seconds(link.Finish-v.Tick)} s schützen, damit der Nachschub durchkommt";
            int left=Seconds(link.Due-v.Tick);
            return $"B · {link.State} · Verbindung "+(left>0 ? $"in {left} s schließen" : "jetzt schließen")+
                (link.Detour ? $" · sonst Umweg, noch {v.DeliverySeconds} s" : " · sonst bleibt Munition aus");
        }
        if (v.FrontReport is {} front && (front.Line.Fighting || v.DeliveryBlocked))
            return $"Sektor {(char)('A'+front.Focus)} · "+(v.DeliveryBlocked ?
                front.Line.Closure(v.Tick)+(RouteSwitched(front.Line) ? " · Umleitung geplant" :
                    front.Line.Alternative ? " · Nachschub umleiten" : " · kein Umweg") :
                $"unter Druck · {v.DeliverySeconds} s bis zur Lieferung halten");
        if (Match.Journal is {Delayed:true} && v.Tick<JournalRun.JoinAt)
            return $"B sichern · in {Seconds(JournalRun.JoinAt-v.Tick)} s trifft der eigene Zug ein";
        if (Match.Campaign is not { Mission.Id:Chapter.Serre } run) return null;
        int remaining=run.Mission.Limit*Battle.TicksPerSecond-v.Tick;
        var deadline=SerreDeadline.ForAttack(v.Side,v.Control[1],v.Captures[1],run.Held);
        if (deadline.Win>remaining) return run.Held>0
            ? "B · Zeit reicht nicht mehr für die volle Haltezeit"
            : "B · Zeit reicht nicht mehr für Einnahme und 30 s Halten";
        if (run.Held>0) return $"B halten · noch {Seconds(CampaignRun.SerreHoldTicks-run.Held)} s · Verlust setzt die Haltezeit zurück";
        double window=(remaining-CampaignRun.SerreHoldTicks+1)/(double)Battle.TicksPerSecond;
        var b=v.Map.Zones[1].Cell;
        if (v.Contacts.Count(p=>p.Kind.Captures() && p.Cell.Y<b.Y-4)>=2)
            return $"Nordflanke unter Druck · B binnen {window:0.##} s nehmen";
        if (v.Captures[1].Contested || v.Contacts.Any(p=>p.Cell.Within(b,5)))
            return $"B umkämpft · Reserve prüfen · noch {window:0.##} s für die Einnahme";
        return null;
    }
}
