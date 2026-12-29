using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

public partial class Lobby
{
    private Button network=null!;
    private readonly Panel pairing=new() { Visible=false };
    private readonly OptionButton interfaces=new();
    private readonly LineEdit address=new() { PlaceholderText="IPv4 oder IPv6", MaxLength=64 };
    private readonly LineEdit ticket=new() { PlaceholderText="Einmalcode eingeben oder einfügen", MaxLength=64, Secret=true };
    private readonly Label connectionStatus=new();
    private readonly Label connectionDetails=new();
    private readonly Control connectionForm=new();
    private readonly LineEdit invitation=new() { Editable=false, SelectAllOnFocus=true };
    private Button accept=null!, cancel=null!, invite=null!, join=null!;
    private DuelLink? link;

    private static string GameType(DuelMode mode) => mode switch
    {
        DuelMode.Bridges=>"Brückenherrschaft",
        DuelMode.Front=>"Wechselnde Front", DuelMode.Trenches=>"Grabenherrschaft",
        DuelMode.Verdun=>"Zermürbung", DuelMode.Headquarters=>"HQ-Gefecht", _=>DuelSettings.MissionFor(mode)!.Name
    };
    private DuelMode duelMode;
    private DuelMode SelectedMode => duel ? duelMode : SelectedSite.IsNimy ? DuelMode.Bridges :
        SelectedSite.IsVerdun ? DuelMode.Verdun :
        moving ? DuelMode.Front : trenches ? DuelMode.Trenches : DuelMode.Headquarters;
    private DuelSettings Offer => new(location,SelectedMode,side) { Options=SelectedSite.IsNimy ? default : StandardRules };

    private void ChooseDuel(int index)
    {
        var choices=DuelSettings.Modes(index);
        var mode=SelectedMode;
        if (practice && index==location)
            mode=Map.IsNimy && practiceSetup==CampaignMission.NimyChapters.Count ? DuelMode.Bridges :
                (Map.IsWinter || Map.IsNimy) && Drill<0 ? choices.Single(m=>DuelSettings.MissionFor(m)?.Index==practiceSetup) :
                !Map.TrenchVictory ? DuelMode.Headquarters :
                duelMode==DuelMode.Front ? DuelMode.Front : DuelMode.Trenches;
        duelMode=choices.Contains(mode) ? mode : choices[0];
        location=index;
        duel=true;
        practice=book=campaign=moving=trenches=false;
        practiceSetup=0;
        Refresh();
    }

    private void SetupNetwork()
    {
        network=Choice("1 gegen 1",917,697,155,OpenNetwork);
        network.Size=new(155,60);
        network.TooltipText="Über das Netzwerk einladen oder beitreten";
        network.AddThemeStyleboxOverride("normal",Box(new Color("405c52")));
        AddChild(pairing);
        pairing.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        pairing.OffsetLeft=-598; pairing.OffsetRight=598;
        pairing.OffsetTop=-281; pairing.OffsetBottom=281;
        pairing.AddThemeStyleboxOverride("panel",new StyleBoxEmpty());
        pairing.Draw+=()=>dialogArt.Portrait(pairing,new(Vector2.Zero,pairing.Size),348);

        void Place(Control parent,Control item,int x,int y,int width,int height,int size=17)
        {
            parent.AddChild(item);
            item.Position=new(x,y);
            item.Size=new(width,height);
            item.AddThemeFontSizeOverride("font_size",size);
        }
        void Caption(Control parent,string text,int x,int y,int size,Color color)
        {
            var label=new Label { Text=text };
            if (size>=28) label.AddThemeFontOverride("font",dialogArt.Heading);
            label.AddThemeColorOverride("font_color",color);
            Place(parent,label,x,y,760,34,size);
        }
        Button ButtonAt(Control parent,string text,int x,int y,int width,Action run,bool primary=false)
        {
            var button=new Button { Text=text,MouseDefaultCursorShape=CursorShape.PointingHand };
            Place(parent,button,x,y,width,46);
            DialogArt.Style(button,primary);
            button.Pressed+=run;
            return button;
        }
        Caption(pairing,"REDOUBT     /     NETZWERK",40,21,14,accent);
        Caption(pairing,"1 gegen 1",39,54,30,light);
        Caption(pairing,$"Direkte Verbindung über TCP {DuelLink.Port}   ·   Nur mit einer vertrauten Person spielen",40,99,16,paper);
        Place(pairing,connectionDetails,40,130,768,82,17);
        connectionDetails.AddThemeColorOverride("font_color",light);
        Place(pairing,connectionForm,40,216,768,194);
        Caption(connectionForm,"Einladen",0,0,20,accent);
        Caption(connectionForm,"Beitreten",380,0,20,accent);
        Caption(connectionForm,"Eigene IP-Adresse wählen",0,40,15,paper);
        Place(connectionForm,interfaces,0,78,339,41,16);
        interfaces.FitToLongestItem=false;
        Place(connectionForm,address,380,37,388,39,16);
        Place(connectionForm,ticket,380,83,388,39,16);
        invite=ButtonAt(connectionForm,"Einladung öffnen",0,138,339,()=>Connect(true),true);
        join=ButtonAt(connectionForm,"Verbindung anfragen",380,138,388,()=>Connect(false));
        Place(pairing,invitation,40,245,768,54,21);
        Place(pairing,connectionStatus,40,418,770,58,16);
        connectionStatus.AddThemeColorOverride("font_color",paper);
        accept=ButtonAt(pairing,"Partie bestätigen",40,482,266,Approve,true);
        cancel=ButtonAt(pairing,"Zurück   Esc",626,482,182,CloseNetwork);
    }

    private void OpenNetwork()
    {
        title.Hide();
        panel.Hide();
        pairing.Show();
        interfaces.Clear();
        try
        {
            var local=NetworkInterface.GetAllNetworkInterfaces()
                .Where(n=>n.OperationalStatus==OperationalStatus.Up)
                .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address)
                .Where(ip=>!IPAddress.IsLoopback(ip) && DuelLink.ValidAddress(ip.ToString()))
                .Distinct().OrderBy(ip=>ip.AddressFamily!=AddressFamily.InterNetwork);
            foreach (var ip in local) interfaces.AddItem(ip.ToString());
        }
        catch (NetworkInformationException) { }
        invite.Disabled=interfaces.ItemCount==0;
        ResetNetwork(invite.Disabled ? "Keine Netzwerkschnittstelle zum Einladen gefunden." :
            "Öffne eine Einladung für zwei Minuten oder gib IP-Adresse und Einmalcode ein.");
        cancel.GrabFocus();
    }

    private void ResetNetwork(string status)
    {
        link?.Dispose();
        link=null;
        address.Text="";
        ticket.Text="";
        invitation.Text="";
        invitation.Hide();
        accept.Hide();
        connectionForm.Show();
        cancel.Text="Zurück   Esc";
        if (status!="")
        {
            dialogArt.Select(Offer.Map,side);
            pairing.QueueRedraw();
        }
        connectionDetails.Text=MatchDetails(Offer,side);
        connectionStatus.Text=status;
    }

    private static string MatchDetails(DuelSettings settings,Redoubt.Side player)
    {
        var map=settings.Map;
        string title=$"{map.Name}   /   {GameType(settings.Mode)}";
        var details=settings.Mission is { } m ?
            $"{title}   ·   {map.Unit(player)}\n{m.Task(player)}   ·   Zeitlimit {m.Limit} s" :
            $"{title}\nDu spielst für {map.Unit(player)}.";
        if (settings.Mode==DuelMode.Bridges)
            details=$"{title}   ·   {map.Unit(player)}\n{BridgeOrderText}";
        if (map.IsVerdun)
            details=$"{title}   ·   {map.Unit(player)}\n"+
                (player==Redoubt.Side.Blue ? "Souville halten" : "Auf Souville vorstoßen")+
                "   ·   2–3 Std. ohne Zeitlimit   ·   Keine Netzwerkspielstände";
        return details+"\n"+(map.IsNimy ? "Feste Einsatzgruppen · F8 für Pionieraufträge · Ohne Kampagnensterne" : Summary(settings.Options));
    }

    private void CloseNetwork()
    {
        ResetNetwork("");
        pairing.Hide();
        if (page==Page.Setup)
        {
            ShowPage(Page.Setup);
            return;
        }
        panel.Show();
        (duel ? start : network).GrabFocus();
    }

    private async void Connect(bool host)
    {
        if (link!=null || !pairing.Visible) return;
        string ip=host ? interfaces.GetItemText(interfaces.Selected) : address.Text.Trim();
        if (!DuelLink.ValidAddress(ip) || !host && ticket.Text.Trim().Length!=DuelLink.CodeLength)
        {
            connectionStatus.Text="Prüfe die IP-Adresse und den vollständigen Einmalcode mit 43 Zeichen.";
            return;
        }
        var attempt=link=new DuelLink();
        connectionForm.Hide();
        cancel.Text="Abbrechen   Esc";
        cancel.GrabFocus();
        try
        {
            if (host)
            {
                var opening=attempt.InviteAsync(IPAddress.Parse(ip),Offer);
                invitation.Text=attempt.Code;
                invitation.Show();
                connectionDetails.Text=$"Deine IP-Adresse   ·   {ip}\nEinmalcode   ·   Zum Kopieren markieren";
                connectionStatus.Text="Warte bis zu zwei Minuten auf einen Gast.\nTeile den Code nur über einen vertraulichen Weg mit deinem Gegenüber.";
                await opening;
            }
            else
            {
                connectionDetails.Text=$"Anfrage an {ip}";
                connectionStatus.Text="Einladung und Zertifikat werden geprüft …";
                var joining=attempt.JoinAsync(ip,ticket.Text.Trim());
                ticket.Text="";
                await joining;
            }
            if (link!=attempt) return;
            invitation.Text="";
            invitation.Hide();
            var setup=attempt.Settings;
            connectionDetails.Text=MatchDetails(setup,attempt.Player);
            connectionStatus.Text="Prüfe die Gegenstelle. Beide müssen innerhalb von zwei Minuten bestätigen.\nDie Spielzeit läuft auch bei offenen Menüs weiter.";
            invitation.Text=attempt.RemoteAddress.ToString();
            invitation.Show();
            accept.Show();
            dialogArt.Select(setup.Map,attempt.Player);
            pairing.QueueRedraw();
            WakeDisplay();
        }
        catch (Exception)
        {
            if (link==attempt) ResetNetwork("Einladung abgelaufen oder Verbindung fehlgeschlagen.\nPrüfe IP, Port, Code und Spielversion und erstelle eine neue Einladung.");
        }
    }

    private async void Approve()
    {
        if (link is not { } attempt || !accept.Visible || attempt.ApprovalExpired) return;
        accept.Hide();
        cancel.GrabFocus();
        connectionStatus.Text="Warte auf Bestätigung und gemeinsamen Startwert …";
        try { await attempt.ConfirmAsync(); }
        catch (Exception)
        {
            if (link==attempt) ResetNetwork("Bestätigung oder gemeinsamer Start fehlgeschlagen. Verbindung geschlossen.");
            return;
        }
        if (link!=attempt) return;
        link=null;
        invitation.Text="";
        address.Text="";
        pairing.Hide();
        Launch(null,connection:attempt);
    }
}
