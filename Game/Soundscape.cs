using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    internal SoundBank Sounds { get; init; }=null!;
    internal bool SoundOpen { get; set; }
    internal event Action? OpenSound;
    // Offscreen Metal checks play warnings and spatial audio on the dummy bus.
    private readonly bool hasOutput=DisplayServer.GetName()!="headless" ||
        OS.GetCmdlineUserArgs().Any(a=>a is "--sommetest" or "--hangtest" or "--pozierestest" or "--abnahme") && RenderingServer.GetRenderingDevice()!=null;
    private int heardUntil=-1, nextStep, nextGear, nextOrder, nextPass;
    private float tension,pressure;
    private AudioStreamPlayer ambience=null!;
    private MusicTrack music=null!;

    private void SetupSounds()
    {
        if (!hasOutput) return;
        SetupSpatial();
        music=new MusicTrack();
        AddChild(music.Current);
        AddChild(music.Incoming);
        ambience=new AudioStreamPlayer { Bus=SoundBank.Bus(Sound.Distance), Stream=Sounds.Ambience };
        AddChild(ambience);
    }

    internal void ResetSounds()
    {
        if (!hasOutput) return;
        foreach (var slot in sources) slot.Player.Stop();
        foreach (var player in motors.Values)
        {
            player.Stop();
            player.QueueFree();
        }
        motors.Clear();
        music.Stop();
        ambience.Stop();
        heardUntil=-1;
        nextStep=nextGear=nextOrder=nextPass=0;
        speechDip=0;
        tension=pressure=0;
    }

    private float DistanceToFocus(Cell cell) =>
        (cell.X-focus.X)*(cell.X-focus.X)+(cell.Y-focus.Z)*(cell.Y-focus.Z);

    private static bool MovementOrder(Piece unit,PlatoonOrder? mission,BattleView after)
    {
        if (mission?.Task==Mission.Cover) return unit.Station is Cell post && post!=unit.Cell;
        if (mission!=null)
            return mission.Task==Mission.Patrol || mission.Task!=Mission.Defend && mission.Goal!=unit.Cell;
        if (unit.Target is not Cell goal || goal==unit.Cell || !unit.Kind.Mobile()) return false;
        if (unit.Assignment is { } order)
            return order.Kind is OrderKind.Advance or OrderKind.Patrol or OrderKind.Retreat
                or OrderKind.Cover or OrderKind.Capture;
        // A right click can also request treatment, repair or an attack.
        return unit.PatientOrder==null && unit.RepairOrder==null && !after.Contacts.Any(p=>p.Occupies(goal)) &&
            (unit.Entering || !after.StandingHouse(goal));
    }

    private void ConfirmOrder(BattleView after)
    {
        if (!hasOutput || Stopped || view.Tick<nextOrder || Sounds.Gain(Sound.Master)<=0 ||
            sources.Any(s=>s.Id is Sound.Order or Sound.Move && s.Player.Playing)) return;
        // The guide can receive a new destination before any individual target changes.
        var platoon=after.Platoons.Except(view.Platoons).FirstOrDefault();
        var changed=platoon?.Leader is int leader ? after.Own.Where(p=>p.Id==leader) : after.Own.Except(view.Own);
        var unit=changed.Where(p=>session.Selection.Contains(p.Id) && !p.Underground(after.Tick))
            .MinBy(p=>DistanceToFocus(p.Cell));
        if (unit==null) return;
        var voice=MovementOrder(unit,platoon?.Order,after) ? Sound.Move : Sound.Order;
        if (Sounds.Gain(voice)<=0) return;
        nextOrder=view.Tick+5;
        EmitAt(voice,unit.Cell,Sounds.Voice(voice,after.Map.Ensign(Player)));
    }

    private void Listen(BattleView previous)
    {
        if (!hasOutput || Stopped || Sounds.Gain(Sound.Master)<=0) return;
        // Use the player's observed state, once per simulation tick.
        pressure=view.Impacts.Length>0 || view.Captures.Any(c=>c.Contested || c.Claimant==Player.Other()) ? 1 :
            view.Platoons.Any(p=>p.Order?.Task is Mission.Attack or Mission.Assault) ||
            view.Own.Any(p=>p.Assignment?.Kind is OrderKind.Attack or OrderKind.Assault or OrderKind.Barrage) ? .65f : 0;
        for (int i=0;i<view.Control.Length;i++)
        {
            if (view.Control[i]==Player && previous.Control[i]!=Player)
                EmitAt(Sound.Capture,Location.Zones[i].Cell);
            if (previous.Control[i]==Player && view.Control[i]!=Player)
                EmitAt(Sound.Loss,Location.Zones[i].Cell);
        }
        ImpactsAt(view,previous);
        if (camera.Size>=22 || Tactical) return;
        Flybys(view);
        if (view.Tick<nextStep) return;
        // A group moving together should not produce dozens of simultaneous steps.
        var movers=view.Own.Where(p=>p.Kind.GroundTroop() && !p.Underground(view.Tick) &&
            previous.Own.Any(old=>old.Id==p.Id && old.Cell!=p.Cell) && InField(Screen(p.Cell)))
            .OrderBy(p=>DistanceToFocus(p.Cell));
        Cell? first=null;
        foreach (var mover in movers)
        {
            var cell=mover.Cell;
            if (first is Cell other && cell.Within(other,3)) continue;
            EmitAt(Sound.Steps,cell,Sounds.Footstep(view,cell));
            if (view.Tick>=nextGear)
            {
                EmitAt(Sound.Gear,cell);
                nextGear=view.Tick+Random.Shared.Next(3,6);
            }
            nextStep=view.Tick+2;
            if (first!=null) break;
            first=cell;
        }
    }

    private void Flybys(BattleView seen)
    {
        // Leave two of the five combat sources free for reports. Only use
        // the trajectories already available to the player's renderer.
        if (seen.Tick<nextPass || Sounds.Gain(Sound.Distance)<=0 ||
            sources.Count(s=>s.Id==Sound.Distance && s.Player.Playing)>2) return;
        foreach (var mark in seen.Shots(0))
        {
            if (mark.Direction.Y>=0) continue;
            var at=new Cell(Mathf.RoundToInt(mark.Position.X),Mathf.RoundToInt(mark.Position.Z));
            if (DistanceToFocus(at)>25) continue;
            EmitAt(Sound.Distance,at,Sounds.ShellPass);
            nextPass=seen.Tick+Battle.WarningTicks;
            return;
        }
        foreach (var hit in seen.Impacts)
        {
            if (!Troops.Traced(hit) || hit.Kind==Kind.Biplane) continue;
            var from=new Vector2(hit.From.X,hit.From.Y);
            var line=new Vector2(hit.At.X,hit.At.Y)-from;
            var listenerAt=new Vector2(focus.X,focus.Z);
            float along=(listenerAt-from).Dot(line)/line.LengthSquared();
            if (along is <.16f or >.84f || line.LengthSquared()<9) continue;
            var closest=from+along*line;
            if (closest.DistanceSquaredTo(listenerAt)>4) continue;
            EmitAt(Sound.Distance,new(Mathf.RoundToInt(closest.X),Mathf.RoundToInt(closest.Y)),Sounds.BulletPass);
            nextPass=seen.Tick+3;
            return;
        }
    }

    private void ImpactsAt(BattleView seen,BattleView previous)
    {
        if (Sounds.Gain(Sound.Blast)>0)
            foreach (var cell in seen.BlastSounds(previous).OrderBy(DistanceToFocus).Take(4))
                EmitAt(Sound.Blast,cell,Sounds.Blast(seen.Visible(cell) ?
                    GroundEffects.At(seen,cell) : GroundKind.Earth));
        if (Sounds.Gain(Sound.Distance)<=0) return;
        // Only locate a muzzle if its crew is visible. An unseen MG
        // retains the anonymous impact sound at the visible target.
        var guns=seen.Own.Concat(seen.Contacts).Where(p=>p.LastAttack==seen.Tick &&
            (p.Kind.Outpost() || p.Kind==Kind.Infantry && !p.Carrier &&
                seen.Impacts.Any(i=>!i.Melee && i.From!=i.At && i.From==p.Cell && i.Kind==Kind.Infantry && i.Loss==null)))
            .OrderBy(p=>DistanceToFocus(p.Cell)).Take(2).ToArray();
        foreach (var gun in guns)
            EmitAt(Sound.Distance,gun.Cell,Sounds.Report(gun,seen.Map));
        if (guns.Length==2) return;
        var hits=seen.Impacts.Where(i=>!i.Melee && i.Loss==null &&
            !((i.Kind==Kind.Nest || i.Kind==Kind.Infantry) && guns.Any(g=>g.Cell==i.From)) &&
            !seen.Explosions.Any(e=>e.Born==seen.Tick && e.At==i.At)).Select(i=>i.At);
        foreach (var cell in seen.FiringGuns().Concat(hits).Distinct().Where(c=>!guns.Any(g=>g.Cell==c))
                     .OrderBy(DistanceToFocus).Take(2-guns.Length))
            EmitAt(Sound.Distance,cell);
    }

    private void Mix(float delta)
    {
        if (!hasOutput) return;
        if (!Stopped) tension=Mathf.MoveToward(tension,pressure,delta*(pressure>tension ? .65f : .15f));
        UpdateSpatial(delta);
        if (Sounds.Gain(Sound.Distance)<=0) ambience.Stop();
        else
        {
            if (ambience.StreamPaused!=Stopped) ambience.StreamPaused=Stopped;
            ambience.VolumeDb=-5-6*speechDip-3*tension;
            if (!Stopped && !ambience.Playing) ambience.Play();
        }
        music.Mix(Sounds,Stopped,(.30f+.70f*tension)*(1-.55f*speechDip));
        if (Stopped || view.Tick<heardUntil) return;
        var alerted=view.Own.Where(p=>p.WarningUntil>view.Tick && !p.Underground(view.Tick))
            .MinBy(p=>DistanceToFocus(p.Cell));
        if (alerted!=null)
        {
            heardUntil=view.Tick+Battle.WarningTicks;
            EmitAt(Sound.Warning,alerted.Cell);
        }
    }

    // Use audio playback time so pausing also freezes an in-progress crossfade.
    private sealed class MusicTrack
    {
        public AudioStreamPlayer Current=new() { Bus=SoundBank.Bus(Sound.Music) };
        public AudioStreamPlayer Incoming=new() { Bus=SoundBank.Bus(Sound.Music) };
        private const float FadeSeconds=2;

        public void Stop()
        {
            Current.Stop();
            Incoming.Stop();
        }

        public void Mix(SoundBank sounds,bool paused,float gain)
        {
            if (sounds.Gain(Sound.Music)<=0) { Stop(); return; }
            if (Current.StreamPaused!=paused && (Current.Playing || !paused)) Current.StreamPaused=paused;
            if (Incoming.StreamPaused!=paused && (Incoming.Playing || !paused)) Incoming.StreamPaused=paused;
            if (paused) return;
            if (!Current.Playing)
            {
                if (Incoming.Playing) (Current,Incoming)=(Incoming,Current);
                else
                {
                    Current.Stream=sounds.Next(Sound.Music);
                    Current.VolumeLinear=gain;
                    Current.Play();
                }
            }
            float remaining=(float)Current.Stream.GetLength()-Current.GetPlaybackPosition();
            if (remaining<=FadeSeconds && !Incoming.Playing)
            {
                Incoming.Stream=sounds.Next(Sound.Music);
                Incoming.VolumeDb=-80;
                Incoming.Play();
            }
            float angle=Mathf.Clamp(1-remaining/FadeSeconds,0,1)*Mathf.Pi*.5f;
            Current.VolumeLinear=Math.Max(.00001f,gain*Mathf.Cos(angle));
            if (Incoming.Playing) Incoming.VolumeLinear=Math.Max(.00001f,gain*Mathf.Sin(angle));
        }
    }
}
