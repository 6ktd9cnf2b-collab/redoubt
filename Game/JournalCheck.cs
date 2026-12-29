using Godot;
using Redoubt;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private void CheckJournalLines(Font font)
    {
        int[] strength=[140,70,69,35,34,1,0,0];
        var report=new JournalReport(false,false,[..SerreJournal.Roster(null)
            .Select((unit,i)=>unit with { Health=strength[i] })]);
        var rows=Main.JournalLines(report,true);
        Require(rows.SequenceEqual(["Gesund (2)   T01  T02","Verwundet zurück (2)   T03  T04",
            "Verwundet, kein Einsatz (2)   T05  T06","Gefallen (2)   T07  T08"]),
            "Vier getrennte Gruppen vor der Erholung");

        // A legacy second report can have eleven marks, including T09 and T20–22.
        var old=SerreJournal.Decode("""{"Version":1,"Attack":[0,0,140,140,140,140,140,140,140]}""")!.Attack!;
        foreach (bool first in new[]{true,false})
        foreach (int hp in new[]{140,35,34,0})
        {
            var team=SerreJournal.Roster(first ? null : old);
            var full=new JournalReport(true,false,[..team.Select(p=>p with { Health=hp })]);
            var lines=Main.JournalLines(full,first);
            float Width(string text,int size) => font.GetStringSize(text,fontSize:size).X;
            Require(lines.All(line=>Width(line,16)<=665) && Width(string.Join(" · ",lines),14)<=932,
                "Alle Kennungen im Gefechtsbericht und Rückblick");
            if (first) Require(Width(lines[0]+"     ·     "+lines[1],15)<=665 &&
                Width(lines[2]+"     ·     "+lines[3],15)<=665,"Kennungen in der Einweisung");
        }
    }

    private async Task CheckJournal()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            if (!args.Contains("--bildtest")) GetWindow().Size=new(1280,800);
            await Frame();
            async Task Picture(string name)
            {
                if (!args.Contains("--bildtest")) return;
                await Drawn();
                await Capture("Zugbuch-"+name);
            }
            void Pick(string name)
            {
                var button=title.FindChildren("*","TextureButton",owned:false).Cast<TextureButton>()
                    .Single(b=>b.Visible && b.AccessibilityName==name);
                Click(button.GetGlobalTransform()*(button.Size*.5f));
            }
            void Play(bool withdraw)
            {
                var active=game!;
                var session=active.Current;
                var run=session.Match.Journal!;
                Press(Key.Enter);
                Require(!session.Match.Paused && session.Player==Side.Blue,"Zugbuch starten");
                PickByNumber(Key.Key1);
                Require(session.Selection.Count>0 && session.Selection.SetEquals(session.View.Members(1).Select(p=>p.Id)),
                    "Zugbuch · Z + 1 ab dem ersten Schritt");
                for (int i=0;i<400 && !session.Ended;i++)
                {
                    if (i==(run.Delayed ? JournalRun.JoinAt : 0))
                    {
                        var team=session.View.Own.Where(p=>run.Member(p.Id) is { Relief:false }).Select(p=>p.Id).ToArray();
                        PickByNumber(run.Delayed ? Key.Key2 : Key.Key1);
                        Require(team.Length>0 && session.Selection.SetEquals(team),"Zugbuch · eigenen Zug wählen");
                        active.CheckOrderLayout();
                        if (withdraw) Press(Key.T);
                        else Click(active.ZoneBadge(1),MouseButton.Right);
                    }
                    active._Process(Session.StepSeconds);
                }
                Require(run.Report!=null && run.Report.Withdrawn==withdraw && run.Report.Won!=withdraw,
                    $"Zugbuch · Ergebnis {run.Report?.Result} · {session.View.Tick}");
            }
            Array.Fill(sommeStars,2);
            Array.Fill(winterStars,1);
            defaultAutonomy=Autonomy.Support;
            ShowPage(Page.Campaigns);
            await Picture("Kampagnen");
            Pick("Zugbuch");
            Require(!journalLoaded,"Zugbuch erst am gewählten Ort laden");
            Pick("Serre");
            Require(journalLoaded && JournalExercises.Site==Somme.Serre,"Serre als erster Ort");
            await Frame();
            foreach (bool withdraw in new[]{true,false})
            {
                Pick("1. Am Hang");
                game!.SetProcess(false);
                await Frame();
                CheckJournalLines(game.Fonts.Interface);
                await Picture("Angriff");
                Play(withdraw);
                await Frame();
                await Picture(withdraw ? "Rueckzug" : "Verluste");
                Press(Key.F7);
                int end=game.HistoryIndex;
                Require(end>0 && game.HistoryComparison is {} result && result.Contains("Vorher")!=withdraw &&
                    (withdraw || result.Contains("Jetzt   Erfüllt") && result.Contains("Vorher   Rückzug")) &&
                    result.Contains($"{journal.Attack!.ReadyCount} einsatzbereit") &&
                    result.Contains("B nicht eingenommen · Zug sofort") &&
                    (withdraw || result.Contains($"B erstmals nach {LessonRecords.Time(game.Current.Match.Tick)} · Wache für 12 s")) &&
                    result.Split('\n').All(row=>game.Fonts.Interface.GetStringSize(row,fontSize:15).X<=932),
                    "Vergleich nur mit vorherigem Angriff · "+game.HistoryComparison);
                Press(Key.Pageup);
                Require(game.HistoryIndex<end,"Vorheriger Wendepunkt");
                Click(game.JumpButton(true).GetCenter());
                Require(game.HistoryIndex==end,"Nächster Wendepunkt");
                if (!withdraw) await Picture("Vergleich");
                Press(Key.F7);
                await Frame();
                string first=journal.Encode();
                ReadJournal();
                Require(journal.Encode()==first && journal.Defence==null,"Ersten Bericht einzeln laden");
                Require(journal.Attack!=null && journal.Attack.NeedsRelief!=withdraw,"Folge im Bericht");
                Click(game.DialogButton("Zur Verteidigung"));
                game!.SetProcess(false);
                await Frame();
                Require(game.Current.Match.Journal is { Defending:true } defence && defence.Delayed!=withdraw,"Weiter nach Rückzug oder Angriff");
                await Picture(withdraw ? "Reserve" : "Abloesung");
                Play(false);
                await Frame();
                await Picture("Ende");
                string saved=journal.Encode();
                Require(journal.Defence?.Won==true,"Verteidigung sichern");
                Press(Key.R);
                Require(game.Current.Match.Tick==0 && game.Current.Match.Journal?.Report==null,"Bericht nach R");
                Return();
                await Frame();
                ReadJournal();
                Require(journal.Encode()==saved && page==Page.Journal,"Wiederanlauf");
                await Picture("Auswahl");
                Pick("2. Die eigene Linie");
                game!.SetProcess(false);
                await Frame();
                Press(Key.Enter);
                game._Process(Session.StepSeconds);
                Return();
                await Frame();
                ReadJournal();
                Require(journal.Encode()==saved && sommeStars.All(n=>n==2) && winterStars.All(n=>n==1),
                    "Abbruch verändert Spielstand");
            }
            Require(sounds.IsTest,"Isolierter Spielstand");
            File.WriteAllText(JournalPath,"{");
            ReadJournal();
            Require(journalReadError && journal.Attack==null,"Defekten Stand erkennen");
            Pick("1. Am Hang");
            game!.SetProcess(false);
            await Frame();
            Play(true);
            Require(journal.Attack?.Withdrawn==true && File.ReadAllText(JournalPath)=="{",
                "Unlesbaren Stand erhalten und nur in der Sitzung fortsetzen");
            Return();
            GD.Print("ZUGBUCHTEST OK · Angriff, Rückzug, Ablösung, Reserve, Wiederholung, Speichern und Laden");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PrintErr(ex); GetTree().Quit(1); }
        finally { if (sounds.IsTest) File.Delete(JournalPath); }
    }
}
