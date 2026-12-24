using System;

// Feedback is in GPU milliseconds, never in simulation ticks or in time
// spent waiting for the frame limiter. Allow for the delayed Metal samples.
internal sealed class FieldQuality
{
    internal const int Native=12, Minimum=8;
    internal int Scale { get; private set; }=Native;
    internal bool Reduced { get; private set; }
    private double total;
    private int count, spare, skip;

    // Both one-shot shadow exposures precede the first composite. Their
    // delayed samples cannot predict the cost of the new steady state.
    internal void BeginComposite()
    {
        total=0;
        count=spare=0;
        skip=5;
    }

    internal void Measure(double milliseconds,int fps,bool moving,bool composite)
    {
        if (skip>0) { skip--; return; }
        if (!double.IsFinite(milliseconds) || milliseconds<=0 || fps is not (30 or 40 or 60)) return;
        total+=Math.Min(milliseconds,50);
        if (++count<8) return;
        double load=total*fps/(1000*count);
        total=0;
        count=0;
        // Discarding the light exposures redraws the entire horizon. A
        // settled composite needs no reserve for a changing projection.
        // Still leave 16% for the native canvas and frame-to-frame variation.
        double limit=composite && !moving ? .84 : .72;
        if (load>limit)
        {
            spare=0;
            if (!Reduced) Reduced=true;
            else if (Scale>Minimum)
            {
                // Reserve part of the frame for changing the projection,
                // effects and the native canvas. Avoid cascading reallocations.
                Scale=Math.Max(Minimum,(int)(Scale*Math.Sqrt(.53/load)));
                skip=5;
            }
        }
        else if (load>.42 || moving) spare=0;
        else if (++spare>=12)
        {
            if (Scale<Native) { Scale++; skip=5; }
            else Reduced=false;
            spare=0;
        }
    }
}
