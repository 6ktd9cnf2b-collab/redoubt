using Redoubt;
using System.Diagnostics;
using System.Globalization;

internal static class LargeChecks
{
    internal static void Run(int count)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.WriteLine("map,troopsPerSide,minutes,p50ms,p95ms,p99ms,maxMs,paths,pathMs,sightMs,managedBytes,rss,allocatedBytes,contacts,impacts");
        foreach (var map in new[]{Somme.TrenchMaps[0],LargeTrial.Terrain()})
        {
            var board=map.Board;
            Cell start=new(0,0),end=new(board.Width-1,board.Height-1);
            if (board.Route(start,end)==null || board.Route(start,end,new HashSet<Cell>{new(0,1),new(1,0),new(1,1)})!=null ||
                map.Zones.Any(z=>board.Route(end,z.Cell)==null)) throw new Exception("Randweg");
            var battle=LargeTrial.Create(map,count);
            using var process=Process.GetCurrentProcess();
            var times=new double[30*60*Battle.TicksPerSecond];
            for (int block=0;block<6;block++)
            {
                using var profile=new SimulationProfile();
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                int contacts=0,impacts=0;
                for (int i=0;i<times.Length;i++)
                {
                    long startTime=Stopwatch.GetTimestamp();
                    if (battle.Tick>0 && battle.Tick%240==0)
                        LargeTrial.Wave(battle,count,battle.Tick/240);
                    battle.Advance();
                    var view=battle.Observe(Side.Blue);
                    contacts+=view.Contacts.Count();
                    impacts+=view.Impacts.Count();
                    times[i]=Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
                }
                if (battle.Finished || contacts==0 || impacts==0) throw new Exception("Fehlende Gefechtslast");
                long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
                Array.Sort(times);
                long live=GC.GetTotalMemory(true);
                process.Refresh();
                Console.WriteLine($"{map.Name},{count},{(block+1)*30},{times[3600]:F3},{times[6840]:F3},{times[7128]:F3},{times[^1]:F3},{profile.Paths.Calls},{profile.Paths.Milliseconds:F1},{profile.Visibility.Milliseconds:F1},{live},{process.WorkingSet64},{bytes},{contacts},{impacts}");
            }
        }
    }
}
