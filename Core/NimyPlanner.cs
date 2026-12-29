namespace Redoubt;

public sealed partial class Battle
{
    internal void NimyPlan(BattleView view,Difficulty level,bool delegated)
    {
        // The computer assigns separate posts to guards, reserves and
        // runners. Delegating free squads with F2 never breaks up a platoon.
        if (!delegated && view.Tick==0 && view.Platoons.Length>0)
        {
            foreach (var group in view.Platoons) Disband(view.Side,group.Number);
            view=Observe(view.Side);
        }
        var mission=Campaign?.Mission;
        var chapter=mission?.Id;
        bool blue=view.Side==Side.Blue;
        bool easy=level==Difficulty.Leicht, hard=level==Difficulty.Schwer;
        int seconds=view.Tick/TicksPerSecond;
        // On easy the British either rush the road or wait for the rest
        // of the column. In thick mist, keep assault orders for two seconds.
        bool rushRoad=blue && easy && !view.EarlySpecialists;
        if (mission==null && !delegated && (easy && !rushRoad && seconds<8 ||
            hard && view.Mist>2f/3 && seconds%2!=0)) return;
        var troops=view.Own.Where(p=>p.Kind.Captures() && p.Ready(view.Tick) && p.PlatoonNumber==null)
            .OrderBy(p=>p.Id).ToArray();
        var available=troops.Where(p=>!delegated ||
            view.Level(p)==Autonomy.Independent && !p.Directed && !p.Garrisoned && !DefendingCover(p)).ToArray();
        bool assault=!blue && hard && !delegated;
        var road=Map.Zones[3].Cell;
        // Keep the column moving. Break distance ties in favour of the
        // squads that have already pushed farther south.
        if (assault && chapter==Chapter.Bridgehead)
            available=available.OrderBy(p=>p.Target==null).ThenBy(p=>p.Cell.Distance(road))
                .ThenByDescending(p=>p.Cell.Y).ToArray();
        var claimed=troops.Where(p=>!available.Contains(p)).Select(p=>p.Target ?? p.Cell).ToHashSet();
        bool Own(int i) => CampaignRun.Secured(view.Control,view.Captures,i,view.Side);
        bool Danger(int i) => view.Captures[i].Contested || view.Captures[i].Claimant==view.Side.Other() ||
            view.Contacts.Any(p=>p.Kind.Captures() && p.Cell.Within(Map.Zones[i].Cell,5));
        int Closest(Piece p,IEnumerable<int> zones) => zones.MinBy(i=>p.Cell.Distance(Map.Zones[i].Cell));
        int[] crossings=[0,1,2];
        var open=crossings.Where(i=>view.Bridges[i].Open).ToArray();
        bool linked=open.Any(Own);
        int rate=view.BridgeRate(view.Side);
        bool lastPush=view.BridgeBattle && hard && view.RivalScore>view.Score &&
            VictoryScore-view.RivalScore<=30*view.BridgeRate(view.Side.Other());
        var guards=new HashSet<int>();

        void Send(Piece p,Zone zone,int index)
        {
            if (zone.Contains(p.Cell) && claimed.Add(p.Cell))
            {
                if (p.Target!=null && p.Target!=p.Cell) ApplyCommand(view.Side,[p.Id],null);
                return;
            }
            var sites=zone.Sites().Concat(zone.Sites().SelectMany(Board.Cardinal)).Distinct()
                .Where(c=>view.Board.Open(c) && !claimed.Contains(c) &&
                    !troops.Any(t=>t.Id!=p.Id && t.Cell==c && (t.Target==null || t.Target==c)));
            foreach (var target in sites.OrderBy(c=>(!zone.Contains(c),p.Target!=c,c.Distance(p.Cell))))
            {
                if (p.Target!=target && ApplyCommand(view.Side,[p.Id],target)!=null) continue;
                claimed.Add(target);
                if (delegated) pieces[p.Id]=pieces[p.Id] with { Duty=new(DutyKind.Zone,index) };
                return;
            }
        }

        // React only to the public crossing state. Delegated pioneers leave
        // demolition and closing a friendly route to the player.
        bool Engineer(Piece p,int lane)
        {
            if (p.Kind!=Kind.Pioneer) return false;
            if (p.Assignment is BridgeWork) return true;
            var bridge=view.Bridges[lane];
            if (mission==null && !easy && bridge.Open && !bridge.Prepared && Own(lane) && !Danger(lane))
            {
                var repairs=crossings.Where(k=>Own(k) && !view.Bridges[k].Open && view.Bridges[k].Work==null).ToArray();
                if (repairs.Length>0)
                {
                    lane=Closest(p,repairs);
                    bridge=view.Bridges[lane];
                }
            }
            BridgeAction? job=null;
            if (bridge.Charge==view.Side.Other()) job=BridgeAction.Disarm;
            else if ((!blue || mission==null) && !bridge.Open)
                job=bridge.Destroyed ? BridgeAction.Repair : BridgeAction.Open;
            else if (blue && !delegated && !easy && chapter is Chapter.Bridgehead or Chapter.MonsRetreat && bridge.Open &&
                open.Length>1 && view.Control[lane]==Side.Blue)
            {
                if (hard && lane==1 && seconds>=12 && Danger(lane)) job=bridge.Prepared ? BridgeAction.Detonate : BridgeAction.Prepare;
                if (lane==2 && chapter==Chapter.MonsRetreat) job=BridgeAction.Close;
            }
            return job!=null && bridge.Work==null && WorkBridge(view.Side,p.Id,lane,job.Value);
        }

        for (int i=0;i<available.Length;i++)
        {
            var p=available[i];
            if (easy && seconds<3*(i%4) && !view.Contacts.Any(e=>e.Cell.Within(p.Cell,4))) continue;
            if (blue && view.Column?.ContainsKey(p.Id)==true)
            {
                if (!p.Withdrawing) Withdraw(p,view);
                continue;
            }
            int lane=Closest(p,crossings);
            if (Engineer(p,lane)) continue;

            // Wait near the north bank while a pioneer turns the bridge.
            // Avoid committing the entire northern force to a long detour.
            if (!blue && p.Cell.Y<Nimy.CanalY && !view.Bridges[lane].Open &&
                (view.Bridges[lane].Work!=null || seconds<10 &&
                    troops.Any(t=>t.Kind==Kind.Pioneer && t.Cell.Within(Nimy.Bank(lane,Side.Gold),5))))
            {
                Send(p,new(new(Nimy.Axis(lane),Nimy.CanalY-5)),lane);
                continue;
            }

            int target=lane;
            if (mission==null)
            {
                if (!view.Bridges[lane].Open && !(rushRoad && seconds<12)) target=Closest(p,open);
                // Secure two crossings. Keep one guard even at a quiet
                // bridge unless the enemy is about to win on points.
                if (Own(target) && !Danger(target) && rate<2 && (lastPush || !guards.Add(target)))
                {
                    var help=open.Where(k=>!Own(k) || Danger(k)).ToArray();
                    if (help.Length>0) target=Closest(p,help);
                }
            }
            else if (chapter==Chapter.FirstContact)
            {
                if (!blue && p.Cell.Y<Nimy.CanalY && !view.Bridges[lane].Open) target=Closest(p,open);
                if (!easy && Own(target) && !guards.Add(target) && !Danger(target))
                {
                    var help=crossings.Where(k=>!Own(k) && (blue || view.Bridges[k].Open)).ToArray();
                    if (help.Length>0) target=Closest(p,help);
                }
            }
            else if (chapter==Chapter.MonsRetreat)
            {
                // At C, engineers follow the road to Mons without reserving
                // infantry positions at D before they can join the fight.
                if (assault && lane==2 && p.Kind==Kind.Pioneer && !p.Cell.Within(road,5))
                {
                    Send(p,mission.Exit!,3);
                    continue;
                }
                target=!blue || p.Cell.X>=45 || hard && p.Kind==Kind.Pioneer ? 3 : 1;
                if (!blue && easy && i%3==0 && seconds<35) target=lane;
            }
            else if (assault)
            {
                // A secures the supply line. Probe D from B and C. If the
                // road is defended, secure a crossing before sending reserves.
                if (!view.Bridges[lane].Open) lane=Closest(p,open);
                bool guard=view.Control[3]==view.Side && troops.Length>1 &&
                    Map.Zones[3].Contains(p.Cell) && guards.Add(3);
                bool advance=view.Control[3]!=view.Side && lane!=0 &&
                    (!Danger(3) || p.Cell.Y>=road.Y-3);
                target=linked || guard || advance ? 3 : lane;
            }
            else if (blue)
            {
                if (p.Cell.Y>=31 || !easy && Danger(3)) target=3;
                else if (hard && !Danger(lane) && Own(lane) && !guards.Add(lane)) target=3;
            }
            else
            {
                if (!view.Bridges[lane].Open) target=Closest(p,open);
                if (linked && (troops.Length==1 || !Own(target) || !guards.Add(target)) ||
                    !easy && p.Cell.Y>Nimy.CanalY+2 && lane==2 && i%3!=0)
                    target=3;
            }
            Send(p,Map.Zones[target],target);
        }
    }
}
