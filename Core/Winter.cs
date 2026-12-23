namespace Redoubt;

public readonly record struct SnowTrack(Cell Cell,Cell From,int Tick)
{
    public static int Lifetime(bool storm) => (storm ? 6 : 32)*Battle.TicksPerSecond;
}

internal sealed record WinterWeather(int Seed, Chapter Chapter)
{
    internal bool Storm(int tick)
    {
        int phase=(tick/Battle.TicksPerSecond+(Seed&7))%60;
        return Chapter switch
        {
            Chapter.Supply => phase is >=20 and <38,
            Chapter.Withdrawal => phase is >=12 and <26,
            _ => phase is >=28 and <40
        };
    }

    internal bool Sees(Cell from,Cell to,int range,int tick) => Sees(from,to,range,Storm(tick));

    internal static bool Sees(Cell from,Cell to,int range,bool whiteout)
    {
        if (!Uschok.Map.Board.Contains(to) || !Uschok.Map.Board.Contains(from)) return false;
        int limit=whiteout ? 2 : range+(Uschok.Rise(from,to)<=-32 ? 2 : 0);
        return from.Within(to,limit) && OpenSlope(from,to);
    }

    // Sample the dominant axis symmetrically. The observer and target stand
    // .12 scene units above ground. A tangent to the ridge stays visible.
    internal static bool OpenSlope(Cell from,Cell to)
    {
        int dx=to.X-from.X,dy=to.Y-from.Y;
        int n=Math.Max(Math.Abs(dx),Math.Abs(dy));
        int rise=Uschok.Rise(from,to);
        for(int i=1;i<n;i++)
        {
            Cell c=new((int)Math.Round(from.X+i*dx/(double)n),(int)Math.Round(from.Y+i*dy/(double)n));
            if ((Uschok.Rise(from,c)-12)*n>rise*i) return false;
        }
        return true;
    }
}

public sealed partial class Battle
{
    internal const string FixedRoster="Feste Einsatzgruppe am Uschok-Pass";
    private WinterWeather? weather;
    private readonly Dictionary<Cell,SnowTrack> trail = [];
    internal void SetWeather(Chapter chapter)
    {
        weather=new(Seed,chapter);
        foreach(var p in pieces.Values)
            pieces[p.Id]=p with { Weather=weather };
    }

    internal static (int Delay,int Fatigue) WinterStep(Piece p,int duration,int fatigue,int tick)
    {
        int load=duration-1+(p.Weather?.Storm(tick)==true ? 1 : 0);
        return (duration+(fatigue>=75 ? 2 : 0)+(p.Carrier ? 1 : 0),Math.Min(100,fatigue+load));
    }

    private void WinterTick()
    {
        bool storm=weather!.Storm(Tick);
        foreach(var (cell,track) in trail)
            if (Tick-track.Tick>=SnowTrack.Lifetime(storm)) trail.Remove(cell);
        foreach(var p in pieces.Values)
        {
            if (p.MoveAt>Tick) continue;
            if (p.Packed && p.Target==null)
                pieces[p.Id]=p with { Packed=false };
            if (Tick%TicksPerSecond!=0 || p.Fatigue==0 || p.Firing(Tick) ||
                p.Target!=null && p.Target!=p.Cell) continue;
            bool warm=p.Garrisoned && Uschok.Shelter(p.Cell) && houses.GetValueOrDefault(p.Cell)>0;
            pieces[p.Id]=p with { Fatigue=Math.Max(0,p.Fatigue-(warm ? 12 : storm ? 1 : 3)) };
        }
    }

    private void Footsteps(Cell from,Cell to)
    {
        if (Map.Terrain(to) is not ('.' or '=') || Map.Terrain(from)=='#') return;
        trail[to]=new(to,from,Tick);
    }
}
