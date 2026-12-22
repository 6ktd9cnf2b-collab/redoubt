namespace Redoubt;

// A platoon can replace its own attack or pause without overriding a
// subordinate's identical-looking personal F or S.
internal sealed record PlatoonAttack(int Enemy) : Assignment(OrderKind.Attack,Enemy);
internal sealed record PlatoonPause(int Enemy=-1) : Assignment(OrderKind.Stop,Enemy);

public sealed partial class Battle
{
    // Keep an active passage and its reserved exit until the next free cell.
    private static Piece EndManoeuvre(Piece unit) => unit with
    {
        PlatoonRetreat=false, Assignment=null, Target=null, Automatic=null, Entering=false,
        Station=null, Waiting=false, Treating=null, AidBase=null, FightingOnMarch=false,
        WindowOrder=false, Halted=false
    };

    private string? SecureGround(BattleView view,Platoon group,Piece officer,Piece[] members,Mission task,Cell? point)
    {
        if (task==Mission.Attack)
        {
            // Use the ordinary F rules for each weapon, including visibility,
            // reachable targets and preference for nearby flamethrowers.
            bool accepted=false;
            foreach (var unit in members.Where(p=>p.Id==officer.Id || p.CanFollowPlatoon))
                if (AttackTarget(unit,view,point,platoon:true))
                    accepted=true;
            if (!accepted) return "Kein sichtbarer Gegner erreichbar";
        }
        if (pieces[officer.Id].Assignment is not PlatoonAttack)
            ApplyCommand(view.Side,[officer.Id],null);
        platoons[(int)view.Side][group.Number]=group with
        {
            Order=new(task,officer.Cell), Contact=null, Returning=null, Bound=null,
            Guard=null, Decision=null, ReleasedEnemy=null, ResumeAt=0, Regrouping=[]
        };
        HoldGround(members);
        return null;
    }

    // Unlike area defence, V never redistributes the men. Each fighter
    // whose contact ends secures the ground he actually reached.
    private void HoldGround(Piece[] members)
    {
        foreach (var member in members)
        {
            var unit=pieces[member.Id];
            if (!unit.CanFollowPlatoon || unit.Assignment is PlatoonAttack) continue;
            SetStation(unit with { Response=null },unit.Cell,false);
        }
    }

    private string? StopSelection(Side side,IEnumerable<int> ids)
    {
        var selected=ids.ToHashSet();
        var view=Observe(side);
        var group=SelectedGroundPlatoon(view,view.Own.Where(p=>selected.Contains(p.Id)));
        // Gathering before the first mission is also a platoon activity.
        // A stop here must not turn every follower into a personal hold.
        if (group==null) return ApplyCommand(side,selected,null,halt:true);
        var following=view.Own.Where(group.PausesWithOfficer).ToArray();
        selected.UnionWith(following.Select(p=>p.Id));
        if (ApplyCommand(side,selected,null,halt:true) is string error) return error;
        foreach (var unit in following)
        {
            var pause=unit.Assignment as PlatoonPause ??
                new PlatoonPause(unit.Assignment is PlatoonAttack attack ? attack.Enemy : -1);
            pieces[unit.Id]=pieces[unit.Id] with { Assignment=pause };
        }
        return null;
    }

    // Explicitly abandon a personal order, including a running patrol. J
    // remains safe to use on mixed selections without cancelling marches.
    internal string? Rejoin(Side side,int[] ids)
    {
        var view=Observe(side);
        var members=view.Own.Where(p=>ids.Contains(p.Id) && p.Commandable(Tick) &&
            view.Platoons.Any(g=>g.Number==p.PlatoonNumber && g.Leader!=null && g.Leader!=p.Id)).ToArray();
        if (members.Length==0 || members.Length!=ids.Length) return "Geführte Zugmitglieder wählen";
        if (members.Any(p=>p.BoundToHouse)) return "Zuerst das Gebäude verlassen";
        return ApplyCommand(side,ids,null);
    }

    private void ResumeMission(Piece unit,PlatoonPause pause)
    {
        var order=FormationOf(unit)?.Order;
        if (order?.Task==Mission.Retreat)
            WithdrawFoot(unit with { PlatoonRetreat=true },Observe(unit.Side),null);
        else if (order?.Task==Mission.Attack && pause.Enemy>=0)
        {
            var view=Observe(unit.Side);
            var enemy=view.Contacts.FirstOrDefault(p=>p.Id==pause.Enemy);
            if (enemy!=null && CanAttack(unit,enemy,view)) AttackEnemy(unit,enemy,platoon:true);
        }
    }
}

public partial record BattleView
{
    public IEnumerable<Piece> ReleaseTargets(IReadOnlySet<int> selected)
    {
        var group=Battle.SelectedGroundPlatoon(this,Own.Where(p=>selected.Contains(p.Id)));
        return Own.Where(p=>p.CanRelease && (selected.Contains(p.Id) ||
            p.Assignment is PlatoonPause && group!=null && p.PlatoonNumber==group.Number));
    }
}
