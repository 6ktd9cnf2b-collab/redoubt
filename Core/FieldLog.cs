using System.Collections.Immutable;

namespace Redoubt;

// A frozen, deliberately small projection. Neither a Battle nor a replay
// cursor is needed to open it. Contacts have no ids or orders.
public sealed record FieldMoment(int Tick,string Event,ImmutableArray<Cell> Own,ImmutableArray<Cell> Contacts,
    ImmutableArray<Cell> Course,ImmutableArray<Side?> Owners,int Ammo,bool Blocked)
{
    internal bool Valid(int tick) => Tick>=0 && Tick<=tick && Event is { Length:>0 and <=240 } &&
        Own is { IsDefault:false,Length:<=256 } && Contacts is { IsDefault:false,Length:<=256 } &&
        Course is { IsDefault:false,Length:<=256 } && Owners is { IsDefault:false,Length:<=16 };
}

public sealed class FieldLog
{
    internal const int Limit=128;
    private readonly List<FieldMoment> moments=[];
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
        int contacts=view.Contacts.Count(p=>p.Kind!=Kind.HQ);
        if (last==null) change=(change ?? "Aufstellung")+(contacts>0 ? " · Kontakt" : "");
        if (last!=null)
        {
            void Note(string label) => change=change==null ? label : change+" · "+label;
            for (int i=0;i<view.Control.Length;i++)
                if (last.Owners[i]!=view.Control[i])
                    Note($"{(char)('A'+i)} "+(view.Control[i]==null ? "neutral" : view.Control[i]==view.Side ? "erobert" : "verloren"));
            if (last.Blocked!=view.DeliveryBlocked) Note(view.DeliveryBlocked ? "Nachschub unterbrochen" : "Nachschub frei");
            if (contacts>last.Contacts.Length) Note($"Kontakt · {contacts} sichtbar");
            else if (contacts==0 && last.Contacts.Length>0) Note("Sicht verloren");
            if (own.Length<last.Own.Length) Note("Ausfall");
            if (own.Length>last.Own.Length) Note("Verstärkung");
            if (view.FiringGuns().Any()) Note("Feuer");
            if (view.Finished) Note(view.Outcome);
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
            int remove=0;
            for (int i=1;i<Limit-32;i++)
                if ((moments[i].Event.StartsWith("Weg",StringComparison.Ordinal) || i>3 && i%3==0) && remove<32) remove++;
                else moments[i-remove]=moments[i];
            moments.RemoveRange(Limit-32-remove,remove);
        }
        var route=view.Platoons.SelectMany(g=>g.Order?.Course ?? []).Take(256);
        moments.Add(new(now,change is {Length:>240} ? change[..240] : change!,
            [..own.Take(256).Select(p=>p.Cell)],[..view.Contacts.Where(p=>p.Kind!=Kind.HQ).Take(256).Select(p=>p.Cell)],
            [..route],[..view.Control],view.Ammunition,view.DeliveryBlocked));
    }
}

public sealed partial class Session
{
    public FieldLog History { get; private set; }=new();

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
                "Weg blockiert · jetzt Nachschub umleiten" : $"unter Druck · {v.DeliverySeconds} s bis zur Lieferung halten");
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
