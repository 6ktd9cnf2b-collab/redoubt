namespace Redoubt;

// The numbers are part of the wire format. No side, path, text, script,
// resource, object type or arbitrary method name is accepted.
public enum PlayerAction
{
    Target, Order, Assist, Retreat, CeaseFire, Release, Dismantle,
    Build, Line, Posture, Bayonet, Autonomy, Train=13, Recruit,
    Cancel, Plan=17, Enlist=19, Detach, Defend, Tactic, Recall,
    Reinforce=25, Disband, AimNest=28, OpenPassage, Rejoin, Consolidate, RefillBattery, MergeBatteries,
    SupportSector, Divert, Relieve, CancelRelief
}

public sealed record PlayerCommand(PlayerAction Action, int Value=0, int Option=0,
    int[]? Units=null, Cell? Point=null, Cell? End=null, PlatoonPlan? Plan=null)
{
    public static PlayerCommand Recruit(int number,Kind kind,int count) =>
        new(PlayerAction.Recruit,number,count is >=1 and <=Platoon.Limit ? 16*PlatoonPlan.Types.IndexOf(kind)+count : 0);

    internal int[] Ids => Units ?? [];
    private int Id => Ids[0];
    internal int? EditedQueue => Action==PlayerAction.Cancel || Action==PlayerAction.Plan && Value!=0 ? Id : null;

    // Used for outgoing and incoming commands. Check the exact shape before
    // entering the simulation, including unused fields and enum ranges.
    internal bool Valid(Scenario map)
    {
        if (Value is <0 or >255 || Option is <0 or >255 ||
            Point is Cell p && !map.Board.Contains(p) || End is Cell e && !map.Board.Contains(e) ||
            End!=null && Point==null || Ids.Length>DuelFrame.MaxUnits ||
            Ids.Any(id=>id<0) || Ids.Distinct().Count()!=Ids.Length) return false;
        int cells=End!=null ? 2 : Point!=null ? 1 : 0;
        int count=Ids.Length;
        bool group=Value is >=1 and <=Platoon.PerSide;
        bool flag=Option<=1;
        bool plain=Value==0 && Option==0;
        if ((Action==PlayerAction.Plan) != (Plan!=null) || Plan is { Valid:false })
            return false;
        if (Action is not (PlayerAction.Target or PlayerAction.Order or PlayerAction.Assist
            or PlayerAction.Build or PlayerAction.Line or PlayerAction.AimNest or PlayerAction.OpenPassage) && cells!=0) return false;
        return Action switch
        {
            PlayerAction.SupportSector => map.IsVerdun && count==0 && Value<4 && Option==0,
            PlayerAction.Divert => map.IsVerdun && count==0 && Value<7 && Option==0,
            PlayerAction.CancelRelief => map.IsVerdun && count==0 && plain,
            PlayerAction.Relieve => map.IsVerdun && count==0 && group && Option<7,
            PlayerAction.Target => count>0 && Value<=1 && Option==0 && cells<=1 && (Value==0 || cells==1),
            PlayerAction.Order => count>0 && (OrderKind)Value switch
            {
                OrderKind.Capture => cells==0 && Option<=map.Zones.Count,
                OrderKind.Patrol or OrderKind.FireLine => cells==2 && Option==0,
                OrderKind.Advance or OrderKind.Barrage or OrderKind.Salvo or OrderKind.Ambush => cells==1 && Option==0,
                OrderKind.Assault => cells<=1 && Option==0,
                OrderKind.Attack or OrderKind.Retreat or OrderKind.Stop or OrderKind.Hold or OrderKind.Cover =>
                    cells==0 && Option==0,
                _ => false
            },
            PlayerAction.Assist => count>0 && cells==1 && (Kind)Value is Kind.Pioneer or Kind.Medic && Option==0,
            PlayerAction.Retreat or PlayerAction.Consolidate => count==0 && plain,
            PlayerAction.CeaseFire => Value==(count==0 ? 0 : 1) && Option==0,
            PlayerAction.Rejoin or PlayerAction.Release or PlayerAction.Enlist => count>0 && plain,
            PlayerAction.Dismantle => count==1 && plain,
            PlayerAction.AimNest => count==1 && plain && cells<=1,
            PlayerAction.OpenPassage => count>0 && plain && cells==1,
            PlayerAction.Build => count==0 && (cells==1 || cells==2 && (Kind)Value==Kind.Nest && Point!=End) &&
                Option==0 &&
                (Kind)Value is Kind.Nest or Kind.Balloon or Kind.Factory or Kind.Barracks or Kind.Airfield or Kind.Biplane,
            PlayerAction.Line => count==0 && cells==2 && Option==0 && ((Kind)Value).Barrier(),
            PlayerAction.Posture => count>0 && Option==0 && (Posture)Value is Posture.Auto or Posture.Kneel or Posture.Prone,
            PlayerAction.Bayonet => count>0 && Value<=1 && Option==0,
            PlayerAction.Autonomy => Option==0 && (Value==0 ? count>0 : Enum.IsDefined((Autonomy)(Value-1))),
            PlayerAction.Train => count==1 && Option is 1 or 5 or 10 &&
                (((Kind)Value).Trained() && !((Kind)Value).PlatoonOnly() || ((Kind)Value).Artillery()),
            PlayerAction.Recruit => group && count==0 && Option%16 is >=1 and <=Platoon.Limit &&
                Option/16<PlatoonPlan.Types.Length,
            PlayerAction.Cancel => count==1 && flag,
            PlayerAction.Plan => count==1 && Option==0,
            PlayerAction.Detach => group && count>0 && Option==0,
            PlayerAction.Tactic => group && count==0 && Enum.IsDefined((MarchTactic)Option),
            PlayerAction.Defend or PlayerAction.Recall or PlayerAction.Disband => group && count==0 && Option==0,
            PlayerAction.RefillBattery => Value is >=1 and <=Battery.Limit && count==0 && Option==0,
            PlayerAction.MergeBatteries => count>=2 && plain,
            PlayerAction.Reinforce => group && count==0 && Option==0,
            _ => false
        };
    }

    internal string? Execute(Session actor)
    {
        var battle=actor.Match;
        var side=actor.Player;
        switch (Action)
        {
            case PlayerAction.SupportSector: case PlayerAction.Divert:
                return battle.SupportSector(side,Value,Action==PlayerAction.Divert);
            case PlayerAction.CancelRelief: return battle.CancelRelief(side);
            case PlayerAction.Relieve: return actor.RequestRelief(Option,Value);
            case PlayerAction.Target: return actor.Command(Point,Value==1);
            case PlayerAction.Order: return actor.Order(Ids,(OrderKind)Value,Option==0 ? null : Option-1,Point,End);
            case PlayerAction.Assist: return actor.Assist((Kind)Value,Point!.Value);
            case PlayerAction.Retreat: return actor.RetreatAll();
            case PlayerAction.CeaseFire: return actor.StopBarrage(Value==1);
            case PlayerAction.Rejoin: return actor.ReturnToPlatoon(Ids);
            case PlayerAction.Release: return $"Freigegeben   ·   {actor.Release()}";
            case PlayerAction.Dismantle: return actor.DismantleSelected();
            case PlayerAction.AimNest: return battle.AimNest(side,Id,Point);
            case PlayerAction.OpenPassage: return battle.OpenPassage(side,Ids,Point!.Value);
            case PlayerAction.Build: return battle.Build(side,(Kind)Value,Point!.Value,End);
            case PlayerAction.Line: return battle.OrderLine(side,(Kind)Value,Point!.Value,End!.Value);
            case PlayerAction.Posture: return battle.SetPosture(side,Ids,(Posture)Value);
            case PlayerAction.Bayonet: return battle.SetBayonet(side,Ids,Value==1);
            case PlayerAction.Autonomy: return battle.SetAutonomy(side,Value==0 ? null : (Autonomy)(Value-1),
                Units is {Length:>0} ? Units : null);
            case PlayerAction.Train: return battle.Train(side,Id,(Kind)Value,Option);
            case PlayerAction.Recruit:
                return Valid(battle.Map) ? battle.TrainForPlatoon(side,Value,PlatoonPlan.Types[Option/16],Option%16)
                    : "Ungültiger Ausbildungsauftrag";
            case PlayerAction.Cancel: return battle.CancelTraining(side,Id,Value,Option==1) ? null : "Auftrag nicht verfügbar";
            case PlayerAction.Plan: return battle.PlanPlatoon(side,Id,Plan!,Value==0 ? null : Value-1);
            case PlayerAction.Enlist: return battle.Enlist(side,Ids);
            case PlayerAction.Detach: return battle.Detach(side,Value,Ids);
            case PlayerAction.Defend:
                var group=actor.View.Platoons.FirstOrDefault(g=>g.Number==Value);
                return group==null ? "Zug nicht verfügbar" :
                    actor.Defend(Value,actor.View.Own.Single(p=>p.Id==group.Leader));
            case PlayerAction.Tactic: return battle.SetTactic(side,Value,(MarchTactic)Option);
            case PlayerAction.Recall: return battle.RecallScreen(side,Value);
            case PlayerAction.RefillBattery: return battle.RefillBattery(side,Value);
            case PlayerAction.MergeBatteries: return actor.MergeBatteries(Ids);
            case PlayerAction.Reinforce: return battle.Reinforce(side,Value);
            case PlayerAction.Consolidate: return actor.Consolidate();
            case PlayerAction.Disband: return battle.Disband(side,Value);
            default: throw new InvalidDataException();
        }
    }
}

public sealed partial class Session
{
    internal Duel? Network { get; init; }
    internal string? RequestRelief(int zone,int number)
    {
        var before=View;
        string? error=Match.Relieve(Player,zone,number);
        if (error==null) ReplaceChanged(before,before.Members(number).Select(p=>p.Id).ToHashSet());
        return error;
    }

    public string? Submit(PlayerCommand input)
    {
        if (Network!=null) return Network.Queue(input);
        if (Planning)
            return input.Action is PlayerAction.Target or PlayerAction.Order or PlayerAction.Assist or
                PlayerAction.Retreat or PlayerAction.CeaseFire or PlayerAction.Release or PlayerAction.Posture or
                PlayerAction.Bayonet or PlayerAction.Defend or PlayerAction.Rejoin or PlayerAction.AimNest or
                PlayerAction.OpenPassage or PlayerAction.Relieve or PlayerAction.SupportSector or
                PlayerAction.Divert or PlayerAction.CancelRelief ? Schedule(input) : "Erst die taktische Pause beenden";
        return input.Execute(this);
    }
}
