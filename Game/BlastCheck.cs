using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

internal sealed partial class Troops
{
    internal async Task CheckAction(BattleView start,Piece soldier,Func<string,Task> capture)
    {
        void Require(bool good,string message)
        {
            if (!good) throw new Exception($"Gefechtsbild {start.Side} · {message}");
        }
        var site=new Cell(22,12);
        var gun=new Piece(9201,start.Side,Kind.Nest,new(20,12),240,LastAttack:10);
        var impact=new Impact(gun.Cell,new(24,12),Kind.Nest,false);
        var centre=Point(start,site)+Vector3.Up*.55f;
        var scene=start with { Tick=10, Own=[gun,soldier with { Cell=new(23,13) }], Contacts=[],
            Impacts=[impact], Houses=new Dictionary<Cell,int> { [new(22,11)]=40 } };
        camera.Position=centre+new Vector3(1,6,9);
        camera.LookAt(centre);
        foreach (float span in new[]{3.5f,10f,18f})
        {
            Reset();
            camera.Size=span;
            Update(scene,true,0,span);
            Update(scene,true,.075f,span);
            Require(rounds.VisibleInstanceCount==1 && fires.VisibleInstanceCount==1,"MG und Dachbrand");
            var flow=flames!.GetShaderParameter(RoofFlow).AsVector2();
            Update(scene,false,.2f,span);
            Require(flow==flames.GetShaderParameter(RoofFlow).AsVector2(),"Brand in Pause");
            if (span<=10) await capture($"Feuer-{span}");
            var follow=scene with { Tick=11,Impacts=[] };
            Update(follow,true,.03f,span);
            Require(rounds.VisibleInstanceCount==1,"zweiter Teil der Salve");
            Update(follow,true,.23f,span);
            Require(rounds.VisibleInstanceCount==0,"Salvenende");
            var ruin=follow with { Tick=12,Houses=new Dictionary<Cell,int> { [new(22,11)]=0 } };
            Update(ruin,true,.01f,span);
            Require(collapses.Count==1 && fires.VisibleInstanceCount==0,"Einsturz");
            for (int i=0;i<14;i++) Update(ruin,true,1f/30,span);
            Require(collapses.Count==1 && smoke.Count>0 && debris.Count>0,"fallende Fassade");
            if (span<4) await capture("Einsturz");
            for (int i=0;i<64;i++) Update(ruin,true,1f/30,span);
            Require(!EffectsMoving,"Ruine in Ruhe");
        }
        foreach (var kind in new[]{Kind.HQ,Kind.Barracks,Kind.Factory,Kind.Airfield})
        foreach (float span in new[]{3f,7f,12f})
        {
            Reset();
            camera.Size=span;
            var post=new Piece(9203,start.Side,kind,site,kind.Info().Health/4);
            var active=scene with { Own=[post],Impacts=[],Houses=new Dictionary<Cell,int>() };
            Update(active,true,.01f,span);
            Require(fires.VisibleInstanceCount==1,$"{kind} brennt");
            var gone=active with { Tick=11,Own=[] };
            Update(gone,true,.01f,span);
            Require(fires.VisibleInstanceCount==0 && collapses.Count==0,"Kontaktverlust ohne Einsturz");
            Update(active,true,.01f,span);
            Update(gone with { Impacts=[new(site,site,kind,true,kind,start.Side)],
                Wrecks=new Dictionary<Cell,Wreck> { [site]=new(start.Side,kind) } },true,.01f,span);
            Require(collapses.Count==1 && structures[site].Stage==Condition.Ruin &&
                fires.VisibleInstanceCount==0,$"{kind} zerstört bei Zoom {span}");
        }
        Reset();
        camera.Size=7;
        var hidden=scene with { Own=[], Impacts=[impact with { From=impact.At }, impact with { Melee=true }] };
        Update(hidden,true,.01f,7);
        Require(fires.VisibleInstanceCount==0 && rounds.VisibleInstanceCount==0,"Sichtschutz und Nahkampf");
        var blast=Explosion.Create(new(22,11),default,Kind.Heavy,10,3);
        var seen=scene with { Explosions=[blast],Impacts=[] };
        Update(seen,true,.13f,7);
        Require(splinters.VisibleInstanceCount>0 && clods.VisibleInstanceCount>0,"Holz und Erde");
        Require(Main.Shock(seen,centre,7,.01f).Length() is >0 and <3.2f &&
            Main.Shock(seen,centre,7,.4f)==Vector2.Zero && Main.Shock(seen,centre,30,0)==Vector2.Zero &&
            Main.Shock(seen,centre+Vector3.Left*10,7,0)==Vector2.Zero &&
            Main.Shock(seen with { Own=[] },centre,7,0)==Vector2.Zero,"Kamerabeben");
        await capture("Splitter");
        Reset();
        var rifle=scene with { Tick=11, Own=[soldier], Houses=new Dictionary<Cell,int>(),
            Impacts=[new(soldier.Cell,impact.At,Kind.Infantry,false)] };
        Update(rifle,true,0,7);
        Require(plumes.VisibleInstanceCount==1 && rounds.VisibleInstanceCount==1,"Mündungsfeuer am Gewehr");
        Update(rifle,true,.08f,7);
        Require(plumes.VisibleInstanceCount==0 && rounds.VisibleInstanceCount==1,"Kurzer Lichtblitz am Gewehr");
        Update(rifle with { Tick=12, Impacts=[new(site,site,Kind.Infantry,false)] },true,0,7);
        Require(plumes.VisibleInstanceCount==0 && rounds.VisibleInstanceCount==0,"Verdeckte Mündung");
        Reset();
        var plane=new Piece(9202,start.Side,Kind.Biplane,new(20,9),100)
            { Flight=new Flight(FlightPhase.Outbound,new(20,9),0,2.25f,Throttle:.83f) };
        camera.Position=centre+new Vector3(1,6,6);
        camera.LookAt(centre+Vector3.Forward*3);
        var fly=scene with { Own=[plane],Impacts=[],Houses=start.Houses };
        Update(fly,true,0,7);
        var high=Position(plane,fly);
        for (int i=0;i<60;i++) Update(fly,true,1f/30,7);
        Require(Position(plane,fly).Y<high.Y-.9f &&
            InspectionModel(plane.Id).CastShadow==GeometryInstance3D.ShadowCastingSetting.On,"Tiefflug und Schatten");
        await capture("Tiefflug");
        Reset();
        camera.Size=2;
        var edge=(from at in start.Board.Ladders
                  from next in new[]{at with { X=at.X+1 },at with { X=at.X-1 }}
                  where start.Board.Open(next) && !start.Board.Trenches.Contains(next)
                  select (at,next)).First();
        var foot=soldier with { Cell=edge.at };
        var march=start with { Tick=1,Own=[foot],Contacts=[] };
        Update(march,true,.01f,2);
        var model=figures[foot.Id];
        var bank=Point(start,edge.next)+Vector3.Up*.14f;
        camera.Position=bank+new Vector3(1,4,5);
        camera.LookAt(bank);
        var moving=foot with { Cell=edge.next,MoveAt=12 };
        march=march with { Tick=2,Own=[moving] };
        Update(march,true,.05f,2);
        Update(march,true,model.Duration*.4f,2);
        Require(model.Climb && model.Travel<model.Duration,"Aufstieg");
        await capture("Aufstieg");
        for (int i=0;i<60;i++) Update(march,true,.05f,2);
        var flat=moving with { Cell=site,MoveAt=0,Preference=Posture.Prone };
        Reset();
        var prone=march with { Tick=13,Own=[flat] };
        Update(prone,true,.2f,2);
        Require(figures[foot.Id].Prone is >0 and <1,"Hinwerfen");
        Update(prone,true,.2f,2);
        Require(figures[foot.Id].Prone==1,"Liegen");
        var stand=prone with { Tick=14,Own=[flat with { Preference=Posture.Stand }] };
        for (int i=0;i<12;i++) Update(stand,true,.05f,2);
        Require(figures[foot.Id].Prone==0,"Aufstehen");
        var run=stand with { Tick=15,Own=[flat with { Cell=new(23,12),AlertUntil=20,MoveAt=20 }] };
        Update(run,true,.14f,2);
        Require(figures[foot.Id].Sprint>0,"Sprint");
        Reset();
        GD.Print($"GEFECHTSBILD OK · {start.Side}");
    }

    internal void CheckRoofPlume(BattleView start, Piece soldier)
    {
        if (start.Map!=Somme.TrenchMaps[1]) return;
        var observer = soldier with { Cell=new(40,22) };
        var seen = start with { Own=[observer], Contacts=[] };
        float initial = camera.Size;
        void Check(BattleView scene,float span,bool show,bool running=false)
        {
            camera.Size = span;
            Update(scene,running,.25f,span);
            if (roofPlume==null || roofPlume.Visible!=show ||
                show && roofPlume.Mesh!=billows[(int)FigureMesh.Detail(span)] || roofSmoke!.Visible)
                throw new Exception($"Dachrauch bei C · {start.Side}, Zoom {span}, sichtbar {show}");
            // Ambient haze must not reveal a change of occupants or damage
            // behind the fog of war. It fades with zoom, even while paused.
            if (villageHaze==null || villageHaze.Visible!=(span<15) ||
                villageHaze.Visible && (villageHaze.Mesh!=hazeHulls[(int)FigureMesh.Detail(span)] ||
                    !dustLight!.GetShaderParameter(RoofFlow).AsVector2().IsEqualApprox(
                        new((float)phase,1-Mathf.SmoothStep(11,15,span)))))
                throw new Exception($"Dorfdunst bei C · {start.Side}, Zoom {span}");
        }
        float Clock() => plumeAsh!.GetShaderParameter(RoofFlow).AsVector2().X;
        Check(seen,9,true,true);
        float time = Clock();
        Check(seen,2,true);
        Check(seen,12,true);
        if (time!=Clock()) throw new Exception("Dachrauch bewegt sich in der Pause");
        Check(seen,16,false);
        Check(seen,25,false);
        Check(seen with { Own=[] },9,false);
        foreach (int hp in new[]{150,120,82,41,0})
        {
            var houses = seen.Houses.ToDictionary();
            houses[GardenRoof] = hp;
            Check(seen with { Houses=houses },9,hp is 82 or 41);
        }
        Check(seen,9,true,true);
        if (Clock()<=time) throw new Exception("Dachrauch steht nach der Pause still");
        camera.Size = initial;
        Reset();
        GD.Print($"DACHRAUCH OK · {start.Side} · Dorfdunst und Sicht geprüft");
    }
}

public partial class Main
{
    // Read the nodes only in this test. Simulate lost instance parameters on
    // a mesh change or after hiding, while the requested pose stays the same.
    private void CheckPoses(BattleView start, Piece soldier)
    {
        void Show(Piece unit, float zoom, bool running = false) =>
            troops.Update(start with { Own=[unit], Contacts=[] },running,1f/60,zoom);

        var kneeling = soldier with { Preference=Posture.Kneel };
        for (int i=0; i<36; i++) Show(kneeling,2,true);
        var body = troops.InspectionModel(soldier.Id);
        var root = body.GetParent<Node3D>();
        var hip = body.GetChild<Node3D>(0);
        var knee = hip.GetChild<Node3D>(0);
        Vector4 Pose() => body.GetInstanceShaderParameter("posture").AsVector4();
        Vector4 Motion() => body.GetInstanceShaderParameter("motion").AsVector4();
        var before = Pose();
        Show(kneeling,2,true);
        if (before.Z==Pose().Z || before.W==Pose().W || Motion().X!=1)
            throw new Exception($"Blick, Atmung oder Knien {soldier.Side}");
        var pose = Pose();
        var scale = body.Scale;
        var formation = new Vector2(body.Position.X,body.Position.Z);
        var leg = (hip.Rotation,knee.Rotation);
        void Check(string state)
        {
            if (!root.Visible || body.Scale!=scale || body.GetInstanceShaderParameter("gesture").AsVector4()!=Vector4.Zero ||
                new Vector2(body.Position.X,body.Position.Z)!=formation ||
                Pose()!=pose || Motion()!=new Vector4(1,0,0,0) || leg!=(hip.Rotation,knee.Rotation))
                throw new Exception($"Figurenhaltung {soldier.Side} bei {state}");
        }

        float previousZoom = 2;
        foreach (float zoom in new[]{5f,10f,overview,2f})
        {
            if (FigureMesh.Detail(zoom)!=FigureMesh.Detail(previousZoom))
            {
                body.SetInstanceShaderParameter("motion",Vector4.Zero);
                body.SetInstanceShaderParameter("gesture",Vector4.One);
            }
            Show(kneeling,zoom);
            Check($"Zoom {zoom}");
            previousZoom = zoom;
        }
        Show(kneeling with { Garrisoned=true },2);
        if (body.Scale==scale || Motion().X!=.78f)
            throw new Exception($"Fensterstellung {soldier.Side}");
        Show(kneeling,2);
        Check("Rückkehr aus Haus");
        var visit = new ShelterVisit(soldier.Cell,[soldier.Cell],start.Tick);
        Show(kneeling with { Response=new(null,start.Tick+2,true,Visit:visit) },2);
        if (root.Visible) throw new Exception($"Unterstand {soldier.Side}");
        body.SetInstanceShaderParameter("posture",Vector4.Zero);
        body.SetInstanceShaderParameter("gesture",Vector4.One);
        knee.Rotation = Vector3.Zero;
        Show(kneeling,2);
        Check("Rückkehr aus Unterstand");

        var aiming = kneeling with { LastAttack=start.Tick };
        for (int i=0; i<11; i++) Show(aiming,2,true);
        var steady = Pose();
        float kick = Motion().W;
        Show(aiming,2,true);
        if (Motion().Z!=1 || Motion().W>=kick || Pose()!=steady)
            throw new Exception($"Zielen und Rückstoß {soldier.Side}");
        for (int i=0; i<24; i++) Show(kneeling,2,true);
        if (Motion().Z!=0 || Pose().W==steady.W)
            throw new Exception($"Absetzen {soldier.Side}");
        troops.Reset();
    }

    // Test a change of equipment without advancing the simulation or rebuilding
    // the scene. The same geometry must appear automatically in a trench.
    private async Task CheckEffects(string? output)
    {
        SetProcess(false);
        hud.Hide();
        if (output!=null) System.IO.Directory.CreateDirectory(output);
        camera.Near = 1;
        camera.Far = 35;
        foreach (var side in new[]{Player,Player.Other()})
        {
            troops.Reset();
            var start = session.Match.Observe(side);
            var soldier = start.Own.First(p=>p.Kind==Kind.Infantry) with { Cell=new(22,12) };
            troops.CheckRoofPlume(start,soldier);
            CheckPoses(start,soldier);
            await troops.CheckAction(start,soldier,name=>output==null ? Task.CompletedTask :
                SaveFilmFrame($"{output}/{side}-{name}.jpg"));
            foreach (float zoom in new[]{12f,6f,.92f})
            {
                camera.Size = zoom;
                var target = new Vector3(soldier.Cell.X,start.Ground(soldier.Cell)+.23f,soldier.Cell.Y);
                camera.Position = target+new Vector3(side==Redoubt.Side.Blue ? 6 : -6,2.4f,3.8f);
                camera.LookAt(target);
                Mesh? plain = null, equipped = null;
                foreach (bool on in new[]{false,true,false})
                {
                    view = start with { Own=[soldier with { ManualBayonet=on }], Contacts=[] };
                    troops.Update(view,false,0,zoom);
                    var mesh = troops.InspectionModel(soldier.Id).Mesh;
                    if (plain!=null && (on ? mesh.GetAabb().End.X<=plain.GetAabb().End.X+.1f : mesh!=plain))
                        throw new Exception($"Bajonettwechsel {side} bei Zoom {zoom}");
                    if (on) equipped = mesh;
                    if (zoom<1 && output!=null && (plain==null || on))
                        await SaveFigures(output,$"Bajonett-{side}-{(on ? "An" : "Aus")}");
                    plain ??= mesh;
                }
                var inside = soldier with { Cell=start.Board.Trenches.First() };
                troops.Update(start with { Own=[inside], Contacts=[] },false,0,zoom);
                if (troops.InspectionModel(soldier.Id).Mesh!=equipped)
                    throw new Exception($"Automatisches Bajonett {side} bei Zoom {zoom}");
                troops.Reset();
            }
        }

        var empty = session.View with { Own=[], Contacts=[], Tick=1 };
        int frame=0;
        foreach (var kind in Troops.BurstKinds)
        {
            // Same orientation and age for each shape in a comparison row.
            var impacts = Enumerable.Range(0,Explosion.Variants).Select(i =>
                Explosion.Create(new(17+i*5,12),default,kind,0,7) with { Variant=i }).ToArray();
            view = empty with { Explosions=impacts };
            foreach (float zoom in new[]{13.5f,4.2f})
            {
                float height = zoom<10 && kind==Kind.Heavy ? 1.12f : .69f;
                var target = new Vector3(zoom>10 ? 24.5f : 22,view.Ground(impacts[1].At)+height,12);
                camera.Size = zoom;
                camera.Position = target+new Vector3(0,8,12);
                camera.LookAt(target);
                troops.Update(view,false,0,zoom);
                float size = kind switch { Kind.Infantry=>.52f, Kind.Flame=>.88f, Kind.Light=>1, Kind.Field=>1.5f, _=>2 };
                foreach (var hit in impacts)
                    if (!troops.BurstModels.Any(b=>b.Visible && b.Mesh==Workshop.Get($"Burst{kind}{hit.Variant}L{(zoom<10 ? 1 : 0)}") &&
                        b.Scale.IsEqualApprox(Vector3.One*size)))
                        throw new Exception($"Explosionsmodell oder Größe {kind} {hit.Variant} Zoom {zoom}");
                if (output!=null)
                    await SaveFilmFrame($"{output}/Explosion-{kind}-{(zoom>10 ? "Reihe" : "Nah")}.jpg");
                if (zoom>10 && output!=null && OS.GetCmdlineUserArgs().Contains("--effektfilm"))
                {
                    for (int i=-6;i<60;i++)
                    {
                        var sample = i<0 ? empty : view with { Tick=i/6 };
                        troops.Update(sample,true,1f/24,zoom);
                        await SaveFilmFrame($"{output}/Varianten-{frame++:D4}.jpg");
                    }
                }
                if (zoom<10 && output!=null && kind==Kind.Field)
                {
                    for (int tick=2;tick<=6;tick+=2)
                    {
                        troops.Update(view with { Tick=tick },false,0,zoom);
                        await SaveFilmFrame($"{output}/Rauch-{tick}.jpg");
                    }
                }
            }
        }
        troops.Update(empty,false,0,camera.Size);
        if (troops.BurstModels.Any(b=>b.Visible))
            throw new Exception("Explosion nach Ende sichtbar");
        GD.Print("FIGURENHALTUNGEN OK");
        GD.Print("BAJONETT UND EXPLOSIONSVARIANTEN OK");
    }

    // Use real simulation steps and interpolate six frames per step.
    private async Task CaptureBlast(string folder)
    {
        SetProcess(false);
        hud.Hide();
        System.IO.Directory.CreateDirectory(folder);
        var match = session.Match;
        match.Paused = false;
        Cell site = new(6,11);
        int squad = view.Own.Single(p=>p.Kind==Kind.Infantry).Id;
        // Respect the full HQ footprint when picking the fixture's building site.
        var factory = view.Board.Cells().First(c=>Battle.PlacementError(view,Kind.Factory,c)==null &&
            Battle.Exits(Footprint.Site(Kind.Factory,c)).All(n=>Battle.PlacementError(view,Kind.Nest,n)==null &&
                Location.Info(Kind.Field).Reaches(n,site)));
        if (match.Build(Player,Kind.Factory,factory) is string buildError)
            throw new Exception($"Testaufbau für Einschlag bei {factory} · {buildError}");
        for (int i=0;i<Kind.Factory.Info().BuildTicks;i++) match.Advance();
        if (match.Build(Player,Kind.Field,factory) is string productionError)
            throw new Exception(productionError);
        if (match.Command(Player,[squad],new(7,12)) is string moveError)
            throw new Exception($"Testtrupp für Einschlag · {moveError}");
        for (int i=0;i<Kind.Field.Info().BuildTicks;i++)
            match.Advance();
        view = session.View;
        var gun = view.Own.Single(p=>p.Kind==Kind.Field);
        var plot = gun.Cell;
        int post = gun.Id;
        match.Command(Player,[post],null);
        for (int i=0;i<Battle.RollTicks;i++) match.Advance();
        view = session.View;
        troops.Reset();
        camera.Size = 9;
        focus = new((plot.X+site.X)*.5f,0,(plot.Y+site.Y)*.5f);
        Aim();
        troops.Update(view,false,0,camera.Size);
        if (match.Command(Player,[post],site) is string failure)
            throw new Exception(failure);
        const int impact = Battle.WarningTicks*6;
        for (int frame=0;frame<impact+294;frame++)
        {
            if (frame%6==0)
            {
                match.Advance();
                view = session.View;
                landscape.Update(view);
                if (frame==impact)
                    match.StopBarrage(Player);
            }
            if (frame==impact && view.Explosions.Single().At!=site ||
                frame==impact+282 && (view.Explosions.Count!=0 || !landscape.Scarred(site)))
                throw new Exception("Lebensdauer der Rauchwolke");
            troops.Update(view,true,1f/24,camera.Size);
            if (troops.ShownShots!=(frame<impact ? 1 : 0))
                throw new Exception($"Flugbahn fehlt oder zu lange sichtbar, Bild {frame}");
            await SaveFilmFrame($"{folder}/Einschlag-{frame:D4}.jpg");
        }
        GD.Print("EXPLOSION OK");
    }
}
