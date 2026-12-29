namespace Redoubt;

public sealed partial class Battle
{
    // Use this side's snapshot. Only the escort consults the progress of its
    // own convoy. The intercept force knows the road and public objectives.
    internal void WinterPlan(BattleView view,Difficulty level,bool delegated,FieldPlan? field=null,IReadOnlySet<int>? busy=null)
    {
        if (Campaign is not { } run) return;
        bool blue=view.Side==Side.Blue;
        bool easy=level==Difficulty.Leicht, hard=level==Difficulty.Schwer;
        var mission=run.Mission.Id;
        int remaining=run.Mission.Limit*TicksPerSecond-view.Tick;
        int focus=mission==Chapter.Withdrawal ? 0 : 1;
        var troops=view.Own.Where(p=>p.Kind.GroundTroop() && p.Ready(view.Tick)).OrderBy(p=>p.Id).ToArray();
        var column=blue ? troops.Where(p=>run.ConvoyIds.Contains(p.Id)).ToArray() : [];
        var guards=troops.Except(column).Where(p=>p.Kind!=Kind.Medic && busy?.Contains(p.Id)!=true).ToArray();
        var enemies=view.Contacts.Where(p=>p.Kind.GroundTroop()).ToArray();
        var claims=new HashSet<Cell>();
        bool Free(Piece p) => !delegated || p.PlatoonNumber==null && Level(p)==Autonomy.Independent &&
            !p.Directed && !p.Garrisoned && !DefendingCover(p);
        void Approach(Piece p,Zone zone,int index,bool exact)
        {
            if (!Free(p)) return;
            // Keep occupied sites and claims distinct. Advance to another
            // entrance if a stationary friendly unit blocks the first one.
            if (zone.Contains(p.Cell) && claims.Add(p.Cell))
            {
                if (p.Target!=null && p.Target!=p.Cell) ApplyCommand(view.Side,[p.Id],null);
                return;
            }
            var sites=zone.Sites().Where(c=>view.Board.Open(c) && !claims.Contains(c) &&
                !troops.Any(t=>t.Id!=p.Id && t.Cell==c && (t.Target==null || t.Target==c)));
            if (!exact) sites=sites.Concat(Board.Cardinal(zone.Cell).SelectMany(Board.Cardinal)
                .Where(c=>view.Board.Open(c) && !claims.Contains(c)));
            foreach(var goal in sites.Distinct().OrderBy(c=>(!zone.Contains(c),p.Target!=c,c.Distance(p.Cell))))
            {
                if (goal!=p.Target && goal!=p.Cell &&
                    ApplyCommand(view.Side,[p.Id],goal)!=null) continue;
                claims.Add(goal);
                if (delegated && goal!=p.Cell) pieces[p.Id]=pieces[p.Id] with { Duty=new(DutyKind.Zone,index) };
                return;
            }
        }

        for(int i=0;i<guards.Length;i++)
        {
            var p=guards[i];
            if (!Free(p)) continue;
            var target=Map.Zones[focus];
            var contact=enemies.MinBy(t=>t.Cell.Distance(p.Cell));
            bool close=contact!=null && p.Cell.Within(contact.Cell,view.Whiteout ? 2 : 5);
            bool reserve=i==guards.Length-1 && guards.Length>2;
            if (easy && i>0 && view.Tick<i*6*TicksPerSecond && !close) continue;
            // The slower commander detaches a flank guard even when time
            // is short. Better commanders recall it as the objective changes.
            if (easy && !blue && mission==Chapter.Withdrawal && i>=guards.Length-2 && guards.Length>2 &&
                !close && view.Tick<58*TicksPerSecond && view.Control[2]!=view.Side)
                target=Map.Zones[2];
            if (mission==Chapter.PassAttack && reserve && !easy && view.Tick<55*TicksPerSecond &&
                (blue ? !hard : view.Control[focus]==view.Side) && !close)
                target=Map.Zones[2];
            if (mission==Chapter.PassAttack && blue && easy && i<2 && view.Tick<35*TicksPerSecond)
                target=Map.Zones[0];
            // An early counterattack down to the bend leaves the pass exposed.
            // The middle setting screens B. Hard keeps the main force on B.
            if (!blue && easy && mission==Chapter.PassAttack && view.Control[1]==view.Side && !close &&
                view.Tick<60*TicksPerSecond)
                target=Map.Zones[0];
            if (!blue && level==Difficulty.Normal && mission==Chapter.PassAttack && view.Control[1]==view.Side &&
                remaining>60*TicksPerSecond && !close && !reserve)
                target=new(new(35,17));
            if (mission==Chapter.Supply)
            {
                if (blue && column.Length>0)
                {
                    var lead=column.MaxBy(t=>t.Cell.X)!;
                    // Screen the road ahead of the loads, leaving the
                    // checkpoint itself free for the unarmed column.
                    int x=hard ? Math.Clamp(lead.Cell.X+9,37,64) : Math.Clamp(lead.Cell.X+7,28,64);
                    int y=x<34 ? 18 : 16;
                    target=new(new(x,y+(i%2==0 ? -1 : 1)));
                }
                else if (!blue && !hard && (!reserve || easy))
                    target=new(new(easy ? 29 : 39,easy ? 18 : 16));
            }
            if (mission==Chapter.Withdrawal && !blue && hard && reserve && remaining>90*TicksPerSecond)
                target=new(new(28,24));
            if (mission==Chapter.Withdrawal && blue && reserve && easy && column.Any(t=>t.Cell.X>37))
                target=new(new(31,23));
            if (close && !easy && mission!=Chapter.Withdrawal && !p.Stats.Reaches(p.Cell,contact!.Cell) &&
                (hard || mission==Chapter.Supply) && remaining>20*TicksPerSecond)
                target=new(contact.Cell);
            // A confirmed push recalls the screen to the pass or the bend.
            // On the supply road only divert a spare guard. The column keeps
            // its own waypoints and is never part of the reaction force.
            if (field!=null)
            {
                if (mission!=Chapter.Supply && field.Urgent(focus) && (reserve || !easy && !close))
                    target=Map.Zones[focus];
                else if (mission==Chapter.Withdrawal && reserve && !easy && field.Urgent(1) &&
                    !field.Urgent(0) && (!blue || column.Any(t=>t.Cell.X>Map.Zones[1].Cell.X)))
                    target=Map.Zones[1];
                if (mission==Chapter.Supply && reserve && !close)
                {
                    int threatened=field.Weight[0]>field.Weight[1] ? 0 : 1;
                    if (field.Urgent(threatened) && (!blue || column.Any(t=>t.Cell.X<=Map.Zones[threatened].Cell.X)))
                        target=Map.Zones[threatened];
                }
            }
            if (p.Exhausted && !close && !easy && view.Control[focus]==view.Side && p.Target==null)
            {
                var march=PreviewWalk(view,p,target.Cell);
                if (march!=null && remaining>march.Ticks+CaptureTicks+12*TicksPerSecond) continue;
            }
            Approach(p,target,focus,false);
        }

        foreach(var p in column)
        {
            if (run.Waypoint(p.Id) is not { } waypoint || !Free(p)) continue;
            if (!easy && p.Carrier && remaining>70*TicksPerSecond && guards.Length>0 &&
                enemies.Any(t=>p.Cell.Within(t.Cell,5)) && !view.Whiteout)
            {
                if (p.Target!=null) ApplyCommand(view.Side,[p.Id],null);
                continue;
            }
            Approach(p,waypoint,focus,true);
        }
        if (delegated) return;
        foreach (var battery in view.Batteries)
        {
            if (battery.Guns.Any(p=>p.InTransit(view.Tick))) continue;
            var ids=battery.Guns.Select(p=>p.Id).ToArray();
            var aim=enemies.FirstOrDefault(e=>battery.Guns.Any(p=>CanBombard(p,Map,e.Cell)) &&
                troops.All(p=>!p.Cell.Within(e.Cell,2)));
            if (aim!=null && view.HasAmmunition(battery.Guns[0]))
                Order(view.Side,ids,OrderKind.Barrage,point:aim.Cell);
            else if (battery.Fire!=null)
                Command(view.Side,ids,null);
            else if (battery.Guns.All(p=>p.Cell.X<34))
                Relocate(view.Side,ids,new(35,17));
        }
    }
}
