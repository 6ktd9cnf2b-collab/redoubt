using Redoubt;

internal static class RollingChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Feuerwalze · "+message);
    }

    private enum Approach { Direct, Wait, Follow }
    private sealed record Result(int? Arrival,int Lost,int Spent,int? Recovery,int? FirstSeen,int? SecondColumn,
        int Wounds,int Near);

    private static Result[] Trial(Side side,Approach approach)
    {
        var match=Battle.RailwayHollow(side);
        var plan=new RollingFire(side,20,false,false);
        int start=approach switch
        {
            Approach.Direct => 0,
            Approach.Wait => plan.LastShot+Battle.WarningTicks+1,
            _ => plan.Start+10
        };
        if (approach!=Approach.Direct) Check(match.StartRolling(plan)==null,"Start");
        Side[] armies=[side,side.Other()];
        Dictionary<int,int> last=[],calm=[];
        int[] losses=[8,3],spent=[0,0],wounds=[0,0],near=[0,0];
        int?[] seen=[null,null];
        int? arrival=null,second=null;
        var observer=new SerrePlanner();
        var opening=SerreTrial.Stage.Create(side,match.Seed).Observe(side.Other());
        while (match.Tick<240)
        {
            if (match.Tick==start)
                Check(match.DirectPlatoon(side,1,Mission.Capture,zone:1)==null,"Angriff");
            if (match.Tick==180)
            {
                var ids=match.Observe(side).Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToArray();
                if (ids.Length>0) match.Order(side,ids,OrderKind.Retreat);
            }
            match.Advance();
            for (int i=0;i<2;i++)
            {
                var view=match.Observe(armies[i]);
                if (i==1 && match.Tick%4==0)
                {
                    // Feed only the drill's visible contacts to the same three
                    // stationary campaign columns. Keep ownership neutral to
                    // isolate sight from the public capture signal. No orders
                    // are applied to either battle.
                    var sample=opening with { Tick=view.Tick,Contacts=view.Contacts };
                    var orders=observer.Orders(sample,Difficulty.Schwer,0,1200-view.Tick);
                    if (orders.Count(o=>o.Zone==1 && o.Squad==null)>=2) second??=view.Tick;
                    if (observer.Observer.Last!.Sections[1].Visible>0) seen[i]??=match.Tick;
                }
                if (i==0 && view.Own.Any(p=>p.Kind.Captures() && view.Map.Zones[1].Contains(p.Cell)))
                    arrival??=match.Tick;
                foreach (var unit in view.Own)
                {
                    if (unit.Kind.Artillery() && unit.LastAttack==match.Tick) spent[i]+=unit.Stats.AmmunitionCost;
                    var stress=match.Pressure(unit);
                    if (stress.LastFire==match.Tick)
                    {
                        if (stress.Hit) wounds[i]++; else near[i]++;
                        last[unit.Id]=match.Tick;
                        calm.Remove(unit.Id);
                    }
                    if (stress.Level==0 && last.TryGetValue(unit.Id,out int at)) calm.TryAdd(unit.Id,match.Tick-at);
                }
            }
        }
        Result Summary(int i)
        {
            var troops=match.Observe(armies[i]).Own.Where(p=>p.Kind.GroundTroop()).ToArray();
            var survivors=troops.Where(p=>last.ContainsKey(p.Id)).ToArray();
            int? recovery=survivors.Length==0 || survivors.Any(p=>!calm.ContainsKey(p.Id)) ? null :
                survivors.Max(p=>calm[p.Id]);
            return new(i==0 ? arrival : 0,losses[i]-troops.Length,spent[i],recovery,seen[i],
                i==1 ? second : null,wounds[i],near[i]);
        }
        return [Summary(0),Summary(1)];
    }

    private static void Factors()
    {
        var initial=default(Suppression);
        Suppression Salvo(bool hit=false,bool covered=false,bool led=false,bool loss=false) =>
            initial.Step(1,true,hit,loss,covered,led);
        var miss=Salvo();
        Check(miss.Level==6 && !miss.Slowed && !miss.Hit && Salvo(hit:true).Level==8,"Treffer");
        Check(Salvo(covered:true).Level==4 && Salvo(led:true).Level==5 &&
            Salvo(loss:true).Level==10 && Salvo(covered:true,led:true).Level==3,"Deckung, Führung und Verluste");
        var state=miss.Step(3,true,false,false,false,false);
        Check(state.Slowed && state.Level==12 && !state.Hit,"anhaltender Beschuss ohne Treffer");
        for (int tick=4;tick<=19;tick++)
        {
            state=state.Step(tick,false,false,false,false,false);
            Check(state.Slowed==(tick<12) && (state.Level==0)==(tick==19),"Erholung");
        }
    }

    private static void Orders(Side side)
    {
        var plan=new RollingFire(side,8,true,true);
        var match=Battle.RailwayHollow(side);
        BattleView View()=>match.Observe(side);
        void Until(int tick)
        {
            while (match.Tick<tick) match.Advance();
        }
        Check(match.StartRolling(plan with { Side=side.Other() })!=null &&
            match.StartRolling(plan with { Start=0 })!=null,"Seite und Uhr");
        Check(match.StartRolling(plan)==null,"Batterie bereit");
        Until(7);
        match.CancelRolling(side);
        Check(View().Ammunition==24 && !View().Incoming.Any(),"Abbruch vor dem ersten Schuss");
        Check(match.StartRolling(plan)==null,"erneute Freigabe");
        List<(int Tick,int X)> shots=[];
        for (int t=8;t<=plan.LastShot+8;t++)
        {
            match.Advance();
            foreach (var gun in View().Own.Where(p=>p.Kind.Artillery() && p.LastAttack==t))
                shots.Add((t,gun.LastAim!.Value.X));
        }
        Check(shots.SequenceEqual(Enumerable.Range(0,8).Select(i=>
            (8+20*(i/2)+5*(i%2),plan.Column(i/2)))) && match.Rolling==null &&
            View().Ammunition==8 && match.StartRolling(plan with { Start=100 })!=null,"Richtung, Takt und Vorrat");

        match=Battle.RailwayHollow(side);
        Check(match.StartRolling(plan)==null,"Start für Eingriff");
        Until(8);
        var first=View().Own.Single(p=>p.LastAttack==8);
        match.Order(side,[first.Id],OrderKind.Barrage,point:new(41,19));
        Until(9);
        Check(match.Rolling==null && View().Own.Single(p=>p.Id==first.Id).Assignment is
            FireOrder { Mode:OrderKind.Barrage } && View().Incoming.Length==1,"Vorrang des Einzelbefehls");
        match.StopBarrage(side);
        Until(8+Battle.WarningTicks);
        Check(View().Ammunition==22 && match.Observe(side.Other()).Explosions.Count==1 && View().Incoming.Length==0,
            "Abbruch erhält fliegende Granate");

        match=Battle.RailwayHollow(side);
        Check(match.StartRolling(plan)==null,"Rückzug vorbereiten");
        Check(match.DirectPlatoon(side,1,Mission.Capture,zone:1)==null,"Anmarsch");
        Until(9);
        Check(match.DirectPlatoon(side,1,Mission.Retreat)==null,"Rückzug möglich");
        Until(15);
        Check(match.Rolling==plan && View().Platoons.Single().Order?.Task==Mission.Retreat,"Rückzug bleibt");
        match.StopBarrage(side);
        Until(30);
        Check(match.Rolling==null && View().Ammunition==20,"gemeinsamer Feuerstopp");
    }

    private static void FriendlyFire(Side side)
    {
        var match=Battle.RailwayHollow(side);
        match.SetAutonomy(side,Autonomy.Manual);
        int dx=side==Side.Blue ? -1 : 1;
        var plan=new RollingFire(side,1,false,false);
        var aim=new Cell(plan.Column(0),18);
        var near=new Cell(aim.X+2*dx,18);
        var outside=new Cell(aim.X+3*dx,18);
        match.Add(side,Kind.Infantry,aim,0);
        match.Add(side,Kind.Infantry,near,0);
        match.Add(side,Kind.Infantry,outside,0);
        Piece At(Cell c)=>match.Observe(side).Own.Single(p=>p.Cell==c);
        Check(plan.AtRisk(At(aim),0) && plan.AtRisk(At(near),0) && !plan.AtRisk(At(outside),0),"Gefahrenbereich");
        var gun=match.Observe(side).Own.First(p=>p.Kind==Kind.Field);
        match.Order(side,[gun.Id],OrderKind.Barrage,point:aim);
        match.Advance();
        match.StopBarrage(side);
        Check(match.Observe(side).OwnBlastRisk(At(aim)) && match.Observe(side).OwnBlastRisk(At(near)) &&
            !match.Observe(side).OwnBlastRisk(At(outside)),
            "Warnung bleibt nach dem Feuerstopp");
        for (int i=0;i<Battle.WarningTicks;i++) match.Advance();
        Check(At(aim).Health<At(aim).Stats.Health && match.Pressure(At(aim)).Hit,"eigener Treffer");
        Check(At(near).Health==At(near).Stats.Health-7 && match.Pressure(At(near)).Hit &&
            At(outside).Health==At(outside).Stats.Health,"Splitter bis zum zweiten Feld");
    }

    private static void Rate(Side side)
    {
        foreach (bool drill in new[]{false,true})
        {
            var match=drill ? Battle.RailwayHollow(side) : Practice.Create(Somme.SerreSections,1916);
            var start=new Cell(32,13);
            match.Add(side,Kind.Infantry,start,0);
            match.Add(side.Other(),Kind.Infantry,new(35,13),0);
            match.Add(side.Other(),Kind.Nest,new(36,13),0);
            match.SetAutonomy(side,Autonomy.Manual);
            match.SetAutonomy(side.Other(),Autonomy.Manual);
            Piece Unit()=>match.Observe(side).Own.Single(p=>p.Cell==start);
            for (int i=1;i<=9;i++)
            {
                match.Advance();
                if (i==1) Check(match.Pressure(Unit()).Slowed==drill,"Niederhalten nur in der Übung");
                if (i==5) Check(Unit().LastAttack==(drill ? 1 : 5),"Feuerrate");
            }
            Check(Unit().LastAttack==9,"erneuter Schuss");
            match.Order(side,[Unit().Id],OrderKind.Retreat);
            Check(Unit().Assignment?.Kind==OrderKind.Retreat,"direkter Rückzug bei Beschuss");
        }
    }

    internal static void Run()
    {
        Factors();
        foreach (var side in Enum.GetValues<Side>())
        {
            Orders(side);
            FriendlyFire(side);
            Rate(side);
            foreach (var approach in Enum.GetValues<Approach>())
            {
                var result=Trial(side,approach);
                Console.WriteLine($"WALZE {side} {approach} {result[0]} {result[1]}");
                Check(result.SequenceEqual(Trial(side,approach)),"Wiederholung");
                Check(result[0].Spent==(approach==Approach.Direct ? 0 : RollingFire.Cost),"Verbrauch");
                Check(result[1].SecondColumn>=result[1].FirstSeen && result[0].Near>0 &&
                    result[0].Wounds>0,"Sicht vor Verstärkung, Druck und Treffer getrennt");
                if (approach==Approach.Follow) Check(result[0].Arrival.HasValue,"hinter der Linie bis B");
            }
        }
    }
}
