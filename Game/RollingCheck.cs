using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckRolling()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool pictures=args.Contains("--bildtest");
            if (pictures)
            {
                Require(RenderingServer.GetRenderingDevice()!=null,"Bildtest braucht einen Renderer");
                bool small=args.Contains("--klein");
                GetWindow().Mode=small ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
                if (small) GetWindow().Size=new(1024,640);
            }
            else GetWindow().Size=new(1280,800);
            await Frame();
            async Task Picture(string name)
            {
                if (!pictures) return;
                await Drawn();
                await Capture($"Walze-{side}-{name}");
            }
            SetMode(2);
            Choose(Practice.Maps.ToList().IndexOf(Somme.Serre));
            void Pick(Button b) => Click(b.GetGlobalRect().GetCenter());
            foreach (var army in Enum.GetValues<Side>())
            {
                Pick(sides[(int)army]);
                Pick(practiceSetups[2]);
                await Frame();
                Require(RollingSetup && Map==Somme.SerreSections && side==army,"Übungsvariante");
                await Picture("Auswahl");
                Pick(start);
                var active=game ?? throw new Exception("Übung nicht gestartet");
                active.SetProcess(false);
                var session=active.Current;
                var match=session.Match;
                await Frame();
                await Picture("Einweisung");
                Press(Key.Enter);
                Require(match.DrillAttacker==army && !match.Paused && !match.Rules.UnlimitedSupply &&
                    match.Campaign==null && session.View.Platoons.Length==1,"Aufstellung");
                void Button(int i) => Click(active.FireButton(i).GetCenter());
                Button(0); Button(1); Button(2); Button(3);
                Require(match.Rolling is { Start:40,Slow:true,Reverse:true },"Vorplanung");
                Button(3);
                Require(match.Rolling==null && session.View.Own.All(p=>p.Assignment is not FireOrder),"Widerruf");
                Button(0); Button(0); Button(0); Button(1); Button(2);
                await Picture("Vorschau");
                Button(3);
                Require(match.Rolling is { Start:20,Slow:false,Reverse:false },"Start");
                void Until(int tick)
                {
                    for (int i=match.Tick;i<tick;i++) active._Process(Session.StepSeconds);
                    Require(match.Tick==tick,"Spieluhr");
                }
                Until(30);
                session.Select([session.View.Platoons.Single().Leader!.Value],false);
                Click(active.ZoneBadge(1),MouseButton.Right);
                Require(session.View.Platoons.Single().Order?.Zone==1,"Anmarsch auf B");
                Until(51);
                await Picture("Vormarsch");
                Press(Key.F3);
                Require(active.Player==army.Other() && match.Rolling!=null,"Seitenwechsel");
                await Picture("Gegenüber");
                Press(Key.F3);
                Button(3);
                Require(match.Rolling==null && session.View.Ammunition==Battle.StartingAmmunition-14,"Abbruch");
                Until(80);
                Require(session.View.Ammunition==10,"Kein weiterer Schuss");
                Press(Key.R);
                Require(session.Match!=match && session.Match.Rolling==null && session.Match.Tick==0 &&
                    session.View.Ammunition==Battle.StartingAmmunition,"Neustart");
                if (session.Match.Paused) Press(Key.Enter);
                var troops=session.View.Members(1).ToArray();
                session.Select(troops.Select(p=>p.Id),false);
                active._Process(0);
                active.CheckMissionButtons(troops.Length);
                Click(active.DirectButton(Key.D).GetCenter());
                Require(active.ActiveOrder(Key.D) && session.View.Platoons.Single().Order?.Task==Mission.Cover,
                    "Deckung über die Zugauswahl");
                session.Select([session.View.Platoons.Single().Leader!.Value],false);
                Click(active.ZoneBadge(1),MouseButton.Right);
                Require(!active.ActiveOrder(Key.D) && session.View.Platoons.Single().Order?.Zone==1,
                    "Einnahme ersetzt Deckung");
                Press(Key.D);
                active._Process(Session.StepSeconds);
                Require(active.ActiveOrder(Key.D) && session.View.Platoons.Single().Order?.Task==Mission.Cover,
                    "Deckung über den Offizier");
                Return();
                await Frame();
                Pick(practiceSetups[1]);
                Require(!RollingSetup && Map==Somme.SerreSections,"Freie Übung");
            }
            GD.Print($"WALZENTEST OK · {GetWindow().Size} · {GetWindow().Mode} · {DisplayServer.GetName()}");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}
