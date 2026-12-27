using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    internal Kind? SelectedBlueprint => blueprint;
    private BattleView? batteryView;
    private Battery[] batteryRows=[];
    private Battery[] BatteryRows
    {
        get
        {
            if (!ReferenceEquals(batteryView,view))
            {
                batteryView=view;
                batteryRows=view.Batteries;
            }
            return batteryRows;
        }
    }

    private void PickBattery(int number,bool extend,bool center)
    {
        int row=Array.FindIndex(BatteryRows,b=>b.Number==number);
        if (row<0) { Notify($"Batterie {number} ist nicht aufgestellt"); return; }
        Choose(null);
        session.Select(BatteryRows[row].Guns.Select(p=>p.Id),extend);
        RevealRow(FirstBattery+row);
        if (center) CenterSelection();
    }

    private void DrawBattery(Battery battery,Rect2 rect)
    {
        bool selected=battery.Guns.All(p=>session.Selection.Contains(p.Id));
        bool over=rect.HasPoint(cursor);
        float x=rect.Position.X,y=rect.Position.Y;
        Fill(rect,over ? Hover : selected ? Active : Slate);
        Frame(rect,over ? Brass : selected ? Mine : Trim,selected ? 2 : 1);
        Picture(battery.Kind,new(x+17,y+18),27);
        Text(battery.Key,x+34,y+15,13,selected ? Mine : Brass);
        string name=battery.Kind switch { Kind.Light=>"Leicht",Kind.Field=>"Feld",_=>"Schwer" };
        Text(name,x+60,y+15,12,Ivory);
        Text(battery.Strength,x+rect.Size.X-22,y+15,12,Ivory,true);
        string task=battery.Guns.Any(p=>p.InTransit(view.Tick)) && battery.Fire==null ? "Verlegung" : battery.Task;
        Text(task,x+34,y+30,11,Muted,maxWidth:rect.Size.X-37);
        Strip(new(x+4,y+34),rect.Size.X-8,battery.Guns.Sum(p=>p.Health),Battery.Size(battery.Kind)*battery.Guns[0].Stats.Health);
    }

    private readonly List<(Battery Unit,Rect2 Box)> batteryLabels=[];
    private int? HoveredBattery => !Stopped && blueprint==null && !Targeting && drag==null && OnMap(cursor)
        ? batteryLabels.FirstOrDefault(b=>b.Box.HasPoint(cursor)).Unit?.Number : null;

    private void BatteryMarkers(List<Rect2> reserved)
    {
        foreach (var b in BatteryRows)
        {
            var visible=b.Guns.Select(Marker).Where(at=>InField(at) && !AttackOverlay.HasPoint(at)).ToArray();
            if (visible.Length==0) continue;
            var center=visible.Aggregate(Vector2.Zero,(sum,at)=>sum+at)/visible.Length;
            foreach (var offset in new Vector2[]{new(0,-40),new(0,25),new(0,-66),new(0,51),new(-74,-10),new(74,-10)})
            {
                var rect=new Rect2((center+offset-Vector2.Right*32).Round(),new(64,20));
                if (!FieldBounds.Encloses(rect) || reserved.Any(r=>r.Intersects(rect.Grow(3)))) continue;
                batteryLabels.Add((b,rect));
                reserved.Add(rect);
                break;
            }
        }
    }

    private void DrawBatteries()
    {
        foreach (var (b,rect) in batteryLabels)
        {
            bool selected=b.Guns.All(p=>session.Selection.Contains(p.Id));
            bool hot=HoveredBattery==b.Number;
            Fill(rect,hot ? Brass : selected ? Ivory : Ink);
            Frame(rect,selected || hot ? Ink : Mine);
            PlatoonText($"{b.Key} · {b.Strength}",rect.GetCenter().X,rect.GetCenter().Y+4,12,selected || hot ? Ink : Ivory,true);
        }
    }

    private static readonly OrderButton refillBattery=new(null,"Batterie auffüllen",Key.None,
        "Alle fehlenden Geschütze bei einer eigenen Waffenfabrik bestellen.");
    private static readonly OrderButton mergeBatteries=new(null,"Batterie zusammenführen",Key.None,
        "Ausgewählte gleichartige Batterien vereinen. Erst Vorschau prüfen, dann bestätigen.");
    private string? pendingMerge,mergeCaption;

    private void ManageBatteries(bool merge)
    {
        var ids=session.Selection.Order().ToArray();
        if (!merge)
        {
            Choose(null);
            var b=BatteryRows.Single(b=>b.Guns.Any(p=>session.Selection.Contains(p.Id)));
            var result=session.Submit(new(PlayerAction.RefillBattery,b.Number));
            Notify(result ?? (duel==null ? $"{b.Key} · {b.Missing} Ersatz bestellt" : "Ersatz vorgemerkt"));
        }
        else
        {
            var error=session.Match.PreviewBatteryMerge(Player,session.Selection,out string preview);
            string key=Player+" "+string.Join(',',ids)+" "+preview;
            if (error!=null) { Choose(null); Notify(error); return; }
            if (pendingMerge!=key || messageTime<=0)
            {
                pendingMerge=key;
                mergeCaption="Bestätigen · "+preview;
                Notify($"{preview} · Zum Zusammenführen erneut klicken");
                return;
            }
            Choose(null);
            var result=session.Submit(new(PlayerAction.MergeBatteries,Units:ids));
            Notify(result ?? (duel==null ? $"Zusammengeführt · {preview}" : "Zusammenführung vorgemerkt"));
        }
        view=session.View;
    }
}
