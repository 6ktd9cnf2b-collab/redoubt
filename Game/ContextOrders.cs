using Godot;
using Redoubt;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    // One snapshot drives drawing, help and hit testing, including a menu that
    // stays open across simulation ticks. Selection can change between ticks.
    private sealed record PlatoonContext(Platoon Group, Piece Anchor, int Following, int Total, bool Direct);
    private sealed record OrderSection(OrderMenu Id, OrderButton[] Buttons, OrderButton[] Entries);
    private sealed record OrderContext(Piece[] Units, bool HasGround, bool Strip, OrderSection[] Sections,
        HashSet<int> Assault,int Releases,int GroundStops,bool Resume,int Formations,int Individuals,int Marchers,
        PlatoonContext? Platoon=null)
    {
        public OrderSection Section(OrderMenu menu) => Sections[(int)menu];
        public IEnumerable<OrderButton> All => Sections.SelectMany(s=>s.Buttons.Concat(s.Entries));
    }
    private OrderContext? context;
    private BattleView? contextView;
    private readonly HashSet<int> contextIds=[];
    private OrderContext Commands
    {
        get
        {
            if (context==null || !ReferenceEquals(contextView,view) || !contextIds.SetEquals(session.Selection))
            {
                contextView=view;
                contextIds.Clear();
                contextIds.UnionWith(session.Selection);
                context=BuildCommands();
            }
            return context;
        }
    }

    private OrderContext BuildCommands()
    {
        var units=view.Own.Where(p=>contextIds.Contains(p.Id) && p.Commandable(view.Tick)).ToArray();
        bool Has(Kind kind) => units.Any(p=>p.Kind==kind);
        int troops=units.Count(p=>p.Kind.GroundTroop());
        bool guns=units.Any(p=>p.Kind.Artillery());
        bool mixed=units.Any(p=>Category(p)!=Category(units[0]));
        var formation=Battle.SelectedGroundPlatoon(view,units);
        var formations=Battle.CompletePlatoons(view,contextIds);
        int individuals=units.Count(p=>p.Kind.GroundTroop() && formations.All(g=>g.Number!=p.PlatoonNumber));
        int marchers=individuals+formations.Sum(g=>view.Members(g.Number).Count(p=>p.CanStartMission));
        var releasable=view.ReleaseTargets(contextIds).ToArray();
        bool resume=releasable.Length>0 && releasable.All(p=>p.PausedByPlatoon);
        var general=new List<OrderButton>();
        var more=new List<OrderButton>();
        var skills=new List<OrderButton>();
        var management=new List<OrderButton>();
        var attack=ButtonFor(OrderKind.Attack);
        var stop=ButtonFor(OrderKind.Stop);
        if (formation!=null)
            attack=attack with { Hint="Sichtbare Gegner angreifen. Danach hält der Zug die erreichten Plätze." };
        if (formations.Length>0)
            stop=stop with { Hint="Zughalt schützt Einzelaufträge im Zug. J setzt den Zug fort." };
        var patrol=ButtonFor(OrderKind.Patrol) with { Scope=UnitScope.Ground };
        var capture=ButtonFor(OrderKind.Capture) with { Scope=UnitScope.Ground };
        var retreat=ButtonFor(OrderKind.Retreat);
        if (troops==0) retreat=retreat with { Caption="Rückflug", Hint="Zum Heimatflugplatz zurückkehren." };
        else if (formation!=null)
            retreat=retreat with { Hint="Freie Mitglieder ziehen sich gedeckt zurück. Umschalt + T löst auch Einzelaufträge aller Fußtrupps ab." };

        if (guns)
        {
            skills.AddRange([bombard,salvo,fireLine,cease]);
            if (units.All(p=>p.Kind.Artillery()))
            {
                var batteries=BatteryRows.Where(b=>b.Guns.Any(p=>contextIds.Contains(p.Id))).ToArray();
                if (batteries.Length>1) more.Add(mergeBatteries);
                else if (batteries is [{ Missing:>0 }] && !Location.FixedRoster) more.Add(refillBattery);
            }
        }
        if (units.Count(p=>p.Mount!=null)==1) skills.AddRange([aimNest,autoNest]);
        if (Has(Kind.Pioneer) && view.Options.Passages) skills.Add(openWay);
        if (Has(Kind.Medic)) skills.Add(aid);
        if (Has(Kind.Pioneer) && (!Location.IsNimy || view.Own.Any(p=>p.Kind==Kind.Nest))) skills.Add(repair);
        var (led,individual)=Battle.AssaultSelection(view,units);
        var attackers=individual.Select(p=>p.Id).ToHashSet();
        foreach (var group in led)
            attackers.UnionWith(view.Members(group.Number).Where(p=>p.CanStartMission &&
                Battle.CanAssault(p.Kind)).Select(p=>p.Id));
        if (Battle.HasEnemyTrenches(Location,Player) && (led.Length>0 || attackers.Count>0)) skills.Add(assault);
        if (!Location.IsWinter && Has(Kind.Infantry)) skills.Add(blade);

        // A mixed selection with buildings, MG nests or aircraft still uses
        // the general panel. Never describe just a subset in the portrait.
        bool strip=units.Length>0 && units.Length==contextIds.Count &&
            units.All(p=>p.Kind.GroundTroop() || p.Kind.Artillery());
        if (troops>0)
        {
            var march=ButtonFor(OrderKind.Advance) with { Scope=UnitScope.Ground };
            var cover=ButtonFor(OrderKind.Cover) with { Scope=UnitScope.Ground };
            var hold=ButtonFor(OrderKind.Hold) with { Scope=UnitScope.Ground };
            bool showRelease=resume || units.All(p=>p.Halted);
            general.Add(march);
            general.Add(attack);
            general.Add(formation==null ? cover : cover with
                { Hint="Ersetzt den Zugauftrag. Freie Trupps suchen und halten Deckung." });
            general.Add(showRelease ? release : stop);
            general.Add(retreat);
            more.Add(formation==null ? hold : hold with
                { Hint="Alle freien Trupps halten ihren Platz bis zum nächsten Zugauftrag." });
            more.Add(patrol);
            if (units.Any(p=>p.Kind==Kind.Infantry && !p.Carrier))
                more.Add(ButtonFor(OrderKind.Ambush) with { Scope=UnitScope.Ground });
            if (units.Any(p=>p.Kind.Captures())) more.Add(capture);
            if (!showRelease) more.Add(release);
            if (formation!=null)
                more.Add(administration.Single(o=>o.Action==Management.Defend));
            if (units.All(p=>view.Platoons.Any(g=>g.Number==p.PlatoonNumber && g.Leader!=null)) &&
                units.Any(p=>!p.CanTakeMission))
                skills.Insert(0,rejoin);
        }
        else
        {
            if (units.Length>0) general.Add(stop);
            if (units.Any(p=>p.Stats.Power>0))
                general.Add(guns && !units.Any(p=>p.Stats.Power>0 && !p.Kind.Artillery()) ? gunAttack : attack);
            if (Has(Kind.Biplane)) general.Add(retreat);
        }
        if (mixed)
        {
            foreach (var group in units.GroupBy(Category))
            {
                string name=group.Key switch
                {
                    UnitScope.Ground=>"Bodentrupps", UnitScope.Artillery=>"Artillerie",
                    _=>Has(Kind.Nest) && Has(Kind.Biplane) ? "MG und Flugzeuge" : Has(Kind.Nest) ? "MG" : "Flugzeuge"
                };
                if (group.Any(p=>p.Stats.Power>0) && units.Any(p=>Category(p)!=group.Key && p.Stats.Power>0))
                    more.Add((group.Key==UnitScope.Artillery ? gunAttack :
                        group.Key==UnitScope.Ground ? attack : ButtonFor(OrderKind.Attack)) with
                        { Caption=$"Angriff · {name}", Key=Key.None, Scope=group.Key });
                if (group.Key!=UnitScope.Artillery)
                    more.Add((group.Key==UnitScope.Ground ? stop : ButtonFor(OrderKind.Stop)) with
                        { Caption=$"Halt · {name}", Key=Key.None, Scope=group.Key });
            }
            if (troops>0 && Has(Kind.Biplane))
            {
                more.Add(retreat with { Caption="Rückzug · Bodentrupps", Key=Key.None, Scope=UnitScope.Ground });
                more.Add(retreat with { Caption="Rückflug · Flugzeuge", Key=Key.None, Scope=UnitScope.Other,
                    Hint="Nur Flugzeuge zum Heimatflugplatz zurückrufen." });
            }
        }
        var focus=troops>0 ? formation ?? FocusedPlatoon() : null;
        PlatoonContext? target=null;
        if (focus?.Leader is int leader)
        {
            var members=view.Members(focus.Number).ToArray();
            var guide=members.Single(p=>p.Id==leader);
            int following=members.Count(p=>p.CanStartMission);
            target=new(focus,guide,following,members.Length,formation!=null);
        }
        management.AddRange(administration.Where(o=>o.Action switch
        {
            Management.Enlist => troops==units.Length && CanEnlist &&
                units.Where(p=>p.PlatoonNumber!=null).Select(p=>p.PlatoonNumber).Distinct().Count()<=1,
            Management.Detach => focus!=null && units.All(p=>p.PlatoonNumber==focus.Number),
            Management.Defend => formation==null && focus?.Leader!=null,
            Management.Tactic or Management.Recall => focus?.Leader!=null,
            Management.Reinforce => focus!=null && CanReinforce(focus),
            _ => focus!=null
        }).Select(o=>o.Action==Management.Tactic ? o with { Caption="Taktik · "+focus!.TacticLabel } : o));

        // Preserve the most frequent actions. Extra abilities stay with their
        // troop type, never in the menu for general orders or platoon command.
        if (formation!=null && !mixed && management.FirstOrDefault(o=>o.Action==Management.Tactic) is { } tactic)
            more.Add(tactic);
        int slots=guns ? 4 : 2;
        return new(units,troops>0,strip,[
            new(OrderMenu.General,general.ToArray(),more.ToArray()),
            new(OrderMenu.Skills,skills.Take(slots).ToArray(),skills.Skip(slots).ToArray()),
            new(OrderMenu.Platoon,[],management.ToArray())
        ],attackers,releasable.Length,view.StopTargets(contextIds).Count(p=>p.Kind.GroundTroop()),
            resume,formations.Length,individuals,marchers,target);
    }

    private PlatoonContext? CommandedPlatoon(OrderButton order) => order.Action==Management.Defend ? Commands.Platoon :
        order.Scope is null or UnitScope.Ground && PlatoonOrder.MissionFor(order.Kind)!=null &&
        Commands.Platoon is { Direct:true } target ? target : null;

    private int AdditionalUnits(OrderButton order) => order.Scope!=null ? 0 : order.Kind switch
    {
        OrderKind.Retreat => Commands.Units.Count(p=>p.Flight!=null),
        OrderKind.Attack => Commands.Units.Count(p=>!p.Kind.GroundTroop() && p.Stats.Power>0),
        _ => 0
    };

    private static Mission CommandMission(OrderButton order) =>
        PlatoonOrder.MissionFor(order.Kind) ?? Mission.Defend;

    private int Recipients(OrderButton order)
    {
        if (order==rejoin) return Commands.Units.Length;
        if (order==openWay || order==aimNest || order==autoNest) return 1;
        if (order==release) return Commands.Releases;
        if (order.Kind==OrderKind.Ambush) return 1;
        if (order==assault) return Commands.Assault.Count;
        if (order.Kind==OrderKind.Advance) return Commands.Marchers;
        if (CommandedPlatoon(order) is { } target)
            return target.Following+AdditionalUnits(order);
        if (order.Kind==OrderKind.Stop && order.Scope is null or UnitScope.Ground)
            return Commands.GroundStops+(order.Scope==null ? Commands.Units.Count(p=>!p.Kind.GroundTroop()) : 0);
        return Commands.Units.Count(p=>(order.Scope==null || Category(p)==order.Scope) && (order switch
        {
            { Key:Key.X } => p.Kind==Kind.Infantry,
            { Helper:Kind role } => p.Kind==role,
            { Kind:OrderKind.Assault } => Battle.CanAssault(p.Kind),
            { Kind:OrderKind.Stop, Scope:UnitScope.Artillery } => p.Assignment is FireOrder,
            { Kind:OrderKind.Capture } => p.Kind.Captures(),
            { Kind:OrderKind.Attack } => p.Stats.Power>0,
            { Kind:OrderKind.Retreat } => Battle.CanRetreat(p),
            _ => true
        }));
    }

    private string? Disabled(OrderButton order)
    {
        if (CommandedPlatoon(order) is { Following:0 } && AdditionalUnits(order)==0)
            return "Kein freier Trupp für diesen Auftrag.";
        if (order.Action==Management.Recall && FocusedPlatoon()?.Contact is not { Bypass:false })
            return "Keine Sicherung im Einsatz.";
        if (order==rejoin && Commands.Units.Any(p=>p.BoundToHouse)) return "Zuerst das Gebäude verlassen.";
        if (order.Kind==OrderKind.Attack && Recipients(order)==0) return "Keine bewaffneten Einheiten ausgewählt.";
        if (order.Kind==OrderKind.Stop && order!=cease && Recipients(order)==0)
            return "Kein freier Trupp · Einzelaufträge laufen weiter.";
        if (order==release && Recipients(order)==0) return "Kein markierter Bodentrupp kann freigegeben werden.";
        if (order==assault && !Battle.HasEnemyTrenches(Location,Player)) return "Keine gegnerischen Gräben verfügbar.";
        if (order==assault && Recipients(order)==0) return "Kein freier Sturmtrupp.";
        if (order==cease && Recipients(order)==0) return "Kein markiertes Geschütz hat einen Feuerauftrag.";
        if (order==repair && !SupportTargets(Kind.Pioneer).Any()) return "Keine beschädigten eigenen Stellungen oder Ballone.";
        if (order==aid && Recipients(order)!=1) return "Für einen Behandlungsauftrag genau einen Sanitäter auswählen.";
        if (order==aid && Commands.Units.Any(p=>p.Kind==Kind.Medic && p.BoundToHouse))
            return "Der Sanitäter muss zuerst das Gebäude verlassen.";
        if (order==aid && !SupportTargets(Kind.Medic).Any()) return "Kein verwundeter eigener Trupp verfügbar.";
        return null;
    }

    private bool Highlighted(OrderButton order)
    {
        if (order==aimNest) return special==PlayerAction.AimNest || SelectedNest?.Mount?.Fixed==true;
        if (order==autoNest) return SelectedNest?.Mount?.Fixed==false;
        if (order==openWay) return special==PlayerAction.OpenPassage || Commands.Units.Any(p=>p.Assignment is PassageWork);
        if (order==release) return Recipients(order)>0;
        if (order==cease || order==refillBattery || order==mergeBatteries) return false;
        if (order==bombard && Commands.Units.Any(p=>p.Assignment is FireOrder {Mode:OrderKind.Assault})) return true;
        if (order.Helper!=null && assisting==order.Helper) return true;
        if (order.Kind!=null && plotting==order.Kind && plotList==order.Scope) return true;
        if (order==assault && Commands.Platoon is { Direct:true } command)
            return command.Group.Order?.Task==Mission.Assault && command.Anchor.CanFollowPlatoon;
        if (CommandedPlatoon(order) is { } target)
        {
            var task=CommandMission(order);
            if (target.Group.Order?.Task!=task) return false;
            var guide=target.Anchor;
            return task==Mission.Retreat ? guide.Assignment?.Kind==OrderKind.Retreat ||
                guide.Automatic?.AfterRetreat==true : guide.CanFollowPlatoon;
        }
        return Commands.Units.Any(p=>(order.Scope==null || Category(p)==order.Scope) && (order switch
        {
            { Key:Key.X } => p.Kind==Kind.Infantry && (session.Planning ? session.ManualBayonet(p) : view.BayonetActive(p)),
            { Kind:OrderKind.Advance } => p.Advancing,
            { Helper:Kind.Medic } => p.PatientOrder!=null,
            { Helper:Kind.Pioneer } => p.RepairOrder!=null,
            { Kind:OrderKind.Stop } => p.Halted,
            { Kind:OrderKind.Hold } => p.Assignment?.Kind==OrderKind.Hold && p.Directed,
            { Kind:OrderKind kind } => p.Assignment is not PassageWork and not BridgeWork && (p.Assignment is FireOrder fire ? fire.Mode : p.Assignment?.Kind)==kind,
            _ => false
        }));
    }
}
