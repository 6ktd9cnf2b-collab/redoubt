using Godot;
using Redoubt;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckFields()
    {
        try
        {
            await Frame();
            bool pictures=OS.GetCmdlineUserArgs().Contains("--bildtest");
            Require(sounds.IsTest && DisplayServer.GetName()=="headless" &&
                (!pictures || RenderingServer.GetRenderingDevice()!=null),"Fensterloser Kartentest");
            async Task Picture(string label)
            {
                if (!pictures) return;
                await Drawn();
                await Capture(label);
            }
            void Pick(string name)
            {
                var button=title.FindChildren("*","TextureButton",owned:false).Cast<TextureButton>()
                    .Single(b=>b.Visible && b.AccessibilityName==name);
                Click(button.GetGlobalTransform()*(button.Size*.5f));
            }
            var before=sommeStars.Concat(winterStars).ToArray();
            SetMode(2);
            foreach (var e in FieldExercises.All)
            {
                Choose(Practice.Maps.ToList().IndexOf(e.Site));
                foreach (var army in Enum.GetValues<Side>())
                for (int n=0;n<Drills.Length;n++)
                {
                    if (army==Side.Gold && n!=3) continue;
                    side=army;
                    defaultAutonomy=Autonomy.Support;
                    difficulty=Difficulty.Normal;
                    practiceSetup=Layouts+n;
                    Refresh();
                    ShowPage(Page.Setup);
                    if (n==3 && army==Side.Blue) await Picture($"{e.Key}-Auswahl");
                    Pick("Übung starten");
                    var active=game ?? throw new Exception(e.Key+" · Start");
                    active.SetProcess(false);
                    await Frame();
                    Press(Key.Enter);
                    var session=active.Current;
                    var match=session.Match;
                    Require(!match.Paused && session.Player==army && (n switch
                    {
                        0=>match.DrillAttacker==army && match.Map==e.Sections,
                        1=>match.Map==e.Hollow && HollowRoute.Choose(session.View)!=null,
                        2=>match.Map==e.Connection && SupplyLine.Preview(session.View)!=null,
                        _=>match.Campaign?.Mission==e.Contest && active.FixedPlan==(n==4)
                    }),e.Key+" · "+Drills[n]);
                    active.CheckOrderLayout();
                    if (army==Side.Blue) await Picture($"{e.Key}-{n}");
                    if (n==3)
                    {
                        string trace=SerreTrial.Play(session,true,()=>active._Process(Session.StepSeconds),
                            zone=>Click(active.ZoneBadge(zone),MouseButton.Right));
                        GD.Print($"KARTEN-LAUF {e.Key} {trace}");
                        await Picture($"{e.Key}-Ergebnis-{army}");
                    }
                    Return();
                    await Frame();
                }
                ShowPage(Page.JournalSites);
                Pick(e.Site.Name);
                Require(page==Page.Journal && JournalExercises==e && journal.Attack==null,e.Key+" · eigener Stand");
                Pick("1. Am Hang");
                var first=game!;
                first.SetProcess(false);
                await Frame();
                Press(Key.Enter);
                Require(first.Location==e.Attack,e.Key+" · erster Einsatz");
                first.Current.Select(first.Current.View.Members(1).Select(p=>p.Id),false);
                Press(Key.T);
                for (int i=0;i<400 && !first.Current.Ended;i++) first._Process(Session.StepSeconds);
                Return();
                await Frame();
                ReadJournal();
                Require(journal.Attack?.Withdrawn==true,e.Key+" · Rückzug");
                ShowPage(Page.Journal);
                Pick("2. Die eigene Linie");
                await Frame();
                Require(game?.Location==e.Defence && game.Current.Match.Journal is { Delayed:false },e.Key+" · Reserve");
                await Picture($"{e.Key}-Reserve");
                Return();
                await Frame();
                Require(before.SequenceEqual(sommeStars.Concat(winterStars)),e.Key+" · Kampagnensterne");
            }
            GD.Print("KARTEN OK");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
        finally
        {
            if (sounds.IsTest)
                foreach (var e in FieldExercises.All) File.Delete(ProjectSettings.GlobalizePath(journalTestFile+"."+e.Key));
        }
    }
}
