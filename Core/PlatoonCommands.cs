namespace Redoubt;

// These orders belong to the formation so that S and J can pause and
// resume it without interrupting an individual member's orders.
internal sealed record PlatoonAttack(int Enemy) : Assignment(OrderKind.Attack,Enemy);
internal sealed record PlatoonPause(int Enemy=-1) : Assignment(OrderKind.Stop,Enemy);

public sealed partial class Battle
{
    // Keep an active passage and its reserved exit until the next free cell.
    private static Piece EndManoeuvre(Piece unit) => unit with
    {
        PlatoonRetreat=false, Assignment=null, Target=null, Automatic=null, Entering=false,
        Station=null, Waiting=false, Treating=null, AidBase=null, FightingOnMarch=false,
        WindowOrder=false, Halted=false, HoldingCover=false
    };

    private string? SecureGround(BattleView view,Platoon group,Piece guide,Piece[] members,Mission task,Cell? point)
    {
        if (task==Mission.Attack)
        {
            // Use the ordinary F rules for each weapon, including visibility,
            // reachable targets and preference for nearby flamethrowers.
            bool accepted=false;
            foreach (var unit in members.Where(p=>p.Id==guide.Id || p.CanFollowPlatoon))
                if (AttackTarget(unit,view,point,platoon:true))
                    accepted=true;
            if (!accepted) return "Kein sichtbarer Gegner erreichbar";
        }
        if (pieces[guide.Id].Assignment is not PlatoonAttack)
            ApplyCommand(view.Side,[guide.Id],null);
        platoons[(int)view.Side][group.Number]=group with
        {
            Order=new(task,guide.Cell), Contact=null, Returning=null, Bound=null,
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
        var groups=CompletePlatoons(view,selected);
        if (groups.Length==0) return ApplyCommand(side,selected,null,halt:true);
        var targets=view.StopTargets(selected).ToArray();
        if (targets.Length==0) return "Kein freier Trupp · Einzelaufträge laufen weiter";
        if (ApplyCommand(side,targets.Select(p=>p.Id),null,halt:true) is string error) return error;
        foreach (var unit in targets.Where(p=>groups.Any(g=>g.PausesWithPlatoon(p))))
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
            p.PlatoonNumber!=null).ToArray();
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
    // A whole platoon pauses its manoeuvre, including gathering before
    // the first mission. A partial selection stops personal orders instead.
    public IEnumerable<Piece> StopTargets(IReadOnlySet<int> selected)
    {
        var groups=Battle.CompletePlatoons(this,selected);
        return Own.Where(p=>selected.Contains(p.Id) && p.Commandable(Tick) &&
            groups.All(g=>p.PlatoonNumber!=g.Number || g.PausesWithPlatoon(p)));
    }

    public IEnumerable<Piece> ReleaseTargets(IReadOnlySet<int> selected)
    {
        var paused=Battle.CompletePlatoons(this,selected)
            .Where(g=>Members(g.Number).Any(p=>p.Assignment is PlatoonPause))
            .Select(g=>g.Number).ToHashSet();
        return Own.Where(p=>p.CanRelease && selected.Contains(p.Id) &&
            (p.Assignment is PlatoonPause || p.PlatoonNumber is not int number || !paused.Contains(number)));
    }
}
