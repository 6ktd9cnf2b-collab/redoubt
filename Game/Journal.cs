using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Side = Redoubt.Side;

public partial class Lobby
{
    private int journalSite=Practice.Maps.ToList().IndexOf(Somme.Serre);
    private FieldExercises JournalExercises => FieldExercises.For(Practice.Maps[journalSite]);
    private SerreJournal journal=new();
    private readonly string journalTestFile=$"user://zugbuch-test-{Guid.NewGuid():N}.json";
    private Side? attackSide;
    private string JournalKey => attackSide is {} army ? $"serre-angriff-{army}" : JournalExercises.Key;
    private string JournalPath => ProjectSettings.GlobalizePath(sounds.IsTest ?
        journalTestFile+"."+JournalKey : $"user://{JournalKey}-zugbuch.json");

    private void OpenAttackJournal()
    {
        if (attackSide==side) return;
        journalSite=Practice.Maps.ToList().IndexOf(Somme.Serre);
        attackSide=side;
        journalLoaded=false;
        ReadJournal();
    }
    private bool journalLoaded, journalReadError;

    private void ReadJournal()
    {
        journal=new();
        journalReadError=false;
        try
        {
            if (!File.Exists(JournalPath)) return;
            if (new FileInfo(JournalPath).Length<=SerreJournal.FileLimit && SerreJournal.Decode(File.ReadAllText(JournalPath)) is { } saved)
                journal=saved;
            else journalReadError=true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { journalReadError=true; }
    }

    private string SaveJournal(JournalRun run)
    {
        journal=journal.Record(run);
        if (journalReadError) return "Alter Stand unlesbar · Nur für diese Sitzung";
        try
        {
            string path=JournalPath;
            File.WriteAllText(path+".tmp",journal.Encode());
            File.Move(path+".tmp",path,true);
            return "Zugbuch gespeichert";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Nur für diese Sitzung gespeichert";
        }
    }

    private MenuPage JournalSites()
    {
        void Open(int index)
        {
            // The journal path uses the exercise catalogue. Leave it unloaded
            // for ordinary starts, especially duels and network checks.
            if (!journalLoaded || index!=journalSite)
            {
                attackSide=null;
                journalSite=index;
                ReadJournal();
                journalLoaded=true;
            }
            ShowPage(Page.Journal);
        }
        var sites=FieldExercises.All.Select((entry,i)=>new MenuItem(entry.Site.Name,()=>Open(i),entry.Site.Date,
            Photo:previews[i],Caption:entry.Site.AlliedUnit)).ToArray();
        return new(TitleScreen.Motif.Meldeblock,sites,[BackItem,HomeItem],"Zugbuch","Eigener Spielstand je Schauplatz");
    }

    private MenuPage JournalList()
    {
        var map=JournalExercises.Attack;
        var attack=journal.Attack;
        string Record(JournalReport r) => $"{r.Result} · {r.ReadyCount} bereit · {r.Lost} gefallen";
        return new(TitleScreen.Motif.Meldeblock,[
            new("1. Am Hang",()=>Launch(null,journalMode:true),
                attack==null ? $"Angriff · {map.AlliedUnit}" : Record(attack),
                Photo:previews[journalSite],Caption:map.IsSerre ? "1. Juli 1916 · 7.30 Uhr" : map.Date,
                Tip:"Ein neuer Abschluss ersetzt beide Berichte. Abbrechen erhält den alten Stand."),
            new("2. Die eigene Linie",attack==null ? null : ()=>Launch(null,journalMode:true,checkpoint:attack),
                journal.Defence is { } second ? Record(second) : attack==null ? "Nach dem ersten Einsatz" :
                    attack.NeedsRelief ? "Ablösung · Eigener Zug nach 12 s" : "Reserve sofort verfügbar",
                Photo:previews[journalSite],Caption:map.IsSerre ? "1. Juli 1916 · Später am Tag" : map.Date,
                Tip:attack==null ? "" : string.Join("\n",Main.JournalLines(attack,true).Append(Main.NextDuty(attack)))),
            RulesItem(StandardRules)
        ],[BackItem,HomeItem],$"Zugbuch · {map.Name}",journalReadError ? "Lesefehler · Nur für diese Sitzung" : "Eine fiktive Zuggeschichte");
    }
}

public partial class Main
{
    internal SerreJournal? Archive { get; set; }
    internal JournalReport? Checkpoint { get; init; }
    internal Func<JournalRun,string>? FinishJournal;
    private static string Marks(IEnumerable<JournalUnit> members)
    {
        var marks=string.Join("  ",members.Select(p=>p.Mark));
        return marks.Length==0 ? "–" : marks;
    }

    internal static string[] JournalLines(JournalReport report,bool first)
    {
        string Group(JournalCondition condition,string label)
        {
            var members=report.Units.Where(p=>p.Condition==condition).ToArray();
            return members.Length==0 ? $"{label} (0)" : $"{label} ({members.Length})   {Marks(members)}";
        }
        return [
            Group(JournalCondition.Healthy,"Gesund"),
            Group(JournalCondition.WoundedReady,first ? "Verwundet zurück" : "Verwundet, einsatzbereit"),
            Group(JournalCondition.WoundedOut,first ? "Verwundet, kein Einsatz" : "Schwer verwundet"),
            Group(JournalCondition.Lost,"Gefallen")
        ];
    }

    internal static string NextDuty(JournalReport report)
    {
        int fit=report.ReadyCount;
        const int minimum=JournalReport.MinimumReady, delay=JournalRun.JoinAt/Battle.TicksPerSecond;
        string ready=$"{fit} von {report.Units.Length} einsatzbereit";
        if (report.NeedsRelief && fit>=minimum) return $"{ready} · Alter Bericht · Ablösung, Zug nach {delay} s";
        return report.NeedsRelief ? $"{ready} · Unter {minimum} starten T20–22, dein Zug folgt nach {delay} s" :
            $"{ready} · Ab {minimum} startet dein Zug sofort";
    }

    private void DrawJournalStrip(JournalRun run)
    {
        Plate(MissionPlate);
        if (Coordinated)
        {
            Title("Angriffsplan",24,88,18,Brass);
            Text($"B halten   {run.Held/4} / 30 s    ·    Noch {300-view.Tick/4} s",178,88,16,Ivory);
            string next=session.NextDispatch is {} entry ? $"{entry.Name} in {Span(entry.Due-view.Tick)}   ·   " : "";
            Text(next+(session.Opportunity(view) ?? "F6   Planen     ·     F7   Rückblick"),456,88,15,Mine,maxWidth:Size.X-470);
            return;
        }
        Title(run.Defending ? "2/2   ·   Eigene Linie" : "1/2   ·   Am Hang",24,88,18,Brass);
        string task=!run.Defending ? "B einnehmen   ·   T zieht den Zug zurück" :
            run.Delayed && view.Tick<JournalRun.JoinAt ? $"1. Zug hält B · Eigener Zug in {Seconds(JournalRun.JoinAt-view.Tick)}" :
            $"B besetzt halten   ·   {Seconds(run.Held)} / 30 s";
        Text(task,235,88,16,Ivory);
        Text(view.Captures[1].Contested ? "B umkämpft" : view.Control[1]==Player ?
            run.Held>0 ? "B besetzt" : "B ohne Besatzung" : "Rechtsklick auf B",Size.X*.61f,88,16,Mine);
        Text($"Noch {run.Limit-view.Tick/Battle.TicksPerSecond} s",Size.X-148,88,16,Brass);
    }

    private void DrawJournal(Vector2 c,JournalRun run)
    {
        void Row(string s,int y,Color color,int size=16) => Text(s,c.X,c.Y+y,size,color,true,maxWidth:665);
        var report=run.Report;
        if (Coordinated && report==null)
        {
            Title("Serre   ·   Angriffsplan",c.X,c.Y-78,30,Ivory,true);
            Row("Nimm B in fünf Minuten und halte den Graben 30 Sekunden.",-36,Brass,18);
            Row("Zug 1 kommt vom Hang. Zug 2 bleibt als Reserve im Süden.",-6,Ivory);
            Row("F6   Weg, Feuerwalze und Abmarsch planen      ·      F7   Rückblick",22,Mine);
            Row($"Ab {JournalReport.MinimumReady} einsatzbereiten Trupps startet dein Zug im nächsten Einsatz sofort.",47,Brass,15);
            Row($"Sonst verteidigt eine Ablösung B für {JournalRun.JoinAt/Battle.TicksPerSecond} s.   ·   R wiederholt die Aufstellung.",67,Muted,15);
            return;
        }
        Title(report==null ? run.Defending ? "II   ·   Die eigene Linie" : "I   ·   Am Hang" :
            $"Gefechtsbericht   ·   {report.Result}",c.X,c.Y-83,30,Ivory,true);
        Line(c+new Vector2(-313,-65),c+new Vector2(313,-65),Hairline);
        if (report!=null)
        {
            var lines=JournalLines(report,!run.Defending);
            Row(lines[0],-44,Mine);
            Row(lines[1],-24,Mine);
            Row(lines[2],-4,Ivory);
            Row(lines[3],16,Enemy);
            Row(run.Defending ? $"Zwei Einsätze    {Marks(report.Units.Where(p=>p.Tours==2))}" :
                NextDuty(report),37,Brass,17);
            Row(run.Defending ? recordMessage : recordMessage+"   ·   Weiter auch ohne Sieg",61,Muted,15);
            return;
        }
        if (run.Previous is not { } last)
        {
            Row($"{Location.AlliedUnit}   ·   {Location.Date}"+(Location.IsSerre ? ", 7.30 Uhr" : ""),-39,Brass,18);
            Row("Nimm B in 90 s ein. Markiere den Zug und klicke mit rechts auf B.",-12,Ivory);
            Row("Mit T kannst du den Zug retten. Der Einsatz endet nach dem Rückzug.",12,Ivory);
            Row("Ausfälle und Verwundungen bestimmen deine Reserve in Einsatz II.",36,Ivory);
            Row("Fiktiver Zug · Ein neuer Abschluss ersetzt beide bisherigen Berichte.",64,Muted,15);
            return;
        }
        var groups=JournalLines(last,true);
        Row("Halte B mit Besatzung 30 s am Stück. Du hast 80 s.",-43,Ivory,18);
        Row(groups[0]+"     ·     "+groups[1],-21,Mine,15);
        Row(groups[2]+"     ·     "+groups[3],-1,Ivory,15);
        Row(NextDuty(last),20,Brass);
        Row($"{last.Result}   ·   Ersatz    {Marks(run.Team.Where(p=>p.Replacement && !p.Relief))}",41,Ivory);
        Row(Location.IsSerre ? "1. Juli 1916, später am Tag   ·   Fiktive Verteidigung bei Railway Hollow" :
            $"{Location.Date}   ·   Fiktive Verteidigung · {Location.Name}",63,Muted,15);
    }
}
