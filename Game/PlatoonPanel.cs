using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    internal static Rect2 ReinforceButton(Rect2 row) => new(row.End.X-29,row.Position.Y+5,24,28);
    private readonly System.Collections.Generic.Dictionary<int,PlatoonProgress> progress=[];
    private BattleView? progressView;
    private PlatoonProgress MissionProgress(Platoon group)
    {
        if (!ReferenceEquals(progressView,view))
        {
            progress.Clear();
            progressView=view;
        }
        if (progress.TryGetValue(group.Number,out var label)) return label;
        var status=group.Progress(view);
        if (view.Members(group.Number).Any(p=>p.Joining && p.Waiting))
            status=new("Kein sicherer Weg",Blocked:true);
        else if (group.Leader is int id && group.Order is { } job)
        {
            var leader=view.Own.Single(p=>p.Id==id);
            if (leader.PausedByPlatoon) status=new("Hält · Fortsetzen");
            else if (view.Members(group.Number).Any(p=>p.FightingOnMarch)) status=new("Im Feuergefecht");
            else if (status.Approaching &&
                Battle.PreviewWalk(view,leader,job.Goal,job.Zone>=0 ? job.Zone : null) is { Ticks:>0 } trip)
            {
                int seconds=(trip.Ticks+Battle.TicksPerSecond-1)/Battle.TicksPerSecond;
                string target=job.Zone>=0 ? $"Auf {(char)('A'+job.Zone)}" : "Rückt vor";
                status=status with { Text=$"{target} · ca. {seconds} s" };
            }
        }
        return progress[group.Number]=status;
    }

    private string PlatoonDetail(Platoon group)
    {
        var members=view.Members(group.Number).ToArray();
        int detached=members.Count(p=>!p.CanTakeMission);
        var status=MissionProgress(group);
        string info=$"{group.Number}. Zug · Kampfkraft {group.CombatPercent(members)} % · {status.Text}";
        if (status.ReportedWaiting>0) info+=" auf freien Platz";
        int waiting=members.Count(p=>p.Waiting || p.WaitFor!=null)-status.ReportedWaiting;
        if (waiting>0)
        {
            string count=waiting==1 ? "1 wartet" : $"{waiting} warten";
            info+=" · "+count+(status.ReportedWaiting>0 ? " zusätzlich" : "")+" auf freien Platz";
        }
        if (detached>0) info+=$" · {detached} mit Einzelauftrag";
        int march=members.Count(p=>p.Joining);
        info+=$" · Ist {members.Length} / Soll {group.Strength.Length}";
        if (Location.FixedRoster) return $"{info} · {march} unterwegs";
        int ordered=view.Training.Values.SelectMany(t=>t.Batches).Where(b=>b.PlatoonNumber==group.Number).Sum(b=>b.Count);
        return $"{info} · {ordered} bestellt · {march} unterwegs";
    }

    private bool CanReinforce(Platoon group) => !Location.FixedRoster && view.Missing(group).Any();

    private void DrawPlatoon(Platoon group,Rect2 r)
    {
        var members = view.Members(group.Number).ToArray();
        int selected=members.Count(p=>session.Selection.Contains(p.Id));
        var pos = r.Position;
        Fill(r,r.HasPoint(cursor) ? Hover : Active);
        Frame(r,selected==members.Length ? Mine : Trim);
        if (selected>0) Fill(new(pos,new Vector2(3,r.Size.Y)),Mine);
        bool missing=CanReinforce(group);
        string label=missing ?
            $"{group.Number}. {PlatoonCount(members.Length,selected,group.Strength.Length)} · {group.CombatPercent(members)} %" :
            PlatoonLabel(group,members,selected);
        PlatoonText(label,pos.X+7,pos.Y+15,11,Brass,maxWidth:r.Size.X-(missing ? 40 : 14));
        if (missing)
        {
            var button=ReinforceButton(r);
            Fill(button,button.HasPoint(cursor) ? Hover : Slate);
            Frame(button,Brass);
            Text("+",button.GetCenter().X,button.GetCenter().Y+6,18,Brass,true);
        }
        PlatoonText(MissionProgress(group).Text,pos.X+7,pos.Y+31,11,Ivory,maxWidth:r.Size.X-(missing ? 40 : 14));
    }

    private void PickPlatoon(int number,bool extend,bool center)
    {
        var ids=view.Members(number).Select(p=>p.Id);
        // Add missing members of a partial selection. A second Shift-click
        // removes a complete platoon.
        if (extend && !ids.All(session.Selection.Contains)) ids=ids.Except(session.Selection);
        session.Select(ids,extend);
        if (center) CenterSelection();
    }

    // A digit consumes B or Z even if the requested number is vacant.
    private enum Chord { Up, Held, Used }
    private Chord zKey,bKey;
    private bool FormationShortcut(InputEvent input)
    {
        if (Stopped || input is InputEventMouseButton { Pressed:true })
        {
            zKey=bKey=Chord.Up;
            return false;
        }
        if (input is not InputEventKey { Echo:false } key) return false;
        if (key.Keycode is Key.Z or Key.B)
        {
            bool isBattery=key.Keycode==Key.B;
            ref var chord=ref (isBattery ? ref bKey : ref zKey);
            bool tapped=!key.Pressed && chord==Chord.Held && !HasCommandModifier(key);
            chord=key.Pressed && !HasCommandModifier(key) ? Chord.Held : Chord.Up;
            if (key.Pressed)
            {
                if (isBattery) zKey=Chord.Up;
                else bKey=Chord.Up;
            }
            if (tapped)
            {
                if (isBattery) BuildCard(Kind.Balloon);
                else CommandKey(key);
            }
            return true;
        }
        if (zKey==Chord.Up && bKey==Chord.Up || !key.Pressed || key.Keycode==Key.Shift) return false;
        if (key.Keycode is <Key.Key0 or >Key.Key9 || HasCommandModifier(key))
        {
            zKey=bKey=Chord.Up;
            return false;
        }
        int number=key.Keycode==Key.Key0 ? 10 : (int)key.Keycode-(int)Key.Key0;
        if (bKey!=Chord.Up)
        {
            bKey=Chord.Used;
            PickBattery(number,key.ShiftPressed,false);
            return true;
        }
        zKey=Chord.Used;
        int row=Array.FindIndex(view.Platoons,g=>g.Number==number);
        if (row<0)
            Notify($"Zug {number} ist nicht aufgestellt");
        else
        {
            Choose(null);
            PickPlatoon(number,key.ShiftPressed,false);
            RevealRow(row);
        }
        return true;
    }

    internal enum Management { Enlist, Detach, Defend, Tactic, Recall, Reinforce, Disband }
    private static readonly OrderButton[] administration =
    [
        new(null,"Zug bilden / unterstellen",Key.None,"Bis zu zwölf freie Fußtrupps wählen oder einem Zug zuweisen.",Action:Management.Enlist),
        new(null,"Herauslösen",Key.None,"Markierte Mitglieder aus ihrem Zug nehmen.",Action:Management.Detach),
        new(null,"Gebiet verteidigen",Key.None,"Im Umkreis von sechs Feldern in Deckung gehen. Freie Häuser werden beim nächsten Auftrag verlassen.",Action:Management.Defend),
        new(null,"Taktik",Key.None,"Klicken, um die Marschtaktik dieses Zugs zu wechseln.",Action:Management.Tactic),
        new(null,"Sicherung zurückrufen",Key.None,"Die Sicherung bricht den Kampf ab und sucht einen sicheren Weg zum Zug.",Action:Management.Recall),
        new(null,"Verluste ersetzen",Key.None,"Alle Verluste einmalig nachbestellen.",Action:Management.Reinforce),
        new(null,"Zug auflösen",Key.None,"Trupps freigeben. Offene Aufträge für Infanterie, Scharfschützen und Flammenwerfer stornieren.",Action:Management.Disband)
    ];

    private Platoon? FocusedPlatoon()
    {
        var selected = view.Platoons.Where(g=>view.Members(g.Number).Any(p=>session.Selection.Contains(p.Id))).ToArray();
        return selected.Length==1 ? selected[0] : null;
    }

    private bool CanEnlist => view.Own.Any(p=>session.Selection.Contains(p.Id) && p.Kind.GroundTroop() &&
        p.PlatoonNumber==null);

    private void EnlistAt(int memberId) => Manage(Management.Enlist,memberId);

    private void Manage(Management action, int? recipient=null)
    {
        var group = FocusedPlatoon();
        var ids = session.Selection.ToHashSet();
        if (recipient is int leader) ids.Add(leader);
        var selected = view.Own.Where(p=>ids.Contains(p.Id)).ToArray();
        int n = group?.Number ?? 0;
        var error = action switch
        {
            Management.Enlist => session.Submit(new(PlayerAction.Enlist,Units:[..ids])),
            _ when group==null => "Mitglieder genau eines Zugs wählen",
            Management.Detach => session.Submit(new(PlayerAction.Detach,n,Units:[..selected.Select(p=>p.Id)])),
            Management.Defend => session.Submit(new(PlayerAction.Defend,n)),
            Management.Tactic => session.Submit(new(PlayerAction.Tactic,n,(int)(group.Tactic switch
            {
                MarchTactic.Closed => MarchTactic.Flexible,
                MarchTactic.Flexible => MarchTactic.Objective,
                MarchTactic.Objective => MarchTactic.Bounding,
                _ => MarchTactic.Closed
            }))),
            Management.Recall => session.Submit(new(PlayerAction.Recall,n)),
            Management.Reinforce => session.Submit(new(PlayerAction.Reinforce,n)),
            Management.Disband => session.Submit(new(PlayerAction.Disband,n)),
            _ => "Unbekannter Auftrag"
        };
        var label = administration.Single(o=>o.Action==action).Caption;
        RecordInput(view.Tick,label,ids,error ?? "OK",training:action==Management.Reinforce);
        view = session.View;
        if (duel!=null)
        {
            Notify(error ?? $"{label} · vorgemerkt");
            return;
        }
        if (error==null && action==Management.Tactic)
        {
            expanded=OrderMenu.Platoon;
            label+=" · "+FocusedPlatoon()!.TacticLabel;
        }
        if (error==null && action==Management.Enlist && FocusedPlatoon() is Platoon formed)
        {
            session.Select(view.Members(formed.Number).Select(p=>p.Id),false);
            RevealRow(Array.IndexOf(view.Platoons,formed));
        }
        Notify(error ?? (session.Planning ? $"{label} · geplant" : $"{label} · bestätigt"));
    }

    private string ReplacementCost(Batch[] missing) => view.UnlimitedSupply ? "kostenlos" :
        $"{missing.Sum(b=>b.Kind.Info().Cost*b.Count)} Nachschub";

    private static string ReplacementUnits(Batch[] missing)
    {
        int count=missing.Sum(b=>b.Count);
        string squads=count==1 ? "1 Trupp" : $"{count} Trupps";
        return squads;
    }

    private bool ListedRole(Kind kind) => !Location.FixedRoster || Location.Allows(Player,kind) ||
        Commands.Platoon?.Group.Strength.Contains(kind)==true;

    private int StrengthHeight => Location.FixedRoster && Commands.Platoon!=null ?
        88+18*Recruits.Count(ListedRole) : 178;
    private void DrawStrength()
    {
        var r = MenuArea;
        float x = r.Position.X+14, y = r.End.Y-StrengthHeight;
        Line(new(x,y),new(r.End.X-14,y),Trim);
        if (FocusedPlatoon() is not Platoon group)
        {
            Text("SO BILDEST DU EINEN ZUG",x,y+28,14,Brass);
            Text("Trupps auswählen, dann Umschalt",x,y+55,14,Ivory);
            Text("+ Rechtsklick auf die Zugzeile.",x,y+76,14,Ivory);
            Text("Oder freie Trupps gruppieren.",x,y+97,14,Ivory);
            Text("M   Position     U   Patrouille",x,y+128,14,Mine);
            Text("Z   Einnahme     T   Rückzug",x,y+150,14,Mine);
            return;
        }
        var missing = view.Missing(group).ToArray();
        var decision=group.Decision;
        PlatoonText($"{group.Number}. Zug  ·  {group.Order?.Label ?? "Sammeln"}",x,y+22,12,Brass,maxWidth:152);
        Text(Location.FixedRoster ? "Ist    Soll" : "Ist    Soll    Bestellt",x+158,y+22,12,Patina);
        foreach (var kind in Recruits)
        {
            if (!ListedRole(kind)) continue;
            y+=decision==null ? 22 : 18;
            Text(kind.Info().Name,x,y+22,14,Ivory);
            Text(view.Members(group.Number).Count(p=>p.Kind==kind).ToString(),x+165,y+22,14,Mine,true);
            Text(group.Strength.Count(k=>k==kind).ToString(),x+201,y+22,14,Ivory,true);
            if (!Location.FixedRoster) Text(view.Pending(group.Number,kind).ToString(),x+249,y+22,14,Patina,true);
        }
        string losses=Location.IsVerdun ? "Verstärkung über die Forts" :
            Location.FixedRoster ? "Keine Nachbestellungen" :
            missing.Length>0 ? $"{ReplacementUnits(missing)}  ·  {ReplacementCost(missing)}" : "Soll gedeckt";
        int moving=view.Members(group.Number).Count(p=>p.Joining);
        if (moving>0) losses+=$" · {moving} unterwegs";
        bool retreat=group.Order?.Task==Mission.Retreat;
        bool split=group.Screen!=null || group.Bound!=null || retreat;
        Text(losses,x,y+(split || decision!=null ? 42 : 51),moving>0 ? 12 : 13,Brass,maxWidth:r.Size.X-28);
        if (retreat)
            Text(group.Status(view),x,y+61,13,Mine);
        if (group.Screen is { } contact)
        {
            int count=contact.Detail.Length;
            string task=group.Returning!=null ? "Rückkehr" : "Sicherung";
            Text($"Hauptteil {view.Members(group.Number).Count()-count}    ·    {task} {count}",x,y+61,13,Mine);
        }
        if (group.Bound is { } bound)
        {
            string task=bound.CheckingRoute ? "bereit" : "rückt vor";
            Text($"{bound.MovingName} {task} · {bound.Moving.Length}     {bound.CoverName} sichert · {bound.Covering.Length}",x,y+61,13,Mine);
        }
        if (group.Bound is { CheckingRoute:true })
            Text("Zug prüft den Marschweg",x,r.End.Y-8,13,Ivory);
        else if (decision!=null)
            Text($"{decision.Choice.Label}  ·  {decision.Reason}",x,r.End.Y-8,13,Ivory,maxWidth:r.Size.X-24);
    }
}
