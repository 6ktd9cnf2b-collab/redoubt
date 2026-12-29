namespace Redoubt;

// These numbers are part of the duel and save formats. Keep gaps reserved.
public enum PlayerAction
{
    Target, Order, Assist, Retreat, CeaseFire, Release, Dismantle,
    Build, Line, Posture, Bayonet, Autonomy, Train=13, Recruit,
    Cancel, Plan=17, Enlist=19, Detach, Defend, Tactic, Recall,
    Reinforce=25, Disband, AimNest=28, OpenPassage, Rejoin, Consolidate, RefillBattery, MergeBatteries,
    SupportSector, Divert, Relieve, CancelRelief, Bridge
}

public sealed record PlayerCommand(PlayerAction Action, int Value=0, int Option=0,
    int[]? Units=null, Cell? Point=null, Cell? End=null, PlatoonPlan? Plan=null)
{
    // The low four bits encode the count. The type index follows PlatoonPlan.Types.
    private const int RecruitStride=16;
    public static PlayerCommand Recruit(int number,Kind kind,int count) =>
        new(PlayerAction.Recruit,number,count is >=1 and <=Platoon.Limit ?
            RecruitStride*PlatoonPlan.Types.IndexOf(kind)+count : 0);

    private int RecruitIndex => Option/RecruitStride;
    internal Kind RecruitKind => PlatoonPlan.Types[RecruitIndex];
    internal int RecruitCount => Option%RecruitStride;
    internal int[] Ids => Units ?? [];
    internal int? EditedQueue => Action==PlayerAction.Cancel || Action==PlayerAction.Plan && Value!=0 ? Ids[0] : null;

    internal bool Plannable => Action is PlayerAction.Target or PlayerAction.Order or PlayerAction.Assist or
        PlayerAction.Retreat or PlayerAction.CeaseFire or PlayerAction.Release or PlayerAction.Posture or
        PlayerAction.Bayonet or PlayerAction.Defend or PlayerAction.Rejoin or PlayerAction.AimNest or
        PlayerAction.OpenPassage or PlayerAction.Relieve or PlayerAction.SupportSector or
        PlayerAction.Divert or PlayerAction.CancelRelief or PlayerAction.Bridge;

    internal bool Valid(Scenario map)
    {
        if (Value<0 || Option<0 ||
            Point is Cell p && !map.Board.Contains(p) || End is Cell e && !map.Board.Contains(e) ||
            End!=null && Point==null ||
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
            PlayerAction.Bridge => map.IsNimy && count>0 && Option<3 && Enum.IsDefined((BridgeAction)Value),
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
            PlayerAction.Recruit => group && count==0 && RecruitCount is >=1 and <=Platoon.Limit &&
                RecruitIndex<PlatoonPlan.Types.Length,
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
}
