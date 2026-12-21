namespace Redoubt;

internal enum SerreDirection { North, South, East, West }
internal sealed record SerrePush(int Zone,SerreDirection From,int Peak,int Start,int Last);

// One history per side in one campaign run. Never retain a contact ID,
// target, session or player identity. Only completed pushes form a pattern.
internal sealed class SerreHistory
{
    private const int PairWindow=90*Battle.TicksPerSecond;
    internal const int Expectation=32*Battle.TicksPerSecond;
    private readonly SerrePush?[] active=new SerrePush?[3], previous=new SerrePush?[3], last=new SerrePush?[3];

    internal SerrePush? Last(int zone) => last[zone];

    internal SerrePush? Observe(SerreAssessment report,Side side)
    {
        int now=report.Tick;
        SerrePush? expected=null;
        foreach (var section in report.Sections)
        {
            int i=section.Zone;
            if (active[i] is { } push && now-push.Last>=SerreObserver.Lifetime)
            {
                previous[i]=last[i];
                last[i]=push;
                active[i]=null;
            }
            if (active[i] is { } ongoing)
            {
                if (section.Visible>0)
                    active[i]=ongoing with { Peak=Math.Max(ongoing.Peak,section.Visible), Last=now };
            }
            else if (section.Visible>=2 && section.Approaching>0 && section.From is { } from)
                active[i]=new(i,from,section.Visible,now,now);

            if (last[i] is not { } latest || previous[i] is not { } earlier ||
                latest.From!=earlier.From || latest.Last-earlier.Last>PairWindow ||
                now-latest.Last>Expectation || Math.Min(latest.Peak,earlier.Peak)<3) continue;
            if (report.Sections.Any(s=>s.Zone!=i && (s.Visible>=2 || s.Capture.Claimant==side.Other())) ||
                section.Visible>=2 && section.From!=latest.From)
            {
                // A new direction supersedes the prediction even if the
                // scouts disappear before the next decision.
                previous[i]=null;
                continue;
            }
            if (expected==null || latest.Last>expected.Last) expected=latest;
        }
        return expected;
    }
}
