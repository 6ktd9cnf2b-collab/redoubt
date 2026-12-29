using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using Side = Redoubt.Side;

internal sealed partial class Troops
{
    private const float FigureScale = .74f;
    internal const float Centimetre = FigureScale * FigureMesh.Scale;
    // Stagger the rear pair along the direction of travel. These offsets
    // sum to zero, leaving the squad centre and selection point in place.
    private static readonly Vector3[] FieldOffsets =
        [new(-.032f,0,-.164f), new(.167f,0,-.022f), new(-.135f,0,.186f)];
    private static readonly StringName Portrait = "portrait", Pose = "posture", Motion = "motion", Ankle = "ankle";

    private static readonly StringName Swivel = "swivel", Drift = "drift", Collapse = "collapse";

    private struct Leg
    {
        public readonly MeshInstance3D Hip, Knee;
        public Vector3 Rotation;
        public float Flex, Foot;

        public Leg(MeshInstance3D body, int side)
        {
            Hip = new() { Position = new Vector3(9.14f * side, FigureMesh.Hip, 0) * FigureMesh.Scale };
            Knee = new() { Position = Vector3.Down * ((FigureMesh.Hip - FigureMesh.Knee) * FigureMesh.Scale) };
            body.AddChild(Hip);
            Hip.AddChild(Knee);
        }
    }

    // Both field and window animation own the same nodes. Keep the last
    // values sent to Godot with those nodes and compare without a tolerance.
    private struct SoldierPose(MeshInstance3D body)
    {
        private Leg left = new(body, -1), right = new(body, 1);
        private Vector3 rotation;
        private Vector4 posture, motion, gesture;
        public Vector3 Position { get; private set; }
        public Vector3 Slot { get; private set; }
        public float Scale { get; private set; }
        private bool valid;
        private (float Walk, float Swing, float Bend, float Prone, float Bob, float Stagger, bool Snow, Vector2 Ground) legs;

        public void Invalidate() => valid = false;

        public void SetMeshes(Mesh thigh, Mesh shin)
        {
            left.Hip.Mesh = right.Hip.Mesh = thigh;
            left.Knee.Mesh = right.Knee.Mesh = shin;
            Invalidate();
        }

        public void Form(Vector3 position, float scale)
        {
            // The first terrain sample needs the new global position.
            body.Position = Position = Slot = position;
            Scale = scale;
            Invalidate();
        }

        public void PoseLegs(float walk, float swing, float bend, float prone, float bob, float stagger=0,
            bool snow=false,Vector2 ground=default)
        {
            // Breathing and looking around do not move the legs.
            var next = (walk, walk==0 ? 0 : swing, bend, prone, bob, stagger, snow, ground);
            if (valid && legs==next) return;
            legs = next;
            PoseLeg(ref left, !valid, -1, walk, swing + Mathf.Pi, bend, prone, bob-ground.X, stagger, snow);
            PoseLeg(ref right, !valid, 1, walk, swing, bend, prone, bob-ground.Y, stagger, snow);
        }

        public void Apply(Vector3 position, Vector3 turn, float scale, float gaze, float lean,
            Vector4 movement,Vector4 hands=default)
        {
            var pose = new Vector4(left.Rotation.X, right.Rotation.X, gaze, lean);
            if (!valid || Position != position) body.Position = position;
            if (!valid || Scale != scale) body.Scale = Vector3.One * scale;
            if (!valid || rotation != turn) body.Rotation = turn;
            if (!valid || posture != pose) body.SetInstanceShaderParameter(Pose, pose);
            if (!valid || motion != movement) body.SetInstanceShaderParameter(Motion, movement);
            if (!valid || gesture != hands) body.SetInstanceShaderParameter(Gesture, hands);
            gesture = hands;
            Position = position;
            Scale = scale;
            rotation = turn;
            posture = pose;
            motion = movement;
            valid = true;
        }
    }

    private sealed class Model
    {
        public readonly Node3D Root = new();
        public readonly List<MeshInstance3D> Bodies = [];
        public SoldierPose[] Soldiers = [];
        private Vector3 troopScale;
        public FigureMesh.Quality? Level;
        public Kind Kind;
        public Cell Cell;
        public Vector3 From, Sway;
        public int Links, SampleTick = -1;
        public Condition Condition;
        public Flight? OldPose, Pose;
        public float Blend, Propeller, Pass;
        public float Turn, Fall;
        public bool Balloon, Inside, Bayonet, Packed, Carrier;
        public Cell? WindowTarget;
        public MeshInstance3D? Light;
        public MeshInstance3D? Ring;
        public Vector4 RingStyle;
        public Vector3 Envelope => Root.Transform * (Vector3.Up * Models.Altitude + Sway);
        public float Travel, Duration;
        public bool Jump, Climb, Scramble, Descend;
        public float Step, Walk, Sprint, Kneel, Prone, Raise, Yaw, Pulse, Frontage;
        public int Attack = -100, BurstCount;
        public SquadAction Action;
        public Vector4 CrewPose;

        public void ScaleTroop(Vector3 scale)
        {
            if (troopScale != scale)
                Root.Scale = troopScale = scale;
        }
    }

    private readonly Dictionary<int, Model> figures = [];
    private readonly Dictionary<int, Vector3> sidesteps = [];
    private readonly List<Model> falling = [];
    private readonly Models meshes = new();
    private readonly FigureMesh soldiers = new();
    private readonly Landscape landscape;
    private readonly Camera3D camera;
    private readonly Node3D holder = new();
    private readonly List<MeshInstance3D> previews = [];
    private readonly StandardMaterial3D valid = PreviewColor(new("77e8bd98"));
    private readonly StandardMaterial3D invalid = PreviewColor(new("ff684eaa"));
    private readonly List<(MeshInstance3D Puff, float Age, float Size, float Drift)> smoke = [];
    private readonly QuadMesh dust = new() { Size = new(1.69f, 1.69f) };
    private BattleView? lastView;
    private double phase;
    internal bool MarkersMoving { get; private set; }
    internal bool VisibleMotion { get; private set; }
    internal bool EffectsMoving => falling.Count > 0 || gunWrecks.Count > 0 || debris.Count > 0 || collapses.Count > 0 || smoke.Count > 0;

    public Troops(Node3D parent, Landscape landscape, Camera3D camera)
    {
        this.landscape = landscape;
        this.camera = camera;
        dust.Material = landscape.GrainMaterial("res://Dust.gdshader");
        landscape.BindHeights(ringMaterial);
        ringMesh.Material = ringMaterial;
        landscape.BindHeights(unitRingMaterial);
        unitRingMesh.Material = unitRingMaterial;
        parent.AddChild(holder);
        PrepareBlasts();
    }

    private static StandardMaterial3D PreviewColor(Color color) => new()
    {
        AlbedoColor = color, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
    };

    private static Vector3 Point(BattleView view, Cell cell) => new(cell.X, view.Ground(cell) + (view.Map.Board.Trenches.Contains(cell) ? .034f : .002f), cell.Y);

    public void Preview(BattleView view, Kind? kind, Cell cell, Cell? start = null)
    {
        foreach (var old in previews) old.Hide();
        if (kind is not Kind type || !view.Board.Contains(cell)) return;
        var path = Battle.ConstructionPath(type.Barrier() ? start ?? cell : cell,cell);
        for (int i=0;i<path.Length;i++)
        {
            if (i==previews.Count)
            {
                var node = new MeshInstance3D { CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
                holder.AddChild(node);
                previews.Add(node);
            }
            var ghost = previews[i];
            var site = path[i];
            ghost.Position = type==Kind.Factory ? Foundation(view,Footprint.Site(type,site)) :
                Point(view,site)+Vector3.Up*.03f;
            int links = 0;
            if (type.Barrier())
            {
                links = view.Links(view.Side,type,site);
                if (i>0) links |= BattleView.Link(site,path[i-1]);
                if (i+1<path.Length) links |= BattleView.Link(site,path[i+1]);
            }
            ghost.Mesh = meshes.Get(type,view.Side,FigureMesh.Quality.Distant,links,winter:view.Map.IsWinter,nimy:view.Map.IsNimy);
            var error = type.Barrier() ? Battle.SectionError(view,type,site) : Battle.PlacementError(view,type,site);
            ghost.MaterialOverride = error==null ? valid : invalid;
            ghost.Rotation = new(0,type is Kind.Nest or Kind.Balloon ? InitialYaw(type,view.Side,view.Map) : 0,0);
            ghost.Show();
        }
    }

    private static Vector3 Foundation(BattleView view, Footprint area) =>
        new(area.CenterX, view.Map.Grade(area.CenterX, area.CenterY)+.002f, area.CenterY);

    public Vector3 Position(Piece piece, BattleView view) => figures.TryGetValue(piece.Id, out var model)
        ? model.Balloon ? model.Envelope : piece.Kind == Kind.Biplane ? model.Bodies[0].GlobalPosition :
            model.Root.Position : piece.Opposite!=null ? Foundation(view,piece.Area) : Point(view, piece.Cell);

    internal Vector3 AirPosition(BattleView view, Cell cell, Kind kind)
    {
        foreach (var piece in view.Own)
            if (piece.Cell == cell && piece.Kind == kind)
                return Position(piece, view);
        foreach (var piece in view.Contacts)
            if (piece.Cell == cell && piece.Kind == kind)
                return Position(piece, view);
        if (kind == Kind.Balloon)
            foreach (var lost in falling)
                if (lost.Cell == cell)
                    return lost.Envelope;
        return Point(view, cell) + Vector3.Up * (kind == Kind.Balloon ? Models.Altitude : 2.45f);
    }

    internal MeshInstance3D InspectionModel(int id) => figures[id].Bodies[0];

    public void Reset()
    {
        foreach (var figure in figures.Values)
            figure.Root.QueueFree();
        ClearRemnants();
        foreach (var puff in smoke) Recycle(puff.Puff,spareSmoke);
        foreach (var loss in falling)
            loss.Root.QueueFree();
        foreach (var structure in structures.Values)
            structure.Node.QueueFree();
        structures.Clear();
        foreach (var fort in forts.Values) fort.QueueFree();
        forts.Clear();
        foreach (var node in additions.Values) node.QueueFree();
        additions.Clear();
        foreach (var part in debris) Recycle(part.Node,spareDebris);
        debris.Clear();
        foreach (var (shell,_,_) in collapses) shell.QueueFree();
        collapses.Clear();
        foreach (var wreck in gunWrecks) Recycle(wreck.Node,spareGuns);
        gunWrecks.Clear();
        fires.VisibleInstanceCount=0;
        hearths.Clear();
        burstsInProgress.Clear();
        rounds.VisibleInstanceCount=splinters.VisibleInstanceCount=0;
        lastView = null;
        falling.Clear();
        smoke.Clear();
        figures.Clear();
        MarkersMoving = VisibleMotion = false;
        phase = 0;
        foreach (var ghost in previews) ghost.Hide();
    }

    private static float InitialYaw(Kind kind, Side side, Scenario map)
    {
        if (kind.Barrier() || kind is Kind.HQ or Kind.Airfield or Kind.Barracks or Kind.Factory) return 0;
        // The two banks at Nimy are north and south of the canal.
        if (map.IsNimy) return side==Side.Blue ? 0 : Mathf.Pi;
        return kind==Kind.Balloon || side==Side.Blue ? -1.571f : 1.571f;
    }

    private Model Create(Piece p, Vector3 position, Scenario map)
    {
        var model = new Model { Kind=p.Kind, Cell = p.Cell, Balloon = p.Kind == Kind.Balloon };
        holder.AddChild(model.Root);
        model.Root.Position = position;
        model.Root.Rotation = new(0,InitialYaw(p.Kind,p.Side,map),0);
        model.Yaw = model.Root.Rotation.Y;
        int count = p.Kind switch { Kind.Infantry => 3, Kind.Sniper or Kind.Flame or Kind.Pioneer => 2, _ => 1 };
        if (p.Kind.GroundTroop()) model.Soldiers = new SoldierPose[count];
        for (int i = 0; i < count; i++)
        {
            var body = new MeshInstance3D();
            model.Root.AddChild(body);
            model.Bodies.Add(body);
            if (p.Kind.Outpost()) body.ExtraCullMargin = .35f;
            if (model.Balloon)
                body.ExtraCullMargin = 1.5f;
            if (!p.Kind.GroundTroop())
                continue;
            // Allow for the torso extending past its standing bounds when prone.
            body.ExtraCullMargin = .61f;
            model.Soldiers[i] = new SoldierPose(body);
            Formation(model,p,i,count);
        }
        return model;
    }

    // Warm both uniforms, including the first encounter and the bayonet
    // pose, without advancing the battle or creating an unseen opponent.
    internal void PrepareModels(BattleView view)
    {
        bool winter=view.Map.IsWinter;
        var kinds=view.Own.Select(p=>p.Kind).Where(k=>k.GroundTroop()).Append(Kind.Infantry).Distinct().ToArray();
        foreach (var level in Enum.GetValues<FigureMesh.Quality>())
        foreach (var side in Enum.GetValues<Side>())
        {
            bool french=view.Map.IsVerdun && side==Side.Blue;
            foreach (var kind in kinds)
                soldiers.Get(kind,side,level,winter:winter,french:french,nimy:view.Map.IsNimy);
            soldiers.Get(Kind.Infantry,side,level,bayonet:true,winter:winter,french:french,nimy:view.Map.IsNimy);
            soldiers.Get(Kind.Infantry,side,level,FigureMesh.Part.Thigh,winter:winter,french:french);
            soldiers.Get(Kind.Infantry,side,level,FigureMesh.Part.Shin,winter:winter,french:french);
            meshes.Get(view.Map.IsNimy ? Kind.Nest : winter ? Kind.Light : Kind.Field,side,level,
                winter:winter,french:french,nimy:view.Map.IsNimy);
        }
    }

    public void Update(BattleView view, bool running, float delta, float zoom, double skippedTime = 0)
    {
        // Ambient movement runs continuously. A new action must not start
        // a quarter second into its animation because the previous tick was idle.
        if (running)
            phase += delta + skippedTime;
        if (MarkersMoving || VisibleMotion || EffectsMoving)
            delta += (float)skippedTime;
        MarkersMoving = VisibleMotion = false;
        var detail = FigureMesh.Detail(zoom);
        bool winter = view.Map.IsWinter;
        bool changed = view.Tick != lastView?.Tick;
        UpdateBlasts(view, running, changed, delta, zoom);
        bool observed=!ReferenceEquals(lastView,view);
        if (observed)
        {
            var visible=view.Own.Concat(view.Contacts);
            var shown = visible.Select(p => p.Id).ToHashSet();
            // Keep the guard at the centre. Split the passing squads across
            // the field so their figures and selection rings remain distinct.
            sidesteps.Clear();
            var squads=visible.Where(p=>p.Kind.GroundTroop() && !p.Underground(view.Tick));
            foreach (var group in squads.GroupBy(p=>p.Cell).Where(g=>g.Count()>1))
            {
                int index=0;
                foreach (var p in group.OrderBy(p=>p.MoveAt>view.Tick).ThenBy(p=>p.Id).Skip(1))
                {
                    float angle=Mathf.Tau*index++/(group.Count()-1);
                    sidesteps[p.Id]=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.28f;
                }
            }
            foreach (var id in figures.Keys.Where(id => !shown.Contains(id)).ToArray())
            {
                var lost = figures[id];
                lost.Ring?.Hide();
                if (lost.Kind is Kind.HQ or Kind.Barracks or Kind.Factory or Kind.Airfield &&
                    view.Impacts.Any(hit=>hit.Destroyed && hit.At==lost.Cell && hit.Kind==lost.Kind))
                    CollapseBuilding(lost.Bodies[0],true);
                if (lost.Balloon && view.Impacts.Any(hit => hit.Destroyed && hit.Kind == Kind.Balloon && hit.At == lost.Cell))
                {
                    Emit(lost.Envelope, .74f);
                    falling.Add(lost);
                }
                else
                {
                    lost.Root.Hide();
                    lost.Root.QueueFree();
                }
                figures.Remove(id);
            }
        }
        if (changed)
        {
            if (Remnants>0)
            {
                foreach (var blast in view.Explosions)
                    if (blast.Born==view.Tick) ClearSite(blast.At);
                foreach (var unit in view.Own.Concat(view.Contacts))
                    if (!unit.Kind.Mobile()) ClearSite(unit.Cell);
            }
            foreach (var hit in view.Impacts)
            {
                LeaveKit(view,hit);
                if (hit.Destroyed && hit.Kind.Artillery() && hit.Loss is Side owner)
                    ShatterGun(view,hit,owner,detail);
                if (hit.Destroyed && hit.Kind is Kind.HQ or Kind.Airfield or Kind.Barracks or Kind.Factory)
                    BreakApart(hit.Kind==Kind.HQ && hit.Loss is Side lostSide ?
                        Foundation(view,view.Map.Headquarters(lostSide)) : hit.Kind==Kind.Factory ?
                        Foundation(view,Footprint.Site(hit.Kind,hit.At)) : Point(view,hit.At),Condition.Ruin,true,detail);
                if (hit.Destroyed ? hit.Loss != null && hit.Kind is not (Kind.Balloon or Kind.Flame) : hit.Kind == Kind.Flame)
                    Emit(Point(view, hit.At), hit.Destroyed ? .59f : .29f);
                if (hit.Kind.Artillery() || hit.Kind == Kind.Biplane || hit.From == hit.At)
                    continue;
                var actor = view.Own.Concat(view.Contacts).FirstOrDefault(p => p.Cell == hit.From && p.Kind == hit.Kind);
                if (actor != null && figures.TryGetValue(actor.Id, out var model))
                {
                    float yaw = Mathf.Atan2(hit.From.X - hit.At.X, hit.From.Y - hit.At.Y);
                    model.Yaw = yaw;
                    if (!actor.Kind.GroundTroop() && !actor.Kind.Outpost())
                        model.Root.Rotation = new(0, yaw, 0);
                }
            }
        }
        if (running || view.Finished)
        {
            AnimateFalling(delta);
            FadeGuns(delta);
            AnimateSmoke(delta);
            Settle(delta);
        }
        carriages?.Detail(detail);
        packs?.Detail(detail);
        UpdateFires(view,zoom);
        UpdateRoofSmoke(view,detail);
        UpdateBuildings(view,FigureMesh.LandmarkDetail(zoom));
        if (view.Map.IsVerdun) UpdateForts(view,detail);
        if (TraceAnimation) AnimationTicks=0;
        foreach (var piece in view.Own)
            Animate(piece);
        foreach (var piece in view.Contacts)
            Animate(piece);
        UpdateRounds(view,lastView,zoom);
        lastView=view;

        void Animate(Piece p)
        {
            if (!TraceAnimation || !p.Kind.GroundTroop() && !p.Kind.Outpost())
            {
                Place(p);
                return;
            }
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            Place(p);
            AnimationTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
        }

        void Place(Piece p)
        {
            bool plane = p.Kind == Kind.Biplane;
            bool ready = p.Ready(view.Tick);
            var position = p.Opposite!=null ? Foundation(view,p.Area) : Point(view,p.Cell);
            float clock = (float)phase + p.Id;
            if (!figures.TryGetValue(p.Id, out var model))
                figures[p.Id] = model = Create(p, position, view.Map);
            int links = p.Kind.Barrier() && ready && (changed || model.Level == null)
                ? view.Links(p.Side, p.Kind, p.Cell) : model.Links;
            var state = p.Kind.Mobile() ? Condition.Intact : Buildings.State(p.Health, p.Stats.Health);
            bool bayonet = view.BayonetActive(p);
            var level=detail;
            if (p.Kind.GroundTroop())
            {
                if (FixedFigures) level=FigureMesh.Quality.Standard;
                else if (view.Map.IsVerdun) level=FigureMesh.Detail(FigureMesh.GroupSpan(zoom,p.Id%FigureMesh.ZoomGroups));
            }
            if (model.Level != level || links != model.Links || model.Condition != state || model.Bayonet != bayonet ||
                model.Packed != p.Packed || model.Carrier != p.Carrier)
            {
                // A new contact and a change of equipment also assign meshes.
                // Count only existing squads crossing a detail threshold.
                ulong begin=TraceChanges && p.Kind.GroundTroop() && model.Level!=null && model.Level!=level
                    ? FrontClock.Now : 0;
                if (state > model.Condition && model.Level != null)
                {
                    Emit(position + Vector3.Up * .344f,.346f);
                    if (p.Kind is Kind.HQ or Kind.Airfield or Kind.Barracks or Kind.Factory)
                        BreakApart(position,state,true,detail);
                }
                model.Condition = state;
                model.Bayonet = bayonet;
                model.Packed = p.Packed;
                model.Carrier = p.Carrier;
                model.Links = links;
                for (int i = 0; i < model.Bodies.Count; i++)
                {
                    var body = model.Bodies[i];
                    if (p.Kind.GroundTroop())
                    {
                        body.Mesh = soldiers.Get(p.Kind, p.Side, level, bayonet:bayonet,
                            winter:winter, carrier:p.Carrier, french:view.Map.IsVerdun && p.Side==Side.Blue,nimy:view.Map.IsNimy);
                        body.SetInstanceShaderParameter(Portrait, (float)((i + p.Id) % 3));
                        model.Soldiers[i].SetMeshes(
                            soldiers.Get(p.Kind, p.Side, level, FigureMesh.Part.Thigh, winter:winter,french:view.Map.IsVerdun && p.Side==Side.Blue),
                            soldiers.Get(p.Kind, p.Side, level, FigureMesh.Part.Shin, winter:winter,french:view.Map.IsVerdun && p.Side==Side.Blue));
                    }
                    else
                    {
                        body.Mesh = meshes.Get(p.Kind, p.Side, detail, links,
                            p.Kind is Kind.HQ or Kind.Airfield or Kind.Barracks or Kind.Factory ? state : Condition.Intact,
                            winter:winter, packed:p.Packed, french:view.Map.IsVerdun && p.Side==Side.Blue,nimy:view.Map.IsNimy);
                        if (p.Kind.Outpost()) model.CrewPose=new(float.NaN,0,0,0);
                        if (p.Kind.Outpost() || p.Kind is Kind.HQ or Kind.Airfield or Kind.Barracks or Kind.Factory)
                            body.SetInstanceShaderParameter("ensign",(int)view.Map.Ensign(p.Side));
                        if (!plane)
                            body.SetInstanceShaderParameter(Damage, (float)state * .25f);
                    }
                }
                model.Level = level;
                if (begin!=0)
                {
                    ChangeCpu+=FrontClock.Now-begin;
                    ChangedSquads++;
                }
            }
            var root = model.Root;
            if (p.Kind.GroundTroop())
            {
                bool visible = root.Visible;
                if (p.Underground(view.Tick))
                {
                    if (visible) root.Hide();
                    model.Action=default;
                    // Shelling can hide the route while the squad is still below.
                    root.Position = p.Shelter is { } shelter ? Point(view,shelter.Door) : position;
                    return;
                }
                position+=sidesteps.GetValueOrDefault(p.Id);
                if (!visible)
                {
                    root.Show();
                    foreach (ref var soldier in model.Soldiers.AsSpan()) soldier.Invalidate();
                    root.Position = position-Vector3.Up*.29f;
                    model.Travel = model.Duration;
                }
                if (p.Shelter is { } visit)
                {
                    MarkersMoving = true;
                    var path = visit.Trail;
                    float walk = Mathf.Clamp(path.Length+view.Tick-visit.InsideAt+
                        betweenTicks*Battle.TicksPerSecond,0,path.Length);
                    int i = Math.Min((int)walk,path.Length-1);
                    var next = Point(view,path[Math.Min(i+1,path.Length-1)]);
                    if (i==path.Length-1)
                        next -= Vector3.Up*.36f;
                    position = Point(view,path[i]).Lerp(next,walk-i);
                    root.Position = position;
                }
            }
            if (plane && p.Flight is Flight flight)
            {
                root.Visible = ready;
                if (ready)
                {
                    AnimateFlight(model, flight, view, running, delta);
                    if (flight.Phase != FlightPhase.Parked || model.Blend < 1 && model.OldPose != flight)
                    {
                        MarkersMoving = true;
                        if (!VisibleMotion) VisibleMotion = camera.IsPositionInFrustum(root.Position);
                    }
                }
                return;
            }
            if (p.Kind is Kind.HQ or Kind.Airfield or Kind.Barracks or Kind.Factory)
                model.Bodies[0].SetInstanceShaderParameter(Drift,
                    new Vector3(clock*2.7f, clock*3.1f, .036f*Mathf.Sin(2.6f*clock)));
            if (model.Inside && !p.Garrisoned)
            {
                model.Inside = false;
                model.WindowTarget = null;
                model.Light?.Hide();
                for (int i = 0; i < model.Bodies.Count; i++)
                    Formation(model,p,i,model.Bodies.Count);
            }
            var previous = root.Position;
            bool rolling = p.RollFrom!=null;
            if (p.RollFrom is Cell factory)
            {
                float t = Mathf.Clamp((view.Tick-p.ReadyAt+betweenTicks*Battle.TicksPerSecond)/Battle.RollTicks,0,1);
                var gate = Foundation(view,Footprint.Site(Kind.Factory,factory));
                var current = gate.Lerp(position,t);
                // Leave the central doorway straight before turning onto one of the two exit cells.
                current.X = Mathf.Lerp(gate.X,position.X,Mathf.SmoothStep(.4f,1,t));
                current.Y += .045f*(1-Mathf.SmoothStep(.55f,.83f,t));
                root.Position = position = current;
                model.Yaw = Mathf.Pi + (p.Cell.X-gate.X)*Mathf.Sin(Mathf.Pi*Mathf.SmoothStep(.4f,1,t));
                model.Turn = model.Yaw-root.Rotation.Y;
                MarkersMoving = true;
            }
            var offset = position - previous;
            bool walking = offset.Length() > .015f;
            if (!VisibleMotion && (walking || rolling || p.Shelter != null))
                VisibleMotion = camera.IsPositionInFrustum(previous);
            MarkersMoving |= walking || model.Balloon;
            if ((p.Kind.GroundTroop() || p.Kind.Artillery()) && p.Cell != model.Cell)
            {
                var trenches = view.Map.Board.Trenches;
                model.Jump = !trenches.Contains(model.Cell) && trenches.Contains(p.Cell) && !view.Breaches.Contains(p.Cell);
                model.Climb = trenches.Contains(model.Cell) && !trenches.Contains(p.Cell) && !view.Breaches.Contains(model.Cell);
                model.Scramble = view.Crater(model.Cell);
                model.Descend = view.Crater(p.Cell);
                // The infantry clock already includes the extra time for
                // loads and exhaustion. Reassembly is separate from travel.
                int ticks = view.TravelTicks(model.Cell, p.Cell) * (p.Kind.Artillery() ? 2 : 1);
                if (winter && p.Kind.GroundTroop()) ticks = Math.Max(ticks,p.MoveAt-view.Tick);
                model.Duration = ticks * (float)Session.StepSeconds;
                model.From = root.Position;
                model.Cell = p.Cell;
                model.Travel = 0;
            }
            if (walking && running)
            {
                if (model.Travel < model.Duration)
                {
                    model.Travel += delta;
                    float t = Math.Min(1, model.Travel / model.Duration);
                    var current = model.From.Lerp(position, t);
                    if (model.Scramble || model.Descend ||
                        !model.Jump && !model.Climb && !view.Map.Board.Trenches.Contains(p.Cell))
                        current.Y = landscape.FloorAt(current) + .003f;
                    if (model.Jump)
                        current.Y += .31f * Mathf.Sin(Mathf.Pi * t);
                    if (model.Climb)
                        current.Y = Mathf.Lerp(model.From.Y, position.Y + .09f, Mathf.SmoothStep(.06f, .52f, t))
                            - .09f * Mathf.SmoothStep(.52f, .85f, t);
                    if (model.Jump || model.Climb)
                        current.Y=Mathf.Max(current.Y,landscape.FloorAt(current));
                    root.Position = current;
                }
                else
                    root.Position = root.Position.MoveToward(position, delta * 1.45f);
                if (Mathf.Abs(offset.X) + Mathf.Abs(offset.Z) > .02f)
                {
                    if (view.Tick - p.LastAttack > 2)
                        model.Yaw = Mathf.Atan2(-offset.X, -offset.Z);
                }
            }
            if (p.Garrisoned)
            {
                if (changed)
                    foreach (var hit in view.Impacts)
                        if (!hit.Destroyed && hit.From == p.Cell && hit.Kind == p.Kind && hit.At != hit.From)
                        {
                            model.WindowTarget = hit.At;
                            Emit(WindowPoint(view,p.Cell,hit.At),.094f);
                        }
                if (model.Inside || root.Position.DistanceTo(position) < .42f || p.Firing(view.Tick))
                {
                    AtWindows(model,p,view,running ? delta : 0,clock);
                    model.Action=default;
                    return;
                }
            }
            float progress = ready ? 1 : 1f - (p.ReadyAt - view.Tick) / (float)p.Stats.BuildTicks;
            var scale = new Vector3(1, .16f + .84f * progress, 1);
            if (p.Kind.GroundTroop()) model.ScaleTroop(scale * FigureScale);
            else root.Scale = scale;
            if (p.Kind.Barrier())
            {
                var map = view.Map;
                var at = p.Cell;
                float dx = map.Grade(at.X+.5f,at.Y)-map.Grade(at.X-.5f,at.Y);
                float dz = map.Grade(at.X,at.Y+.5f)-map.Grade(at.X,at.Y-.5f);
                root.Basis = new Basis(new(1,dx,0),new(0,.16f+.84f*progress,0),new(0,dz,1));
            }
            if (model.Balloon)
            {
                float ascent = Mathf.SmoothStep(.32f, 1, progress);
                root.Scale = Vector3.One * (.34f + .66f * Mathf.SmoothStep(0, .45f, progress));
                model.Sway = new Vector3(.122f * Mathf.Sin(clock * .72f),
                    -1.18f * (1 - ascent) + .061f * Mathf.Sin(clock * 1.04f), .077f * Mathf.Cos(clock * .57f));
                model.Bodies[0].SetInstanceShaderParameter(Drift, model.Sway);
            }
            if (p.Kind.Outpost())
                Operate(model,p,view.Tick,running,rolling || walking,previous.DistanceTo(root.Position),delta,detail,winter,view.Map.IsVerdun && p.Side==Side.Blue);
            if (!p.Kind.GroundTroop())
                return;

            bool fieldSquad = p.Kind == Kind.Infantry;
            bool moving = walking && (model.Travel < model.Duration ||
                fieldSquad && p.MoveAt>view.Tick && p.Target!=null);
            float dt = running ? delta : 0;
            bool working = p.Repairing != null || p.Assignment is BridgeWork { Started:not null };
            bool shooting = p.Firing(view.Tick) && !working;
            ref var action=ref model.Action;
            if (observed) action.Observe(view,p,changed);
            if (!moving && !shooting)
            {
                if (p.Assignment is BridgeWork { Started:not null } job)
                {
                    float centre=Nimy.Axis(job.Index)+(job.Index==0 ? 0 : .5f);
                    model.Yaw=Mathf.Atan2(p.Cell.X-centre,p.Cell.Y-Nimy.CanalY);
                }
                else if (action.Partner is Cell at && at!=p.Cell)
                    model.Yaw=Mathf.Atan2(p.Cell.X-at.X,p.Cell.Y-at.Y);
                else if (action.Cover && p.PlatoonNumber is int n)
                    foreach (var group in view.Platoons)
                        if (group.Number==n && group.Bound is { } bound)
                            model.Yaw=Mathf.Atan2(bound.Rear.X-bound.Front.X,bound.Rear.Y-bound.Front.Y);
            }
            if (running)
            {
                var previousRotation = root.Rotation;
                var rotation = new Vector3(0, Mathf.LerpAngle(previousRotation.Y, model.Yaw, 1 - Mathf.Exp(-14 * dt)), 0);
                if (previousRotation != rotation) root.Rotation = rotation;
                // A full cycle covers two steps of twice the 41 cm leg
                // reach. Infantry use a smaller scale than single figures.
                const float cadence = Mathf.Tau / (4 * 41 * Centimetre * .73f);
                model.Step += previous.DistanceTo(root.Position) * (fieldSquad ? cadence : 13.45f);
            }
            if (p.Repairing is int id && view.Own.FirstOrDefault(b => b.Id == id) is Piece site)
                model.Yaw = Mathf.Atan2(p.Cell.X - site.Cell.X, p.Cell.Y - site.Cell.Y);
            bool trench = view.Board.Trenches.Contains(p.Cell) && !view.Breaches.Contains(p.Cell);
            if (shooting && model.Attack != p.LastAttack)
            {
                model.Attack = p.LastAttack;
                model.Pulse = 1;
            }
            var stance = action.Blend(p,moving ? Posture.Stand : view.Stance(p),moving,shooting,dt);
            model.Walk = Mathf.MoveToward(model.Walk, moving ? 1 : 0, dt * 7);
            bool rush=moving && !trench && !model.Climb && !model.Jump && !p.Exhausted && !p.Carrier &&
                (p.AlertUntil>view.Tick || p.Assignment is TrenchOrder || p.Withdrawing ||
                 model.Duration<=.75f && !model.Scramble && !model.Descend);
            model.Sprint=Mathf.MoveToward(model.Sprint,rush ? 1 : 0,dt*6);
            bool diving=stance==Posture.Prone;
            model.Prone = Mathf.MoveToward(model.Prone, diving ? 1 : 0, dt * (diving ? 3.2f : 1.86f));
            float crossingTime=moving && (model.Jump || model.Climb) ? Math.Min(1,model.Travel/model.Duration) : 0;
            float land=model.Jump ? Mathf.SmoothStep(.53f,.95f,crossingTime) : 0;
            model.Kneel = Mathf.MoveToward(model.Kneel, stance == Posture.Kneel ? 1 : land*.72f, dt * 3.15f);
            model.Raise = Mathf.MoveToward(model.Raise, shooting ? 1 : 0, dt * (shooting ? 6 : 3));
            model.Pulse = Mathf.MoveToward(model.Pulse, 0, dt * 4.5f);
            if (!VisibleMotion && (model.Walk > 0 || model.Prone is > 0 and < 1 || model.Kneel is > 0 and < 1 ||
                model.Raise > 0 || working || action.Active))
                VisibleMotion = camera.IsPositionInFrustum(root.Position);
            bool crossing = moving && (model.Jump || model.Climb);
            float slope = moving && (model.Scramble || model.Climb) ?
                Mathf.Sin(Mathf.Pi * Math.Min(1,model.Travel / model.Duration)) : 0;
            bool deepSnow = winter && view.Map.Terrain(p.Cell)=='.';
            if (winter && moving)
                slope = Mathf.Clamp(2.2f * (position.Y-model.From.Y),-.38f,1);
            if (!winter && moving && !crossing)
                slope=Mathf.Clamp(slope+2.6f*(position.Y-model.From.Y),-.36f,1);
            float climb=model.Climb ? Mathf.Sin(Mathf.Pi*crossingTime) : 0;
            var formation = root.GlobalTransform;
            if (fieldSquad)
            {
                // Close ranks on entering cover, independently of camera
                // zoom and selection. Always sample under the new feet.
                float space = trench || view.Crater(p.Cell) || p.Shelter != null || crossing ? 0 : 1;
                model.Frontage = moving ? Mathf.MoveToward(model.Frontage,space,dt*6) : space;
            }
            for (int i = 0; i < model.Bodies.Count; i++)
            {
                ref var soldier = ref model.Soldiers[i];
                float time = clock + i * 1.29f;
                float bias = (p.Id + i) % 3 - 1;
                float delay=fieldSquad ? .135f*i+.04f*(p.Id%3) : 0;
                float walk=fieldSquad ? Mathf.SmoothStep(delay,1,model.Walk) : model.Walk;
                float swing = model.Step + i * 2.16f + .47f*(p.Id%5);
                // Flatten the speed of the supporting foot through mid-step.
                if (fieldSquad && model.Walk > 0)
                {
                    // Vary cadence without drifting into lockstep over a long march.
                    swing += .31f*bias*Mathf.Sin(.071f*model.Step);
                    swing -= .145f * Mathf.Sin(2 * swing);
                }
                float stagger = i * .054f;
                float support=fieldSquad && moving && !shooting && (model.Climb || model.Scramble || model.Jump) ?
                    Mathf.Clamp(model.Travel/model.Duration-.04f*i,0,1) : 0;
                float press=model.Jump ? 0 : Mathf.SmoothStep(.06f,.34f,support)*(1-Mathf.SmoothStep(.45f,.84f,support));
                float prone = Mathf.SmoothStep(.38f + stagger, 1, model.Prone);
                float bend = Mathf.Max(Mathf.SmoothStep(stagger, 1, model.Kneel),
                    Mathf.SmoothStep(stagger, .51f + stagger, model.Prone));
                bend=Mathf.Max(bend,.84f*press);
                float kneel = bend * (1 - prone);
                // Brace on the leading knee going down, push up on the
                // way back. Both endpoints retain the original stance.
                float brace=4*model.Prone*(1-model.Prone);
                float sprint=model.Sprint*(1-bend)*walk;
                float raise = Mathf.Max(Mathf.SmoothStep(.18f, .74f, model.Prone),
                    Mathf.SmoothStep(stagger, 1, model.Raise));
                float kick = model.Pulse * raise;
                if ((winter || view.Map.IsNimy) && shooting && kick == 0)
                {
                    // Negative impulse encodes the bolt cycle after the recoil.
                    float age = (view.Tick-p.LastAttack)*(float)Session.StepSeconds + betweenTicks;
                    kick = -Mathf.Clamp((age-.24f-stagger)*1.58f,0,1);
                }
                float bob = walk * (4.8f * Mathf.Cos(2 * swing) - 5.4f);
                bob += sprint*(3.7f*Mathf.Cos(2*swing)-1.4f)-climb*8;
                float leadFoot = 0;
                if (fieldSquad)
                {
                    // Shift weight to the back leg at rest. The ankle solver
                    // needs a little more knee flexion at full extension.
                    leadFoot = bias<0 ? -16 : 12 + 6*bias;
                    bob -= (1-bend)*(2.8f+.9f*bias);
                }
                // Steady the torso as the weapon comes up. At full aim neither
                // breathing nor looking around needs a new posture each frame.
                float gaze = 0, breath = 0;
                if (raise < 1)
                {
                    gaze = (.19f * Mathf.Sin(time * .77f) + .13f * Mathf.Cos(time * .43f)) * (1 - raise);
                    breath = .012f * Mathf.Sin(2 * time) * (1 - raise);
                }
                float lean = .021f + breath + .19f * slope
                    + walk * ((trench ? .34f : .12f) + Mathf.Sin(2 * swing) * .026f)
                    + kneel * (trench ? .58f - raise * .41f : .23f - raise * .09f) + .068f * raise;
                float carry = raise;
                if (fieldSquad && raise < 1)
                {
                    // Vary the load carried over the front foot and the
                    // direction of attention. Settle both before aiming.
                    float relaxed = (1 - raise) * (1 - bend);
                    lean += relaxed * (.109f + .049f*bias + .14f*model.Walk + .66f*breath);
                    gaze += (1-raise)*(.17f*bias - .32f*model.Walk*gaze);
                    // Keep the rifle close to the chest, with the same
                    // rigid grip for both hands all the way to full aim.
                    carry += relaxed*(.18f+.086f*bias+.011f*Mathf.Sin(2*time)
                        + model.Walk*(.27f+.048f*Mathf.Cos(2*swing+.65f)));
                }
                if (trench)
                {
                    float watch = (1-raise)*(1-prone);
                    lean += watch*(.086f+.062f*bias+.036f*Mathf.Sin(time*1.14f));
                    gaze += watch*.28f*Mathf.Sin(time*.62f + i);
                    if (p.Kind==Kind.Flame)
                        carry += watch*(1-bend)*(.12f+.17f*i+.027f*Mathf.Sin(2*time));
                }
                if (winter)
                    lean += (1-raise) * ((p.Carrier ? .094f : 0) + .086f * model.Walk + .001f*p.Fatigue);
                lean += (.18f*sprint+.39f*climb+.23f*land*(1-model.Kneel))*(1-.68f*raise);
                carry = Mathf.Lerp(carry,.52f,climb*(1-raise));
                lean = Mathf.Lerp(lean, 1.29f, prone) + brace*(diving ? .33f : .21f);
                if (working)
                    lean += .24f + .11f * Mathf.Sin(time*5);
                float withdraw=action.Retreat*(1-raise);
                float guard=action.Watch*(1-raise);
                float duck=action.Flinch*(1-action.Flinch)*4;
                float hurt=i==(p.Id%model.Bodies.Count) ? Mathf.Sin(action.Hurt*Mathf.Pi) : 0;
                float recoil=(1-prone)*(.28f*duck+.17f*action.Low+.13f*hurt);
                bool medic=p.Kind==Kind.Medic;
                float aid=i==0 ? action.Aid : 0;
                lean+=recoil+aid*(medic ? .39f : .11f)+withdraw*walk*.13f;
                lean=Mathf.Lerp(lean,1.14f,press);
                gaze+=guard*(.24f*bias+.37f*Mathf.Sin(2*time))+withdraw*(i==0 ? .85f : -.58f);
                bob-=recoil*15*(1-bend);
                if (fieldSquad)
                {
                    lean+=.09f*action.Stride*walk*(1-raise);
                    carry=Mathf.Lerp(carry,.88f,guard);
                    carry=Mathf.Lerp(carry,.32f,withdraw);
                    carry=Mathf.Lerp(carry,.63f,duck*(1-raise));
                    carry=Mathf.Lerp(carry,.84f,press);
                }
                float drop = 42 * kneel + 80 * prone - bob;
                var local = fieldSquad ? soldier.Slot + FieldOffsets[i]*model.Frontage : soldier.Slot;
                if (fieldSquad && guard>0)
                {
                    // Fan the rifles into one low line. Leave the leading
                    // file clear for the other group, even after a turn.
                    float width=.23f+.2f*model.Frontage;
                    local=local.Lerp(new(i==0 ? 0 : i==1 ? width : -width,0,i==0 ? -.1f : .07f),guard);
                }
                if (fieldSquad && action.Stride>0)
                    local.Z+=action.Stride*walk*model.Frontage*(i==0 ? -.1f : .08f);
                local.Z+=walk*delay*.26f;
                if (aid>0) local=local.Lerp(new(0,0,medic ? -.54f : -.52f),aid);
                if (fieldSquad && prone>0 && !trench && !crossing)
                {
                    // Draw back the front file before lowering the rifle
                    // against the sandbags of an adjacent intact trench.
                    var ahead=formation.Origin-formation.Basis.Z.Normalized();
                    var bank=new Cell(Mathf.RoundToInt(ahead.X),Mathf.RoundToInt(ahead.Z));
                    if (view.Board.Trenches.Contains(bank) && !view.Breaches.Contains(bank))
                        local.Z=Mathf.Lerp(local.Z,Mathf.Max(.08f,local.Z),prone);
                }
                float floor = ready && !trench && !crossing ?
                    Mathf.Clamp(landscape.FloorAt(formation*local) - formation.Origin.Y, -.32f, .32f) : 0;
                float roll=(.038f+.032f*sprint)*Mathf.Cos(swing)*walk + brace*.095f+.21f*hurt;
                var ground=Vector2.Zero;
                if (ready && !trench && !crossing && bend<1)
                {
                    // Keep the same foot contact when the camera crosses an LOD
                    // boundary, including the first zoom from the overview.
                    // Offsets under each sole in centimetres. Leave the torso,
                    // pack and rifle on the same bias as the pelvis. Limit knee
                    // travel near steep crater walls and fade into cover poses.
                    float cm=Centimetre*soldier.Scale;
                    float stride=Mathf.Lerp(leadFoot==0 ? 9.5f : leadFoot,41*Mathf.Sin(swing),walk);
                    var step=new Vector3(9.14f,0,-stride)*(FigureMesh.Scale*soldier.Scale);
                    float ankle=formation.Origin.Y+floor;
                    float weight=1-bend;
                    float tilt=9.14f*Mathf.Sin(roll);
                    ground=new(
                        weight*Mathf.Clamp((landscape.FloorAt(formation*(local-step))-ankle)/cm+tilt,-12,18),
                        weight*Mathf.Clamp((landscape.FloorAt(formation*(local+step))-ankle)/cm-tilt,-12,18));
                    // Settle the pelvis if the downhill leg would be too short
                    // to plant the sole, particularly at the end of a stride.
                    float leg=FigureMesh.Hip-(fieldSquad ? 10 : 0);
                    float limit=Mathf.Sqrt(leg*leg-stride*stride)-leg+Mathf.Min(ground.X,ground.Y);
                    drop+=weight*Mathf.Max(0,bob-limit);
                    bob=Mathf.Lerp(bob,Mathf.Min(bob,limit),weight);
                }
                // Alternate knees on the ladder. On open ground increase
                // heel lift during recovery, leaving the planted foot fixed.
                if (climb>0)
                {
                    float step=Mathf.Cos(Mathf.Tau*crossingTime+i*Mathf.Pi);
                    ground=climb*new Vector2(17+15*step,17-15*step);
                }
                else if (sprint>0)
                {
                    float lift=15*sprint*Mathf.Cos(swing);
                    ground+=new Vector2(Mathf.Max(0,-lift),Mathf.Max(0,lift));
                }
                soldier.PoseLegs(walk,swing,bend,prone,bob,leadFoot,deepSnow,ground);
                local.Y = floor / FigureScale - drop * FigureMesh.Scale * soldier.Scale;
                float spread = i == 0 ? -.05f : i == 1 ? .23f : -.25f;
                float twist = fieldSquad ? .053f - .035f*raise : .053f;
                var rotation = new Vector3(0, spread * (1 - .84f * raise) + twist * Mathf.Sin(swing) * walk,roll);
                var hands=action.Hands(i,medic,support);
                if (press>0 && zoom<6)
                    PlantHand(ref hands,formation,local,soldier.Scale,rotation,lean,zoom,press);
                soldier.Apply(local, rotation, soldier.Scale, gaze, lean, new(kneel, prone, carry, kick),hands);
            }
        }
    }

    private static void AnimateFlight(Model model, Flight pose, BattleView view, bool running, float delta)
    {
        if (model.SampleTick != view.Tick)
        {
            model.OldPose = running && model.SampleTick == view.Tick - 1 ? model.Pose : pose;
            model.Pose = pose;
            model.SampleTick = view.Tick;
            model.Blend = 0;
        }
        if (running)
            model.Blend = Mathf.Min(1, model.Blend + delta * Battle.TicksPerSecond);
        float t = model.Blend;
        var last = model.OldPose ?? pose;
        float x = Mathf.Lerp(last.Position.X,pose.Position.X,t);
        float z = Mathf.Lerp(last.Position.Y,pose.Position.Y,t);
        float height = Mathf.Lerp(last.Height,pose.Height,t);
        float scale = .332f + .668f * Mathf.SmoothStep(0,2.25f,height);
        // Preserve the flight path and the aircraft's full-size silhouette.
        // Ease down over the front and pull up for the return. The same
        // transform projects the moving shadow through the directional light.
        float pitch = Mathf.Lerp(last.Pitch,pose.Pitch,t);
        if (running) model.Pass=Mathf.MoveToward(model.Pass,pose.OnMission ? 1 : 0,.58f*delta);
        float dive=Mathf.SmoothStep(0,1,model.Pass);
        height-=Mathf.Min(.98f,Mathf.Max(0,height-1.27f))*dive;
        pitch+=(pose.OnMission ? -.21f : .21f)*Mathf.Sin(Mathf.Pi*model.Pass);
        float course = Mathf.LerpAngle(last.Course,pose.Course,t);
        float bank = Mathf.Lerp(last.Bank,pose.Bank,t);
        float throttle = Mathf.Lerp(last.Throttle,pose.Throttle,t);
        float wheels = .08f + .218f * Mathf.Cos(pitch) - .229f * Mathf.Sin(pitch);
        model.Root.Position = new(x,view.Map.Grade(x,z) + .043f + wheels * scale + height,z);
        model.Root.Rotation = new(pitch,-Mathf.Pi*.5f-course,bank);
        model.Root.Scale = Vector3.One * scale;
        if (running)
            model.Propeller = (model.Propeller + throttle * delta * 39) % Mathf.Tau;
        model.Bodies[0].SetInstanceShaderParameter(Swivel, model.Propeller + .46f);
    }

    private static void PoseLeg(ref Leg leg, bool initial, float side, float walk,
        float rhythm, float kneel, float prone, float bob, float stagger, bool snow)
    {
        // Set the foot on the ground during the support phase, then lift it on the return arc.
        float reach = Mathf.Lerp(side * (stagger==0 ? 9.5f : stagger), 41 * Mathf.Sin(rhythm), walk);
        float lift = walk * (snow ? 26 : 18) * Mathf.Max(0, Mathf.Cos(rhythm));
        // Solve to the ankle while the sole is planted. Only let the toe
        // trail the shin on the return stroke. Cover poses keep the old rig.
        float plant = stagger==0 ? 0 : (1-kneel)*(1-prone);
        float down = FigureMesh.Hip - .55f + bob - lift - 10*plant;
        float thigh = FigureMesh.Hip - FigureMesh.Knee;
        float shin = FigureMesh.Knee - 10*plant;
        float cosine = (reach * reach + down * down - thigh * thigh - shin * shin) / (2 * thigh * shin);
        float flex = Mathf.Acos(Mathf.Clamp(cosine, -1, 1));
        float angle = Mathf.Atan2(reach, down) + Mathf.Atan2(shin * Mathf.Sin(flex), thigh + shin * Mathf.Cos(flex));
        angle = Mathf.Lerp(angle, side < 0 ? 1.5f : -.18f, kneel);
        flex = Mathf.Lerp(flex, side < 0 ? 1.47f : 1.65f, kneel);
        angle = Mathf.Lerp(angle, -1.44f, prone);
        flex = Mathf.Lerp(flex, .33f, prone);
        var rotation = new Vector3(angle, -(.115f + .18f * kneel - .36f * prone) * side, .032f * side);
        if (initial || rotation != leg.Rotation)
            leg.Hip.Rotation = leg.Rotation = rotation;
        if (initial || flex != leg.Flex)
        {
            leg.Knee.Rotation = new(-flex, 0, 0);
            leg.Flex = flex;
        }
        float foot = plant * (angle-flex) * (1-.028f*lift);
        if (initial || foot != leg.Foot)
        {
            leg.Knee.SetInstanceShaderParameter(Ankle,foot);
            leg.Foot = foot;
        }
    }

    private void AnimateFalling(float dt)
    {
        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var loss = falling[i];
            loss.Fall += dt / 1.24f;
            if (loss.Fall >= 1)
            {
                Emit(loss.Root.Position, .38f);
                loss.Root.QueueFree();
                falling.RemoveAt(i);
                continue;
            }
            float t = loss.Fall;
            var body = loss.Bodies[0];
            body.SetInstanceShaderParameter(Drift, loss.Sway.Lerp(new(.23f, -2.02f, .29f), t * t));
            body.SetInstanceShaderParameter(Collapse, t);
            body.Transparency = Mathf.SmoothStep(.72f, 1, t);
        }
    }

    private readonly Stack<MeshInstance3D> spareSmoke=[], spareDebris=[], spareGuns=[];

    private MeshInstance3D Reuse(Stack<MeshInstance3D> pool,Mesh mesh,Vector3 position)
    {
        if (!pool.TryPop(out var node)) holder.AddChild(node=new MeshInstance3D());
        node.Mesh=mesh;
        node.Transform=new(Basis.Identity,position);
        node.Transparency=0;
        node.Show();
        return node;
    }

    private static void Recycle(MeshInstance3D node,Stack<MeshInstance3D> pool)
    {
        node.Hide();
        pool.Push(node);
    }

    private void Emit(Vector3 position, float scale)
    {
        int count=lightEffects ? 2 : 5;
        for (int i=0; i<count && smoke.Count<128; i++)
        {
            var puff=Reuse(spareSmoke,dust,position+new Vector3(Mathf.Sin(i)*.116f,.115f,Mathf.Cos(i)*.132f));
            puff.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            float size = scale * (.53f + .1f * i);
            puff.Scale = Vector3.One * size * .38f;
            puff.Transparency = .31f;
            smoke.Add((puff, 0, size, .3f + .12f * i));
        }
    }

    private void AnimateSmoke(float dt)
    {
        for (int i = smoke.Count - 1; i >= 0; i--)
        {
            var (puff, age, size, drift) = smoke[i];
            age += dt;
            if (age >= 1.5f)
            {
                Recycle(puff,spareSmoke);
                smoke.RemoveAt(i);
                continue;
            }
            puff.Position += (Wind+Vector3.Up*drift) * dt;
            puff.Scale = Vector3.One * size * (.38f + age);
            puff.Transparency = .31f + .69f * age / 1.5f;
            smoke[i] = (puff, age, size, drift);
        }
    }
}
