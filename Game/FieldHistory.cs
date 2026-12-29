using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using Side = Redoubt.Side;

public partial class Main
{
    private readonly Node2D historyLayer=new();
    private bool historyOpen,wasPaused;
    private int momentIndex;
    private IReadOnlyList<FieldMoment> moments=Array.Empty<FieldMoment>();
    private JournalReport? historyReport;
    internal Rect2 HistoryBox => new(Size*.5f-new Vector2(490,297),new(980,594));
    private sealed record Summary(string Outcome,int? Tick,int Lost,int Ready,string? Attack=null,int? Seed=null)
    {
        internal static Summary From(JournalReport report,Side? attacker)
        {
            string? attack=null;
            if (attacker is {} side)
            {
                string capture=report.FirstCaptureB(side) switch
                {
                    (false,_) => "Einnahme B unbekannt",
                    (true,null) => "B nicht eingenommen",
                    (true,int tick) => $"B erstmals nach {Span(tick)}"
                };
                string next=report.NeedsRelief ? $"Wache für {Span(JournalRun.JoinAt)}" : "Zug sofort";
                attack=$"{capture} · {next}";
            }
            return new(report.Won ? "Erfüllt" : report.Withdrawn ? "Rückzug" : "Verfehlt",
                report.Moments.LastOrDefault()?.Tick,report.Lost,report.ReadyCount,attack);
        }

        public override string ToString() =>
            $"{Outcome} · {(Tick is int tick ? Span(tick) : "Zeit unbekannt")} · {Lost} gefallen · {Ready} einsatzbereit"+
            (Attack==null ? "" : " · "+Attack);
    }
    private Summary? lastResult,previousResult;
    private JournalReport? completedReport;
    private FieldLog? completedLog;

    private void RememberResult()
    {
        if (session.Match.Journal is { Report:{} current } run)
        {
            // SaveJournal replaces the older result immediately after this call.
            var previous=run.Defending ? Archive?.Defence : Archive?.Attack;
            Side? attacker=!run.Defending && Location.IsSerre ? Player : null;
            previousResult=previous==null ? null : Summary.From(previous,attacker);
            lastResult=Summary.From(current,attacker);
            completedReport=current;
            return;
        }
        // A switch of side starts a partial history. Never compare it with a
        // complete run. A restored Verdun game has its own saved loss counter.
        if (Player!=InitialSide || view.VerdunStatus==null && session.History.Moments.FirstOrDefault()?.Tick!=0) return;
        previousResult=lastResult;
        string outcome=session.Attempt?.State switch
        {
            AttemptState.Solved => "Gelöst", AttemptState.Failed => "Verfehlt",
            _ => view.Outcome
        };
        lastResult=new(outcome,view.Tick,view.VerdunStatus?.Losses ?? session.History.TroopLosses,
            view.Own.Count(p=>(view.VerdunStatus==null ? p.Kind.GroundTroop() : p.Kind.Captures()) && p.Ready(view.Tick)),
            Seed:CanRepeatBattle ? session.Match.Seed : null);
        completedLog=session.History;
    }

    internal string? HistoryComparison
    {
        get
        {
            if (historyReport!=null ? historyReport!=completedReport : completedLog!=session.History) return null;
            if (previousResult==null) return $"Abschluss   {lastResult}";
            string start=lastResult?.Seed==null ? "" : lastResult.Seed==previousResult.Seed ? " · Gleiche Lage" : " · Neue Lage";
            return $"Jetzt   {lastResult}{start}\nVorher   {previousResult}";
        }
    }

    internal int HistoryIndex => momentIndex;
    private bool KeyMoment(int i) => i==0 || i==moments.Count-1 || moments[i].KeyAfter(moments[i-1]);
    private void Jump(int direction)
    {
        for (int i=momentIndex+direction;i>=0 && i<moments.Count;i+=direction)
            if (KeyMoment(i)) { momentIndex=i; return; }
    }
    internal Rect2 JumpButton(bool next) => new(HistoryBox.Position+new Vector2(next ? 499 : 374,14),new(112,32));

    private void OpenHistory()
    {
        if (Connection!=null) return;
        var report=session.Match.Journal?.Report;
        if (session.History.Moments.Count==0)
            report=Checkpoint ?? Archive?.Defence ?? Archive?.Attack;
        if (report?.Moments.Length>0) moments=report.Moments;
        else moments=session.History.Moments;
        if (moments.Count==0) { Notify("Noch keine Ereignisse aufgezeichnet"); return; }
        historyReport=report;
        wasPaused=session.Match.Paused;
        session.Match.Paused=true;
        StopCamera();
        historyOpen=true;
        momentIndex=moments.Count-1;
        actions.Hide();
        PausePolicy.Root.Hide();
        hud.QueueRedraw();
    }

    private void CloseHistory()
    {
        historyOpen=false;
        session.Match.Paused=wasPaused;
        ShowActions();
    }

    private bool CanRepeatMoment => session.Ended && historyReport==session.Match.Journal?.Report;
    // Serre moves B to the friendly line for the second mission. Always
    // project the archived objective set, even when opened from the other one.
    internal Scenario HistoryMap => !Location.IsSerre || historyReport==null ? Location :
        historyReport==Archive?.Defence ? SerreJournal.Front : SerreJournal.Approach;
    private int FirstMoment => Math.Clamp(momentIndex-4,0,Math.Max(0,moments.Count-9));
    private Rect2 EventRow(int row) => new(HistoryBox.Position+new Vector2(612,84+32*row),new(346,29));
    private Rect2 HistoryButton(int x,int w) => new(HistoryBox.Position+new Vector2(x,544),new(w,32));
    internal Rect2 RepeatMomentButton => HistoryButton(556,237);

    private void HistoryInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed:true } key)
        {
            if (key.Keycode is Key.Escape or Key.F7) { CloseHistory(); return; }
            if (key.Keycode==Key.Pageup) Jump(-1);
            if (key.Keycode==Key.Pagedown) Jump(1);
            if (key.Keycode is Key.Right or Key.Down) momentIndex++;
            if (key.Keycode is Key.Left or Key.Up) momentIndex--;
        }
        if (input is InputEventMouseMotion motion) cursor=motion.Position;
        if (input is InputEventMouseButton { Pressed:true } click)
        {
            cursor=click.Position;
            if (click.ButtonIndex==MouseButton.WheelDown) momentIndex++;
            if (click.ButtonIndex==MouseButton.WheelUp) momentIndex--;
            if (click.ButtonIndex==MouseButton.Left)
            {
                bool Hit(int x,int w) => HistoryButton(x,w).HasPoint(cursor);
                if (JumpButton(false).HasPoint(cursor)) Jump(-1);
                if (JumpButton(true).HasPoint(cursor)) Jump(1);
                if (Hit(812,146)) { CloseHistory(); return; }
                if (Hit(22,112)) momentIndex--;
                if (Hit(143,112)) momentIndex++;
                if (Hit(268,132) && Archive?.Attack is {Moments.Length:>0} first) Display(first);
                if (Hit(409,132) && Archive?.Defence is {Moments.Length:>0} second) Display(second);
                if (RepeatMomentButton.HasPoint(cursor) && CanRepeatMoment)
                {
                    CloseHistory();
                    if (CanRepeatBattle) RequestRepeat();
                    else RequestRestart();
                    return;
                }
                for (int i=0;i<9;i++)
                    if (EventRow(i).HasPoint(cursor)) { momentIndex=FirstMoment+i; break; }
                var bar=new Rect2(HistoryBox.Position+new Vector2(24,369),new(562,24));
                if (bar.HasPoint(cursor))
                    momentIndex=Mathf.RoundToInt((moments.Count-1)*(cursor.X-bar.Position.X)/bar.Size.X);
            }
        }
        momentIndex=Math.Clamp(momentIndex,0,moments.Count-1);
        hud.QueueRedraw();

        void Display(JournalReport report)
        {
            historyReport=report;
            moments=report.Moments;
            momentIndex=moments.Count-1;
        }
    }

    // The full event is visible above the map. Keep complete phrases in
    // the narrow list, including the recipient and action where possible.
    internal string HistoryLabel(string entry)
    {
        const string prefix="Planwechsel · ";
        string label=entry.StartsWith(prefix,StringComparison.Ordinal) ? entry[prefix.Length..] : entry;
        if (interfaceFont.GetStringSize(label,fontSize:12).X<=250) return label;
        while (label.Length>0)
        {
            int cut=label.LastIndexOf(" · ",StringComparison.Ordinal);
            if (cut<0) cut=label.LastIndexOf(' ');
            if (cut<0) break;
            label=label[..cut].TrimEnd();
            if (interfaceFont.GetStringSize(label+" …",fontSize:12).X<=250) return label+" …";
        }
        return "…";
    }

    private string HistoryPosition => $"Eigene Sicht  ·  {Location.Name}  ·  {momentIndex+1}/{moments.Count}";
    private const int HistoryPositionWidth=332;
    private int HistoryPositionSize => FitTextSize(HistoryPosition,HistoryPositionWidth,15);

    private void DrawHistory()
    {
        var box=HistoryBox;
        var a=box.Position;
        var m=moments[momentIndex];
        Fill(new(Vector2.Zero,Size),new Color("10191b"));
        Plate(box);
        Title("Zugbuch   /   Gefechtsverlauf",a.X+22,a.Y+39,26,Brass);
        Chip(JumpButton(false),"‹ Wendepunkt",Brass);
        Chip(JumpButton(true),"Wendepunkt ›",Brass);
        Text(HistoryPosition,a.X+626,a.Y+37,HistoryPositionSize,Ivory,maxWidth:HistoryPositionWidth);
        string heading=$"{Span(m.Tick)}    {m.Event}";
        if (interfaceFont.GetStringSize(heading,fontSize:14).X<=932)
            Text(heading,a.X+22,a.Y+68,FitTextSize(heading,932,16),Ivory,maxWidth:932);
        else
        {
            int cut=heading.LastIndexOf(' ',heading.Length/2);
            string firstLine=heading[..cut], secondLine=heading[(cut+1)..];
            Text(firstLine,a.X+22,a.Y+60,FitTextSize(firstLine,932,14),Ivory,maxWidth:932);
            Text(secondLine,a.X+22,a.Y+77,FitTextSize(secondLine,932,14),Ivory,maxWidth:932);
        }
        var map=new Rect2(a+new Vector2(22,84),new(564,274));
        Fill(map,new Color("203334"));
        Frame(map,Hairline);
        for (int j=1;j<12;j++)
        {
            var top=map.Position+new Vector2(47*j,0);
            Line(top,top+Vector2.Down*map.Size.Y,new Color(Hairline,.4f));
        }
        var terrain=HistoryMap;
        bool detail=Coordinated && (historyReport==null || historyReport!=Archive?.Defence);
        Vector2 At(Cell c) => map.Position+(detail ?
            new Vector2(12+Mathf.Clamp((c.X-17)*14,0,540),12+Mathf.Clamp((c.Y-4)*8,0,250)) :
            new Vector2(12+540f*c.X/terrain.Board.Width,12+250f*c.Y/terrain.Board.Height));
        if (terrain.IsNimy)
            DrawNimyCrossings(new(540f/terrain.Board.Width,250f/terrain.Board.Height),At,m.Bridges);
        // Only public objective coordinates and other data from this one
        // moment. The current view may have a completely different front.
        for (int i=0;i<Math.Min(terrain.Zones.Count,m.Owners.Length);i++)
        {
            var pos=At(terrain.Zones[i].Cell);
            var tint=m.Owners[i]==null ? Muted : m.Owners[i]==Player ? Mine : Enemy;
            var section=terrain.Zones[i].Section;
            for (int j=1;j<section.Length;j++) Line(At(section[j-1]),At(section[j]),new Color(tint,.45f),5);
            canvas.DrawCircle(pos,14,tint,false,2,true);
            if (terrain.IsNimy)
            {
                var label=pos+new Vector2(-25,0);
                canvas.DrawCircle(label,10,new Color("10191b"),true,-1,true);
                Text(Letter(i),label.X,label.Y+5,15,tint,true);
            }
            else Text(Letter(i),pos.X,pos.Y-17,15,tint,true);
        }
        foreach (var p in m.Course) canvas.DrawCircle(At(p),2,Brass);
        foreach (var p in m.Own) canvas.DrawCircle(At(p),3.5f,Mine);
        foreach (var p in m.Contacts) Frame(new(At(p)-Vector2.One*4,Vector2.One*8),Enemy,3);
        Line(a+new Vector2(24,381),a+new Vector2(586,381),Burnish,2);
        for (int i=0;i<moments.Count;i++)
        {
            var mark=a+new Vector2(24+562f*i/Math.Max(1,moments.Count-1),381);
            if (KeyMoment(i)) Line(mark-Vector2.Down*7,mark+Vector2.Down*7,Brass,3);
            else canvas.DrawCircle(mark,2,Muted);
            if (i==momentIndex) canvas.DrawCircle(mark,6,Mine);
        }
        for (int i=0;i<9 && FirstMoment+i<moments.Count;i++)
        {
            var row=EventRow(i);
            bool active=FirstMoment+i==momentIndex;
            var entry=moments[FirstMoment+i];
            if (active || row.HasPoint(cursor)) Fill(row,active ? Active : Hover);
            bool key=KeyMoment(FirstMoment+i);
            if (key) Fill(new(row.Position,new(3,29)),Brass);
            Text(Span(entry.Tick),row.Position.X+9,row.Position.Y+20,13,key ? Brass : Muted);
            string label=HistoryLabel(entry.Event);
            Text(label,row.Position.X+91,row.Position.Y+20,FitTextSize(label,250,14),active ? Mine : Ivory,maxWidth:250);
        }
        Text($"●  Eigene  {m.Own.Length}",a.X+22,a.Y+412,14,Mine);
        Text($"□  Kontakte  {m.Contacts.Length}",a.X+173,a.Y+412,14,Enemy);
        Text("·  Marschweg",a.X+330,a.Y+412,14,Brass);
        Text($"Munition  {m.Ammo}     ·     Nachschub {(m.Blocked ? "unterbrochen" : "frei")}",a.X+612,a.Y+412,14,Muted);
        Line(a+new Vector2(22,429),a+new Vector2(958,429),Hairline);
        if (historyReport is {} report)
        {
            bool first=report==Archive?.Attack || session.Match.Journal is {Defending:false} && report==session.Match.Journal.Report;
            var team=first ? SerreJournal.Roster(report) : report.Units;
            Text(string.Join(" · ",JournalLines(report,first)),
                a.X+22,a.Y+454,14,Ivory,maxWidth:932);
            string relief=first ? NextDuty(report) : $"{report.Result}   ·   {report.Saved} gerettet";
            Text($"{relief}     ·     Ersatz   {Marks(team.Where(p=>p.Replacement && !p.Relief))}",
                a.X+22,a.Y+481,15,Brass,maxWidth:932);
        }
        else Text("Mit Pfeiltasten oder Klick zwischen den aufgezeichneten Beobachtungen wechseln.",
            a.X+22,a.Y+467,15,Muted);
        string summary=HistoryComparison ?? "Goldene Striche markieren Wendepunkte. Mit Bild ↑ und Bild ↓ springst du direkt dorthin.";
        var rows=summary.Split('\n');
        for (int i=0;i<rows.Length;i++)
            Text(rows[i],a.X+22,a.Y+(rows.Length==1 ? 520 : 503+22*i),FitTextSize(rows[i],932,15),Brass,maxWidth:932);
        Chip(HistoryButton(22,112),"‹  Zurück",Ivory);
        Chip(HistoryButton(143,112),"Weiter  ›",Ivory);
        if (Archive?.Attack is {Moments.Length:>0}) Chip(HistoryButton(268,132),"I   Angriff",Brass);
        if (Archive?.Defence is {Moments.Length:>0}) Chip(HistoryButton(409,132),"II   Linie",Brass);
        if (CanRepeatMoment) Chip(RepeatMomentButton,CanRepeatBattle ? "Gleiche Lage" : "Diesen Einsatz wiederholen",Mine);
        Chip(HistoryButton(812,146),"Schließen   F7",Ivory);
    }
}
