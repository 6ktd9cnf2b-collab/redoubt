namespace Redoubt;

public sealed partial class Session
{
    internal Duel? Network { get; init; }

    public string? Submit(PlayerCommand input)
    {
        if (Network!=null) return Network.Queue(input);
        if (Planning) return input.Plannable ? Schedule(input) : "Erst die taktische Pause beenden";
        if (!Match.Accepts(Player,input)) return "Ungültiges Ziel oder Auswahl";
        return Execute(input);
    }

    // Recipients come from the command, even if the player has selected other units since.
    internal string? Execute(PlayerCommand input, bool mini=false, bool append=false)
    {
        var (action,value,option,_,point,end,plan)=input;
        var ids=input.Ids;
        return action switch
        {
            PlayerAction.Target => Command(View.CompleteBatteries(ids),point,value==1,append),
            PlayerAction.Order => Order(ids,(OrderKind)value,option==0 ? null : option-1,point,end,mini,append),
            PlayerAction.Assist => Assist(ids.ToHashSet(),(Kind)value,point!.Value),
            PlayerAction.Retreat => RetreatAll(),
            PlayerAction.CeaseFire => StopBarrage(value==1 ? View.CompleteBatteries(ids) : null),
            PlayerAction.Rejoin => ReturnToPlatoon(ids),
            PlayerAction.Release => $"Freigegeben   ·   {Release(ids.ToHashSet())}",
            PlayerAction.Dismantle => Dismantle(ids[0]),
            PlayerAction.AimNest => Match.AimNest(Player,ids[0],point),
            PlayerAction.Bridge => BridgeOrder(ids,option,(BridgeAction)value),
            PlayerAction.OpenPassage => OpenPassage(ids,point!.Value),
            PlayerAction.Build => Match.Build(Player,(Kind)value,point!.Value,end),
            PlayerAction.Line => Match.OrderLine(Player,(Kind)value,point!.Value,end!.Value),
            PlayerAction.Posture => Match.SetPosture(Player,ids,(Posture)value),
            PlayerAction.Bayonet => Match.SetBayonet(Player,ids,value==1),
            PlayerAction.Autonomy => Match.SetAutonomy(Player,value==0 ? null : (Autonomy)(value-1),
                ids.Length==0 ? null : ids),
            PlayerAction.Train => Match.Train(Player,ids[0],(Kind)value,option),
            PlayerAction.Recruit => Match.TrainForPlatoon(Player,value,input.RecruitKind,input.RecruitCount),
            PlayerAction.Cancel => Match.CancelTraining(Player,ids[0],value,option==1) ? null : "Auftrag nicht verfügbar",
            PlayerAction.Plan => Match.PlanPlatoon(Player,ids[0],plan!,value==0 ? null : value-1),
            PlayerAction.Enlist => Match.Enlist(Player,ids),
            PlayerAction.Detach => Match.Detach(Player,value,ids),
            PlayerAction.Defend => Defend(value),
            PlayerAction.Tactic => Match.SetTactic(Player,value,(MarchTactic)option),
            PlayerAction.Recall => Match.RecallScreen(Player,value),
            PlayerAction.RefillBattery => Match.RefillBattery(Player,value),
            PlayerAction.MergeBatteries => MergeBatteries(ids),
            PlayerAction.Reinforce => Match.Reinforce(Player,value),
            PlayerAction.Consolidate => Consolidate(),
            PlayerAction.Disband => Match.Disband(Player,value),
            PlayerAction.SupportSector or PlayerAction.Divert => Match.SupportSector(Player,value,action==PlayerAction.Divert),
            PlayerAction.CancelRelief => Match.CancelRelief(Player),
            PlayerAction.Relieve => RequestRelief(option,value),
            _ => throw new InvalidDataException("Unbekannter Spielerbefehl")
        };
    }

    private const string NoEngineer="Freien Pionier mit Zugang zum Ufer wählen";
    private string? BridgeOrder(int[] ids,int index,BridgeAction action)
    {
        var view=View;
        if (BridgeState.Error(view.Bridges,index,Player,action) is string error) return error;
        if (Battle.PreviewBridge(view,ids.ToHashSet(),index,action) is not {} job ||
            !Match.WorkBridge(Player,job.Crew,index,action)) return NoEngineer;
        if (followups.Count>0) ReplaceSteps([job.Crew]);
        return null;
    }

    private string? OpenPassage(int[] ids,Cell site)
    {
        var before=View;
        var error=Match.OpenPassage(Player,ids,site);
        if (error==null && followups.Count>0)
            ReplaceSteps(View.ChangedRecipients(before,ids.ToHashSet()));
        return error;
    }

    private string? RequestRelief(int zone,int number)
    {
        var before=View;
        string? error=Match.Relieve(Player,zone,number);
        if (error==null) ReplaceChanged(before,before.Members(number).Select(p=>p.Id).ToHashSet());
        return error;
    }
}
