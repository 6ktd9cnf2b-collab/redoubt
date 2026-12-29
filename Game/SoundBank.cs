using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal enum Sound { Master, Distance, Blast, Steps, Gear, Order, Move, Capture, Loss, Warning, Music }

internal sealed class SoundBank
{
    internal static readonly string[] Names=["Gesamtlautstärke","Gefechtsgeräusche","Explosionen",
        "Schritte","Ausrüstung in Bewegung","Befehlsbestätigung","Bewegungsrufe","Abschnitt erobert","Abschnitt verloren",
        "Warnsignal","Musik"];
    internal readonly int[] Levels=[80,37,65,48,30,58,58,56,56,75,29];
    internal readonly bool[] Enabled=Enumerable.Repeat(true,Names.Length).ToArray();
    // Each surface has its own shuffle bag but shares the Steps fader.
    private readonly Dictionary<string,Variants> clips=[];
    private readonly Dictionary<(Kind,Redoubt.Side,bool),AudioStream> reports=[];
    private AudioStream french75=null!, lebel=null!;
    internal AudioStream ShellPass { get; private set; }=null!;
    internal AudioStream BulletPass { get; private set; }=null!;
    internal AudioStreamOggVorbis Ambience { get; private set; }=null!;
    private int sampleSurface;
    internal bool IsTest { get; }=OS.GetCmdlineUserArgs().Any(a=>a is "--landkarten" or "--abnahme" or "--bedienung" or
        "--nimytest" or "--wintertest" or "--freie-uebung" or "--sommetest" or "--spiele" or "--pakettest" or "--benchmark" or "--uebungskarten" or "--la-boisselle"
        or "--ki-test" or "--beendentest" or "--startbildtest" or "--serretest" or "--serre-probe"
        or "--walzentest" or "--muldenprobe" or "--zugbuchtest" or "--gefechtstest" or "--kartentest" or "--hangtest" or "--pozierestest" or "--variantentest" || a.StartsWith("--serre-paar=",StringComparison.Ordinal));
    private string FileName => IsTest ? "user://ton-test.cfg" : "user://ton.cfg";

    internal void Load()
    {
        using var config=new ConfigFile();
        if (config.Load(FileName)!=Error.Ok) return;
        foreach (var id in Enum.GetValues<Sound>())
        {
            // A newly separated track inherits its previous mute and volume once.
            string key=id switch
            {
                Sound.Blast when !config.HasSection("Blast") => "Distance",
                Sound.Move when !config.HasSection("Move") => "Order",
                _ => id.ToString()
            };
            Enabled[(int)id]=config.GetValue(key,"aktiv",true).AsBool();
            Levels[(int)id]=Math.Clamp(config.GetValue(key,"pegel",Levels[(int)id]).AsInt32(),0,100);
        }
    }

    internal bool Save()
    {
        using var config=new ConfigFile();
        foreach (var id in Enum.GetValues<Sound>())
        {
            config.SetValue(id.ToString(),"aktiv",Enabled[(int)id]);
            config.SetValue(id.ToString(),"pegel",Levels[(int)id]);
        }
        return config.Save(FileName)==Error.Ok;
    }

    internal float Gain(Sound id) => Enabled[0] && Enabled[(int)id] ?
        Levels[0]*.01f*(id==Sound.Master ? 1f : Levels[(int)id]*.01f) : 0;

    internal static string Bus(Sound id) => "Redoubt "+id;

    // Apply the user's mix after spatial attenuation. Otherwise a nearby
    // source can reach the 3D player's gain ceiling even at a quiet setting.
    internal void ApplyMix()
    {
        foreach (var id in Enum.GetValues<Sound>())
        {
            if (id==Sound.Master) continue;
            string name=Bus(id);
            int index=AudioServer.GetBusIndex(name);
            if (index<0)
            {
                index=AudioServer.BusCount;
                AudioServer.AddBus();
                AudioServer.SetBusName(index,name);
            }
            float gain=Gain(id);
            AudioServer.SetBusMute(index,gain<=0);
            if (gain>0) AudioServer.SetBusVolumeLinear(index,gain);
        }
    }

    internal static string Surface(char terrain) => terrain switch
    {
        '=' or 'p' or 'r' => "Path",
        'g' or 'b' => "Boards",
        '~' or 'L' or 'v' or 'O' or 'W' => "Mud",
        _ => "Grass"
    };

    internal static int Count(Sound id) => id switch
    {
        Sound.Master => 0,
        Sound.Blast or Sound.Steps or Sound.Gear or Sound.Move => 6,
        Sound.Order => 5,
        Sound.Warning or Sound.Distance => 4,
        _ => 3
    };

    internal void Prepare()
    {
        if (clips.Count!=0) return;
        static AudioStream Mono(string name)
        {
            string path=$"res://Workshop/Ton/{name}.wav";
            if (GD.Load<AudioStream>(path) is not AudioStreamWav { Stereo:false } stream || stream.GetLength()<=0)
                throw new InvalidOperationException($"Monoaufnahme fehlt oder passt nicht · {path}");
            return stream;
        }
        void LoadReport(Kind kind,Redoubt.Side side,string name,bool winter) =>
            reports.Add((kind,side,winter),Mono(name));
        Ambience=GD.Load<AudioStreamOggVorbis>("res://Workshop/Ton/Front.ogg");
        if (Ambience is not { Loop:true }) throw new InvalidOperationException("Frontschleife fehlt");
        ShellPass=Mono("ShellPass1");
        BulletPass=Mono("BulletPass1");
        french75=Mono("French75");
        lebel=Mono("Lebel");
        LoadReport(Kind.Infantry,Redoubt.Side.Blue,"LeeEnfield",false);
        LoadReport(Kind.Infantry,Redoubt.Side.Gold,"Gewehr98",false);
        foreach (var kind in Enum.GetValues<Kind>().Where(k=>k.Outpost()))
        foreach (var side in Enum.GetValues<Redoubt.Side>())
            LoadReport(kind,side,$"{kind}{side}",false);
        LoadReport(Kind.Infantry,Redoubt.Side.Blue,"Mannlicher",true);
        LoadReport(Kind.Infantry,Redoubt.Side.Gold,"Mosin",true);
        LoadReport(Kind.Light,Redoubt.Side.Blue,"MountainGun",true);
        foreach (string group in new[] { "FrOrder","FrMove","EnOrder","EnMove","AuOrder","RuOrder","RuMove" })
            clips.Add(group,new Variants([Mono(group+"1"),Mono(group+"2")]));
        foreach (var material in Enum.GetValues<GroundKind>())
        {
            if (material==GroundKind.Earth) continue;
            string name="Hit"+material;
            clips.Add(name,new Variants([Mono(name+"1"),Mono(name+"2")]));
        }
        foreach (var id in Enum.GetValues<Sound>())
        {
            if (id==Sound.Master) continue;
            bool stereo=id==Sound.Music;
            string[] groups=id==Sound.Steps ? ["Grass","Path","Mud","Snow","Boards","Brick"] : [id.ToString()];
            foreach (var name in groups)
            {
                var files=new AudioStream[Count(id)];
                for (int i=0;i<files.Length;i++)
                {
                    string path=$"res://Workshop/Ton/{name}{i+1}."+(stereo ? "ogg" : "wav");
                    var stream=GD.Load<AudioStream>(path);
                    if (stream==null || stream.GetLength()<=0 || !stereo && stream is not AudioStreamWav { Stereo:false })
                        throw new InvalidOperationException($"Tondatei fehlt oder passt nicht · {path}");
                    files[i]=stream;
                }
                clips.Add(name,new Variants(files));
            }
        }
    }

    internal AudioStream Next(Sound id,char terrain='.') =>
        clips[id==Sound.Steps ? Surface(terrain) : id.ToString()].Next();

    internal AudioStream Blast(GroundKind ground) =>
        ground==GroundKind.Earth ? Next(Sound.Blast) : clips["Hit"+ground].Next();

    internal AudioStream Footstep(BattleView seen,Cell cell)
    {
        string group=GroundEffects.At(seen,cell,walking:true) switch
        {
            GroundKind.Boards => "Boards",
            GroundKind.Brick => "Brick",
            GroundKind.Snow => "Snow",
            GroundKind.Mud or GroundKind.Water => "Mud",
            _ => Surface(seen.Map.Terrain(cell))
        };
        return clips[group].Next();
    }

    internal AudioStream Report(Piece source,Scenario map)
    {
        if (map.IsVerdun && source.Side==Redoubt.Side.Blue)
        {
            if (source.Kind==Kind.Field) return french75;
            if (source.Kind==Kind.Infantry) return lebel;
        }
        bool winter=map.IsWinter && (source.Kind==Kind.Infantry ||
            source.Kind==Kind.Light && source.Side==Redoubt.Side.Blue);
        return reports[(source.Kind,source.Side,winter)];
    }

    internal AudioStream Voice(Sound id,Flag flag)
    {
        string prefix=flag switch
        {
            Flag.France => "Fr",
            Flag.Russia => "Ru",
            Flag.AustralianBlueEnsign when id==Sound.Order => "Au",
            Flag.UnionJack or Flag.AustralianBlueEnsign => "En",
            _ => ""
        };
        return clips[prefix+id].Next();
    }

    internal AudioStream Sample(Sound id) => id==Sound.Steps ?
        Next(id,".=~"[sampleSurface++%3]) : Next(id);

    private sealed class Variants(AudioStream[] files)
    {
        private int remaining;
        private AudioStream? previous;
        public AudioStream Next()
        {
            // The previous cycle ended at slot zero. Exclude it from the
            // first draw of the new cycle, then consume every take exactly once.
            if (remaining==0)
            {
                Random.Shared.Shuffle(files);
                if (files[^1]==previous)
                    (files[^1],files[0])=(files[0],files[^1]);
                remaining=files.Length;
            }
            return previous=files[--remaining];
        }
    }
}
