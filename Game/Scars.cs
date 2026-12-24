using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Landscape
{
    // Weathering is presentation only. Remember the strongest *observed*
    // mark per cell. Keep a single small texture, even in a very long match.
    private const int Texels = 8;
    private readonly Dictionary<Cell,float> impressions = [];
    private readonly Dictionary<(int X,int Y),int> worn=[];
    private Redoubt.Side? observer;
    private int observedTick=-1;
    // R stores disturbed earth, G stores flattened grass. No marks are
    // added to the simulation or to another player's view.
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
            worn[(x,y)]=observedTick;
        }
        HasTracks = true;
    }

    internal void Update(BattleView view,BattleView? previous = null)
    {
        UpdateBanks(view.Breaches);
        UpdateCraters(view.ShellCraters);
        UpdateGardens(view);
        bool reset=observer!=view.Side || view.Tick<observedTick || view.Tick==0;
        if (reset || previous?.Weather!=view.Weather) DropRelief();
        bool dirty=false;
        if (reset)
        {
            observedPrints.Clear();
            if (observer!=null)
            {
                marks.Fill(Colors.Black);
                dirty=true;
            }
            impressions.Clear();
            worn.Clear();
            HasTracks=false;
        }
        observer=view.Side;
        observedTick=view.Tick;
        if (map.IsWinter) UpdateFootprints(view);
        // Keep only the most recent pass through each texel. Recovery is
        // stepped by the simulation clock and stops when the game is paused.
        if (worn.Count>0 && view.Tick%Battle.TicksPerSecond==0 && previous?.Tick==view.Tick-1)
        {
            foreach (var ((x,y),tick) in worn)
            {
                if (view.Tick-tick<24*Battle.TicksPerSecond) continue;
                var colour=marks.GetPixel(x,y);
                colour.G=Math.Max(0,colour.G-.047f);
                if (colour.G<=0) worn.Remove((x,y));
                marks.SetPixel(x,y,colour);
                dirty=true;
            }
            HasTracks=worn.Count!=0;
        }
        if (!map.IsWinter && previous!=null && previous.Tick+1==view.Tick && previous.Side==view.Side)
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
            if (hit.Kind!=Kind.Flame || !view.Visible(hit.At)) continue;
            int x=hit.At.X*Texels+Texels/2,y=hit.At.Y*Texels+Texels/2;
            for (int j=y-2;j<=y+2;j++)
            for (int i=x-2;i<=x+2;i++)
            {
                var colour=marks.GetPixel(i,j);
                colour.B=1-((x-i)*(x-i)+(y-j)*(y-j))*.10f;
                marks.SetPixel(i,j,colour);
            }
            dirty=true;
        }
        foreach (var impact in view.Explosions)
        {
            var site = impact.At;
            float radius = impact.Kind==Kind.Infantry ? .31f : impact.Width*.32f;
            // Carry thrown soil over the existing lip, including the edge of a
            // collapsed trench. Only the simulation can create a crater or breach.
            if (impact.Kind.Artillery()) radius*=1.46f;
            if (impressions.GetValueOrDefault(site)>=radius) continue;
            impressions[site] = radius;
            int x = site.X*Texels+Texels/2, z = site.Y*Texels+Texels/2;
            int size = Mathf.CeilToInt(radius*Texels);
            for (int j=Math.Max(0,z-size); j<=Math.Min(z+size,marks.GetHeight()-1); j++)
            for (int i=Math.Max(0,x-size); i<=Math.Min(x+size,marks.GetWidth()-1); i++)
            {
                var delta = new Vector2(i+.5f-x,j+.5f-z);
                float r = delta.Length()/(radius*Texels);
                float edge = 1-.16f*Mathf.Sin(2.83f*i+1.79f*j);
                float strength = 1-Mathf.SmoothStep(.17f,edge,r);
                var color = marks.GetPixel(i,j);
                if (strength>color.R)
                    marks.SetPixel(i,j,new Color(strength,color.G,color.B));
            }
            dirty = true;
        }
        if (dirty) scorch.Update(marks);
    }
}
