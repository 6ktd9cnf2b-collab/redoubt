using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    internal static Rect2 PlatoonButton(Rect2 row) => new(row.End.X-31,row.End.Y-22,28,20);
    private readonly System.Collections.Generic.Dictionary<int,string> progress=[];
    private BattleView? progressView;
    private string MissionProgress(Platoon group)
    {
        if (!ReferenceEquals(progressView,view))
        {
            progress.Clear();
            progressView=view;
        }
        if (progress.TryGetValue(group.Number,out var label)) return label;
        string status=group.Status(view);
        if (group.Leader is int id && group.Order is { } job)
        {
            var leader=view.Own.Single(p=>p.Id==id);
            if (leader.Halted) status="Hält · Fortsetzen";
            else if (view.Members(group.Number).Any(p=>p.FightingOnMarch)) status="Im Feuergefecht";
            else if (status==job.Label || status==job.Label+" einnehmen")
            {
                if (job.Task is Mission.Capture or Mission.Position &&
                    Battle.PreviewWalk(view,leader,job.Goal,job.Zone>=0 ? job.Zone : null) is { Ticks:>0 } trip)
                {
                    int seconds=(trip.Ticks+Battle.TicksPerSecond-1)/Battle.TicksPerSecond;
                    status=(job.Zone>=0 ? $"Auf {(char)('A'+job.Zone)}" : "Rückt vor")+$" · ca. {seconds} s";
                }
            }
        }
        return progress[group.Number]=status;
    }

    private string PlatoonDetail(Platoon group)
    {
        var members=view.Members(group.Number).ToArray();
        int detached=members.Count(p=>p.Id!=group.Leader && !p.CanTakeMission);
        int waiting=members.Count(p=>p.Waiting || p.WaitFor!=null);
        string info=$"{group.Number}. Zug · {MissionProgress(group)}";
        if (detached>0) info+=$" · {detached} mit Einzelauftrag";
        if (waiting>0) info+=$" · {waiting} warten auf freien Platz";
        return info+" · Doppelklick zentriert";
    }

    private void DrawPlatoon(Platoon group,Rect2 r)
    {
        var members = view.Members(group.Number).ToArray();
        int selected=members.Count(p=>session.Selection.Contains(p.Id));
        var leader = members.FirstOrDefault(p=>p.Id==group.Leader);
        var tint = leader==null ? Enemy : Brass;
        var pos = r.Position;
        Fill(r,r.HasPoint(cursor) ? Hover : Active);
        Frame(r,selected==members.Length ? Mine : Trim);
        if (selected>0) Fill(new(pos,new Vector2(3,r.Size.Y)),Mine);
        PlatoonText($"{group.Number}. Zug   {PlatoonCount(members.Length,selected)}",pos.X+10,pos.Y+15,11,tint);
        PlatoonText(Location.IsWinter && leader!=null ? $"St. {leader.Grade+1}" : leader?.Name switch { "Second Lieutenant"=>"2nd Lt", "Oberleutnant"=>"Oblt.",
            "Lieutenant"=>"Lt", "Hauptmann"=>"Hptm.", "Leutnant"=>"Lt.", "Captain"=>"Capt.", _=>"–" },
            r.End.X-22,pos.Y+15,11,Patina,true);
        string status=group.Offer is { } offer ? offer.Destination is int n ? $"Zu Zug {n} wechseln" :
            "Offizier verfügbar" : MissionProgress(group);
        PlatoonText(status,pos.X+7,pos.Y+31,11,group.Offer!=null ? Mine : Ivory,maxWidth:r.Size.X-(leader==null ? 39 : 14));
        if (leader==null) PlanButton(PlatoonButton(r),group.Offer!=null ? "!" : "…",group.Offer!=null);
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

    // Defer a lone Z until release. A digit consumes the chord even if
    // the number is vacant, so selection never issues a capture or build.
    private enum ZKey { Up, Held, Used }
    private ZKey zKey;
    private bool PlatoonShortcut(InputEvent input)
    {
        if (Location.IsWinter && !Location.WinterExercise) return false;
        if (Stopped || input is InputEventMouseButton { Pressed:true })
        {
            zKey=ZKey.Up;
            return false;
        }
        if (input is not InputEventKey { Echo:false } key) return false;
        if (key.Keycode==Key.Z)
        {
            bool capture=!key.Pressed && zKey==ZKey.Held;
            zKey=key.Pressed && !HasCommandModifier(key) ? ZKey.Held : ZKey.Up;
            if (capture && !HasCommandModifier(key)) CommandKey(key);
            return true;
        }
        if (zKey==ZKey.Up || !key.Pressed || key.Keycode==Key.Shift) return false;
        if (key.Keycode is <Key.Key0 or >Key.Key9 || HasCommandModifier(key))
        {
            zKey=ZKey.Up;
            return false;
        }
        zKey=ZKey.Used;
        int number=key.Keycode==Key.Key0 ? 10 : (int)key.Keycode-(int)Key.Key0;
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

    internal enum Management { Enlist, Detach, Defend, Tactic, Recall, Commission, Reinforce, Disband }
    private static readonly OrderButton[] administration =
    [
        new(null,"Zug bilden / unterstellen",Key.None,"Einen Offizier und bis zu zwölf Fußtrupps wählen.",Action:Management.Enlist),
        new(null,"Herauslösen",Key.None,"Markierte Mitglieder aus ihrem Zug nehmen. Der Offizier bleibt.",Action:Management.Detach),
        new(null,"Gebiet verteidigen",Key.None,"Im Umkreis von sechs Feldern in Deckung gehen. Freie Häuser werden beim nächsten Auftrag verlassen.",Action:Management.Defend),
        new(null,"Taktik",Key.None,"Klicken, um die Marschtaktik dieses Zugs zu wechseln.",Action:Management.Tactic),
        new(null,"Sicherung zurückrufen",Key.None,"Die Sicherung bricht den Kampf ab und sucht einen sicheren Weg zum Offizier.",Action:Management.Recall),
        new(null,"Offizier zuweisen",Key.None,"Mit einem führungslosen Zug einen freien Offizier markieren.",Action:Management.Commission),
        new(null,"Verluste ersetzen",Key.None,"Alle Verluste einmalig nachbestellen. Fehlt der Offizier, kommt er zuerst.",Action:Management.Reinforce),
        new(null,"Zug auflösen",Key.None,"Trupps freigeben. Offene Aufträge für Infanterie, Scharfschützen und Flammenwerfer stornieren.",Action:Management.Disband)
    ];

    private Platoon? FocusedPlatoon()
    {
        var selected = view.Platoons.Where(g=>view.Members(g.Number).Any(p=>session.Selection.Contains(p.Id))).ToArray();
        return selected.Length==1 ? selected[0] : null;
    }

    private bool CanEnlist => view.Own.Any(p=>session.Selection.Contains(p.Id) && p.Kind.GroundTroop() &&
        p.Kind!=Kind.Officer && p.PlatoonNumber==null);

    private void EnlistAt(int officerId) => Manage(Management.Enlist,officerId);

    private void Manage(Management action, int? recipient=null)
    {
        var group = FocusedPlatoon();
        var ids = session.Selection.ToHashSet();
        if (recipient is int leader) ids.Add(leader);
        var selected = view.Own.Where(p=>ids.Contains(p.Id)).ToArray();
        var officer = selected.FirstOrDefault(p=>p.Kind==Kind.Officer && p.PlatoonNumber==null);
        int n = group?.Number ?? 0;
        var error = action switch
        {
            Management.Enlist => session.Submit(new(PlayerAction.Enlist,Units:[..ids])),
            _ when group==null => "Mitglieder genau eines Zugs wählen",
            Management.Detach => session.Submit(new(PlayerAction.Detach,n,Units:[..selected.Where(p=>p.Kind!=Kind.Officer).Select(p=>p.Id)])),
            Management.Defend => session.Submit(new(PlayerAction.Defend,n)),
            Management.Tactic => session.Submit(new(PlayerAction.Tactic,n,(int)(group.Tactic switch
            {
                MarchTactic.Closed => MarchTactic.Flexible,
                MarchTactic.Flexible => MarchTactic.Objective,
                MarchTactic.Objective => MarchTactic.Bounding,
                _ => MarchTactic.Closed
            }))),
            Management.Recall => session.Submit(new(PlayerAction.Recall,n)),
            Management.Commission when officer!=null && selected.Count(p=>p.Kind==Kind.Officer)==1 =>
                session.Submit(new(PlayerAction.Replace,n,Units:[officer.Id])),
            Management.Commission => "Einen freien Offizier hinzuwählen",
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
            routes.Clear();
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
        Notify(error ?? $"{label} · bestätigt");
        routes.Clear();
    }

    private string ReplacementCost(Batch[] missing) => view.UnlimitedSupply ? "kostenlos" :
        $"{missing.Sum(b=>b.Kind.Info().Cost*b.Count)} Nachschub";

    private static string ReplacementUnits(Batch[] missing)
    {
        int count=missing.Where(b=>b.Kind!=Kind.Officer).Sum(b=>b.Count);
        string squads=count==1 ? "1 Trupp" : $"{count} Trupps";
        return count==0 ? "Offizier" : missing[0].Kind==Kind.Officer ? $"Offizier + {squads}" : squads;
    }

    private const int StrengthHeight = 178;
    private void DrawStrength()
    {
        var r = MenuArea;
        float x = r.Position.X+14, y = r.End.Y-StrengthHeight;
        Line(new(x,y),new(r.End.X-14,y),Trim);
        if (FocusedPlatoon() is not Platoon group)
        {
            Text("SO BILDEST DU EINEN ZUG",x,y+28,14,Brass);
            Text("Trupps auswählen, dann Umschalt",x,y+55,14,Ivory);
            Text("+ Rechtsklick auf den Offizier.",x,y+76,14,Ivory);
            Text("Oder beim Offizier ausbilden.",x,y+97,14,Ivory);
            Text("M   Position     U   Patrouille",x,y+128,14,Mine);
            Text("Z   Einnahme     T   Rückzug",x,y+150,14,Mine);
            return;
        }
        var missing = view.Missing(group).ToArray();
        var decision=group.Decision;
        PlatoonText($"{group.Number}. Zug  ·  {group.Order?.Label ?? "Sammeln"}",x,y+22,12,Brass,maxWidth:152);
        Text("Ist    Soll    Bestellt",x+158,y+22,12,Patina);
        foreach (var kind in Recruits.Where(k=>k!=Kind.Officer))
        {
            y+=decision==null ? 22 : 18;
            Text(kind.Info().Name,x,y+22,14,Ivory);
            Text(view.Members(group.Number).Count(p=>p.Kind==kind).ToString(),x+165,y+22,14,Mine,true);
            Text(group.Strength.Count(k=>k==kind).ToString(),x+201,y+22,14,Ivory,true);
            Text(view.Pending(group.Number,kind).ToString(),x+249,y+22,14,Patina,true);
        }
        string losses=missing.Length>0 ? $"{ReplacementUnits(missing)}  ·  {ReplacementCost(missing)}" :
            group.Leader==null ? group.Status(view) : "Keine offenen Verluste";
        bool retreat=group.Order?.Task==Mission.Retreat;
        bool split=group.Screen!=null || group.Bound!=null || retreat;
        Text(losses,x,y+(split || decision!=null ? 42 : 51),13,Brass);
        if (retreat)
            Text(group.Status(view),x,y+61,13,Mine);
        if (group.Screen is { } contact)
        {
            int count=contact.Detail.Length;
            string task=group.Returning!=null ? "Rückkehr" : "Sicherung";
            Text($"Hauptteil {view.Members(group.Number).Count()-count-1} + Offizier    ·    {task} {count}",x,y+61,13,Mine);
        }
        if (group.Bound is { } bound)
        {
            string task=bound.CheckingRoute ? "bereit" : "rückt vor";
            Text($"{bound.MovingName} {task} · {bound.Moving.Length}     {bound.CoverName} sichert · {bound.Covering.Length}",x,y+61,13,Mine);
        }
        if (group.Bound is { CheckingRoute:true })
            Text("Offizier prüft den Marschweg",x,r.End.Y-8,13,Ivory);
        else if (decision!=null)
            Text($"{decision.Choice.Label}  ·  {decision.Reason}",x,r.End.Y-8,13,Ivory,maxWidth:r.Size.X-24);
    }
}
