using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

internal sealed partial class Troops
{
    internal void CheckActions(BattleView view,SquadScene scene,HashSet<string> states)
    {
        foreach (var piece in view.Contacts)
            if (figures[piece.Id].Action is { Cover:true } or { Advance:true } or { Signal:>0 } or { Partner:not null })
                throw new Exception($"Verdeckter Auftrag bei Kontakt {piece.Id}");
        foreach (var p in view.Own)
        {
            var model=figures[p.Id];
            var a=model.Action;
            if (a.Watch>.9f) states.Add("Sicherung");
            if (a.Advance && model.Walk>.5f) states.Add("Sprung");
            if (a.Signal>.2f) states.Add("Zeichen");
            if (a.Flinch>0) states.Add("Schutz");
            if (a.Hurt>0) states.Add("Treffer");
            if (a.Low>.9f) states.Add("Druck");
            if (a.Retreat>.9f && model.Walk>0) states.Add("Rückzug");
            if (model.Climb && model.Walk>0) states.Add("Aufstieg");
            if (model.Jump && model.Walk>0) states.Add("Einstieg");
            if (model.Scramble && model.Walk>0) states.Add("Trichter");
            if (p.Kind==Kind.Medic)
            {
                if (a.Partner!=null && a.Aid>.9f && model.Kneel>.9f) states.Add("Verband");
                if (view.Tick is 21 or 86)
                {
                    if (a.Partner!=null || a.Aid>0 || p.Treating!=null)
                        throw new Exception($"Verband nicht verstaut bei {view.Tick}");
                    states.Add(view.Tick==21 ? "Abbruch" : "Ende");
                }
            }
            if (p.Kind.Outpost() && model.CrewPose!=default)
            {
                if (model.Attack!=p.LastAttack) throw new Exception("Ladebewegung ohne Schuss");
                states.Add(p.Kind.ToString());
            }
            if (scene==SquadScene.Crew && p.Kind==Kind.Field && p.LastAttack==view.Tick)
            {
                var tip=Ordnance.For(p.Kind,p.Side).Muzzle().Rotated(Vector3.Up,model.Yaw);
                if (ShownShots!=1 || !traces[0].Position.IsEqualApprox(model.Root.Position+tip))
                    throw new Exception($"Flugspur und Mündung bei {p.Side} {view.Tick}");
                states.Add("Mündung");
            }
        }
    }

    internal IEnumerable<object> Poses()
    {
        foreach (var m in figures.Values)
        {
            if (!m.Kind.GroundTroop() && !m.Kind.Outpost()) continue;
            yield return (m.Root.Transform,m.Step,m.Walk,m.Kneel,m.Prone,m.Action,m.CrewPose);
            foreach (var man in m.Soldiers) yield return man;
        }
    }

    internal void CheckOverlays(BattleView view,SquadScene scene)
    {
        foreach (var p in view.Own)
        {
            var m=figures[p.Id];
            if (!m.Kind.GroundTroop()) continue;
            var hand=m.Bodies[0].GetInstanceShaderParameter("gesture").AsVector4();
            if (m.Action.Signal is >.4f and <.8f && hand.W<=0 ||
                scene==SquadScene.Aid && p.Kind==Kind.Medic && (m.Action.Aid>0)!=(hand.W<0))
                throw new Exception($"Handhaltung bei {scene}, Schritt {view.Tick}");
            if (scene==SquadScene.Crossing && m.Walk>.9f &&
                m.Bodies.Select(b=>b.GetChild<Node3D>(0).Rotation.X).Distinct().Count()<2)
                throw new Exception("Gleichschritt an der Kante");
            if (m.Ring?.Visible==true) throw new Exception("Auswahlring ohne HUD");
        }
    }

    internal void CheckLost(BattleView view)
    {
        var contact=view.Contacts.First(p=>p.Kind.GroundTroop());
        var old=figures[contact.Id].Root;
        Update(view with { Contacts=[..view.Contacts.Where(p=>p.Id!=contact.Id)] },false,0,10);
        if (figures.ContainsKey(contact.Id) || old.Visible) throw new Exception("Kontakt bleibt stehen");
        Update(view,false,0,10);
        if (figures[contact.Id].Action.Hurt>0) throw new Exception("Treffer aus fremder Sicht");
    }
}

public partial class Main
{
    private static (int Tick,int Frame)[] Moments(SquadScene scene,Side side) => scene switch
    {
        SquadScene.Bound => [(2,2),(5,7),(7,5),(side==Side.Blue ? 12 : 9,3),(16,7),(26,4)],
        SquadScene.Fire => [(33,6),(34,4),(35,2),(36,9),(39,7),(45,8)],
        SquadScene.Crossing => [(2,9),(8,6),(15,8),(31,3),(33,5),(39,4)],
        SquadScene.Aid => [(6,3),(17,5),(21,8),(46,9),(59,5),(85,6)],
        _ => [(4,13),(5,0),(5,4),(9,2),(11,1),(16,12)]
    };

    private Vector3 SquadCentre(SquadScene scene)
    {
        Vector3 At(Piece p) => troops.InspectionModel(p.Id).GetParent<Node3D>().Position;
        if (scene==SquadScene.Crew)
            return (At(view.Own.Single(p=>p.Kind==Kind.Field))+At(view.Own.Single(p=>p.Kind==Kind.Nest)))/2;
        if (scene==SquadScene.Aid)
        {
            var medic=At(view.Own.Single(p=>p.Kind==Kind.Medic));
            var patient=At(view.Own.First(p=>p.Kind==Kind.Infantry));
            return medic.Lerp(patient,Mathf.Min(.5f,.77f/Mathf.Max(.01f,medic.DistanceTo(patient))));
        }
        return At(scene switch
        {
            SquadScene.Fire => view.Own.Single(p=>p.Id==(Player==Side.Blue ? 4 : 5)),
            SquadScene.Bound => view.Own.Single(p=>p.Id==view.Platoons.Single().Leader),
            _ => view.Own.Single(p=>p.Kind==Kind.Infantry)
        });
    }

    internal async Task CheckSquads(string? folder,Action flip)
    {
        var speed=Engine.TimeScale;
        try
        {
            Engine.TimeScale=0;
            foreach (var side in Enum.GetValues<Side>())
            foreach (var scene in Enum.GetValues<SquadScene>())
            foreach (int fps in new[]{30,40,60})
            {
                session=SquadDrill.Start(scene,side);
                var reference=SquadDrill.Start(scene,side);
                elapsed=0;
                Resume();
                ResetSideView();
                float angle=scene switch
                {
                    SquadScene.Aid => 1.02f, SquadScene.Crew => -.74f, SquadScene.Bound => -.12f, _ => -.31f
                };
                RotateMap(angle+(side==Side.Gold ? Mathf.Pi : 0)-yaw);
                void Look(Vector3 at,int span)
                {
                    // Use the crater and bushes as fixed landmarks for the
                    // exchange. Only follow the men in close-up.
                    if (span==10 && scene is SquadScene.Aid or SquadScene.Bound)
                        at=new(side==Side.Blue ? 31 : 51,0,scene==SquadScene.Aid ? 14 : 15);
                    focus=at;
                    camera.Size=span==0 ? overview : span;
                    Aim();
                    _Process(0);
                    hud.QueueRedraw();
                }
                Look(SquadCentre(scene),10);
                var states=new HashSet<string>();
                var moments=Moments(scene,side);
                var strips=new Dictionary<string,Image>();
                int shot=0,frame=0,issued=-1;
                while (view.Tick<SquadDrill.Length(scene))
                {
                    if (issued!=view.Tick)
                    {
                        issued=view.Tick;
                        SquadDrill.Orders(session,scene);
                        SquadDrill.Orders(reference,scene);
                    }
                    _Process(1d/fps);
                    if (view.Tick!=issued)
                    {
                        reference.Step();
                        SquadDrill.Compare(reference.Match,session.Match);
                        troops.CheckActions(view,scene,states);
                        if (scene==SquadScene.Crew && view.Tick==5) troops.CheckLost(view);
                        if (fps==40 && (scene,view.Tick) is (SquadScene.Bound,2) or (SquadScene.Aid,17) or
                            (SquadScene.Fire,34) or (SquadScene.Crew,5))
                        {
                            flip();
                            if (Player==side) throw new Exception("F3 ohne Wechsel");
                            troops.CheckActions(view,scene,states);
                            flip();
                            if (Player!=side) throw new Exception("F3 ohne Rückkehr");
                        }
                        frame=0;
                    }
                    else if (++frame>fps) throw new Exception($"Stillstand {scene} bei {issued}");
                    if (fps!=60 || shot>=moments.Length || (view.Tick,frame)!=moments[shot]) continue;
                    var at=SquadCentre(scene);
                    var before=troops.Poses().ToArray();
                    if (shot==1)
                    {
                        Pause();
                        _Process(.5);
                        Resume();
                    }
                    foreach (int span in new[]{2,0,10})
                    {
                        Look(at,span);
                        if (folder==null) continue;
                        byte[]? previous=null;
                        foreach (bool labels in new[]{true,false})
                        {
                            hud.Visible=labels;
                            UpdateRings();
                            if (!labels) troops.CheckOverlays(view,scene);
                            hud.QueueRedraw();
                            for (int k=0;k<4;k++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                            using var image=GetViewport().GetTexture().GetImage();
                            var bytes=image.GetData();
                            if (previous!=null && previous.AsSpan().SequenceEqual(bytes)) throw new Exception("HUD fehlt");
                            previous=bytes;
                            var name=$"{scene}-{side}-{span}-{(labels ? "Spiel" : "Feld")}";
                            var size=image.GetSize();
                            if (shot==0) strips[name]=Image.CreateEmpty(2*size.X,3*size.Y,false,image.GetFormat());
                            var strip=strips[name];
                            strip.BlitRect(image,new(Vector2I.Zero,size),size*new Vector2I(shot%2,shot/2));
                            if (shot==moments.Length-1)
                            {
                                if (strip.SaveWebp($"{folder}/{name}.webp",true,.88f)!=Error.Ok)
                                    throw new Exception($"Aufnahme fehlt für {name}");
                                strip.Dispose();
                            }
                        }
                        hud.Show();
                        GD.Print(FormattableString.Invariant($"BLICK {scene}-{side}-{span},{view.Tick},{frame},{focus.X:F3},{focus.Z:F3},{yaw:F4},{camera.Size:F2}"));
                    }
                    if (!before.SequenceEqual(troops.Poses())) throw new Exception($"Posenwechsel bei {scene} {side} {shot}");
                    shot++;
                }
                string[] required=scene switch
                {
                    SquadScene.Bound => ["Sicherung","Sprung","Zeichen"],
                    SquadScene.Fire => ["Schutz","Treffer","Druck","Rückzug"],
                    SquadScene.Crossing => ["Trichter","Einstieg","Aufstieg"],
                    SquadScene.Aid => ["Verband","Abbruch","Ende"],
                    _ => ["Field","Nest","Mündung"]
                };
                if (required.Except(states).Any() || fps==60 && shot!=moments.Length)
                    throw new Exception($"{scene} {side} {fps} Hz · {shot} Bilder · fehlt {string.Join(",",required.Except(states))}");
                GD.Print($"TRUPPFOLGE {scene} {side} {fps} Hz · {view.Tick} Schritte · {string.Join(" ",states)}");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
        }
        finally { Engine.TimeScale=speed; hud.Show(); }
    }
}
