using Godot;
using Redoubt;
using System;
using Side = Redoubt.Side;

public partial class Main
{
    private void RoundScore(float left,Side side,MovingFront front)
    {
        Color color=side==Player ? Mine : Enemy;
        Title(side==Player ? "Du" : "Gegner",left,24,17,color);
        Text($"{front.Wins(side)} / 2",left+85,24,15,Ivory);
        Fill(new(left,30,123,3),Burnish);
        Fill(new(left,30,123f*front.Held(side)/MovingFront.Duration,3),color);
        Text($"{front.Held(side)*Session.StepSeconds:0.##} s gehalten",left,48,12,color);
    }

    private void DrawModeStrip()
    {
        if (session.Match.Journal is { } journal)
        {
            DrawJournalStrip(journal);
            return;
        }
        if (view.BridgeBattle)
        {
            Plate(MissionPlate);
            Title("Brückenherrschaft",24,88,18,Brass);
            Text("A, B und C bringen je 1 Punkt/s, solange der Übergang offen und der Brückenkopf gesichert ist.",229,88,15,Ivory);
            Text("D   ·   Kreuzung ohne Punkte",Size.X-252,88,15,Muted);
            return;
        }
        if (view.Front==null && Stage==null) return;
        Plate(MissionPlate);
        if (view.Front is { } front)
        {
            Title("Wechselnde Front",24,88,18,Brass);
            Text($"Runde {front.Round}   ·   Ziel {Letter(front.Active)}",229,88,17,Ivory);
            Text($"Noch {Math.Ceiling(front.Remaining*Session.StepSeconds)} s",Size.X*.5f,88,18,Ivory,true);
            Text(front.Next is int next ? $"Danach   →   {Letter(next)}" : "Zwei Rundensiege entscheiden",
                Size.X-275,88,16,front.Next!=null ? Brass : Muted);
        }
        if (session.Match.Campaign is { } run)
        {
            if (run.Serre!=null)
            {
                DrawSerreStrip(run);
                return;
            }
            var m=run.Mission;
            int limit=m.Limit;
            string heading=duel!=null ? $"1 gegen 1   ·   {m.Name}" :
                $"{m.Index+1}/{m.Chapters.Count}   ·   {(m.IsWinter || m.IsNimy ? m.Name : m.CampaignName)}";
            Title(heading,24,88,m.IsNimy ? StripFont(heading,194,18) : 18,Brass);
            if (m.IsWinter || m.IsNimy)
            {
                Text(m.Task(Player),229,78,15,Ivory);
                Text(m.IsNimy ? run.NimyStatus(Player) : run.WinterStatus(Player),655,78,15,Brass);
                string rule=duel!=null ? m.Rule : $"+   {m.FirstGoal(Player)}       +   {m.SecondGoal(Player)}";
                float hintX=m.IsNimy && duel!=null ? Size.X-536 : 827;
                Text(rule,229,96,FitTextSize(rule,hintX-243,14),Muted);
                Text(Player==run.Player ? run.NextHint : m.Tip(Player),hintX,96,14,Ivory);
            }
            else
            {
                Text(m.Objective,229,88,16,Ivory);
                Text(run.Status,Size.X*.67f,88,16,Brass,true);
            }
            Text(limit>0 ? $"Noch {limit-view.Tick/Battle.TicksPerSecond} s" :
                $"{view.Tick/Battle.TicksPerSecond} s",Size.X-150,88,16,Ivory);
        }
    }

    private void DrawModeDialog(Vector2 c)
    {
        void Row(string s,int y,Color color,int size=17) => Text(s,c.X,c.Y+y,size,color,true);
        string title=view.Finished ? view.Outcome : briefing ? Stage!=null ?
            $"{Stage.CampaignName}   ·   {Stage.Name}" : "Wechselnde Front" : "Pause";
        if (duel==null && Stage is { Last:true } && view.Outcome=="Sieg") title=Stage.CampaignName+" abgeschlossen";
        Title(title,c.X,c.Y-75,33,Ivory,true);
        Line(c+new Vector2(-305,-54),c+new Vector2(305,-54),Hairline);
        if (view.Front is { } front)
        {
            if (view.Finished)
            {
                Row($"Wechselnde Front   ·   {front.Wins(Player)} zu {front.Wins(Player.Other())} Rundensiege",-14,Brass,20);
                Row($"Entschieden in Runde {front.Round} an Graben {Letter(front.Active)}",22,Ivory);
                Row($"Haltezeit   {front.Held(Player)*Session.StepSeconds:0.##} zu {front.Held(Player.Other())*Session.StepSeconds:0.##} s",54,Muted);
                return;
            }
            Row($"Runde {front.Round}   ·   Ziel {Letter(front.Active)}   ·   Halte diesen Graben länger als der Gegner.",-23,Ivory);
            Row("Zur Einnahme den Abschnitt 10 s allein besetzen. Besitz bleibt bestehen.",3,Muted);
            Row("Nach 75 s wechselt das Ziel. Bei Gleichstand erhält niemand einen Punkt.",30,Muted,16);
            Row("15 s Vorlauf für das nächste Ziel   ·   Zwei Rundensiege entscheiden",61,Brass);
        }
        else if (session.Match.Campaign is { } run)
        {
            var m=run.Mission;
            if (duel!=null)
            {
                Row($"1 gegen 1   ·   {m.Name}",-16,Brass,20);
                Row(m.Task(Player),17,Ivory);
                Row(run.Result,53,Muted);
                return;
            }
            if (run.Serre is { } progress)
            {
                DrawSerreDialog(c,run,progress);
                return;
            }
            Row(m.Task(Player),-29,Ivory,18);
            string Extra(bool met) => !view.Finished ? "+  " : run.Stars>0 && met ? "✓  " : "–  ";
            Row(Extra(run.Fast)+m.FirstGoal(Player),-6,Brass);
            Row(Extra(run.Bonus)+m.SecondGoal(Player),16,Brass);
            if (m.IsWinter || m.IsNimy) Row(view.Finished ? run.Result : m.Rule,39,Ivory,15);
            else if (briefing) Row(m.History,39,Ivory,15);
            string info=m.Opponent ? $"Gegner   {Level}" : "Ohne Gegner";
            if (m.Limit>0) info+=$"   ·   Zeitlimit {m.Limit} s";
            Row(!view.Finished ? info+"   ·   Rechtsklick auf Zielbuchstaben" :
                run.Stars>0 ? $"{run.Stars}/3 Sterne   ·   {recordMessage}" :
                m.Id==Chapter.Pozieres ? $"Punkte   {view.Score} zu {view.RivalScore}" :
                m.IsWinter || m.IsNimy ? "Keine Sterne   ·   Erneut versuchen" : "Zeit abgelaufen   ·   Erneut versuchen",62,Muted,16);
        }
    }
}
