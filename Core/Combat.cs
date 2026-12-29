namespace Redoubt;

public sealed partial class Battle
{
    private bool EligibleTarget(Piece actor,Piece target) =>
        actor.Side!=target.Side && !Ignored(target) &&
        (target.Kind!=Kind.HQ || !Map.TrenchVictory && actor.Kind!=Kind.Heavy) &&
        target.Flight?.OnGround!=true && (!target.Kind.Airborne() ||
            actor.Kind.CanEngageAir() && (target.Kind==Kind.Balloon || target.Ready(Tick)));

    private static bool InFiringSector(Piece actor,Piece target) =>
        target.Kind.Airborne() || actor.Mount?.TurningTo==null && actor.InSector(target.AimFrom(actor));

    private bool CanEngage(Piece actor,Piece target,bool ignoreSector=false) =>
        !target.Concealed && !target.Underground(Tick) && EligibleTarget(actor,target) &&
        (ignoreSector || InFiringSector(actor,target)) &&
        actor.Stats.Reaches(actor.Cell,target.AimFrom(actor)) && ClearSight(actor,target);

    // One volley per uninterrupted contact. Changing enemies or issuing
    // another waypoint under fire cannot renew the stop. Actual obstructions
    // and the range of an ordered attack are handled separately in Move.
    private bool FightOnMarch(Piece unit,Cell goal,out bool passing)
    {
        passing=false;
        if (unit.Assignment?.Kind==OrderKind.Retreat)
        {
            var group=FormationOf(unit);
            return unit.Treating!=null || group?.Order?.Task==Mission.Retreat &&
                (group.Guard?.Holds(unit)==true || group.Regrouping.Contains(unit.Id));
        }
        if (unit.Stats.Power==0 || unit.Carrier || unit.Assignment is PassageWork or BridgeWork ||
            unit.Assignment?.Kind is OrderKind.Cover or OrderKind.Attack || unit.Entering) return false;
        var formation=unit.Target==null ? FormationOf(unit) : null;
        if (formation?.Order?.Task==Mission.Cover) return false;
        int zone=unit.Assignment is { Kind:OrderKind.Capture } capture ? capture.ReferenceId :
            formation?.Order is { Task:Mission.Capture } order ? order.Zone : -1;
        bool ahead=false;
        foreach (var other in pieces.Values)
        {
            if (other.Side==unit.Side || other.Stats.Power==0 || other.Kind.Artillery() ||
                !CanEngage(unit,other) || !unit.Sees(other.Nearest(unit.Cell),Tick) || PassContact(unit,other)) continue;
            if (other.Occupies(goal) && ApproachForMelee(unit,other)) continue;
            // A defender holds its assigned area. A trench assault must
            // deal with defenders within the section before sweeping on.
            if (formation?.Order is { Task:Mission.Defend } defence && unit.Cell.Within(defence.Goal,Platoon.Radius) ||
                zone>=0 && Map.Zones[zone].Contains(other.Cell) ||
                unit.Assignment is TrenchOrder assault && assault.Section.Contains(other.Cell)) return true;
            passing=true;
            var at=other.Nearest(unit.Cell);
            if ((goal.X-unit.Cell.X)*(at.X-unit.Cell.X)+(goal.Y-unit.Cell.Y)*(at.Y-unit.Cell.Y)>=0)
                ahead=true;
        }
        return ahead && !unit.PassingContact && ReadyToFire(unit);
    }

    private readonly Random movingRoll;

    private bool ReadyToFire(Piece unit) => unit.Ready(Tick) && unit.NextShot<=Tick &&
        !((unit.UnderArtilleryFire(Tick) || pressure!=null && Pressure(unit).Slowed) &&
          Tick-unit.LastAttack<2*unit.Stats.Cooldown);

    private bool MissesShot(Piece unit) =>
        BayonetActive(unit) && bayonetRoll.Next(10)==0 ||
        unit.Kind.GroundTroop() && unit.MoveAt>Tick && !unit.Garrisoned && movingRoll.Next(10)==0;

    private void ResolveCombat()
    {
        // Both sides act on the same snapshot. A simultaneous loss of both HQs is a draw.
        var damage = new Dictionary<int, int>();
        HashSet<Cell>? breachedNow=null;
        var masonry = new Dictionary<Cell, int>();
        RegroupFireOrders();
        foreach (var unit in pieces.Values)
            if (unit is { Target:null, Assignment:AmbushOrder { Hidden:false } })
                pieces[unit.Id] = PrepareAmbush(unit);
        var units = pieces.Values.ToArray();
        Piece[] visible;
        using (SimulationProfile.Current?.Visibility.Measure())
            visible = units.Where(p=>SeenByOpponent(p,units)).ToArray();
        if (Options.Sectors)
        {
            RotateNests(visible);
            units=pieces.Values.ToArray();
        }
        ObserveMedics(visible);
        foreach (var actor in units)
        {
            if (actor.Carrier || actor.Stats.Power == 0 || !ReadyToFire(actor) || actor.InTransit(Tick) ||
                actor.Response is {Shell:true} || actor.Automatic?.Bunker!=null ||
                actor.Assignment is PassageWork { Started:not null } or BridgeWork { Started:not null } || actor.Repairing != null || actor.Flight is { OnMission: false })
                continue;
            if (actor.Target==null && actor.Assignment is AmbushOrder)
            {
                if (actor.Concealed)
                    TriggerAmbush(actor,visible,damage);
                continue;
            }
            if (actor.Kind.Artillery())
            {
                if (actor.Assignment is FireOrder order)
                    readyGuns.Add((actor,order));
                continue;
            }
            bool house=CanHitHouse(actor);
            if (house)
            {
                var cell = actor.Target!.Value;
                int strength = actor.Stats.Power * (actor.Kind==Kind.Flame ? 2 : 1);
                if (!MissesShot(actor))
                {
                    masonry[cell] = masonry.GetValueOrDefault(cell) + strength;
                    if (actor.Kind==Kind.Flame) Scorch(actor,cell,null);
                }
                impacts.Add(new Impact(actor.Cell,cell,actor.Kind,false));
            }
            else
            {
                var target=ChooseTarget(actor,visible.Where(p=>CanEngage(actor,p)));
                if (target == null)
                    continue;
                if (Melee(actor,target))
                {
                    // Resolve losses together, including the usual consequences of a lost unit.
                    damage[target.Id] = target.Health;
                    impacts.Add(new Impact(actor.Cell,target.Cell,actor.Kind,false,target.Kind) { Melee=true });
                    pieces[actor.Id] = actor with { FireAt=Tick+actor.Stats.Cooldown };
                    continue;
                }
                if (TryGrenade(actor,target,units))
                {
                    smallArms[target.Id] = actor;
                    continue;
                }
                bool miss = ProtectedFrom(target,actor.Cell,units) && coverRoll.Next(5)==0;
                miss |= MissesShot(actor);
                if (!miss)
                {
                    int amount = actor.Stats.Power;
                    if (!target.Kind.Mobile() && actor.Kind==Kind.Flame)
                        amount *= 2;
                    Hit(target,amount);
                    if (actor.Kind==Kind.Flame) Scorch(actor,target.AimFrom(actor),target.Id);
                    if (target.Garrisoned)
                        masonry[target.Cell] = masonry.GetValueOrDefault(target.Cell) + Math.Max(1, amount / 3);
                }
                if ((actor.Kind.GroundTroop() || actor.Kind==Kind.Nest) && target.Kind.GroundTroop())
                    smallArms[target.Id] = actor;
                if (actor.Mount!=null && target.Kind.GroundTroop()) machineGunFire.Add(target.Id);
                impacts.Add(new Impact(actor.Cell, target.AimFrom(actor), actor.Kind, false, miss ? null : target.Kind));
            }
            pieces[actor.Id] = actor with { FireAt = Tick + actor.Stats.Cooldown+(actor.Exhausted ? 2 : 0), LastAttack = Tick };
        }

        FireReadyGuns();
        if (Rolling is { } plan) AfterSalvo(plan);

        // Resolve at the landing cell, never at the target's new position.
        // Already launched shots survive the loss of their source.
        var terrainAfterImpact=shellCraters;
        for (int i=0;i<incoming.Count+external.Count;i++)
        {
            var shot=i<incoming.Count ? incoming[i] : external[i-incoming.Count];
            var blast = shot.Impact;
            if (blast.Born!=Tick)
                continue;
            var at = blast.At;
            if (blast.Origin!=null) blast=blast with { Id=++explosionId };
            if (Options.Passages) DestroyObstacle(at);
            if (Map.IsVerdun) RegisterImpact(at);
            bool breach = BreakTrench(at);
            if (breach) (breachedNow ??= []).Add(at);
            if (OpenGround(at)) terrainAfterImpact=terrainAfterImpact.Add(at);
            int power = blast.Kind.Info().Power;
            bool house = houses.GetValueOrDefault(at)>0;
            var target = units.FirstOrDefault(p=>p.Occupies(at) && !p.Kind.Airborne() && !p.Underground(Tick));
            if (house && (shot.House || target==null))
            {
                masonry[at] = masonry.GetValueOrDefault(at)+power*(blast.Kind==Kind.Heavy ? 2 : 1);
                target = null;
            }
            else if (target!=null)
            {
                if (!target.Kind.GroundTroop())
                    Hit(target,power * (!target.Kind.Mobile() && blast.Kind==Kind.Heavy ? 2 : 1));
                if (target.Garrisoned)
                    masonry[at] = masonry.GetValueOrDefault(at)+Math.Max(1,power/3);
            }
            Blast(blast,power,target?.Id,house);
            impacts.Add(new Impact(blast.Origin==null ? shot.From : at,at,blast.Kind,breach,target?.Kind));
        }
        incoming.RemoveAll(s=>s.Impact.Born<=Tick);
        if (external.Count>0) external.RemoveAll(s=>s.Impact.Born<=Tick);
        foreach (var toss in throws)
            if (toss.Impact.Born==Tick)
                Blast(toss.Impact,GrenadePower);
        throws.RemoveAll(t=>t.Impact.Born<=Tick);

        List<Cell>? collapsed = null;
        // Resolve simultaneous losses in waves. A collapse or another
        // explosion may cause a further loss, never two rolls for one squad.
        var resolved = new HashSet<int>();
        while (true)
        {
            foreach (var (cell, amount) in masonry)
            {
                houses[cell] = Math.Max(0,houses[cell]-amount);
                if (houses[cell]>0)
                    continue;
                (collapsed ??= []).Add(cell);
                Collapse(cell,damage);
            }
            masonry.Clear();
            bool anotherWave = false;
            foreach (var lost in units)
            {
                if (lost.Kind != Kind.Flame || damage.GetValueOrDefault(lost.Id)<lost.Health ||
                    !resolved.Add(lost.Id) || incidents.Next(5)==0)
                    continue;
                Blast(Explosion.Create(lost.Cell,lost.Cell,lost.Kind,Tick,++explosionId),40,lost.Id);
                anotherWave = true;
            }
            if (!anotherWave)
                break;
        }
        // All simultaneous hits use the protection from before the salvo.
        if (pressure!=null) UpdatePressure(units,damage);
        machineGunFire.Clear();
        bool reprice=!Map.IsVerdun && Options.Weather!=0 && shellCraters!=terrainAfterImpact;
        if (Map.IsVerdun) ApplyVerdunDamage(terrainAfterImpact);
        shellCraters=terrainAfterImpact;
        if (reprice) RefreshBoard();
        if (collapsed != null) ReplaceBoard(board.WithoutWalls(collapsed));
        foreach (var (id, amount) in damage)
        {
            var victim = pieces[id];
            if (victim.Health > amount)
                pieces[id] = victim with { Health = victim.Health - amount, AlertUntil = Tick + 10,
                    Assignment = victim.Concealed ? new Assignment(OrderKind.Hold) : victim.Assignment };
            else
                Remove(victim);
        }
        foreach (var plane in pieces.Values.Where(p => p.Flight != null).ToArray())
            if (!pieces.Values.Any(p => p.Side == plane.Side && p.Kind == Kind.Airfield && p.Cell == plane.Flight!.Field))
                Remove(plane);
        var bases = pieces.Values.Where(p => p.Kind == Kind.HQ).ToArray();
        Finished = Rules.Score && bases.Length < 2;
        if (Finished)
            winner = bases.SingleOrDefault()?.Side;

        void Scorch(Piece source,Cell at,int? primary)
        {
            // The jet is not an explosion. Exclude its operator and the whole
            // primary footprint, even if a factory spans several neighbours.
            bool Adjacent(Cell c) => c!=at && Math.Abs(c.X-at.X)<=1 && Math.Abs(c.Y-at.Y)<=1;
            int splash=source.Stats.Power/2;
            foreach (var other in units)
                if (other.Id!=source.Id && other.Id!=primary && !other.Kind.Airborne() && Adjacent(other.Nearest(at)))
                    Hit(other,splash);
            foreach (var (cell,hp) in houses)
                if (hp>0 && Adjacent(cell))
                    masonry[cell]=masonry.GetValueOrDefault(cell)+splash;
        }

        void Blast(Explosion blast, int power, int? primary = null, bool houseTarget = false)
        {
            explosions.Add(blast with { Variant = visualRoll.Next(Explosion.Variants) });
            int splash = blast.Kind is Kind.Flame or Kind.Infantry ? power : power/2;
            foreach (var other in units)
            {
                if (blast.Kind.Artillery() && other.Kind.GroundTroop())
                {
                    if (ArtilleryEffect.InRange(blast.At,other.Cell))
                        Hit(other,other.Id==primary ? power : splash,blast);
                }
                else if (other.Id!=primary && !other.Kind.Airborne() && blast.Intersects(other))
                    Hit(other,splash);
            }
            foreach (var (cell,hp) in houses)
                if (hp>0 && blast.Contains(cell) && (!houseTarget || cell!=blast.At))
                    masonry[cell] = masonry.GetValueOrDefault(cell)+splash;
        }

        void Hit(Piece victim,int amount,Explosion? shell=null)
        {
            if (victim.Underground(Tick) || Map.TrenchVictory && victim.Kind==Kind.HQ)
                return;
            bool bags=victim.Kind!=Kind.Sandbags && !victim.Kind.Airborne() && NearSandbags(victim,units);
            if (victim.Kind.GroundTroop())
            {
                var cell=victim.Cell;
                int protection=victim.Garrisoned ? Buildings.Protection(houses[cell]) :
                    Crater(cell) || houses.GetValueOrDefault(cell,-1)==0 || WreckAnchor(cell)!=null ? 20 :
                    board.Trenches.Contains(cell) && !breaches.Contains(cell) ? 25 : 0;
                if (Map.IsVerdun) protection+=WorkProtection(victim.Side,cell);
                if (shell is { } blast)
                {
                    // A collapsing trench loses its percentage bonus immediately,
                    // but the occupants were sheltered when this salvo arrived.
                    bool covered=protection>0 || bags || breachedNow?.Contains(cell)==true;
                    var effect=ArtilleryEffect.Resolve(blast,victim,covered,amount);
                    if (effect.Damage==0) return;
                    amount=effect.Damage;
                    if (effect.Suppresses)
                        pieces[victim.Id]=pieces[victim.Id] with { ArtilleryUntil=Tick+ArtilleryEffect.Duration };
                }
                amount=(amount*(100-protection)+99)/100;
            }
            if (bags) amount=(amount*2+2)/3;
            damage[victim.Id] = damage.GetValueOrDefault(victim.Id) + amount;
        }

        void Remove(Piece victim)
        {
            // A witnessed loss ends the contact immediately. An unseen
            // disappearance has to go through the ordinary sight timeout.
            if ((victim.Kind.Captures() || victim.Kind==Kind.Nest) && visible.Any(p=>p.Id==victim.Id))
            {
                var groups=platoons[(int)victim.Side.Other()];
                foreach (var group in groups.Values.Where(g=>g.Contact?.Enemy==victim.Id))
                    groups[group.Number]=Recall(group);
            }
            if (Map.IsVerdun && victim.Kind.Captures()) fallen[(int)victim.Side]++;
            RemoveTraining(victim);
            pieces.Remove(victim.Id);
            allocation?.Add(~victim.Id);
            LostMember(victim);
            medicalContacts.Remove(victim.Id);
            foreach (var medic in pieces.Values)
                if (medic.Treating==victim.Id || medic.PatientOrder==victim.Id)
                    pieces[medic.Id] = medic with { Treating=null, PatientOrder=null, Station=null };
            if (!victim.Kind.Mobile())
                wrecks[victim.Cell] = new(victim.Side, victim.Kind);
            impacts.Add(new Impact(victim.Cell, victim.Cell, victim.Kind, true, victim.Kind, victim.Side));
        }
    }
}
