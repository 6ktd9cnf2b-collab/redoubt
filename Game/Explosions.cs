using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Troops
{
    // Only the first moments need a mesh. Reuse its node across impacts,
    // while airborne fragments and lingering haze share two GPU batches.
    private readonly List<MeshInstance3D> bursts = [];
    internal static readonly Kind[] BurstKinds = [Kind.Infantry,Kind.Light,Kind.Field,Kind.Heavy,Kind.Flame];
    internal IReadOnlyList<MeshInstance3D> BurstModels => bursts;
    private readonly Dictionary<Kind,Mesh[,]> sculptures = [];
    private static readonly StringName BurstAge = "age", BurstTint = "dust_tint";
    private ShaderMaterial burstSurface = null!;
    private int shownBursts;
    private readonly Mesh tracer = Workshop.WithMaterial("Tracer",
        new StandardMaterial3D { VertexColorUseAsAlbedo=true, ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded });
    private readonly List<MeshInstance3D> traces = [];
    internal int ShownShots { get; private set; }
    private readonly MultiMesh rounds = new()
    {
        TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
        InstanceCount=256, VisibleInstanceCount=0
    };
    private readonly MultiMesh splinters = new()
    {
        TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
        InstanceCount=256, VisibleInstanceCount=0
    };
    private readonly List<Impact> burstsInProgress = [];
    private readonly MultiMesh clods = new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors=true,
        Mesh = Workshop.Fragment("Clod"),
        InstanceCount=1024, VisibleInstanceCount=0
    };
    private readonly MultiMesh plumes = new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData=true,
        InstanceCount=1024, VisibleInstanceCount=0
    };
    private readonly OmniLight3D burstLight = new() {
        LightColor = new("ffb363"), ShadowEnabled = false, Visible = false
    };
    private float betweenTicks;
    private bool lightEffects;
    private readonly Dictionary<GroundKind,MultiMesh> fragments=[];

    private void PrepareBlasts()
    {
        burstSurface = landscape.GrainMaterial("res://Burst.gdshader");
        foreach (var kind in BurstKinds)
        {
            var shapes = sculptures[kind] = new Mesh[Explosion.Variants,2];
            for (int i=0;i<Explosion.Variants;i++)
            for (int level=0;level<2;level++)
                shapes[i,level] = Workshop.Get($"Burst{kind}{i}L{level}");
        }
        var smoke=landscape.GrainMaterial("res://Blast.gdshader");
        smoke.SetShaderParameter("dust_palette",Enum.GetValues<GroundKind>()
            .Select(g=>GroundEffects.Dust(g).SrgbToLinear()).ToArray());
        plumes.Mesh = new QuadMesh { Size=Vector2.One, Material=smoke };
        rounds.Mesh=tracer;
        splinters.Mesh=plank;
        foreach (var (kind,mesh) in new[] { (GroundKind.Brick,brick),
            (GroundKind.Chalk,Workshop.Fragment("ChalkFlake")), (GroundKind.Snow,Workshop.Fragment("Crust")) })
        {
            var batch=fragments[kind]=new MultiMesh { Mesh=mesh,
                TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, InstanceCount=192, VisibleInstanceCount=0 };
            holder.AddChild(new MultiMeshInstance3D { Multimesh=batch,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        }
        holder.AddChild(new MultiMeshInstance3D { Multimesh=rounds,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        holder.AddChild(new MultiMeshInstance3D { Multimesh=splinters });
        holder.AddChild(new MultiMeshInstance3D { Multimesh=clods });
        holder.AddChild(new MultiMeshInstance3D { Multimesh=plumes, ExtraCullMargin=4,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        holder.AddChild(burstLight);
        AddBurst();
    }

    private static float BurstSize(Explosion blast) => blast.Kind switch
    {
        Kind.Infantry => .52f,
        Kind.Flame => .88f,
        _ => blast.Width*.5f
    };

    private void AddBurst()
    {
        var node = new MeshInstance3D { Mesh=sculptures[Kind.Field][0,0], Visible=false,
            MaterialOverride=burstSurface, ExtraCullMargin=2,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        bursts.Add(node);
        holder.AddChild(node);
    }

    private void ShowBurst(int slot, Explosion blast, Vector3 at, float size, float angle, float age, float zoom, Color tint)
    {
        if (slot==bursts.Count) AddBurst();
        var burst = bursts[slot];
        var mesh = sculptures[blast.Kind][blast.Variant,zoom<10 ? 1 : 0];
        if (burst.Mesh!=mesh) burst.Mesh=mesh;
        burst.Transform = new Transform3D(new Basis(Vector3.Up,angle).Scaled(Vector3.One*size),at);
        burst.SetInstanceShaderParameter(BurstAge,age);
        burst.SetInstanceShaderParameter(BurstTint,tint.SrgbToLinear());
        burst.Visible = true;
    }

    private int UpdateShots(BattleView view, float zoom)
    {
        int count=0, glints=0;
        // Keep the bright tip readable even with the whole map on screen.
        float size=Math.Max(.055f,zoom*.0054f);
        foreach (var mark in view.Shots(betweenTicks*Battle.TicksPerSecond))
        {
            if (count==traces.Count)
            {
                var node=new MeshInstance3D { Mesh=tracer, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
                holder.AddChild(node);
                traces.Add(node);
            }
            var p=mark.Position;
            var d=mark.Direction;
            var basis=Basis.LookingAt(new Vector3(d.X,d.Y,d.Z),Vector3.Up);
            var trace=traces[count++];
            var at=new Vector3(p.X,p.Y,p.Z);
            if (mark.Launch is Cell from)
                foreach (var gun in view.Own)
                    if (gun.Cell==from && gun.Kind.Artillery() && gun.LastAttack==view.Tick && gun.LastAim is Cell aim)
                    {
                        // The trajectory starts at the tile centre. Ease the
                        // tracer from the visible muzzle onto it in one tick.
                        var weapon=Ordnance.For(gun.Kind,gun.Side,view.Map.IsWinter,
                            view.Map.IsVerdun && gun.Side==Redoubt.Side.Blue);
                        var tip=weapon.Muzzle().Rotated(Vector3.Up,Mathf.Atan2(from.X-aim.X,from.Y-aim.Y));
                        var origin=new Vector3(from.X,view.Ground(from)+ShotMark.StartHeight,from.Y);
                        at+=(Point(view,from)+tip-origin)*(1-Mathf.SmoothStep(0,1,betweenTicks*Battle.TicksPerSecond));
                        break;
                    }
            trace.Transform=new Transform3D(basis.ScaledLocal(Vector3.One*size),at);
            trace.Visible=true;
            if (glints<plumes.InstanceCount-view.Explosions.Count)
            {
                var halo=Basis.FromScale(Vector3.One*size*9);
                plumes.SetInstanceTransform(glints,new Transform3D(halo,at));
                plumes.SetInstanceCustomData(glints++,new Color(0,0,-1,0));
            }
        }
        for (int i=count;i<ShownShots;i++)
            traces[i].Visible=false;
        ShownShots=count;
        return glints;
    }

    internal static bool Traced(Impact hit) => !hit.Destroyed && !hit.Melee && hit.From!=hit.At &&
        hit.Kind is Kind.Nest or Kind.Biplane or Kind.Infantry or Kind.Sniper or Kind.Pioneer;

    // Four flashes at 9 Hz in Ordnance.gdshaderinc span two simulation ticks.
    // Keep only the second half of a burst, never an unseen firing position.
    private void UpdateRounds(BattleView view,BattleView? previous,float zoom)
    {
        int count=0, halos=plumes.VisibleInstanceCount;
        if (previous!=null && previous.Tick!=view.Tick)
        {
            burstsInProgress.Clear();
            if (previous.Side==view.Side && previous.Tick+1==view.Tick)
                foreach (var hit in previous.Impacts)
                    if (hit.Kind==Kind.Nest && Traced(hit) && view.Visible(hit.From) && view.Visible(hit.At))
                        burstsInProgress.Add(hit);
        }
        foreach (var hit in burstsInProgress)
            Draw(hit,betweenTicks+(float)Session.StepSeconds);
        foreach (var hit in view.Impacts)
            if (Traced(hit)) Draw(hit,betweenTicks);
        rounds.VisibleInstanceCount=count;
        if (halos!=plumes.VisibleInstanceCount) plumes.VisibleInstanceCount=halos;
        if (count>0) VisibleMotion=true;

        void Draw(Impact hit,float age)
        {
            bool mg=hit.Kind==Kind.Nest;
            int shot=mg ? (int)(age*9) : 0;
            float t=mg ? age*9-shot : age*6;
            if (shot>=4 || t>=1 || count==rounds.InstanceCount) return;
            Vector3 from=hit.Kind switch
            {
                Kind.Biplane => AirPosition(view,hit.From,hit.Kind),
                Kind.Nest => Point(view,hit.From)+Vector3.Up*.344f,
                _ when view.StandingHouse(hit.From) => WindowPoint(view,hit.From,hit.At),
                _ => Point(view,hit.From)+Vector3.Up*.29f
            };
            var target=hit.Victim is Kind victim && victim.Airborne() ? AirPosition(view,hit.At,victim)
                : Point(view,hit.At)+Vector3.Up*(.18f+.036f*Mathf.Sin(shot*4));
            var direction=from.DirectionTo(target);
            if (direction==Vector3.Zero) return;
            if (mg) from+=direction*.384f;
            else if (hit.Kind!=Kind.Biplane && !view.StandingHouse(hit.From))
            {
                // Start the tracer beyond the squad centre. Reuse the halo
                // batch for a brief muzzle flash. Windows have their own light.
                from+=direction*.34f;
                if (age<.06f && zoom<22 && halos<plumes.InstanceCount)
                {
                    float flash=.18f*(1-Mathf.SmoothStep(.017f,.06f,age))*(1-Mathf.SmoothStep(15,22,zoom));
                    plumes.SetInstanceTransform(halos,new Transform3D(Basis.FromScale(Vector3.One*flash),from));
                    plumes.SetInstanceCustomData(halos++,new Color(0,0,-1,0));
                }
            }
            float width=Mathf.Clamp(zoom*.00145f,.008f,.041f)*(mg ? 1.35f : 1);
            float length=Mathf.Min(.115f,from.DistanceTo(target)*.043f)*Mathf.SmoothStep(0,.35f,t);
            var up=Mathf.Abs(direction.Y)>.99f ? Vector3.Right : Vector3.Up;
            var basis=Basis.LookingAt(direction,up).ScaledLocal(new Vector3(width,width,.003f+length));
            rounds.SetInstanceTransform(count++,new Transform3D(basis,from.Lerp(target,t)));
        }
    }

    private void UpdateBlasts(BattleView view, bool running, bool changed, float delta, float zoom)
    {
        if (changed)
            betweenTicks=0;
        else if (running)
            betweenTicks=Math.Min(.25f,betweenTicks+delta);
        lightEffects=landscape.Reduced || view.Explosions.Count>12;
        Span<int> used=stackalloc int[(int)GroundKind.Water+1];
        used.Clear();
        int clouds=UpdateShots(view,zoom), stones=0, chips=0, countBursts=0;
        float brightness=0;
        foreach (var toss in view.Throws)
        {
            if (stones>=clods.InstanceCount)
                break;
            float u = Mathf.Clamp(1+(view.Tick-toss.Impact.Born+betweenTicks*Battle.TicksPerSecond)/Toss.FlightTicks,0,1);
            var position = Point(view,toss.From).Lerp(Point(view,toss.Impact.At),u)
                + Vector3.Up*((1-u)*.39f + 3.2f*u*(1-u));
            var spin = Basis.FromEuler(new Vector3(0,4*u,9*u)).ScaledLocal(new Vector3(.10f,.15f,.10f));
            clods.SetInstanceTransform(stones,new Transform3D(spin,position));
            clods.SetInstanceColor(stones++,new Color("63593b"));
        }
        for (int n=view.Explosions.Count-1;n>=0;n--)
        {
            var blast = view.Explosions[n];
            float t=blast.Age(view.Tick)+betweenTicks;
            float size=BurstSize(blast);
            float age=t/MathF.Sqrt(size);
            var at=Point(view,blast.At);
            float strength=blast.Opacity(t);
            // Let the lighter fringe disperse first. Centre, drift, radius
            // and lifetime continue to follow the smoke used for sight.
            float fringe=Mathf.SmoothStep(.35f,1,t/blast.Duration);
            float radius=blast.Radius(t);
            var drift=new Vector3(blast.X(t)-blast.At.X,0,blast.Y(t)-blast.At.Y);
            float phase=blast.Id*1.728f;

            var ground=age<1.6f ? GroundEffects.At(view,blast.At) : GroundKind.Earth;
            var dust=GroundEffects.Dust(ground);
            // Reserve one low puff for every remaining sight obstacle before
            // allocating flashes or decorative billows, including at age zero.
            Puff(at+drift+Vector3.Up*.16f,radius*2.18f,radius*1.42f,strength*.54f,0,47,centre:true);
            if (age<1.6f)
            {
                ShowBurst(countBursts++,blast,at,size,phase,age,zoom,dust);
                float flash = Math.Max(0,1-age/.29f);
                if (flash>brightness)
                {
                    brightness=flash;
                    burstLight.Position=at+Vector3.Up*(.42f*size);
                    burstLight.OmniRange=2.7f*size;
                }
                if (flash>0)
                    Puff(at+Vector3.Up*(size*.31f),size*1.74f,size*1.42f,flash*.68f,1,77);

                // Ballistic paths share a launch point. The floor is sampled
                // at the landing cell, so fragments can fall into trenches.
                float small = 1-Mathf.SmoothStep(14,22,zoom);
                bool timber=blast.Kind.Artillery() && (view.Board.Trenches.Contains(blast.At) ||
                    view.Houses.ContainsKey(blast.At) || view.WreckAt(blast.At)!=null ||
                    view.Own.Any(HitTimber) || view.Contacts.Any(HitTimber));
                bool HitTimber(Piece p) => p.Kind is Kind.HQ or Kind.Barracks or Kind.Factory or Kind.Airfield or Kind.Nest
                    && p.Occupies(blast.At);
                int count=age<.035f ? 0 : small==0 ? 18 : (int)(38*size);
                if (lightEffects) count/=3;
                fragments.TryGetValue(ground,out var pieces);
                for (int i=0;i<count && stones<clods.InstanceCount;i++)
                {
                    float seed=phase+31.115f*i;
                    bool wood=timber && i%4==0 && chips<splinters.InstanceCount;
                    float lift=2.2f+1.6f*(1+MathF.Sin(seed))+(wood ? .72f : 0);
                    float speed=.92f+.81f*MathF.Cos(seed*2.42f);
                    if (ground==GroundKind.Brick) { lift*=.69f; speed*=.71f; }
                    if (ground==GroundKind.Snow) { lift*=1.13f; speed*=1.28f; }
                    if (ground==GroundKind.Mud) speed*=.64f;
                    var dir=Vector3.Right.Rotated(Vector3.Up,phase+i*2.4f+.32f*MathF.Cos(seed));
                    var p=at+dir*(age*speed*size);
                    p.Y+=size*(.084f+age*(lift-4.18f*age));
                    var cell=new Cell(Mathf.RoundToInt(p.X),Mathf.RoundToInt(p.Z));
                    if (!view.Board.Contains(cell) || p.Y<view.Ground(cell))
                        continue;
                    if (wood)
                    {
                        float scale=(.65f+.23f*MathF.Sin(seed))*size*(i>=18 ? small : 1);
                        var spin=Basis.FromEuler(new Vector3(seed+age*13,age*4,age*9));
                        splinters.SetInstanceTransform(chips++,new Transform3D(spin.Scaled(Vector3.One*scale),p));
                        continue;
                    }
                    float s=(.043f+.025f*MathF.Sin(seed*1.7f))*size;
                    if (i>=18) s*=small;
                    var spinAxis=Basis.FromEuler(new Vector3(t*7,seed,t*11));
                    if (pieces!=null && i%3==1 && used[(int)ground]<pieces.InstanceCount)
                    {
                        float scale=ground==GroundKind.Brick ? s*13 : s*1.9f;
                        pieces.SetInstanceTransform(used[(int)ground]++,new(spinAxis.ScaledLocal(Vector3.One*scale),p));
                        continue;
                    }
                    var basis=spinAxis.ScaledLocal(new Vector3(s,s*1.64f,s*.78f));
                    clods.SetInstanceTransform(stones,new Transform3D(basis,p));
                    clods.SetInstanceColor(stones++,i%3==0 ? dust : dust.Darkened(.35f));
                }
            }

            // The broadening low cloud follows the same drift, footprint
            // and lifetime that the visibility rule samples in Core.
            float rise=1-MathF.Exp(-3.1f*t);
            // The broad centre persists even when the fringe is reduced.
            float medium = Mathf.SmoothStep(6,10,zoom);
            float far = Mathf.SmoothStep(14,20,zoom);
            for (int i=0;i<(lightEffects ? 4 : 10);i++)
            {
                float detail = i<6 ? 1 : i<8 ? 1-far : 1-medium;
                if (detail==0) break;
                float a=phase+i*2.4f+.058f*t;
                float scale=.66f+.18f*MathF.Sin(i+phase);
                var p=at+drift+new Vector3(MathF.Cos(a),0,MathF.Sin(a))*(radius*rise*scale*.86f);
                p.Y+=.12f+rise*(.21f+.22f*MathF.Cos(a*.87f))+.016f*t;
                float w=radius*(.37f+1.31f*rise);
                float opacity=rise*strength*detail*(.29f+.10f*medium+.08f*far);
                Puff(p,w,w*.81f,opacity*(1-fringe*scale),0,i+61);
            }

            void Puff(Vector3 center,float w,float h,float opacity,float heat,int salt,bool centre=false)
            {
                if (clouds>=plumes.InstanceCount-n || opacity<=0 || !centre && opacity<.012f)
                    return;
                plumes.SetInstanceTransform(clouds,new Transform3D(Basis.FromScale(new Vector3(w,h,1)),center));
                float seed=Mathf.PosMod(phase+.1487f*salt,1);
                // The low bit carries heat. Negative values remain reserved for glints.
                plumes.SetInstanceCustomData(clouds++,new Color(seed,opacity,2*(int)ground+heat,t));
            }
        }
        for (int i=countBursts;i<shownBursts;i++)
            bursts[i].Hide();
        shownBursts=countBursts;
        burstLight.Visible=brightness>0;
        burstLight.LightEnergy=brightness*5;
        plumes.VisibleInstanceCount=clouds;
        clods.VisibleInstanceCount=stones;
        splinters.VisibleInstanceCount=chips;
        foreach (var (kind,batch) in fragments) batch.VisibleInstanceCount=used[(int)kind];
    }
}
