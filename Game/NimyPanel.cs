using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    private bool NimyRoster => Location.IsNimy && EntryCount==0;
    private static readonly Kind[] NimyGroups=[Kind.Infantry,Kind.Pioneer,Kind.Nest];
    private Rect2 RosterButton(int i) => new(8+i*54,ListHeader,51,39);

    private void DrawNimyDialog(Vector2 c)
    {
        void Row(string s,int y,Color ink,int size=16) => Text(s,c.X,c.Y+y,size,ink,true);
        string title=view.Finished ? view.Outcome : !briefing ? "Pause" :
            Practice ? "Du steuerst beide Seiten" : $"Brückenherrschaft   ·   {Battle.VictoryScore} Punkte";
        Title(title,c.X,c.Y-75,33,Ivory,true);
        Line(c+new Vector2(-305,-54),c+new Vector2(305,-54),Hairline);
        if (view.Finished)
        {
            string reason=view.BridgeElimination ? view.Outcome switch
            {
                "Sieg" => "Der Gegner hat keine Infanterie und keine Pioniere mehr.",
                "Niederlage" => "Du hast keine Infanterie und keine Pioniere mehr.",
                _ => "Beide Seiten haben ihre Infanterie und Pioniere verloren."
            } : $"Punkteziel von {Battle.VictoryScore} erreicht";
            Row($"Brückenherrschaft   ·   {view.Score} zu {view.RivalScore} Punkten",-29,Ivory,18);
            DrawObjectiveScores(c,view.Bridges.Count);
            Row(reason,63,Brass);
            return;
        }
        if (Practice)
        {
            Row($"Aufstellung {Lobby.NimyLayoutName(PracticeSetup)}   ·   Ohne Wertung und Zeitlimit",-27,Brass,17);
            Row("F3 wechselt die Seite. Bereits erteilte Aufträge bleiben bestehen.",-3,Ivory);
            Row("Übe die Einnahme der Brückenköpfe A bis C und der Kreuzung D.",21,Ivory);
            Row("Lege mit einem Pionier eine Ladung und entschärfe sie von der Gegenseite.",44,Ivory);
        }
        else
        {
            Row("Halte A, B oder C sechs Sekunden allein, um den Brückenkopf einzunehmen.",-27,Ivory,17);
            Row("Jeder offene Übergang bringt 1 Punkt pro Sekunde, solange der Brückenkopf sicher ist.",-3,Ivory);
            Row("Ein Gegenangriff im Ziel stoppt die Punkte. Die Kreuzung D zählt nicht.",21,Ivory);
            Row("Bewahre deine Infanterie und Pioniere. Verlierst du alle, endet die Partie sofort.",44,Brass);
        }
        Row("F8   Brücken und Pioniere      Tab   Lagekarte      F2   Autonomie      F1   Tasten",69,Muted,14);
    }

    private void DrawNimyRoster()
    {
        Text("EINSATZGRUPPE",9,ListHeader-12,12,Brass);
        for (int i=0;i<NimyGroups.Length;i++)
        {
            var kind=NimyGroups[i];
            var button=RosterButton(i);
            int count=view.Own.Count(p=>p.Kind==kind);
            if (count==0) continue;
            bool selected=view.Own.Any(p=>p.Kind==kind && session.Selection.Contains(p.Id));
            Fill(button,button.HasPoint(cursor) ? Hover : selected ? Active : Slate);
            Frame(button,selected ? Mine : Trim);
            Picture(kind,button.Position+new Vector2(16,19),31);
            Text(count.ToString(),button.End.X-12,button.Position.Y+24,13,selected ? Mine : Ivory,true);
        }
    }

    private bool PickNimyGroup(bool extend)
    {
        for (int i=0;i<NimyGroups.Length;i++)
        {
            if (!RosterButton(i).HasPoint(cursor)) continue;
            var ids=view.Own.Where(p=>p.Kind==NimyGroups[i] && p.Ready(view.Tick)).Select(p=>p.Id).ToArray();
            if (ids.Length==0) return false;
            Choose(null);
            session.Select(ids,extend);
            return true;
        }
        return false;
    }

    private bool bridgesOpen;
    private bool BridgePanelVisible => Location.IsNimy && bridgesOpen && !Stopped && !Tactical && !attackOpen;
    private Rect2 BridgePanel => new(Size.X-473,Header+8,462,218);
    private Rect2 PickEngineer => new(BridgePanel.End.X-222,BridgePanel.Position.Y+10,170,28);
    private Rect2 CloseBridges => new(BridgePanel.End.X-42,BridgePanel.Position.Y+10,30,28);
    private Rect2 BridgeRow(int i) => new(BridgePanel.Position+new Vector2(12,46+i*46),new(438,42));
    private Rect2 BridgeControl(int i,int slot) =>
        new(BridgeRow(i).Position+new Vector2(169+136*slot,4),new(130,33));

    private void DrawBridgeButton()
    {
        float left=SupplyPlate.Position.X+14;
        var observer=view.Own.FirstOrDefault(p=>p.Kind.GroundTroop()) ?? view.Own.FirstOrDefault();
        Title(view.Mist>0 ? "Dunst" : "Klare Sicht",left,29,16,Ivory);
        if (observer!=null) Text(observer.Kind==Kind.HQ ? $"HQ-Sicht {observer.Sight}" : $"Sicht {observer.Sight} Felder",left,46,13,Brass);
        var button=SupplyPlate.Grow(-7);
        button.Position+=Vector2.Right*113;
        button.Size-=Vector2.Right*113;
        Fill(button,SupplyPlate.HasPoint(cursor) || BridgePanelVisible ? Hover : Slate);
        Frame(button,Brass);
        Text("F8   Brücken",button.GetCenter().X,37,16,Ivory,true);
    }

    private BridgeAction? SpanAction(int i,int slot)
    {
        var span=view.Bridges[i];
        if (span.Destroyed) return slot==0 ? BridgeAction.Repair : null;
        if (slot==0)
            return i==1 ? null : span.Open ? BridgeAction.Close : BridgeAction.Open;
        if (!span.Prepared) return BridgeAction.Prepare;
        return span.Charge==Player ? BridgeAction.Detonate : BridgeAction.Disarm;
    }

    private string? BridgeError(int index,BridgeAction action)
    {
        if (BridgeState.Error(view.Bridges,index,Player,action) is string reason) return reason;
        if (session.PlannedBridge(index)!=null) return "Im Plan · „Zurück“ entfernt den letzten Auftrag";
        if (view.Own.Any(p=>p.Assignment is BridgeWork job && job.Index==index)) return "Auftrag läuft · Halt bricht ihn ab";
        if (!view.Own.Any(p=>p.Kind==Kind.Pioneer && session.Selection.Contains(p.Id))) return "Zuerst Pionier wählen";
        return null;
    }

    private void DrawBridgePanel()
    {
        var area=BridgePanel;
        Plate(area);
        var engineer=view.Own.FirstOrDefault(p=>p.Kind==Kind.Pioneer && session.Selection.Contains(p.Id));
        int available=view.Own.Count(p=>p.Kind==Kind.Pioneer);
        void Button(Rect2 box,string label,bool enabled,Color color)
        {
            Fill(box,enabled && box.HasPoint(cursor) ? Hover : Slate);
            Frame(box,enabled ? Bronze : Trim);
            Text(label,box.GetCenter().X,box.GetCenter().Y+5,14,enabled ? color : Muted,true);
        }
        Title("Übergänge",area.Position.X+15,area.Position.Y+30,19,Brass);
        Button(PickEngineer,available==0 ? "Kein Pionier" : engineer==null ? "Pionier wählen" :
            available>1 ? "Nächster Pionier" : "Zum Pionier",available>0,Mine);
        Button(CloseBridges,"×",true,Ivory);
        string hint=available==0 ? "Keine eigenen Pioniere mehr im Feld." :
            engineer==null ? "Pionier wählen und am gewünschten Übergang einsetzen." :
            "Der Pionier sucht einen freien Arbeitsplatz am Ufer.";
        for (int i=0;i<3;i++)
        {
            var row=BridgeRow(i);
            var span=view.Bridges[i];
            var crew=view.Own.FirstOrDefault(p=>p.Assignment is BridgeWork job && job.Index==i);
            if (row.HasPoint(cursor)) Fill(row,Slate);
            Text($"{Letter(i)}   {Nimy.Name(i)}",row.Position.X+5,row.Position.Y+16,15,Ivory);
            int secondsLeft=(span.Remaining+Battle.TicksPerSecond-1)/Battle.TicksPerSecond;
            string state=session.PlannedBridge(i) is {} draft ? $"Plan · {BridgeWork.Label(draft)}" :
                span.Waiting ? "Wartet · Brücke belegt" :
                span.Work is {} work ? $"{BridgeWork.Label(work)} · {secondsLeft} s" :
                crew!=null ? "Anmarsch" : span.Status+(span.Prepared ? " · Ladung" : "");
            Text(state,row.Position.X+5,row.Position.Y+35,13,span.Open ? Mine : Brass);
            if (span.Work!=null) Fill(new(row.Position.X,row.End.Y-2,164*span.Progress,2),Mine);
            if (row.HasPoint(cursor)) hint="Name anklicken, um den Übergang zu sehen.";
            for (int slot=0;slot<2;slot++)
            {
                var box=BridgeControl(i,slot);
                if (SpanAction(i,slot) is not {} action)
                {
                    if (i==1 && slot==0) Text("Feste Brücke",box.GetCenter().X,box.GetCenter().Y+5,14,Muted,true);
                    continue;
                }
                string? error=BridgeError(i,action);
                int seconds=BridgeWork.Duration(action)/Battle.TicksPerSecond;
                Button(box,$"{BridgeWork.Label(action)} · {seconds} s",error==null,
                    action==BridgeAction.Detonate ? Enemy : Ivory);
                if (box.HasPoint(cursor)) hint=error ?? action switch
                {
                    BridgeAction.Close or BridgeAction.Detonate=>"Der Übergang muss frei sein. Ein Weg bleibt immer offen.",
                    BridgeAction.Prepare=>"Erst nach dem Legen der Ladung kannst du sprengen.",
                    BridgeAction.Repair=>"Der Behelfsübergang wird nach der Reparatur passierbar.",
                    BridgeAction.Disarm=>"Der Pionier entfernt die gegnerische Ladung.",
                    _=>"Die Brücke wird nach dem Öffnen passierbar."
                };
            }
        }
        Text(hint,area.Position.X+16,area.End.Y-13,14,Brass);
    }

    private void ToggleBridges()
    {
        bridgesOpen=!bridgesOpen;
        if (bridgesOpen)
        {
            Choose(null);
            attackOpen=false;
        }
        hud.QueueRedraw();
    }

    private bool BridgeClick(bool right)
    {
        if (!Location.IsNimy) return false;
        if (SupplyPlate.HasPoint(cursor))
        {
            if (!right) ToggleBridges();
            return true;
        }
        if (!BridgePanelVisible || !BridgePanel.HasPoint(cursor)) return false;
        if (right || CloseBridges.HasPoint(cursor)) ToggleBridges();
        else if (PickEngineer.HasPoint(cursor))
        {
            var candidates=view.Own.Where(p=>p.Kind==Kind.Pioneer).OrderBy(p=>p.Id).ToArray();
            if (candidates.Length==0) Notify("Keine Pioniere mehr im Feld");
            else
            {
                int next=(Array.FindIndex(candidates,p=>session.Selection.Contains(p.Id))+1)%candidates.Length;
                SelectPiece(candidates[next]);
                Center(candidates[next].Cell);
            }
        }
        else for (int i=0;i<3;i++)
        {
            if (!BridgeRow(i).HasPoint(cursor)) continue;
            for (int slot=0;slot<2;slot++)
            {
                if (!BridgeControl(i,slot).HasPoint(cursor) || SpanAction(i,slot) is not {} action) continue;
                string? error=BridgeError(i,action) ??
                    session.Submit(new(PlayerAction.Bridge,(int)action,i,[..session.Selection]));
                string state=session.Planning ? "geplant" : duel!=null ? "vorgemerkt" : "beauftragt";
                Notify(error ?? $"{Nimy.Name(i)} · {BridgeWork.Label(action)} {state}");
                view=session.View;
                return true;
            }
            Center(new(Nimy.Axis(i),Nimy.CanalY));
        }
        return true;
    }
}
