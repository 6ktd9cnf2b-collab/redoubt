using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    private const int Texels = 8, DrySeconds = 32;
    private readonly Dictionary<Cell,int> impressions = [];
    // A cloud can leave sight and return before it disperses.
    private readonly Dictionary<(int Id,int Born),int> stamped=[];
    private readonly Dictionary<(int X,int Y),int> fresh=[];
    private readonly HashSet<Cell> burnt=[];
    internal int ChangedPatches { get; private set; }
    internal int Painted { get; private set; }
    internal int HitsAt(Cell cell) => impressions.GetValueOrDefault(cell);
    private readonly Dictionary<(int X,int Y),int> worn=[];
    private Redoubt.Side? observer;
    private int observedTick=-1;
    // RGBA = disturbed soil, foot traffic, charring, fresh ejecta.
    private readonly Image marks = Image.CreateEmpty(map.Board.Width*Texels,map.Board.Height*Texels,false,Image.Format.Rgba8);
    private ImageTexture scorch = null!;
    internal bool Scarred(Cell at) => impressions.ContainsKey(at);
    internal bool HasTracks { get; private set; }

    private void Track(Piece troop,Cell from)
    {
        var start = new Vector2(from.X+.5f,from.Y+.5f) * Texels;
        var step = new Vector2(troop.Cell.X-from.X,troop.Cell.Y-from.Y);
        var side = new Vector2(-step.Y,step.X).Normalized();
        int samples = Mathf.CeilToInt(step.Length()*Texels);
        // A squad leaves an irregular narrow trail. Repeated passes
        // gradually wear the grass down to bare soil.
        for (int i=0; i<samples; i++)
        {
            float t = i/(float)samples;
            float sway = .62f*Mathf.Sin(3.43f*troop.Id+2.67f*t+from.Y);
            var at = start + step*(t*Texels) + side*(sway+(i%2==0 ? .51f : -.51f));
            int x = (int)at.X, y = (int)at.Y;
            var color = marks.GetPixel(x,y);
            color.G = Math.Min(1,color.G+.22f);
            marks.SetPixel(x,y,color);
            Painted++;
            worn[(x,y)]=observedTick;
        }
        HasTracks = true;
    }

    internal void Update(BattleView view,BattleView? previous = null)
    {
        Painted=ChangedPatches=0;
        UpdateBanks(view.Breaches);
        ShowWork(view);
        UpdateCraters(view.ShellCraters);
        UpdateGardens(view);
        bool reset=observer!=view.Side || view.Tick<observedTick || view.Tick==0 && previous==null;
        if (reset || previous?.Weather!=view.Weather) DropRelief();
        bool dirty=false;
        if (reset)
        {
            observedPrints.Clear();
            if (observer!=null)
            {
                marks.Fill(new Color(0,0,0,0));
                dirty=true;
            }
            impressions.Clear();
            stamped.Clear();
            fresh.Clear();
            burnt.Clear();
            worn.Clear();
            HasTracks=false;
        }
        bool advanced=observedTick!=view.Tick;
        if (view.Tick/Battle.TicksPerSecond!=observedTick/Battle.TicksPerSecond && fresh.Count!=0)
        {
            foreach (var ((x,y),born) in fresh)
            {
                var colour=marks.GetPixel(x,y);
                colour.A=Math.Max(0,1-(view.Tick-born)/(DrySeconds*(float)Battle.TicksPerSecond));
                if (colour.A==0) fresh.Remove((x,y));
                marks.SetPixel(x,y,colour);
                Painted++;
            }
            dirty=true;
        }
        foreach (var (eventKey,expiry) in stamped)
            if (view.Tick>=expiry) stamped.Remove(eventKey);
        observer=view.Side;
        observedTick=view.Tick;
        if (map.IsWinter) UpdateFootprints(view);
        // Keep only the most recent pass through each texel. Recovery is
        // stepped by the simulation clock and stops when the game is paused.
        if (advanced && worn.Count>0 && view.Tick%Battle.TicksPerSecond==0 && previous?.Tick==view.Tick-1)
        {
            foreach (var ((x,y),tick) in worn)
            {
                if (view.Tick-tick<24*Battle.TicksPerSecond) continue;
                var colour=marks.GetPixel(x,y);
                colour.G=Math.Max(0,colour.G-.047f);
                if (colour.G<=0) worn.Remove((x,y));
                marks.SetPixel(x,y,colour);
                Painted++;
                dirty=true;
            }
            HasTracks=worn.Count!=0;
        }
        if (advanced && !map.IsWinter && previous!=null && previous.Tick+1==view.Tick && previous.Side==view.Side)
        {
            // Both endpoints must have been observed on consecutive ticks.
            // Never join the last and next sighting across a gap in vision.
            var origins = previous.Own.Concat(previous.Contacts)
                .Where(p=>p.Kind.GroundTroop() && !p.Underground(previous.Tick)).ToDictionary(p=>p.Id,p=>p.Cell);
            foreach (var unit in view.Own.Concat(view.Contacts))
            {
                if (!unit.Kind.GroundTroop() || unit.Underground(view.Tick) ||
                    !origins.TryGetValue(unit.Id,out var from) || unit.Cell==from ||
                    Math.Abs(unit.Cell.X-from.X)>1 || Math.Abs(unit.Cell.Y-from.Y)>1)
                    continue;
                Track(unit,from);
                dirty = true;
            }
        }
        foreach (var hit in view.Impacts)
        {
            if (hit.Kind!=Kind.Flame || !view.Visible(hit.At) || !burnt.Add(hit.At)) continue;
            int x=hit.At.X*Texels+Texels/2,y=hit.At.Y*Texels+Texels/2;
            for (int j=y-2;j<=y+2;j++)
            for (int i=x-2;i<=x+2;i++)
            {
                var colour=marks.GetPixel(i,j);
                colour.B=1-((x-i)*(x-i)+(y-j)*(y-j))*.10f;
                marks.SetPixel(i,j,colour);
                Painted++;
            }
            dirty=true;
        }
        foreach (var impact in view.Explosions)
        {
            if (impact.Age(view.Tick)>=impact.Duration ||
                !stamped.TryAdd((impact.Id,impact.Born),impact.Born+(int)(impact.Duration*Battle.TicksPerSecond)))
                continue;
            Stamp(impact);
            dirty=true;
        }
        if (dirty) scorch.Update(marks);
    }

    private void Stamp(Explosion impact)
    {
        var site=impact.At;
        int hits=Math.Min(4,HitsAt(site)+1);
        float radius=impact.Kind switch
        {
            Kind.Heavy=>1.81f, Kind.Field=>1.38f, Kind.Light=>.94f,
            Kind.Infantry=>.31f, _=>.58f
        };
        impressions[site]=hits;
        // Throw the next fan across the previous lip. A smaller charge
        // refreshes only its own footprint, never the entire older bowl.
        radius*=1+.074f*(hits-1);
        var axis=Vector2.Right.Rotated(impact.Id*2.4f+impact.Variant*.53f);
        float strength=(impact.Kind.Artillery() ? .69f : .45f)+.10f*(hits-1);
        int x=site.X*Texels+Texels/2, z=site.Y*Texels+Texels/2;
        int size=Mathf.CeilToInt(radius*Texels*1.25f);
        int right=Math.Min(x+size,marks.GetWidth()-1), bottom=Math.Min(z+size,marks.GetHeight()-1);
        int born=Math.Min(impact.Born,observedTick);
        for (int j=Math.Max(0,z-size); j<=bottom; j++)
        for (int i=Math.Max(0,x-size); i<=right; i++)
        {
            var d=new Vector2(i+.5f-x,j+.5f-z)/(radius*Texels);
            float across=d.Cross(axis);
            float r=Mathf.Sqrt(d.LengthSquared()+.49f*across*across)-.12f*d.Dot(axis);
            float edge=1-.12f*Mathf.Sin(2.83f*i+1.79f*j+hits);
            if (r>=edge) continue;
            float depth=strength*(1-Mathf.SmoothStep(.18f,edge,r));
            var color=marks.GetPixel(i,j);
            // Join overlapping fans without raising a second bright rim
            // inside an existing hole. Never change the simulation's floor.
            color.R=Math.Min(1,Math.Max(color.R,depth)+.13f*Math.Min(color.R,depth));
            if (depth>.025f && born>=fresh.GetValueOrDefault((i,j),-1))
            {
                fresh[(i,j)]=born;
                color.A=1-(observedTick-born)/(DrySeconds*(float)Battle.TicksPerSecond);
            }
            marks.SetPixel(i,j,color);
            Painted++;
        }
    }
}
