using Godot;
using Redoubt;
using System;
using System.Globalization;
using System.Linq;

public partial class Main
{
    // Both clocks on the same row, with the ownership clock repeated
    // under the existing clickable B. The map and its hit boxes stay clear.
    private static string Seconds(int ticks) =>
        (ticks*Session.StepSeconds).ToString("0.##",CultureInfo.GetCultureInfo("de-DE"))+" s";

    internal static string SerreSituation(BattleView state)
    {
        var capture=state.Captures[1];
        bool ours=state.Control[1]==state.Side;
        if (capture.Contested) return ours ? "Umkämpft · Haltezeit läuft" : "Umkämpft · Einnahme blockiert";
        if (capture.Claimant is { } side)
        {
            string who=side==state.Side ? "Deine Einnahme" : ours ? "Gegner erobert B zurück" : "Gegner nimmt B ein";
            return $"{who} in {Seconds(Battle.CaptureTicks-capture.Ticks)}";
        }
        if (!ours) return state.Control[1]==null ? "Neutral · B einnehmen" : "In Gegnerhand · B zurückholen";
        bool present=state.Own.Any(p=>p.Kind.Captures() && p.Ready(state.Tick) &&
            !p.Underground(state.Tick) && state.Map.Zones[1].Contains(p.Cell));
        return present ? "Eigener Besitz · B besetzt" : "Ohne eigenen Trupp · Haltezeit läuft";
    }

    private void DrawSerreStrip(CampaignRun run)
    {
        var capture=view.Captures[1];
        Color tint=capture.Contested ? Brass : capture.Claimant==Player.Other() ? Enemy :
            view.Control[1]==Player || capture.Claimant==Player ? Mine : Ivory;
        string label=run.Mission.Training ? Location.Name : "4/5   ·   Serre";
        Title(label,24,88,StripFont(label,Size.X*.19f-32,18),Brass);
        float start=Size.X*.19f;
        float width=Size.X*.25f;
        Text($"B   ·   Haltezeit   {Seconds(run.Held)} / 30 s",start,84,16,Ivory);
        Fill(new(start,91,width,3),Burnish);
        Fill(new(start,91,width*run.Held/CampaignRun.SerreHoldTicks,3),Mine);
        Text(SerreSituation(view),Size.X*.48f,88,16,tint);
        Text($"Noch {run.Mission.Limit-view.Tick/Battle.TicksPerSecond} s",Size.X-144,88,16,Ivory);
    }

    private void DrawSerreDialog(Vector2 c,CampaignRun run,SerreProgress progress)
    {
        void Row(string text,int y,Color color,int size=16) => Text(text,c.X,c.Y+y,size,color,true);
        var stage=run.Mission;
        if (!view.Finished)
        {
            bool history=briefing && !stage.Training;
            Row(history ? $"Halte B 30 s am Stück. Zeitlimit {stage.Limit} s. Zug wählen, Rechtsklick auf B." :
                $"Nimm B ein und halte es 30 s am Stück. Du hast {stage.Limit} s.",-29,Ivory,history ? 17 : 18);
            Row("Auch leer oder umkämpft bleibt B in deinem Besitz. Die Haltezeit läuft weiter.",-6,Ivory);
            Row("Erst wenn der Gegner 10 s allein im Graben ist, verlierst du B und die Haltezeit.",16,Ivory);
            Row($"Je ein Zusatzstern für den Sieg bis {stage.Fast} s und für A oder C bei Spielende.",40,Brass);
            Row(history ? stage.History : "Unten siehst du die Befehle. Wähle im Spiel einen Zug und klicke rechts auf B.",
                65,Muted,15);
            return;
        }

        string change=progress.ChangedAt is int tick ?
            $"B ab {Seconds(tick)} {(progress.Owner==Player ? "in deinem Besitz" : "in Gegnerhand")}" :
            "B blieb neutral";
        string record=run.Stars>0 ? recordMessage : "Zeitlimit erreicht";
        Row($"{run.Stars}/3 Sterne   ·   {record}",-30,Brass,17);
        Row($"{change}   ·   Längste Haltezeit   {Seconds(progress.Longest)} / 30 s",-7,Ivory);
        var (lost,replacements,group,number)=progress.Losses(view);
        Row($"Verluste   ·   Starttrupps {lost}/{progress.InitialCount}   ·   Ersatz {replacements}/{progress.Recruited}",16,Ivory);
        string hint=number>0 ? $"Zug {group} verlor {number} von 13. Prüfe seinen Anmarsch und die Ablösung." :
            run.Stars==0 ? "Schicke einen Zug früher nach B und halte einen zweiten zur Ablösung bereit." :
            "Alle Starttrupps haben überlebt.";
        if (Comparison==null) Row(hint,39,Muted,15);
        string Mark(bool achieved) => run.Stars>0 && achieved ? "✓" : "–";
        Row($"{Mark(run.Fast)}   Sieg bis {stage.Fast} s      ·      {Mark(run.Bonus)}   A oder C am Ende",64,Brass);
    }
}
