using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private readonly List<Source> sources=[];
    private AudioListener3D? listener;
    private float speechDip;
    internal bool WarningPlaying => sources.Any(s=>s.Id==Sound.Warning && s.Player.Playing);

    private sealed record Source(Sound Id,AudioStreamPlayer3D Player);

    private readonly Dictionary<int,AudioStreamPlayer3D> motors=[];
    private readonly HashSet<int> runningMotors=[];
    private AudioStreamWav? propeller;

    // One seamless, original mono loop. The propeller beat and uneven
    // exhaust pulses share a slowly modulated crank phase.
    private static AudioStreamWav MotorLoop()
    {
        const int rate=22050, samples=2*rate;
        byte[] pcm=new byte[2*samples];
        for (int i=0;i<samples;i++)
        {
            float t=Mathf.Tau*i/samples;
            float crank=40*t+.23f*Mathf.Sin(3*t)+.06f*Mathf.Sin(11*t);
            float pulse=4.5f*crank+.15f*Mathf.Sin(crank);
            float beat=.16f*Mathf.Sin(2*crank)+.09f*Mathf.Sin(4*crank+.5f);
            float exhaust=.28f*Mathf.Sin(pulse)+.14f*Mathf.Sin(2*pulse+.6f)
                +.084f*Mathf.Sin(3*pulse)+.07f*Mathf.Sin(5*pulse+.4f)+.034f*Mathf.Sin(8*pulse);
            short value=(short)(30000*(beat+exhaust*(1+.14f*Mathf.Sin(9*t)+.12f*Mathf.Cos(crank*.5f))));
            pcm[2*i]=(byte)value;
            pcm[2*i+1]=(byte)(value>>8);
        }
        return new AudioStreamWav { MixRate=rate, Format=AudioStreamWav.FormatEnum.Format16Bits,
            Data=pcm, LoopMode=AudioStreamWav.LoopModeEnum.Forward, LoopEnd=samples };
    }

    private void UpdateMotors()
    {
        runningMotors.Clear();
        if (Sounds.Gain(Sound.Distance)>0)
        {
            Track(view.Own);
            Track(view.Contacts);
        }
        if (motors.Count==0) return;
        foreach (var (id,player) in motors)
        {
            if (runningMotors.Contains(id)) continue;
            player.Stop();
            player.QueueFree();
            motors.Remove(id);
        }

        void Track(Piece[] units)
        {
            foreach (var p in units)
            {
                if (p.Flight is not { Phase:not FlightPhase.Parked } flight || !p.Ready(view.Tick)) continue;
                runningMotors.Add(p.Id);
                if (!motors.TryGetValue(p.Id,out var player))
                {
                    if (Stopped) continue;
                    player=new AudioStreamPlayer3D
                    {
                        Stream=propeller??=MotorLoop(), Bus=SoundBank.Bus(Sound.Distance),
                        UnitSize=5, MaxDistance=32, MaxDb=-5, PanningStrength=1.35f,
                        AttenuationFilterCutoffHz=3200, AttenuationFilterDb=-15
                    };
                    motors.Add(p.Id,player);
                    AddChild(player);
                }
                float throttle=flight.Throttle;
                player.Position=troops.Position(p,view);
                player.PitchScale=.61f+.58f*throttle;
                player.VolumeDb=-14+9*throttle-5*speechDip;
                if (player.StreamPaused!=Stopped) player.StreamPaused=Stopped;
                if (!Stopped && !player.Playing) player.Play();
            }
        }
    }

    private void SetupSpatial()
    {
        listener=new AudioListener3D();
        AddChild(listener);
        listener.MakeCurrent();

        // Separate budgets keep bursts of impacts from cutting off speech or
        // warnings. The distance values are measured in map cells.
        void Pool(Sound id,int count,float unit,float reach)
        {
            for (int i=0;i<count;i++)
            {
                var player=new AudioStreamPlayer3D
                {
                    AttenuationModel=AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                    Bus=SoundBank.Bus(id), UnitSize=unit, MaxDistance=reach, MaxDb=0, PanningStrength=1.35f,
                    AttenuationFilterCutoffHz=5200, AttenuationFilterDb=-16
                };
                AddChild(player);
                sources.Add(new(id,player));
            }
        }
        Pool(Sound.Blast,8,9,115);
        Pool(Sound.Distance,5,7,90);
        Pool(Sound.Steps,4,3.8f,19);
        Pool(Sound.Gear,2,4.2f,20);
        Pool(Sound.Capture,3,26,0);
        Pool(Sound.Loss,3,26,0);
        Pool(Sound.Order,1,25,0);
        Pool(Sound.Move,1,25,0);
        Pool(Sound.Warning,2,25,0);
    }

    private void AimListener()
    {
        if (listener==null) return;
        // The orthographic camera always sits 50 units away. Listen above
        // the centre of the playing area, independent of the UI margins.
        float height=Mathf.Max(1.2f,camera.Size*.39f);
        listener.Transform=new(camera.Transform.Basis,focus+Vector3.Up*height);
    }

    private void EmitAt(Sound id,Cell cell,AudioStream? report=null)
    {
        if (Stopped || Sounds.Gain(id)<=0 || !view.Board.Contains(cell)) return;
        var source=sources.FirstOrDefault(s=>s.Id==id && !s.Player.Playing && !s.Player.StreamPaused);
        if (source==null) return;
        var player=source.Player;
        if (id is Sound.Distance or Sound.Blast) SetCombatGain(id,player);
        player.Position=new(cell.X,view.Ground(cell)+.2f,cell.Y);
        player.Stream=report ?? Sounds.Next(id,view.Crater(cell) ? 'O' : Location.Terrain(cell));
        player.StreamPaused=false;
        player.Play();
    }

    private void SetCombatGain(Sound id,AudioStreamPlayer3D player)
    {
        float db=speechDip*(id==Sound.Distance ? -6 : -4);
        // A very near source can already be at the attenuation ceiling.
        if (player.VolumeDb!=db) player.VolumeDb=player.MaxDb=db;
    }

    private void UpdateSpatial(float delta=0)
    {
        // Make room for a call without panning it towards the centre or
        // touching the user's bus levels. Restore the ambience more slowly.
        if (!Stopped && delta>0)
        {
            bool call=sources.Any(s=>s.Id is Sound.Move or Sound.Order or Sound.Warning &&
                s.Player.Playing && Sounds.Gain(s.Id)>0);
            speechDip=Mathf.MoveToward(speechDip,call ? 1 : 0,delta*(call ? 16 : 4));
        }
        UpdateMotors();
        foreach (var (id,player) in sources)
        {
            // Godot reports Playing=false for a suspended 3D stream.
            if (!player.Playing && !player.StreamPaused) continue;
            if (Sounds.Gain(id)<=0) { player.Stop(); continue; }
            if (id is Sound.Distance or Sound.Blast) SetCombatGain(id,player);
            if (player.StreamPaused!=Stopped) player.StreamPaused=Stopped;
        }
    }
}
