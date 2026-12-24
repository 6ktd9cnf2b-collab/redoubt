using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Main
{
    internal async Task CheckDamageSites(string folder)
    {
        Resume();
        RotateMap((Player==Side.Gold ? Mathf.Pi : 0)-.12f-yaw);
        if (Location.IsConnection)
        {
            await CheckRepair(folder);
            return;
        }
        // Isolate the same material and stage for both observers. These
        // samples exercise rendering only, never change the live battle.
        var start=view with { Own=[], Contacts=[] };
        troops.Reset();
        if (Location.IsWinter)
        {
            var site=Location.Board.Cells().Where(c=>Location.Terrain(c)=='.' &&
                GroundEffects.At(start,c)==GroundKind.Snow).MinBy(c=>c.Distance(new(41,16)));
            var hit=Explosion.Create(site,default,Kind.Field,4,1);
            int i=0;
            foreach (int tick in new[]{0,5,49,140})
            {
                view=start with { Tick=tick, Explosions=tick==5 ? [hit] : [], ShellCraters=tick==0 ? [] : [site] };
                landscape.Update(view);
                troops.Update(view,false,0,2);
                await RecordDamage(folder,"Uschok",i++,4,site,[2,10]);
            }
            return;
        }

        bool fort=Location.IsVerdun;
        if (fort) troops.CheckForts(start);
        // The two houses by the bend stand side by side. Keep the
        // north and south approaches clear for both comparison cameras.
        var centre=fort ? Verdun.Forts.Single(f=>f.Zone==Verdun.Douaumont).Center : new Cell(48,10);
        if (!fort && !start.Houses.ContainsKey(centre)) throw new Exception("Dorfhaus fehlt");
        int[] health=[150,120,82,41,0,0];
        for (int i=0;i<health.Length;i++)
        {
            var stage=Buildings.State(health[i],Buildings.HouseHealth);
            view=start with { Tick=i+1 };
            if (fort)
            {
                var control=(Side?[])start.Control.Clone();
                control[Verdun.Douaumont]=Player;
                var report=start.FrontReport!;
                view=view with { Control=control,FrontReport=report with {
                    Sectors=[..report.Sectors.Select(s=>s.Zone==Verdun.Douaumont ? s with { Damage=stage } : s)] } };
            }
            else
            {
                var houses=new Dictionary<Cell,int>(start.Houses) { [centre]=health[i] };
                view=view with { Houses=houses, Own=[WorkSample(20001,Kind.Infantry,centre with { X=centre.X-2 },Player)] };
                if (view.Ruin(centre)!=(stage==Condition.Ruin)) throw new Exception("Abweichende Ruine");
            }
            landscape.Update(view);
            troops.Update(view,true,i==4 ? .33f : 1,10);
            await RecordDamage(folder,fort ? "Douaumont" : "Pozieres",i,6,centre,fort ? [6,10] : [2,10]);
            GD.Print($"BAUSCHADEN {Location.Name} {Player} {centre} {stage}");
        }
    }

    private async Task CheckRepair(string folder)
    {
        var game=session.Match;
        var site=SupplyLine.Route(Player).ElementAt(3);
        showSupply=true;
        async Task Record(int step)
        {
            var before=view;
            view=session.View;
            landscape.Update(view,before);
            troops.Update(view,false,0,10);
            var connection=view.Connection!;
            if (connection.Open!=view.Cover(site) || connection.Open!=(step is 1 or 7) ||
                step==4 && view.Ammunition!=22 || step==5 && view.Ammunition!=30)
                throw new Exception($"Verbindung {Player} · {step} · {view.Ammunition}");
            GD.Print($"BAUSTELLE {Player} {view.Tick} {connection.State} · Vorrat {view.Ammunition} · Ankunft {connection.Arrival}");
            await RecordDamage(folder,"Verbindung",step,8,site,[2,10],true);
        }
        void Until(int tick)
        {
            while (game.Tick<tick)
            {
                if (game.Paused || game.Finished) throw new Exception("Stillstand an der Baustelle");
                _Process(Session.StepSeconds);
            }
        }
        void Accept(string? reason)
        {
            if (reason!=null) throw new Exception(reason);
        }

        await Record(0);
        Accept(game.Dig(Player,SupplyLine.Preview(view)!));
        Until(48);
        await Record(1);
        Accept(game.InterruptLine(Player));
        await Record(2);
        Accept(game.Reroute(Player));
        var gun=view.Own.Single(p=>p.Kind==Kind.Field);
        Accept(game.Command(Player,[gun.Id],gun.Cell with { Y=10 }));
        Until(49);
        Accept(game.Command(Player,[gun.Id],null));
        Until(60);
        await Record(3);
        Until(120);
        await Record(4);
        Until(160);
        await Record(5);
        Accept(game.Dig(Player,SupplyLine.Preview(view)!));
        Until(176);
        await Record(6);
        Until(184);
        await Record(7);
    }
}
