#if DEBUG
using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Side = Redoubt.Side;

// Only the editor and debug exports can run this loopback test.
public partial class Lobby
{
    private async Task CheckNetwork()
    {
        async Task Until(Func<bool> done,string phase)
        {
            ulong start=Time.GetTicksMsec();
            while (!done())
            {
                if (Time.GetTicksMsec()-start>15000) throw new Exception("Zeitüberschreitung · "+phase);
                await Frame();
            }
        }

        try
        {
            await Frame();
            if (OS.GetCmdlineUserArgs().Contains("--migrationstest"))
            {
                Require(sounds.Levels[(int)Sound.Master]==23 &&
                    !FileAccess.FileExists("user://nicht-uebernehmen.txt"),"Übernahme in den App-Container");
                GD.Print("MIGRATION OK");
            }
            for (int site=0;site<Practice.Maps.Count;site++)
            foreach (var matchMode in DuelSettings.Modes(site))
            foreach (bool hosting in (Practice.Maps[site].IsWinter || Practice.Maps[site].IsVerdun) ? new[]{true,false} : new[]{site%2==0})
            {
                var expected=new DuelSettings(site,matchMode,site==4 ? Side.Gold : Side.Blue)
                {
                    Options=matchMode==DuelMode.Verdun ? new(Intensity.Extreme,Intensity.High,true,true,true) : default
                };
                variants=hosting ? expected.Options : default;
                // A guest can open the form from an entirely different map.
                ChooseDuel(hosting ? site : 0);
                Click(sides[(int)expected.Host].GetGlobalRect().GetCenter());
                if (hosting && practiceSetups[0].Visible)
                    Click(practiceSetups[DuelSettings.Modes(site).IndexOf(matchMode)].GetGlobalRect().GetCenter());
                Click(start.GetGlobalRect().GetCenter());
                await Frame();
                Require(pairing.Visible && link==null,"Unbeabsichtigte Verbindung");
                using var other=new DuelLink();
                if (hosting)
                {
                    interfaces.Clear();
                    interfaces.AddItem("127.0.0.1");
                    invite.Disabled=false;
                    Click(invite.GetGlobalRect().GetCenter());
                    Require(invitation.Text.Length==DuelLink.CodeLength,"Einladung fehlt");
                    await other.JoinAsync("127.0.0.1",invitation.Text);
                }
                else
                {
                    var waiting=other.InviteAsync(IPAddress.Loopback,expected);
                    address.Text="127.0.0.1";
                    ticket.Text=other.Code;
                    Click(join.GetGlobalRect().GetCenter());
                    await waiting;
                }
                await Until(()=>accept.Visible,"Freigabe");
                Require(other.Settings==expected && connectionDetails.Text.Contains(GameType(matchMode)) &&
                    connectionDetails.Text.Contains(expected.Map.Name) && connectionDetails.Text.Contains(Summary(expected.Options)),
                    "Einladung "+expected);
                Require(dialogArt.Texture==TitleScreen.Illustration(Artwork(expected.Map),other.Player.Other()),
                    "Bild der bestätigten Karte und Seite");
                Require(game==null && ticket.Text=="" && invitation.Text=="127.0.0.1","Gegenstelle bestätigen");
                var agreed=other.ConfirmAsync();
                await Frame();
                Require(game==null && !agreed.IsCompleted,"Beitritt ohne Bestätigung");
                Click(accept.GetGlobalRect().GetCenter());
                await agreed;
                await Until(()=>game!=null,"Start");
                var active=game!;
                var opponent=other.CreateDuel();
                Require(active.Current.Match.Seed==opponent.Session.Match.Seed &&
                    active.Current.View.Options==expected.Options,"Gemeinsamer Startwert und Regeln");
                Require(active.Player==other.Player.Other() && active.Location==other.Settings.Map &&
                    active.Stage==expected.Mission && active.Current.Match.Campaign?.Mission==expected.Mission &&
                    active.FrontMode==(matchMode==DuelMode.Front) && !active.Current.Match.Paused,"Netzwerkspiel gestartet");
                active.CheckInstruments();
                if (active.Stage?.Exit!=null && hosting) Click(active.ColumnButton(false).GetCenter());
                else Press(Key.Q);
                active.CheckStripSelection();
                if (matchMode is DuelMode.Trenches or DuelMode.Verdun)
                    Click(InfantryOrder(active,OrderKind.Capture,2));
                else Press(Key.Z);
                Press(Key.F5);
                Press(Key.R);
                Press(Key.F3);
                Require(!active.ConfirmingRestart && active.Player!=other.Player,"Neustart oder Seitenwechsel");
                Press(Key.F2);
                for (int tick=1;tick<=18;tick++)
                {
                    if (tick==3) { Press(Key.Escape); Press(Key.F1); }
                    if (tick==5) { Press(Key.Escape); Press(Key.Space); }
                    if (tick==7) Press(Key.Escape);
                    bool advanced=false;
                    await Until(()=>(advanced=advanced || opponent.TryStep(other)) &&
                        active.Current.Match.Tick==tick,"Schritt "+tick);
                    Require(!active.Current.Match.Paused && active.Current.View.Supply==
                        opponent.Session.Match.Observe(active.Player).Supply,"Gleichschritt");
                    if (tick==1)
                        Require(active.Current.View.Own.Any(p=>p.Assignment is {Kind:OrderKind.Capture} order &&
                            (matchMode is not (DuelMode.Trenches or DuelMode.Verdun) || order.ReferenceId==2)) ||
                            matchMode==DuelMode.Verdun && active.Current.View.Platoons.Any(g=>g.Order is {Task:Mission.Capture,Zone:2}),
                            $"Einnahmeauftrag {matchMode} · "+string.Join(",",active.Current.View.Platoons.Select(g=>g.Order?.Task)));
                }
                other.Dispose();
                await Until(()=>active.Current.Match.Paused,"Verbindungsabbruch");
                await Frame();
                Click(active.DialogButton("Zur Auswahl"));
                await Until(()=>game==null,"Rückkehr");
                await Frame();
                Require(!pairing.Visible && link==null,"Automatischer Neuaufbau");
                GD.Print($"NETZWERK · {GameType(matchMode)} · {other.Settings.Map.Name} · {active.Player}");
            }
            GD.Print("NETZWERK OK");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PrintErr(ex);
            GetTree().Quit(1);
        }
    }
}
#endif
