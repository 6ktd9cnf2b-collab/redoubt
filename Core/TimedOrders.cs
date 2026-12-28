using System.Collections.Immutable;

namespace Redoubt;

public enum FireDanger { None, Preview, Planned, Rolling, Incoming }
public readonly record struct FireConflict(int? Platoon,int Line,bool OnRoute);
public readonly record struct FireWarning(FireDanger Stage,FireConflict? Conflict,ImmutableArray<int> Troops);

public sealed record Dispatch(int Due,int Number,int Leader,Cell Goal,ImmutableArray<Cell> Course,
    int Cost,int Duration,bool Rolling,bool Slow,bool Sheltered,int Strength,bool Cancelled=false)
{
    public bool Fire => Number==0;
    public string Name => Rolling ? "Walze" : Fire ? $"Stoß · {Strength} Gesch." : $"Zug {Number}";
    public int Impact => Due+1+Battle.WarningTicks;
}

public sealed partial class Battle
{
    internal int[] ExerciseGuns(Side side) => DrillAttacker==side ? [..battery] : [];
}

public sealed partial class Session
{
    private IEnumerable<StepOrder> Pending => PreviewSteps(View).Where(s=>s.Side==Player && s.Timed!=null);
    public Dispatch[] Agenda => ScheduleFor(View);
    public Dispatch? NextDispatch => followups.Where(s=>s.Side==Player && s.Timed!=null)
        .MinBy(s=>s.Timed!.Due)?.Timed;
    public Dispatch[] ScheduleFor(BattleView view) => [..PreviewSteps(view).Where(s=>s.Side==Player && s.Timed!=null)
        .Select(s=>s.Timed!).OrderBy(d=>d.Due)];

    public string DispatchLabel(BattleView view,Dispatch entry)
    {
        if (!entry.Fire || entry.Rolling || view.Side!=Player) return entry.Name;
        var step=drafts.Concat(followups).FirstOrDefault(s=>s.Side==Player && ReferenceEquals(s.Timed,entry));
        if (step==null) return entry.Name;
        var batteries=view.Batteries.Where(b=>b.Guns.Any(p=>step.Command.Ids.Contains(p.Id))).Select(b=>b.Key).ToArray();
        return batteries.Length switch
        {
            0 => entry.Name,
            <=3 => "Stoß "+string.Join("+",batteries),
            _ => $"Stoß {batteries[0]} + {batteries.Length-1} weitere"
        };
    }

    public string? PlanMarch(Cell goal,bool sheltered,int seconds)
    {
        if (!Planning || seconds is <0 or >60) return "In der Planung 0 bis 60 Sekunden wählen";
        var view=View;
        var groups=Battle.CompletePlatoons(view,Selection);
        if (groups.Length!=1) return "Genau einen vollständigen Zug auswählen";
        var group=groups[0];
        var routes=Battle.Compare(view,group.Number,goal);
        var route=sheltered ? routes?.Sheltered : routes?.Direct;
        if (route==null) return Battle.PointError(view,goal) ?? "Kein solcher Weg frei";
        var members=view.Members(group.Number).ToArray();
        if (members.All(p=>!p.CanStartMission)) return "Alle Trupps gebunden";
        if (!Match.Accepts(Player,new(PlayerAction.Order,(int)OrderKind.Advance,Units:[..members.Select(p=>p.Id)],Point:goal)))
            return "Ungültiges Ziel oder Auswahl";
        var order=new Dispatch(view.Tick+seconds*Battle.TicksPerSecond,group.Number,group.Leader!.Value,goal,
            [route.Start,..route.Legs.Select(l=>l.At)],0,route.Ticks,false,false,sheltered,members.Length);
        return Stage(new(Player,new(PlayerAction.Order,(int)OrderKind.Advance,Point:goal),
            false,false,null,null,[group.Identity]) { Timed=order },Selection.Count-members.Length);
    }

    private int[] GunIds(BattleView view,bool rolling) => rolling ? Match.ExerciseGuns(Player) :
        [..view.Own.Where(p=>Selection.Contains(p.Id) && p.Kind.Artillery()).Select(p=>p.Id)];

    public Dispatch? FirePreview(BattleView view,Cell goal,int seconds,bool rolling,bool slow=false)
    {
        var ids=GunIds(view,rolling);
        if (ids.Length==0 || seconds is <0 or >60 || rolling && seconds==60) return null;
        int due=view.Tick+seconds*Battle.TicksPerSecond;
        var line=new RollingFire(Player,due+1,false,slow);
        var guns=view.Own.Where(p=>ids.Contains(p.Id)).ToArray();
        int cost=rolling ? RollingFire.Cost : guns.Sum(p=>p.Stats.AmmunitionCost);
        int span=rolling ? line.LastShot-line.Start : guns.GroupBy(p=>p.Stats.Cooldown)
            .Select(g=>(g.Count()-1)*g.Key/g.Count()).DefaultIfEmpty().Max();
        return new(due,0,0,rolling ? view.Map.Zones[1].Cell : goal,[],cost,
            span,rolling,slow,false,ids.Length);
    }

    public string? PlanFire(Cell goal,int seconds,bool rolling=false,bool slow=false)
    {
        if (rolling && seconds==60) return "Feuerwalze höchstens 59 Sekunden verzögern";
        var view=View;
        if (!Planning || FirePreview(view,goal,seconds,rolling,slow) is not {} order)
            return "Einsatzbereite Batterie wählen";
        var ids=GunIds(view,rolling);
        int? contact=rolling ? null : view.Contacts.FirstOrDefault(p=>p.Occupies(goal))?.Id;
        return Stage(new(Player,new(PlayerAction.Order,(int)OrderKind.Salvo,Units:ids,Point:order.Goal),
            false,false,null,contact,[]) { Timed=order },rolling ? 0 : Selection.Count-ids.Length);
    }

    // Every edit appends a replacement. Undo and discarding a whole pause
    // also work for already confirmed orders waiting on the clock.
    public string? Edit(Dispatch entry,int seconds,bool cancel=false) => Edit(entry,seconds,cancel,out _);

    public string? Edit(Dispatch entry,int seconds,bool cancel,out Dispatch? replacement)
    {
        replacement=null;
        // Two batteries can have identical times, costs, strengths and targets.
        if (!Planning || Pending.FirstOrDefault(s=>ReferenceEquals(s.Timed,entry)) is not {} step)
            return "Auftrag nicht mehr verfügbar";
        if (!cancel && seconds is <0 or >60) return "0 bis 60 Sekunden wählen";
        var changed=entry with { Due=cancel ? entry.Due : View.Tick+seconds*Battle.TicksPerSecond,Cancelled=cancel };
        var error=Stage(step with { Timed=changed,Append=!cancel },0);
        if (error==null && !cancel) replacement=changed;
        return error;
    }

    private static void ApplyTimed(List<StepOrder> route,BattleView view,StepOrder step)
    {
        // A time edit keeps the existing queue. Replace its one timed entry
        // in place, ahead of any waypoints appended since the original plan.
        if (step.Append)
        {
            int index=route.FindIndex(s=>s.Side==step.Side && s.Timed!=null &&
                s.Formations.SequenceEqual(step.Formations) && s.Command.Ids.SequenceEqual(step.Command.Ids));
            if (index>=0) route[index]=step with { Append=false };
            return;
        }
        TrimSteps(route,view,step.Command.Ids,step.Formations);
        if (!step.Timed!.Cancelled) route.Add(step);
    }

    private string? Stage(StepOrder step,int omitted)
    {
        if (drafts.Count+followups.Count>=PlanLimit) return "Befehlsliste voll";
        var order=step.Timed!;
        if (!order.Cancelled)
        {
            if (Validate(step) is string error) return error;
            if (order.Fire && !View.UnlimitedAmmunition && Pending.Where(s=>!s.Command.Ids.Intersect(step.Command.Ids).Any())
                .Sum(s=>s.Timed!.Cost)+order.Cost>View.Ammunition) return "Zu wenig Munition für den Gesamtplan";
        }
        drafts.Add(step);
        if (omitted>0) return $"{order.Name} vorgemerkt · {omitted} andere Einheiten ohne Auftrag";
        return null;
    }

    private string? Validate(StepOrder step)
    {
        var view=View;
        var order=step.Timed!;
        if (step.Side!=Player || !view.Board.Contains(order.Goal)) return "Ziel ungültig";
        if (order.Fire && !Match.Accepts(Player,step.Command)) return "Batterie verändert oder ausgefallen";
        if (!order.Fire)
        {
            var group=view.Platoons.FirstOrDefault(g=>g.Number==order.Number && step.Formations.Contains(g.Identity));
            if (group==null || group.Leader!=order.Leader) return "Zug oder Spitze ausgefallen";
            var guide=view.Own.Single(p=>p.Id==group.Leader);
            if (guide.Cell!=order.Course[0] || !guide.CanStartMission) return "Spitze verlegt oder gebunden";
            if (Battle.PointError(view,order.Goal) is string error) return error;
            if (!Battle.ClearCourse(view,order.Course)) return "Geplanter Weg blockiert";
            return null;
        }
        if (!view.UnlimitedAmmunition && view.Ammunition<order.Cost) return "Zu wenig Munition";
        if (order.Rolling) return BarrageError(order);
        if (step.Contact is int contact && !view.Contacts.Any(p=>p.Id==contact && p.Occupies(order.Goal)))
            return "Zielkontakt verloren";
        var ids=step.Command.Ids;
        var guns=view.Own.Where(p=>ids.Contains(p.Id)).ToArray();
        if (guns.Length!=order.Strength || !view.CompleteBatteries(ids).SetEquals(ids)) return "Batterie verändert oder ausgefallen";
        if (guns.Any(p=>!p.Commandable(view.Tick) || p.InTransit(view.Tick) || p.FireAt>order.Due+1))
            return "Geschütz verlegt oder lädt noch";
        if (view.FriendlyHouse(order.Goal) || guns.Any(p=>!Battle.CanBombard(p,view.Map,order.Goal)))
            return "Feuerziel belegt oder außer Reichweite";
        return null;
    }

    // Use the time the guide enters each field. Warn for the whole line
    // between its two shots and for the final post after arrival.
    public static bool OwnRisk(BattleView view,Dispatch fire,Dispatch[] orders)
        => Conflicts(view,fire,orders).Any();

    private static IEnumerable<(int Id,FireConflict Detail)> Conflicts(BattleView view,Dispatch fire,Dispatch[] orders)
    {
        if (!fire.Fire || fire.Cancelled) yield break;
        var line=new RollingFire(view.Side,fire.Due+1,false,fire.Slow) { Target=fire.Goal };
        var troops=view.Own.Where(p=>p.Kind.GroundTroop() && !p.Underground(view.Tick)).ToArray();
        for (int i=0;i<(fire.Rolling ? RollingFire.Steps : 1);i++)
        {
            int impact=fire.Impact+i*line.Interval;
            int last=impact+(fire.Rolling ? Kind.Field.Info().Cooldown/2 : fire.Duration);
            ImmutableArray<Cell> area=fire.Rolling ? line.Line(i) : [fire.Goal];
            bool InBlast(Cell c) => area.Any(a=>ArtilleryEffect.InRange(a,c));
            foreach (var present in troops)
                if (InBlast(present.Cell)) yield return (present.Id,new(present.PlatoonNumber,i+1,false));
            foreach (var march in orders.Where(d=>!d.Fire && !d.Cancelled && d.Due<last))
            {
                if (troops.FirstOrDefault(p=>p.Id==march.Leader) is not {} leader) continue;
                int at=march.Due+Math.Max(1,leader.MoveAt-march.Due);
                for (int j=1;j<march.Course.Length && at<=last;j++)
                {
                    int next=at+view.TravelTicks(march.Course[j-1],march.Course[j]);
                    if ((next>impact || j==march.Course.Length-1) && InBlast(march.Course[j]))
                    {
                        yield return (march.Leader,new(march.Number,i+1,true));
                        break;
                    }
                    at=next;
                }
            }
        }
    }

    public string? BarrageError(Dispatch order) =>
        Match.CheckRolling(new(Player,order.Due+1,false,order.Slow) { Target=order.Goal });

    public FireDanger Danger(BattleView view,Dispatch[] orders,Dispatch? preview)
        => Danger(view,orders,preview,out _);

    public FireDanger Danger(BattleView view,Dispatch[] orders,Dispatch? preview,out FireConflict? conflict)
    {
        var warning=FireWarning(view,orders,preview);
        conflict=warning.Conflict;
        return warning.Stage;
    }

    public FireWarning FireWarning(BattleView view,Dispatch[] orders,Dispatch? preview)
    {
        FireWarning? Forecast(Dispatch fire,FireDanger stage)
        {
            var risks=Conflicts(view,fire,orders).DistinctBy(r=>r.Id).ToArray();
            return risks.Length==0 ? null : new(stage,fire.Rolling ? risks[0].Detail : null,[..risks.Select(r=>r.Id)]);
        }
        if (view.Own.Any(view.OwnBlastRisk))
            return new(FireDanger.Incoming,null,[..view.Own.Where(view.OwnBlastRisk).Select(p=>p.Id)]);
        if (Match.ActiveBarrage(view.Side) is {} line && view.Own.Any(p=>line.AtRisk(p,view.Tick)))
            return new(FireDanger.Rolling,null,[..view.Own.Where(p=>line.AtRisk(p,view.Tick)).Select(p=>p.Id)]);
        foreach (var order in orders)
            if (order.Fire && Forecast(order,FireDanger.Planned) is {} planned) return planned;
        if (preview!=null && (!preview.Rolling || BarrageError(preview)==null) &&
            Forecast(preview,FireDanger.Preview) is {} prediction) return prediction;
        return new(FireDanger.None,null,[]);
    }

    private void DispatchNow(StepOrder step)
    {
        var order=step.Timed!;
        if (Validate(step) is string error) { Feedback($"{order.Name} entfällt · {error}"); return; }
        if (order.Rolling)
        {
            Feedback(Match.StartRolling(new(Player,Match.Tick+1,false,order.Slow) { Target=order.Goal }) ?? "Feuerwalze beginnt");
            return;
        }
        if (order.Fire)
        {
            Feedback(Match.Order(Player,step.Command.Ids,OrderKind.Salvo,point:order.Goal));
            return;
        }
        var view=View;
        var group=view.Platoons.Single(g=>g.Number==order.Number);
        int able=view.Members(group.Number).Count(p=>p.CanStartMission);
        string? failure=Match.Follow(view,group,order.Course);
        Feedback(failure ?? $"{order.Name} marschiert"+(able<order.Strength ?
            $" · {able}/{order.Strength} einsatzbereit, Rest gebunden oder ausgefallen" : ""));
    }

    private void Feedback(string? message)
    {
        if (!string.IsNullOrEmpty(message)) PlanFeedback=PlanFeedback==null ? message : PlanFeedback+" · "+message;
    }
}
