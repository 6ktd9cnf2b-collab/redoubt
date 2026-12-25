using System.Collections.Immutable;

namespace Redoubt;

public sealed partial class Battle
{
    // One command for the whole side. Rebuild candidates after each transfer:
    // a recipient can become the largest eligible target for another group.
    public string Consolidate(Side side)
    {
        if (Paused || Finished) return "Partie angehalten";
        var changes=new List<(int Source,int Target,string Order)>();
        while (true)
        {
            var view=Observe(side);
            var pair=FindTransfer(view,out string reason);
            if (pair==null)
            {
                if (changes.Count==0) return "Keine Zusammenlegung · "+reason;
                var destinations=changes.GroupBy(c=>(c.Target,c.Order)).Select(g=>
                    $"{string.Join("+",g.Select(c=>c.Source))} → {g.Key.Target} ({g.Key.Order})");
                string freed=changes.Count==1 ? "1 Platz frei" : $"{changes.Count} Plätze frei";
                string remaining=view.Platoons.Length>1 ? " · "+reason : "";
                return $"{string.Join(" · ",destinations)} · {freed} · 0 Nachschub{remaining}";
            }
            var (source,target,recruits,slots)=pair;
            foreach (var member in recruits)
                pieces[member.Id]=JoinFormation(pieces[member.Id],target);
            var groups=platoons[(int)side];
            groups[target.Number]=target with { Strength=slots };
            // A source with a pending order is never eligible. There is no
            // cancellation or refund, even for an unfilled roster position.
            groups.Remove(source.Number);
            changes.Add((source.Number,target.Number,target.Order?.Label ?? "Sammeln"));
        }
    }

    private sealed record Transfer(Platoon Source,Platoon Target,Piece[] Recruits,ImmutableArray<Kind> Slots);

    private static Transfer? FindTransfer(BattleView view,out string reason)
    {
        var groups=view.Platoons.Select(g=>(Group:g,Units:view.Members(g.Number).ToArray()))
            .OrderBy(x=>x.Units.Length).ThenByDescending(x=>x.Group.Number).ToArray();
        reason=groups.Length<2 ? "Mindestens zwei Züge nötig" : "Zu wenig freie Plätze";
        var pending=view.Training.Values.SelectMany(l=>l.Batches)
            .Where(b=>b.PlatoonNumber!=null).GroupBy(b=>b.PlatoonNumber!.Value)
            .ToDictionary(g=>g.Key,g=>g.Sum(b=>b.Count));
        for (int i=0;i<groups.Length-1;i++)
        {
            var (source,units)=groups[i];
            if (pending.ContainsKey(source.Number))
            {
                reason=$"Zug {source.Number} hat offene Bestellungen";
                continue;
            }
            if (units.Any(p=>!Available(p) || p.Garrisoned || p.Passage!=null ||
                !p.Ready(view.Tick) || p.Underground(view.Tick)))
            {
                reason=$"Zug {source.Number} hat gebundene Trupps";
                continue;
            }
            // Later entries are larger or equally large with a lower number.
            for (int j=groups.Length-1;j>i;j--)
            {
                var (target,members)=groups[j];
                if (members.Length+units.Length+pending.GetValueOrDefault(target.Number)>Platoon.Limit) continue;
                var anchor=members.FirstOrDefault(p=>p.Id==target.Leader && Available(p) &&
                    !p.Garrisoned && !p.Underground(view.Tick));
                if (anchor==null)
                {
                    reason=$"Zug {target.Number} ist gebunden";
                    continue;
                }
                if (!units.All(p=>CanJoin(view,p,anchor)))
                {
                    reason=$"Kein sicherer Weg von Zug {source.Number} zu {target.Number}";
                    continue;
                }
                var slots=WithRecruits(view,target,units);
                // Reassign only unmatched, unreserved vacancies, and only
                // where keeping them would exceed the twelve-slot limit.
                foreach (var vacancy in view.Missing(target))
                {
                    if (slots.Length<=Platoon.Limit) break;
                    int open=vacancy.Count-units.Count(p=>p.Kind==vacancy.Kind);
                    for (int k=0;k<open && slots.Length>Platoon.Limit;k++)
                        slots=slots.Remove(vacancy.Kind);
                }
                return new(source,target,units,slots);
            }
        }
        return null;
    }

    private Piece JoinFormation(Piece unit,Platoon group)
    {
        var member=Attach(unit,group.Number);
        return group.Leader is int id && !member.Cell.Within(pieces[id].Cell,4)
            ? member with { Joining=true } : member;
    }
}

public sealed partial class Session
{
    internal string Consolidate()
    {
        var before=View;
        string report=Match.Consolidate(Player);
        var after=View;
        if (before.Platoons.Length==after.Platoons.Length) return report;
        // A shared waypoint may involve both donor and recipient. Remove
        // only the dissolved identity so the remaining route still runs.
        ReplaceSteps([],before.Platoons.Select(g=>g.Identity).Except(after.Platoons.Select(g=>g.Identity)));
        foreach (var group in Battle.CompletePlatoons(before,Selection))
            if (after.Platoons.Any(g=>g.Identity==group.Identity))
                Selection.UnionWith(after.Members(group.Number).Select(p=>p.Id));
        return report;
    }
}
