using Redoubt;
using System;
using System.Diagnostics;
using System.Linq;

internal sealed class VerdunTrial
{
    internal const int Minute=60*Battle.TicksPerSecond;
    internal const int Limit=210*Minute;
    internal const string Header="seed,side,orders,seconds,contact,changes,frSpent,deSpent,frLoss,deLoss,frCutSeconds,deCutSeconds,longestQuietSeconds,outcome,reason,p95ms,maxMs";
    private int contact=-1,last,quiet,changes,blueCut,goldCut,total;
    private readonly double[] steps=new double[Limit];
    private Redoubt.Side?[]? control;

    internal VerdunTrial Fork()
    {
        var copy=new VerdunTrial { contact=contact,last=last,quiet=quiet,changes=changes,
            blueCut=blueCut,goldCut=goldCut,total=total,control=control };
        steps.CopyTo(copy.steps,0);
        return copy;
    }

    internal void Step(Session session,Difficulty orders)
    {
        long start=Stopwatch.GetTimestamp();
        BattlePlanner.Play(session.Match,session.Player,orders);
        session.Step();
        int tick=session.Match.Tick;
        steps[tick-1]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var a=session.Match.Observe(Side.Blue);
        var b=session.Match.Observe(Side.Gold);
        if (contact<0 && (a.Contacts.Any(p=>p.Kind.GroundTroop()) || b.Contacts.Any(p=>p.Kind.GroundTroop())))
            contact=tick;
        if (a.DeliveryBlocked) blueCut++;
        if (b.DeliveryBlocked) goldCut++;
        var f=a.VerdunStatus!;
        var g=b.VerdunStatus!;
        int count=f.Losses+g.Losses+2*Battle.InitialReserves-f.Reserves-g.Reserves;
        quiet=Math.Max(quiet,tick-last);
        if (control!=null)
            for (int i=0;i<control.Length;i++)
                if (control[i]!=a.Control[i]) { last=tick; changes++; }
        if (count!=total) last=tick;
        total=count;
        control=a.Control;
    }

    internal string Result(Session session,Difficulty orders)
    {
        var battle=session.Match;
        int n=battle.Tick;
        Array.Sort(steps,0,n);
        var a=battle.Observe(Side.Blue).VerdunStatus!;
        var b=battle.Observe(Side.Gold).VerdunStatus!;
        return FormattableString.Invariant($"{battle.Seed},{session.Player},{orders},{n/4d},{contact/4d},{changes},{Battle.InitialReserves-a.Reserves},{Battle.InitialReserves-b.Reserves},{a.Losses},{b.Losses},{blueCut/4d},{goldCut/4d},{quiet/4d},{session.View.Outcome},{a.Reason},{steps[n*95/100]:F3},{steps[n-1]:F3}");
    }

    internal static void Run(int seed,Side side,Difficulty orders)
    {
        var session=new Session(()=>new Battle(Verdun.Map,seed),side,Difficulty.Normal);
        var trial=new VerdunTrial();
        Console.WriteLine(Header);
        while (!session.Ended && session.Match.Tick<Limit)
        {
            trial.Step(session,orders);
            if (session.Match.Tick%(10*Minute)==0) Console.Error.WriteLine(session.Match.Tick/Minute);
        }
        Console.WriteLine(trial.Result(session,orders));
    }
}
