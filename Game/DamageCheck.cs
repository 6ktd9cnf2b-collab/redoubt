using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

internal sealed partial class Landscape
{
    internal void CheckWeathering(BattleView start)
    {
        var site=DamageDrill.Field;
        var hit=Explosion.Create(site,default,Kind.Field,1,1);
        var state=start with { Tick=1, Explosions=[hit], ShellCraters=[site] };
        Update(state,start);
        if (ChangedPatches==0 || HitsAt(site)!=1) throw new Exception("Erste Mulde fehlt");
        var wet=GroundMarks();
        Update(state with { Tick=2,Explosions=[] },state);
        Update(state with { Tick=3 });
        if (HitsAt(site)!=1 || !wet.SequenceEqual(GroundMarks()))
            throw new Exception("Einen Rauchschleier zweimal gezählt");
        for (int tick=4;tick<=260;tick++)
        {
            Update(state with { Tick=tick,Explosions=[hit with { Born=tick,Id=tick }] });
            if (ChangedPatches!=0 || stamped.Count>Explosion.Lifetime*Battle.TicksPerSecond ||
                impressions.Count!=1 || HitsAt(site)!=Math.Min(4,tick-2))
                throw new Exception("Unbegrenzte Schäden bei wiederholtem Treffer");
        }
        var freshGround=GroundMarks();
        Update(state with { Tick=400,Explosions=[] });
        if (fresh.Count!=0 || stamped.Count!=0 || !Scarred(site) || wet.SequenceEqual(freshGround) ||
            freshGround.SequenceEqual(GroundMarks())) throw new Exception("Feuchte der Auswurfzone");
        Update(start);
    }
}

internal sealed partial class Troops
{
    internal IEnumerable<object> EffectPoses()
    {
        yield return (ActiveEffects,Remnants,betweenTicks);
        foreach (var batch in new[]{plumes,clods,splinters,rounds}.Concat(fragments.Values))
            for (int i=0;i<batch.VisibleInstanceCount;i++)
            {
                yield return batch.GetInstanceTransform(i);
                if (batch.UseCustomData) yield return batch.GetInstanceCustomData(i);
                if (batch.UseColors) yield return batch.GetInstanceColor(i);
            }
        foreach (var position in Aftermath()) yield return position;
    }

    internal void CheckLoad(BattleView state)
    {
        var site=DamageDrill.Field;
        var losses=new List<Impact>();
        for (int i=0;i<8;i++)
        {
            var cell=new Cell(32+i,16);
            losses.Add(new(cell,cell,Kind.Field,true,Kind.Field,state.Side));
        }
        var salvo=state with { Tick=1, Impacts=[..losses], Explosions=[..Enumerable.Range(1,128)
            .Select(i=>Explosion.Create(site,default,Kind.Heavy,1,i))] };
        Reset();
        Update(salvo,true,0,10);
        Update(salvo,true,.125f,10);
        if (!lightEffects || Remnants!=RegionLimit || plumes.VisibleInstanceCount<salvo.Explosions.Count)
            throw new Exception("Trümmerlimit oder fehlender Rauch bei Last");
        for (int i=0;i<16;i++) Update(salvo with { Tick=i+2 },true,.25f,10);
        Reset();
        Update(state,false,0,10);
        if (Remnants!=0 || ActiveEffects!=0) throw new Exception("Alte Effekte nach Neustart");
    }
}

public partial class Main
{
    private readonly Dictionary<string,Image> sequences=[];

    // Read back only in this test, outside all timed runs. Each file has
    // two columns in chronological order, with the same zoom in each panel.
    private async Task RecordDamage(string? folder,string label,int step,int length,Cell at,int[] spans,bool ui=false)
    {
        if (folder==null) return;
        hud.Visible=ui;
        foreach (int span in spans)
        {
            camera.Size=span==0 ? overview : span;
            focus=new(at.X,0,at.Y);
            Aim();
            troops.Update(view,false,0,camera.Size);
            UpdateRings();
            UpdateDelivery();
            hud.QueueRedraw();
            for (int i=0;i<4;i++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            var size=image.GetSize();
            string key=$"{label}-{Player}-{span}";
            if (step==0) sequences[key]=Image.CreateEmpty(2*size.X,length/2*size.Y,false,image.GetFormat());
            var sequence=sequences[key];
            sequence.BlitRect(image,new(Vector2I.Zero,size),size*new Vector2I(step%2,step/2));
            if (step+1==length)
            {
                if (sequence.SaveWebp($"{folder}/{key}.webp",true,.89f)!=Error.Ok)
                    throw new Exception($"Aufnahme fehlt · {key}");
                sequences.Remove(key);
                sequence.Dispose();
            }
        }
        hud.Show();
    }

    internal async Task CheckDamage(string? folder,Action flip)
    {
        var speed=Engine.TimeScale;
        try
        {
            Engine.TimeScale=0;
            foreach (var army in Enum.GetValues<Side>())
            {
                session=new(Redoubt.Practice.SerreScars,army,Difficulty.Normal);
                ResetAttempt();
                var bank=DamageDrill.Bank;
                var field=DamageDrill.Field;
                RotateMap((army==Side.Gold ? Mathf.Pi : 0)-.16f-yaw);
                var exit=Location.Zones[1].Section.First();
                int[] times=[0,64,71,83,93,105,144,240];
                for (int i=0;i<times.Length;i++)
                {
                    while (view.Tick<times[i])
                    {
                        DamageDrill.Issue(session.Match);
                        _Process(Session.StepSeconds);
                    }
                    if (view.Tick!=times[i] || !view.Cover(exit) || !view.Board.Ladders.Contains(exit) ||
                        view.Cover(bank)!=(i<2) || view.Crater(field)!=(i>=3) ||
                        landscape.HitsAt(bank)!=(i>=2 ? 1 : 0) || landscape.HitsAt(field)!=Math.Clamp(i-2,0,2) ||
                        i==1 && !landscape.HasTracks || i>=6 && view.Explosions.Count!=0)
                        throw new Exception($"Beschussfolge {army} {view.Tick} · {landscape.HitsAt(bank)}/{landscape.HitsAt(field)}");
                    if (i==4)
                    {
                        _Process(.125);
                        var poses=troops.EffectPoses().ToArray();
                        var soil=landscape.GroundMarks();
                        Pause();
                        _Process(.5);
                        Resume();
                        if (!poses.SequenceEqual(troops.EffectPoses()) || !soil.SequenceEqual(landscape.GroundMarks()))
                            throw new Exception("Schaden oder Rauch läuft in Pause weiter");
                    }
                    await RecordDamage(folder,"Serre",i,times.Length,i==1 ? new(38,18) : bank,[2,10,0]);
                    GD.Print($"SCHADENSFOLGE {army} {view.Tick} · B {view.Cover(bank)} · Trichter {view.ShellCraters.Count} · Treffer {landscape.HitsAt(field)} · Rauch {view.Explosions.Count}");
                    if (i==4) _Process(.125);
                }
                flip();
                if (Player==army || landscape.Scarred(bank) || troops.Remnants>0 || !view.Crater(field))
                    throw new Exception("Private Spuren oder fehlender Trichter nach F3");
                flip();
                Restart();
                if (Player!=army || landscape.Scarred(field) || view.Crater(field) || !view.Cover(bank))
                    throw new Exception("Schaden nach Neustart");
                landscape.CheckWeathering(view);
                await CheckKit(folder);
                await CheckMud(folder);
            }
        }
        finally { Engine.TimeScale=speed; }
    }

    private async Task CheckMud(string? folder)
    {
        session=new(()=>Redoubt.Practice.SerreScars().Configure(new(Weather:Intensity.High)),Player,Difficulty.Normal);
        ResetAttempt();
        RotateMap((Player==Side.Gold ? Mathf.Pi : 0)-.16f-yaw);
        int next=0;
        var start=new Cell(Player==Side.Blue ? 37 : 45,18);
        var end=start with { X=start.X+(Player==Side.Blue ? 2 : -2) };
        int id=view.Own.Single(p=>p.Kind==Kind.Infantry).Id;
        int cost=view.TravelTicks(start,start with { X=(start.X+end.X)/2 });
        for (int i=0;i<600 && next<4;i++)
        {
            if (i%16==0 && session.Match.Command(Player,[id],i%32==0 ? end : start) is string failure)
                throw new Exception(failure);
            _Process(Session.StepSeconds);
            if (!(next switch
            {
                0=>view.Forecast==Conditions.Rain && view.ChangeIn==1,
                1=>saturation>=.999f && view.Weather==Conditions.Rain,
                2=>saturation is >.48f and <.52f && view.Weather==Conditions.Clear,
                _=>saturation==0 && view.Weather==Conditions.Clear
            })) continue;
            int ticks=view.TravelTicks(start,start with { X=(start.X+end.X)/2 });
            if (!landscape.HasTracks || ticks!=cost+(next==1 ? 1 : 0))
                throw new Exception($"Wetter und Wegzeit bei {view.Tick} · {ticks}/{cost}");
            GD.Print(FormattableString.Invariant($"NÄSSE {Player} {view.Tick} {view.Weather} {saturation:F2} {ticks}"));
            await RecordDamage(folder,"Regen",next++,4,start with { X=(start.X+end.X)/2 },[2,10]);
        }
        if (next!=4) throw new Exception($"Unvollständige Wetterfolge · {next}");
    }

    private async Task CheckKit(string? folder)
    {
        var start=view;
        var at=new Cell(Player==Side.Blue ? 37 : 45,19);
        var bag=at with { X=at.X+1 };
        troops.CheckLoad(start);
        for (int i=0;i<4;i++)
        {
            view=start with { Tick=1+i, Own=i==0 ? start.Own : [],Contacts=[],
                Impacts=i==1 ? [new(at,at,Kind.Field,true,Kind.Field,Player),
                    new(bag,bag,Kind.Infantry,true,Kind.Infantry,Player)] : [] };
            troops.Update(view,true,i<2 ? 0 : 1.6f,2);
            if (troops.Remnants!=(i==0 ? 0 : 2) || view.Cover(at) || view.Cover(bag))
                throw new Exception("Gerätedichte oder vorgetäuschter Schutz");
            await RecordDamage(folder,"Geraet",i,4,at,[2,10]);
        }
        troops.Reset();
        view=start;
    }
}
