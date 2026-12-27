using Redoubt;

// Wie bei Direkt und Feuer14 aus Checks/AttackSeries.cs. Auf dem Hang
// bleibt die Reserve bei +12 s, nur der Beginn der Feuerwalze wechselt.
static string Run(Side side,Difficulty level,int seed,int fire,bool lines)
{
    Session s=new(()=>Battle.Coordinated(side,seed),side,level);
    void Choose(int n) => s.Select(s.View.Members(n).Select(p=>p.Id),false);
    void Accept(string? problem)
    {
        if (problem!=null) throw new InvalidOperationException(problem);
    }

    if (!s.BeginPlan()) throw new InvalidOperationException("Angriffsplan fehlt");
    var b=s.View.Map.Zones[1].Cell;
    Choose(1);
    Accept(s.PlanMarch(b,false,0));
    var preview=s.Danger(s.View,s.Agenda,s.FirePreview(s.View,b,fire,true),out var first);
    Accept(s.PlanFire(b,fire,true));
    Choose(2);
    Accept(s.PlanMarch(b,false,12));
    var planned=s.Danger(s.View,s.Agenda,null,out var last);
    s.FinishPlan(true);
    int risk=0;
    while (!s.Ended)
    {
        int before=s.Match.Tick;
        s.Step();
        var view=s.View;
        if (view.Tick!=before+1 || view.Tick>1200)
            throw new InvalidOperationException($"Uhr {seed} {side} {level} +{fire}");
        bool danger=view.Own.Any(view.OwnBlastRisk);
        if (danger) risk++;
        var state=s.Danger(view,s.Agenda,null,out var detail);
        if ((state==FireDanger.Incoming)!=danger || danger && detail!=null)
            throw new InvalidOperationException($"Warnung {seed} {side} {level} +{fire} Schritt {view.Tick}");
    }
    static string Explain(FireConflict? hit) => hit is {} h ?
        $",{h.Platoon},{h.Line},{(h.OnRoute ? "Weg" : "Standort")}" : throw new InvalidOperationException("Warnung fehlt");
    return $"{seed},{side},{level},{fire},{preview},{planned},{risk},{s.Match.Tick},{s.Match.Checksum():X16}"+
        (lines ? Explain(first)+Explain(last) : "");
}

int[] seeds=[..Enumerable.Range(1916,9),5072891,5072892,5072893];
var starts=from seed in seeds
           from side in Enum.GetValues<Side>()
           from level in Enum.GetValues<Difficulty>()
           from fire in Enumerable.Range(3,12)
           select (seed,side,level,fire);
bool lines=args.Contains("--linien");
Console.WriteLine("Startwert,Spieler,Stufe,FeuerSek,Vorschau,Geplant,Risiko,Takte,Prüfsumme"+
    (lines ? ",ZugVorschau,LinieVorschau,GrundVorschau,ZugGeplant,LinieGeplant,GrundGeplant" : ""));
foreach (var row in starts.AsParallel().AsOrdered().WithDegreeOfParallelism(8)
    .Select(p=>Run(p.side,p.level,p.seed,p.fire,lines))) Console.WriteLine(row);
