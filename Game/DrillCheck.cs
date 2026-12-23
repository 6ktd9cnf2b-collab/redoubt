using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckDrills()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool pictures=args.Contains("--bildtest"),small=args.Contains("--klein");
            if (pictures)
            {
                Require(RenderingServer.GetRenderingDevice()!=null,"Bildtest braucht einen Renderer");
                GetWindow().Mode=small ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
                if (small) GetWindow().Size=new(1024,640);
            }
            else GetWindow().Size=new(1280,800);
            await Frame();
            async Task Picture(string name)
            {
                if (!pictures) return;
                await Drawn();
                await Capture($"Wege-{(small ? "klein" : "gross")}-{side}-{name}");
            }
            SetMode(2);
            Choose(Practice.Maps.ToList().IndexOf(Somme.Serre));
            void Pick(Button b) => Click(b.GetGlobalRect().GetCenter());
            foreach (var army in Enum.GetValues<Side>())
            foreach (int setup in new[]{3,4})
            {
                Pick(sides[(int)army]);
                Pick(practiceSetups[setup]);
                await Frame();
                var expected=setup==3 ? Somme.SerreHollow : Somme.SerreConnection;
                Require(Map==expected && side==army,"Übungsvariante");
                await Picture($"Menü-{setup}");
                Pick(start);
                var active=game ?? throw new Exception("Übung nicht gestartet");
                active.SetProcess(false);
                var session=active.Current;
                var match=session.Match;
                await Frame();
                CheckPracticeStart(active,expected,setup,army);
                await Picture($"Einweisung-{setup}");
                Press(Key.Enter);
                void Button(int i) => Click(active.DrillButton(i).GetCenter());
                void Until(int tick)
                {
                    for (int i=match.Tick;i<tick;i++) active._Process(Session.StepSeconds);
                    Require(match.Tick==tick,"Spieluhr");
                }
                if (setup==3)
                {
                    foreach (bool wide in new[]{false,true})
                    {
                        active.SerreCamera(wide,new(24,16));
                        Require(new[]{HollowRoute.Start,HollowRoute.Goal,HollowRoute.Turn,new Cell(30,16)}
                            .All(c=>active.FieldArea.HasPoint(active.Screen(c))),"Wege und Sichtgrenze im Bild");
                        await Picture(wide ? "Übersicht" : "Zoom10");
                    }
                    Button(2);
                    Until(59);
                    Press(Key.F3);
                    Require(session.Player==army.Other() && !session.View.Contacts.Any(p=>p.Kind==Kind.Medic),"Gegenhang");
                    Until(60);
                    Require(session.View.Contacts.Any(p=>p.Kind==Kind.Medic),"Erster Kontakt");
                    Press(Key.F3);
                    Until(82);
                    Require(session.View.Own.Single(p=>p.Kind==Kind.Medic).Cell==HollowRoute.Goal,"Marschziel");
                }
                else
                {
                    Button(0);
                    Require(session.View.Connection?.Work==null && session.View.Supply==Battle.StartingSupply,"Vorschau");
                    await Picture("Bauplan");
                    Button(0);
                    Until(48);
                    Require(session.View.Connection?.Open==true,"Verbindung");
                    if (pictures)
                    {
                        active.SerreCamera(false,SupplyLine.Rear(army));
                        await Picture("Nachschub");
                    }
                    Button(2);
                    Require(session.View.DeliveryBlocked,"Unterbrechung");
                    Button(1);
                    Until(92);
                    Require(session.View.Connection is { Detour:true,Report:{Observed:60,Received:92} },"Läufer");
                    await Picture("Umleitung");
                    Button(0);
                    Button(0);
                    Until(120);
                    Require(session.View.Ammunition==32 && session.View.Connection?.Open==true,"Lieferung");
                    Button(3);
                    Require(session.View.Own.Single(p=>p.Kind==Kind.Pioneer).Target==SupplyLine.Front,"Direkter Befehl");
                }
                Press(Key.R);
                CheckPracticeStart(active,expected,setup,army);
                Return();
                await Frame();
            }
            GD.Print($"MULDENPROBE OK · {GetWindow().Size} · {GetWindow().Mode} · {DisplayServer.GetName()}");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}
