namespace Redoubt;

// Only the attempt sees the milestones and the reference trials. Orders are
// evaluated against the two observations immediately before/after acceptance.
public sealed partial class Attempt
{
    private LessonStart Start => Lesson.Start;
    private ExercisePlan Plan => Lesson.Plan!;
    private bool Challenge => Start.Mode==LessonMode.Challenge;
    private int stage;
    public string Status { get; private set; }="";
    public string Failure { get; private set; }="";
    public string Report { get; private set; }="";
    public InputCounts Counts { get; private set; }
    private static string Time(int ticks) => $"{ticks*Session.StepSeconds:0.##} s";
    private void Fail(string reason)
    {
        if (Failure=="") Failure=reason;
    }

    private void PrepareStep(Battle battle)
    {
        if (Start.Id is LessonBook.Passage or LessonBook.Bounds && battle.Tick==0) battle.RecordMarch=ObserveMarch;
        if (Start.Id==LessonBook.Hide && stage==1 && battle.Tick==seenAt+8)
            battle.Order(Start.Side.Other(),[3],OrderKind.Advance,point:Plan.Second);
        if (Start.Id==LessonBook.Aid && Challenge && battle.Tick==5*Battle.TicksPerSecond)
            for (int id=7;id<=10;id++) battle.Dismantle(Start.Side,id);
        if (Start.Id==LessonBook.Route && prediction!=null && battle.Tick==0)
            battle.Order(Start.Side,[2],OrderKind.Advance,point:prediction==0 ? Plan.First : Plan.Second);
    }

    private void ObserveExercise(BattleView view,Battle game)
    {
        switch (Start.Id)
        {
            case LessonBook.Drum:
            case LessonBook.Line: CheckConfirmation(view); break;
            case LessonBook.Hide: ObserveStatus(view,game); break;
            case LessonBook.Mass: Occupation(view); break;
            case LessonBook.Race: Standings(view); break;
            case LessonBook.Route: Arrival(view); break;
            case LessonBook.Leader: ContinueMarch(view); break;
            case LessonBook.Release: Bindings(view); break;
            case LessonBook.Aid: Patients(view); break;
            case LessonBook.Passage:
            case LessonBook.Bounds: MarchPast(view); break;
        }
    }

    internal void Issued(BattleView before,BattleView after,IReadOnlySet<int> ids,OrderKind? kind,
        Cell? point,Cell? end,bool mini,bool attackBuilding=false)
    {
        if (Ended) return;
        Inputs++;
        if (Lesson.Plan==null || before.Side!=Start.Side) return;
        var formation=kind switch
        {
            null when point is Cell at => before.PlanCommand(ids,at,attackBuilding).Group,
            _ when PlatoonOrder.MissionFor(kind)!=null =>
                Battle.SelectedGroundPlatoon(before,before.Own.Where(p=>ids.Contains(p.Id))),
            _ => null
        };
        // Successful reissues replace the immutable record, even when the goal is unchanged.
        bool changed=after.Own.Any(p=>ids.Contains(p.Id) && !before.Own.Any(q=>ReferenceEquals(q,p))) ||
            formation!=null && after.Platoons.Any(g=>g.Number==formation.Number && !ReferenceEquals(g,formation));
        Counts=!changed ? Counts with { Rejected=Counts.Rejected+1 } :
            formation!=null ? Counts with { Platoon=Counts.Platoon+1 } :
            ids.Count>1 ? Counts with { Group=Counts.Group+1 } : Counts with { Single=Counts.Single+1 };
        switch (Start.Id)
        {
            case LessonBook.Drum:
            case LessonBook.Line:
                Confirm(before,after,ids,kind,point,end,mini);
                break;
            case LessonBook.Hide:
                if (ids.Contains(2) && after.Own.FirstOrDefault(p=>p.Id==2) is Piece squad)
                {
                    if (squad.Assignment is AmbushOrder && (squad.Target ?? squad.Cell)!=Plan.First)
                        Fail("Anderer Ort gewählt");
                    if (stage==4 && kind==OrderKind.Stop && squad.Halted) stage=5;
                }
                break;
            case LessonBook.Route:
                if (changed && ids.Contains(2) && after.Own.Single(p=>p.Id==2).Target is Cell next &&
                    next!=before.Own.Single(p=>p.Id==2).Target) changes++;
                break;
            case LessonBook.Release:
                if (!changed && ids.Contains(4)) PreviewCancelled();
                Bindings(after);
                break;
            case LessonBook.Aid:
                if (after.Own.Any(p=>ids.Contains(p.Id) && p.PatientOrder!=null)) direct=true;
                break;
        }
    }

    private int? group, signal, stopped;
    private int accepted, excluded;
    private bool preview, discarded;
    public void PreviewStarted()
    {
        if (Ended) return;
        preview=true;
        if (Start.Id is LessonBook.Line or LessonBook.Drum) Status="Vorschau · noch offen";
    }

    public void PreviewCancelled()
    {
        if (Ended) return;
        if (preview && Start.Id==LessonBook.Line && group!=null) discarded=true;
        if (Start.Id==LessonBook.Release) discarded=true;
        if (Start.Id is LessonBook.Line or LessonBook.Drum)
            Status=group==null ? "Vorschau verworfen" : "Vorschau verworfen · Auftrag bleibt";
        preview=false;
    }

    private void Confirm(BattleView before,BattleView after,IReadOnlySet<int> ids,OrderKind? kind,
        Cell? point,Cell? end,bool mini)
    {
        preview=false;
        if (!ids.Contains(2) || after.Own.FirstOrDefault(p=>p.Id==2) is not Piece unit) return;
        var previous=before.Own.First(p=>p.Id==2).Assignment as FireOrder;
        if (kind==OrderKind.Stop && group!=null && previous?.Group==group && unit.Assignment==null)
        {
            if (Start.Id==LessonBook.Drum) stopped=after.Tick;
            else Fail("Bestätigter Auftrag beendet");
            return;
        }
        if (unit.Assignment is not FireOrder order || order.Group==previous?.Group) return;
        bool line=Start.Id==LessonBook.Line;
        if (order.Mode!=(line ? OrderKind.FireLine : OrderKind.Assault))
        {
            Fail("Anderer Auftragsmodus bestätigt");
            return;
        }
        var cells=line ? Battle.FireLine(Plan.First,Plan.Second!.Value) :
            Battle.TrenchSection(after.Map,after.Side,Plan.First);
        if (line && !(point==Plan.First && end==Plan.Second || point==Plan.Second && end==Plan.First) ||
            !line && (point==null || !cells.Contains(point.Value)) ||
            !order.Section.ToHashSet().SetEquals(cells.Where(c=>Battle.CanBombard(unit,after.Map,c))))
        {
            Fail("Andere Linie bestätigt");
            return;
        }
        if (line && Start.Mode!=LessonMode.Guided && !mini)
        {
            Status="Linie richtig · Minikarte fehlt";
            return;
        }
        group=order.Group;
        stage=1;
        accepted=order.Section.Length;
        excluded=cells.Length-accepted;
        signal=after.Tick+5*Battle.TicksPerSecond;
        stopped=null;
        discarded=false;
    }

    private void CheckConfirmation(BattleView v)
    {
        if (group==null) { Report=Status; return; }
        var order=v.Own.FirstOrDefault(p=>p.Id==2)?.Assignment as FireOrder;
        if (order?.Group!=group && stopped==null) Fail("Bestätigter Auftrag nicht erhalten");
        if (Start.Id==LessonBook.Line)
        {
            Status=$"{accepted} Felder · {excluded} ausgelassen";
            if (discarded && order?.Group==group) stage=2;
            Report=$"1 {Plan.First} · 2 {Plan.Second} · Raster {accepted+excluded} · {Status}"+
                (discarded ? "\nZweite Vorschau verworfen · Auftrag erhalten" : "");
            return;
        }
        stage=v.Tick>=signal ? 2 : 1;
        Status=stage==2 ? "JETZT STOPPEN" : $"Bestätigt · Signal in {Time(signal!.Value-v.Tick)}";
        Report=$"Trommelfeuer · Linie bestätigt · {accepted} Felder";
        if (stopped is int tick)
        {
            int delta=tick-signal!.Value;
            Report+=$"\nStopp {delta*Session.StepSeconds:+0.##;-0.##;0} s zum Signal";
            if (delta<0) Fail("Vor dem Signal beendet");
            else stage=3;
        }
    }

    private int held=-1, lost;
    private HashSet<int>? waiting;
    private void Occupation(BattleView v)
    {
        bool owns=v.Control[1]==v.Side;
        if (stage<2)
        {
            if (!owns && held>=0) { held=-1; lost++; stage=0; }
            if (owns)
            {
                if (held<0) held=v.Tick;
                stage=1;
                if (v.Tick-held>=30*Battle.TicksPerSecond)
                {
                    stage=2;
                    waiting=[];
                }
            }
        }
        if (stage==2)
            foreach (var p in v.Own.Where(p=>p.Id<Lesson.Units.Length && p.Kind.Captures()))
            {
                if (!v.Map.Zones[2].Contains(p.Cell)) waiting!.Add(p.Id);
                else if (waiting!.Contains(p.Id)) stage=3;
            }
        Status=stage>=2 ? "30 s gehalten · Weiter nach C" :
            owns ? $"B seit {Time(v.Tick-held)} · verloren {lost}×" : $"B offen · verloren {lost}×";
        var c=Counts;
        Report=$"B verloren {lost}× · 30 s {(stage>=2 ? "erreicht" : "offen")} · C {(stage==3 ? "erreicht" : "offen")}"+
            $"\nEinzeln {c.Single} · Gruppen {c.Group} · Züge {c.Platoon} · Verwaltung {c.Management} · Ausbildung {c.Training} · Fehlversuche {c.Rejected}";
    }

    private void ContinueMarch(BattleView v)
    {
        if (v.Platoons.FirstOrDefault(g=>g.Number==1) is not Platoon group)
        {
            Fail("Zug aufgelöst");
            return;
        }
        var guard=v.Members(1).FirstOrDefault(p=>p.Id==3);
        if (guard==null)
        {
            Fail("Die Wache fehlt im Zug");
            return;
        }
        bool ordered=group.Order is { Task:Mission.Position } && group.Order.Goal==Plan.First;
        bool following=guard.CanFollowPlatoon && guard.Cell.Within(Plan.First,Platoon.Radius);
        stage=!ordered ? 0 : following && v.Members(1).Any(p=>p.Cell==Plan.First) ? 2 : 1;
        Status=stage==0 ? "Zug zu Punkt 1 schicken" : group.Status(v);
        Report=$"{Status} · Wache {(following ? "beim Zug" : "zurück")} · {Time(v.Tick)}";
    }

    private static bool Moving(Piece p) => p.Directed && p.Target!=null &&
        p.Assignment is null or MarchOrder;
    private void Bindings(BattleView v)
    {
        if (stage==3 || Failure!="") return;
        var p=v.Own.Where(u=>u.Id is >=2 and <=4).OrderBy(u=>u.Id).ToArray();
        if (p.Length!=3) { Fail("Starttrupp fehlt"); return; }
        bool set=p[0].Halted && p[1].Assignment?.Kind==OrderKind.Hold && Moving(p[2]) &&
            (!Challenge || p[2].Assignment is MarchOrder { Second:not null });
        stage=!set ? 0 : v.DefaultAutonomy==Autonomy.Independent ? 2 : 1;
        Status=$"Halt {(p[0].Halted ? 1 : 0)} · Stellung {(p[1].CanRelease ? 1 : 0)} · Marsch {(Moving(p[2]) ? 1 : 0)}";
        if (Challenge && stage==2) Status=p[1].Override!=null ? "Einzelstufe aktiv" :
            !discarded ? "Abbruch fehlt" : "Vorgabe wiederhergestellt";
    }

    internal void Released(BattleView before,BattleView after,IReadOnlySet<int> ids,int count)
    {
        if (Start.Id!=LessonBook.Release || Ended) return;
        Bindings(before);
        Report=$"Erwartet 2 Freigaben · tatsächlich {count} · {Status}";
        foreach (int id in new[]{2,3,4})
        {
            var a=before.Own.FirstOrDefault(p=>p.Id==id);
            var b=after.Own.FirstOrDefault(p=>p.Id==id);
            if (!ids.Contains(id) || a==null || b==null || (id==4
                ? !Moving(a) || a.Target!=b.Target || a.Assignment!=b.Assignment
                : !a.CanRelease || b.CanRelease))
            {
                Fail($"Abweichung in Schritt {after.Tick} bei Trupp {id}");
                return;
            }
        }
        if (stage!=2 || count!=2) Fail($"Aufträge oder F2-Stufe unvollständig · Schritt {after.Tick}");
        else if (Challenge && (!discarded || after.Own.Single(p=>p.Id==3).Override!=null))
            Fail("Abbruch oder Rückkehr zur Vorgabe fehlt");
        else { stage=3; Report+="\nHalt und Stellung freigegeben · Marsch unverändert"; }
    }

    private bool direct;
    private int? firstAid;
    private void Patients(BattleView v)
    {
        var patients=v.Own.Where(p=>p.Id is >=3 and <=5).ToArray();
        if (patients.Length!=3) { Fail("Verwundeter fehlt"); return; }
        var active=v.Own.Where(p=>p.Treating!=null).Select(p=>p.Treating).ToArray();
        if (active.Distinct().Count()!=active.Length) Fail("Patient doppelt zugewiesen");
        if (patients.Any(p=>p.Health>Battle.InitialHealth(Start,p.Id,p.Stats.Health))) firstAid??=v.Tick;
        int done=patients.Count(p=>p.Health==p.Stats.Health);
        if (firstAid!=null && (Start.Mode!=LessonMode.Guided || direct)) stage=1;
        Status=$"Versorgt {done}/3 · zugewiesen {active.Length}";
        Report=$"{Status} · Direktauftrag {(direct ? "ja" : "nein")}"+
            $"\nErste Behandlung {(firstAid is int t ? Time(t) : "offen")} · Abschluss {(done==3 ? Time(v.Tick) : "offen")}";
        if (done==3)
        {
            if (stage==1) stage=2;
            else Fail("Direktauftrag fehlt");
        }
    }
}
