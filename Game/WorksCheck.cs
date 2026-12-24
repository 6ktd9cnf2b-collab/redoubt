using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

internal sealed partial class Landscape
{
    internal void CheckEquipment(BattleView state)
    {
        foreach (var (cell,motif) in equipment)
        {
            string model=motif.Kind switch
            {
                GroundCover.Cases=>"TrenchCrate", GroundCover.Scope=>"Scope",
                GroundCover.Niche=>"AmmoNiche", _=>"FieldPhone"
            };
            var batches=scenery.Where(s=>s.Prefix==model).SelectMany(s=>s.Batches).ToHashSet();
            var items=parts[cell].Where(p=>batches.Contains(p.Slot.Batch)).ToArray();
            if (items.Length!=(motif.Kind==GroundCover.Cases && motif.Scale>1 ? 2 : 1))
                throw new Exception($"{map.Name} · {motif.Id} fehlt bei {cell}");
            foreach (bool broken in new[]{true,false,state.Breaches.Contains(cell)})
            {
                SetRuined(cell,broken);
                foreach (var item in items)
                    if (item.Slot.Batch.GetInstanceTransform(item.Slot.Index).IsEqualApprox(item.Pose)==broken)
                        throw new Exception($"{map.Name} · {motif.Id} beim Reparieren von {cell}");
            }
        }
    }

    internal void CheckRimBatches()
    {
        if (localRims==null || distantRims==null) throw new Exception("Trichterränder fehlen");
        static IEnumerable<(Mesh,Transform3D)> Rims(Node3D group)
        {
            foreach (var node in group.GetChildren().OfType<MultiMeshInstance3D>())
            {
                var batch=node.Multimesh;
                for (int i=0;i<batch.InstanceCount;i++)
                    yield return (batch.Mesh,batch.GetInstanceTransform(i));
            }
        }
        foreach (float span in new[] { 10f,100f,10f })
        {
            Detail(span);
            var expected=Rims(localRims).ToHashSet();
            if (localRims.Visible!=(span<60) || distantRims.Visible==localRims.Visible ||
                expected.Count!=craters.Count || !expected.SetEquals(Rims(distantRims)))
                throw new Exception($"Abweichende Trichterränder bei Zoom {span}");
        }
    }

    internal void CheckGardens(BattleView start)
    {
        for (int i=0;i<Somme.PozieresGardenTrees.Length;i++)
        {
            var at = Somme.PozieresGardenTrees[i];
            var trees = scenery.Where(s=>s.Prefix==$"Tree{5+i}L").SelectMany(s=>s.Batches)
                .Where(batch=>!cropPieces.Any(p=>p.Slot.Batch==batch)).ToArray();
            if (map==Somme.TrenchMaps[1] ? trees.Length!=1 || trees[0].InstanceCount!=1 ||
                !trees[0].GetInstanceTransform(0).Origin.IsEqualApprox(new(at.X,map.Elevation(at),at.Y)) :
                trees.Length!=0)
                throw new Exception($"Gartenbaum und Deckung stimmen nicht überein bei {at}");
        }
        if (map!=Somme.TrenchMaps[1])
        {
            if (gardenPieces.Any(p=>p.A!=p.B) || scenery.Any(s=>s.Prefix.StartsWith("Spoil") &&
                (s.Prefix!="Spoil2L" || boardedSites.Count==0)))
                throw new Exception("Gärten oder Aushub außerhalb der Grabenkarte Pozières");
            return;
        }
        CheckSpoil(start);
        var cell = new Cell(39,22);
        var near = gardenPieces.Where(p=>p.A==cell || p.B==cell).ToArray();
        if (near.All(p=>p.A==p.B) || near.All(p=>p.A!=p.B) ||
            gardenPieces.Count(p=>p.A!=p.B)!=GardenEdges.Length)
            throw new Exception("Mauern oder Trümmer am Gartentor fehlen");
        void Check(BattleView scene,bool clear)
        {
            UpdateGardens(scene);
            foreach (var piece in gardenPieces)
            {
                var pose = piece.Slot.Batch.GetInstanceTransform(piece.Slot.Index);
                bool visible = clear || !near.Contains(piece);
                if (visible ? !pose.IsEqualApprox(piece.Pose) : pose.Origin.Y>piece.Pose.Origin.Y-1)
                    throw new Exception($"Gartenstück bei {piece.A} falsch ein- oder ausgeblendet");
            }
        }
        var house = new Piece(1,Side.Blue,Kind.Barracks,cell,Kind.Barracks.Info().Health);
        Check(start with { ShellCraters=[cell] },false);
        Check(start,true);
        Check(start with { Own=[house] },false);
        Check(start with { Own=[house with { Kind=Kind.Infantry }] },true);
        Check(start with { Contacts=[house with { Side=Side.Gold }] },false);
        Check(start with { Wrecks=new Dictionary<Cell,Wreck>{ [cell]=new(Side.Blue,Kind.Barracks) } },false);
        Check(start,true);
        const float z = 26.5f;
        float SurfaceAt(float offset) => FloorAt(new(CartRoad(z)+offset,0,z));
        if (SurfaceAt(0)<=Math.Max(SurfaceAt(-.216f),SurfaceAt(.216f)))
            throw new Exception("Fahrspuren neben Graben C fehlen");
        GD.Print($"GARTENMAUERN UND TRÜMMER OK · {gardenPieces.Count} Gruppen einschließlich Aushub");
    }

    private void CheckSpoil(BattleView start)
    {
        var exits = LadderLayout();
        foreach (var prefix in new[]{"Spoil0L","Spoil1L","Spoil2L"})
        {
            var batches = scenery.Single(s=>s.Prefix==prefix).Batches.ToHashSet();
            var groups = gardenPieces.Where(p=>batches.Contains(p.Slot.Batch)).ToArray();
            if (groups.Length==0) throw new Exception($"Fehlender Aushub · {prefix}");
            foreach (var group in groups)
            {
                var pose = group.Pose;
                var at = pose.Origin;
                if (!Mathf.IsEqualApprox(at.Y,FloorAt(at)) || map.Crater(group.A) ||
                    Math.Abs(at.X-CartRoad(at.Z))<.95f || InOpening(at,pose.Basis,exits))
                    throw new Exception($"Aushub versetzt oder im Zugang · {prefix} bei {at}");
                var point = new Vector2(at.X,at.Z);
                if (segments.TryGetValue(group.A,out var nearby) &&
                    nearby.Any(s=>s.At.DistanceTo(point)<s.Radius+.10f))
                    throw new Exception($"Aushub im Graben · {prefix} bei {at}");
            }
            var first = groups[0];
            UpdateGardens(start with { ShellCraters=[first.A] });
            if (first.Slot.Batch.GetInstanceTransform(first.Slot.Index).Origin.Y>first.Pose.Origin.Y-1)
                throw new Exception($"Aushub über neuem Trichter · {prefix}");
            UpdateGardens(start);
            if (!first.Slot.Batch.GetInstanceTransform(first.Slot.Index).IsEqualApprox(first.Pose))
                throw new Exception($"Aushub nach Neustart fehlt · {prefix}");
            GD.Print($"AUSHUB OK · {prefix} · {groups.Length} Gruppen");
        }
    }

    internal void CheckFittings()
    {
        var pit = Course(Vector2.Zero,[]);
        if (pit.Count==0 || !pit[pit.Count/2].At.IsZeroApprox() ||
            pit.Any(p=>!p.Tangent.IsEqualApprox(Vector2.Down)))
            throw new Exception("Leiter in einzelnem Grabenfeld ohne Ausrichtung");
        var ladders = scenery.Single(s=>s.Prefix=="Ladder").Batches.ToHashSet();
        var rails = scenery.Single(s=>s.Prefix=="SnappedRails").Batches.ToHashSet();
        var rubble = scenery.Single(s=>s.Prefix=="Breach").Batches.ToHashSet();
        var walls = scenery.Single(s=>s.Prefix=="Revetment").Batches.ToHashSet();
        var lining = scenery.Where(s=>s.Prefix is "Lining" or "LiningPatch").SelectMany(s=>s.Batches).ToHashSet();
        var crates = scenery.Where(s=>s.Prefix=="TrenchCrate").SelectMany(s=>s.Batches).ToHashSet();
        var exits = LadderLayout();
        if ((boardedSites.Count>0) != (lining.Count>0))
            throw new Exception("Holzverschalung weicht vom Profil ab");
        var openings = parts.Values.SelectMany(g=>g)
            .Where(p=>ladders.Contains(p.Slot.Batch)).Select(p=>p.Pose.AffineInverse()).ToArray();
        foreach (var cell in map.Board.Trenches)
        {
            int expected = !map.Board.Ladders.Contains(cell) ? 0 :
                map.ObjectiveTrench(cell) && map.Board.TrenchLinks(cell).Count()<=2 ? 2 : 1;
            var fittings = parts[cell];
            if (fittings.Count(p=>ladders.Contains(p.Slot.Batch))!=expected ||
                fittings.Count(p=>rails.Contains(p.Slot.Batch))!=expected ||
                fittings.Count(p=>rubble.Contains(p.Slot.Batch))!=1 ||
                fittings.Any(p=>p.Fill!=(rails.Contains(p.Slot.Batch) || rubble.Contains(p.Slot.Batch)) ||
                    p.Pose.Basis.Determinant()<=0))
                throw new Exception($"Grabenausstattung bei {cell} unvollständig");
            bool boarded = boardedSites.Contains(cell);
            if (boarded!=fittings.Any(p=>lining.Contains(p.Slot.Batch)) ||
                boarded && fittings.Any(p=>walls.Contains(p.Slot.Batch)))
                throw new Exception($"Falsche Verschalung bei {cell}");
            var cases = fittings.Where(p=>crates.Contains(p.Slot.Batch)).ToArray();
            int stored = equipment.GetValueOrDefault(cell) is { Kind:GroundCover.Cases } m &&
                !map.Bunkers.Contains(cell) && !map.Board.Ladders.Contains(cell) &&
                map.Board.TrenchLinks(cell).Count()==2 ? (int)m.Scale : 0;
            if (map==Somme.TrenchMaps[1])
                stored=cell switch { (41,26)=>1,(42,28)=>2,_=>0 };
            if (cases.Length!=stored)
                throw new Exception($"Falsche Anzahl Kisten bei {cell}");
            foreach (var item in cases)
            {
                var pose = item.Pose;
                // Include the rope handles. On the bend, measure from the
                // nearest point of the actual footprint, including its ends.
                var box = Workshop.Get("TrenchCrate2").GetAabb();
                var scale = pose.Basis.Scale;
                var half = box.Size*scale*.5f;
                if (InOpening(pose.Origin,pose.Basis.ScaledLocal(new(1.12f,1,1)),exits))
                    throw new Exception($"Kiste blockiert Leiter bei {cell}");
                var inverse = pose.AffineInverse();
                foreach (var sample in courses[cell])
                {
                    var local = (inverse*Floor(sample)-box.GetCenter())*scale;
                    var gap = new Vector2(Math.Max(0,Math.Abs(local.X)-half.X),Math.Max(0,Math.Abs(local.Z)-half.Z));
                    if (gap.Length()<.068f)
                        throw new Exception($"Kiste blockiert Laufweg bei {cell}, Abstand {gap.Length()}");
                }
            }
            foreach (var panel in fittings.Where(p=>walls.Contains(p.Slot.Batch) || lining.Contains(p.Slot.Batch)))
            foreach (var inverse in openings)
            {
                var local = inverse*panel.Pose;
                if (local.Origin.LengthSquared()>1) continue;
                // Check the ends and the centre of the transverse beam at rung height.
                foreach (float x in new[]{-.14f,0,.14f})
                {
                    var p = local*(boarded ? new Vector3(x,.325f,-.009f) : new Vector3(x,.273f,-.018f));
                    if (Math.Abs(p.X)<.17f && Math.Abs(p.Z-.45f*p.Y)<.052f)
                        throw new Exception($"Grabenwand überdeckt Leiter bei {cell}");
                }
            }
        }
        // Keep some adjacent pieces intact. Cross both LOD thresholds while
        // the bank is broken, then reset it just as a new match would.
        var lost = map.Board.Trenches.Where((_,i)=>i%2==0).ToHashSet();
        foreach (var breaches in new[] { lost, map.Board.Trenches.Except(lost).ToHashSet(), new HashSet<Cell>() })
        {
            UpdateBanks(breaches);
            foreach (float span in new[]{2f,6f,9f,10f,12f,19f,10f})
            {
                Detail(span);
                foreach (var (prefix,meshes,batches) in scenery)
                    if (batches.Any(b=>b.Mesh!=meshes[(int)(Landmark(prefix) ?
                        FigureMesh.LandmarkDetail(span) : FigureMesh.Detail(span))]))
                        throw new Exception($"Falsche Detailstufe bei {prefix}");
                foreach (var (cell,group) in parts)
                {
                    bool broken = breaches.Contains(cell);
                    if (shelters.TryGetValue(cell,out var door) && door.Visible==broken)
                        throw new Exception($"Falscher Zustand des Unterstands bei {cell}");
                    foreach (var (slot,pose,fill) in group)
                    {
                        var actual = slot.Batch.GetInstanceTransform(slot.Index);
                        if (fill==broken ? !actual.IsEqualApprox(pose) : actual.Origin.Y>pose.Origin.Y-1)
                            throw new Exception($"Fehler im Graben bei {cell}, Zoom {span}");
                    }
                }
            }
        }
        GD.Print($"GRABENAUSSTATTUNG OK · {parts.Count} Felder, {ladders.Sum(b=>b.InstanceCount)} Leitern");
    }
}

public partial class Main
{
    private static Piece WorkSample(int id,Kind kind,Cell at,Side side) => new(id,side,kind,at,kind.Info().Health);

    private BattleView CheckBuildingFlags(BattleView start,Side side)
    {
        var sample=new Cell(18,12);
        var state=start;
        troops.Reset();
        var buildings = new[]{ WorkSample(17,Kind.Barracks,sample,side),WorkSample(18,Kind.HQ,new(16,12),side),
            WorkSample(19,Kind.Factory,new(20,12),side) with { Opposite=new(21,13) },
            WorkSample(20,Kind.Airfield,new(23,12),side) };
        foreach (int percent in new[]{20,50,80,100})
        foreach (float span in new[]{12f,6f,2f})
        {
            var pieces = buildings.Select(p=>p with { Health=p.Health*percent/100 }).ToArray();
            state = side==Player ? start with { Own=pieces } : start with { Contacts=pieces };
            troops.Update(state,true,.016f,span);
            foreach (var building in buildings)
            {
                var model = troops.InspectionModel(building.Id);
                var flag = model.GetInstanceShaderParameter("ensign");
                if (flag.VariantType!=Variant.Type.Int || flag.AsInt32()!=(int)Location.Ensign(side) ||
                    model.GetInstanceShaderParameter("drift").AsVector3().IsZeroApprox())
                    throw new Exception($"Flagge von {building.Kind} für {side} bei Zoom {span} falsch");
            }
        }
        return state;
    }

    private async Task CheckWorks(string? output)
    {
        SetProcess(false);
        SetProcessUnhandledInput(false);
        hud.Hide();
        camera.Near = 1;
        camera.Far = 24;
        landscape.CheckFittings();
        landscape.CheckEquipment(view);
        var start = session.View with { Own=[], Contacts=[] };
        landscape.CheckGardens(start);
        async Task Shot(string title,Cell at,float height,float size,Vector3 offset)
        {
            if (output==null) return;
            var center = new Vector3(at.X,Location.Grade(at.X,at.Y)+height,at.Y);
            camera.Size = size;
            camera.Position = center+offset;
            camera.LookAt(center);
            landscape.Update(view);
            landscape.Detail(size);
            troops.Update(view,false,0,size);
            await SaveFigures(output,$"{Location.Name}-{title}");
        }

        // Real rendering path, including the enemy side under observation.
        var sample = new Cell(18,12);
        foreach (var side in Enum.GetValues<Side>())
        {
            troops.Reset();
            var service = new[]{WorkSample(20,Kind.Pioneer,sample,side),
                WorkSample(21,Kind.Infantry,new(17,12),side),
                WorkSample(22,Kind.Sniper,new(19,12),side),
                WorkSample(23,Kind.Medic,new(18,13),side)};
            view = side==Player ? start with { Own=service } : start with { Contacts=service };
            foreach (float span in new[]{10f,5f,2f})
            {
                troops.Update(view,false,0,span);
                if (service.Select(p=>troops.InspectionModel(p.Id).Mesh).Distinct().Count()!=4)
                    throw new Exception($"Trupptypen bei Zoom {span} nicht getrennt");
                await Shot($"Zug-{side}-{span}",sample,.22f,span,new(3,5,7));
            }
            await Shot($"Sanitaeter-{side}",new(18,13),.27f,.87f,side==Side.Blue ? new(-2,3,-7) : new(-2,3,7));
            await Shot($"Zug-{side}",sample,.27f,.87f,new(3,4,7));
            view=CheckBuildingFlags(start,side);
            await Shot($"Flaggen-{side}",new(17,12),.51f,2.52f,new(2,4,8));
            await Shot($"Kaserne-{side}",sample,.41f,1.26f,new(4,4,8));
        }
        GD.Print($"GEBÄUDEFLAGGEN OK · {Location.Name}");
        if (output==null) return;
        troops.Reset();
        view = start;
        var ladder = Location.Board.Ladders.OrderByDescending(Location.ObjectiveTrench)
            .ThenBy(c=>Math.Abs(c.X-12)+Math.Abs(c.Y-13)).First();
        var offset = new Vector3(-5,8,2);
        await Shot("Leiter",ladder,-.11f,1.47f,offset);
        await Shot("Graben",ladder,-.11f,4.27f,new(-5,9,4));
        view = start with { Breaches=new HashSet<Cell>{ladder} };
        await Shot("Einsturz",ladder,-.11f,1.47f,offset);
        foreach (var type in new[]{Kind.Wire,Kind.Sandbags})
        {
            troops.Reset();
            Cell[] cells = [new(17,12),sample,new(19,12),new(19,13),new(18,11)];
            view = start with { Own=cells.Select((c,i)=>WorkSample(30+i,type,c,Player)).ToArray() };
            await Shot(type.ToString(),sample,.154f,2.23f,new(4,4,8));
        }
        troops.Reset();
        view = start with { Own=[WorkSample(30,Kind.Balloon,sample,Player)] };
        await Shot("Ballon",sample,2.07f,1.85f,new(1,3,8));
        troops.Reset();
        view = start with { Own=[WorkSample(30,Kind.Pioneer,sample,Player)] };
        await Shot("Pioniere",sample,.25f,.81f,new(5,3,4));
    }
}
