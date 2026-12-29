using Godot;
using Redoubt;
using System;
using System.Linq;
using Side = Redoubt.Side;

public partial class Main : Node3D
{
    private readonly Camera3D camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Near = 1, Far = 110 };
    private readonly Control hud = new()
    {
        MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
    };
    private readonly HBoxContainer actions = new();
    private Session session = null!;
    private BattleView view = null!;
    internal Session Current => session;
    private Troops troops = null!;
    private Landscape landscape = null!;
    private Vector3 focus;
    private const float InitialYaw = -.155f;
    private const float OcclusionRadius = .49f;
    private float yaw = InitialYaw;
    private bool overhead;
    private Vector3 BackAxis => new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
    private Vector3 RightAxis => new(BackAxis.Z, 0, -BackAxis.X);
    private float overview;
    private double elapsed;
    private bool briefing = true;
    internal bool Inspecting { get; private set; }
    private string message = "";
    private double messageTime;
    private Kind? blueprint;
    private static readonly Kind[] NumberKeys =
        [Kind.Biplane,Kind.Infantry,Kind.Sniper,Kind.Flame,Kind.Sandbags,Kind.Nest,
         Kind.Light,Kind.Field,Kind.Heavy,Kind.Airfield];
    private Cell? airfieldSite;
    private Cell? VisibleAirfieldSite => blueprint == Kind.Airfield && airfieldSite is Cell site &&
        OnMap(Screen(site)) ? site : null;
    private Vector2 cursor = new(-1, -1);
    private Vector2? drag;
    private Cell hover = new(-1, -1);
    private bool Stopped => ConfirmationOpen || leaveMenu || session.Match.Paused && !session.Planning || session.Ended || AutonomyOpen || PlannerOpen;
    internal event Action? Motion;
    private double skippedTime;
    private Vector2 Size => GetViewport().GetVisibleRect().Size;
    private float Pixels => Size.Y / camera.Size;
    private float Inclination => overhead ? 1 : Mathf.Lerp(.48f, .70f, Mathf.SmoothStep(1.5f, 30, camera.Size));
    public Scenario Location { get; init; } = Somme.Beaumont;
    public Side InitialSide { get; init; }
    public Side Player => session.Player;
    public Difficulty Level { get; init; }
    public event Action? Back;
    internal event Action? Quit;
    public event Action? Help;
    internal event Action<int>? NewLayout;
    public bool Practice { get; init; }
    internal MatchOptions Variants { get; init; }
    internal int PracticeSetup { get; init; }
    internal bool Coordinated { get; init; }
    internal bool RollingExercise { get; init; }
    internal bool FixedPlan { get; init; }
    private bool FireDrill => Practice && RollingExercise;
    private bool HollowDrill => Practice && Location.IsHollow;
    private bool LinkDrill => Practice && Location.IsConnection;
    public Lesson? Exercise { get; init; }
    public bool FrontMode { get; init; }
    public CampaignMission? Stage { get; init; }
    internal char? Comparison { get; init; }
    // The local path and trench markings on the chalk are independent of the HUD layout.
    private bool PozieresTrenchMatch => Location==Somme.TrenchMaps[1] && Stage==null && Exercise==null && !FrontMode;
    internal Func<CampaignRun,string>? FinishMission;
    internal event Action? NextMission;
    private bool CanSwitch => session.Match.Rules.SwitchSides;
    private string ModeName => Location.IsJournal ? "Zugbuch" : Connection!=null ? "1 gegen 1" : session.Attempt?.Lesson.ModeName ?? (Stage is {Opponent:false} ? "Ohne Gegner" : Practice ? "Freie Übung" : Level.ToString());

    // Compile the initial platoon and planner paths once during loading.
    // This scratch battle has no policy binding, recorder, save or UI.
    private static bool serrePrepared;
    private void PrepareSerre()
    {
        if (session.Match.Campaign is not { Serre:not null } run) return;
        // Show a platoon's command bar in the briefing. Its first draw
        // otherwise coincides with the first order during play.
        session.Select(view.Members(view.Platoons[0].Number).Select(p=>p.Id),false);
        if (serrePrepared) return;
        var preview=new Session(()=>Coordinated ? Battle.Coordinated(InitialSide) : run.Mission.Create(InitialSide,1916,Comparison=='A' || FixedPlan),InitialSide,Level);
        preview.Step();
        preview.Select(preview.View.Members(preview.View.Platoons[0].Number).Select(p=>p.Id),false);
        preview.Order(preview.Selection,OrderKind.Capture,1);
        preview.Step();
        serrePrepared=true;
    }

    // The first reassessment, artillery orders and impacts still compile
    // generic code at run time, even in the ReadyToRun export. Exercise
    // both staffs once while loading, isolated from the player's session.
    private static bool verdunPrepared;
    private static void PrepareVerdun()
    {
        if (verdunPrepared) return;
        var opening=new Session(()=>new Battle(Verdun.Map,1916),Side.Blue,Difficulty.Schwer);
        for (int i=0;i<10*Battle.TicksPerSecond && !opening.Ended;i++)
        {
            BattlePlanner.Play(opening.Match,opening.Player,opening.Difficulty);
            opening.Step();
        }
        verdunPrepared=true;
    }

    private int? fixedSeed;
    internal bool CanRepeatBattle => session.CanRepeatBattle;

    private int? TestSeed(string[] args)
    {
        bool scripted=args.Any(a=>a is "--benchmark" or "--bedienung" or "--abnahme" or "--pakettest" or
            "--serretest" or "--gefechtstest" or "--landkarten" or "--variantentest" or "--la-boisselle" or
            "--uebungskarten" or "--freie-uebung" or "--beendentest");
        if (Location.IsNimy && args.Any(a=>a is "--nimytest" or "--gefechtstest")) return 1914;
        if (Location.IsVerdun) return args.Contains("--verdun-lang") ? 1916 : scripted ? 23061916 : null;
        if (args.Contains("--wintertest") || args.Contains("--sommetest") && Location.IsWinter) return 1915;
        return scripted || args.Contains("--sommetest") ? 1916 : null;
    }

    private int NewSeed(int? previous=null)
    {
        if (fixedSeed is int seed) return seed;
        int next;
        do next=System.Random.Shared.Next(); while (next==previous);
        return next;
    }

    public override void _Ready()
    {
        ulong started=Time.GetTicksUsec();
        var args=OS.GetCmdlineUserArgs();
        bool benchmark = args.Contains("--benchmark");
        fixedSeed=TestSeed(args);
        if (Loaded!=null) session=Loaded;
        else if (Connection!=null)
            StartNetwork(Connection);
        else if (Exercise!=null)
            session = new Session(Exercise);
        else
        {
            bool large=benchmark && args.Contains("--front") && (args.Contains("--grossversuch") || args.Contains("--vergleichsfeld"));
            Battle CreateExercise()
            {
                if (large) return LargeTrial.Create(Location,args.Contains("--doppelt") ? 48 : 24);
                if (Location.IsVerdun) return Redoubt.Practice.Create(Location,1916);
                if (Coordinated) return Battle.Coordinated(InitialSide);
                if (Location.IsJournal) return Battle.JournalBattle(Checkpoint,Location,InitialSide);
                if (args.Contains("--hangtest")) return Redoubt.Practice.SerreAscent();
                if (Comparison!=null || Stage?.Training==true) return Stage!.Create(InitialSide,1916,Comparison=='A' || FixedPlan);
                if (FireDrill) return Battle.RailwayHollow(InitialSide,terrain:Location);
                if (HollowDrill) return Battle.HollowDrill(InitialSide,terrain:Location);
                if (LinkDrill) return Battle.ConnectionDrill(terrain:Location);
                if (Stage!=null) return Stage.Create(InitialSide,NewSeed());
                return Redoubt.Practice.Create(Location,NewSeed(),PracticeSetup);
            }
            if (args.Contains("--pozierestest"))
                session=new Session(()=>Redoubt.Practice.PozieresTrial(Variants),InitialSide,Level);
            else if (large || Practice || Stage!=null || Location.IsJournal || args.Contains("--hangtest"))
                session=new Session(()=>CreateExercise().Configure(Variants),InitialSide,Level);
            else session=new Session(Location,NewSeed(),InitialSide,Level,Variants,FrontMode);
            session.Match.SetAutonomy(Player, InitialAutonomy);
            if (Practice)
                session.Match.SetAutonomy(Player.Other(),InitialAutonomy);
        }
        if (!Sounds.IsTest) platoonBook.Load();
        session.Match.Paused = Connection==null;
        view = session.View;
        if (Location.IsVerdun) PrepareVerdun();
        else PrepareSerre();
        BeginPlaytest();
        lastCapture = new int[Location.Zones.Count];
        GetWindow().MouseExited += LeaveWindow;
        GetWindow().MouseEntered += RecheckPointer;
        GetWindow().FocusEntered += RecheckPointer;
        GetWindow().FocusExited += PrepareHelp;
        AddChild(camera);
        SetupSounds();
        // Low light across the Albert road. Keep the sky cool enough to
        // separate a khaki uniform from the sunlit chalk at trench level.
        bool ridge = Location.Landscape.Light==MapLight.Ridge;
        bool lowSun = ridge && Location.TrenchVictory;
        RenderingServer.GlobalShaderParameterSet("somme_ridge",ridge);
        RenderingServer.GlobalShaderParameterSet("pozieres_trenches",lowSun);
        RenderingServer.GlobalShaderParameterSet("carpathians",Location.IsWinter);
        // Grade the existing light and depth fog. Keep sun elevation, shadow
        // coverage and simulation visibility independent of the colour palette.
        var (rotation, energy, sunlight, sky, ambient, haze, density, saturation, contrast) = Location.Landscape.Light switch
        {
            MapLight.Winter => (new Vector3(-29,-54,0),2.02f,"fff1de","bcd7ff",.69f,"bacfe6",.17f,.86f,1.08f),
            MapLight.Overcast => (new Vector3(-31,-55,0),1.92f,"ffebce","cbd2d7",.59f,"d8c6a9",.20f,.83f,1.095f),
            // Morning sun from the east, across the exposed slope above Railway Hollow.
            MapLight.Dawn => (new Vector3(-24,77,0),2.82f,"ffdbac","c1d5ed",.54f,"e4c59c",.15f,.89f,1.09f),
            _ when lowSun => (new Vector3(-21,-117,0),3.37f,"ffd39a","cdd3e0",.49f,"e6bb91",.21f,.90f,1.07f),
            _ when ridge => (new Vector3(-27,-126,0),2.95f,"ffe0b0","c6dcfa",.56f,"d9bea0",.21f,.94f,1.085f),
            MapLight.Village => (new Vector3(-46,-37,0),1.51f,"ffecd3","cad9ec",.59f,"dbc4a6",.16f,.95f,1.085f),
            _ => (new Vector3(-31,-55,0),1.92f,"ffe1b6","c8daee",.59f,"d0c3b0",.20f,.96f,1.085f)
        };
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = rotation, LightEnergy = energy, LightColor = new Color(sunlight),
            Layers = Location.IsVerdun ? Overview.TerrainLayers : 1u,
            ShadowEnabled = true, DirectionalShadowMaxDistance = 89,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            ShadowBias = .029f, ShadowNormalBias = ridge ? .4f : .56f, ShadowBlur = ridge ? .83f : 1.25f
        });
        var atmosphere = new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(Location.IsWinter ? "303d4b" : "202624"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(sky), AmbientLightEnergy = ambient,
                FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth,
                // In the orthographic view the pivot is always 50 units away.
                FogDepthBegin = ridge ? 50 : 47, FogDepthEnd = ridge ? 68 : 82, FogDepthCurve = .87f, FogSkyAffect = 0,
                FogDensity = density, FogLightColor = new Color(haze),
                SsaoEnabled = true, SsaoRadius = OcclusionRadius, SsaoIntensity = 2.4f, SsaoPower = 1.6f,
                SsaoLightAffect = ridge ? .48f : .28f,
                AdjustmentEnabled = true, AdjustmentContrast = contrast, AdjustmentSaturation = saturation
            }
        };
        AddChild(atmosphere);
        landscape = new Landscape(Location);
        landscape.Build(this);
        if (Location.IsWinter) landscape.WinterLight(atmosphere.Environment);
        landscape.BackgroundFog(atmosphere.Environment);
        troops = new Troops(this, landscape, camera);
        SetupField(args);
        AddChild(hud);
        hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        SetupHudLayers();
        SetupPlanName();
        SetupFrameOptions(args);
        hud.VisibilityChanged += UpdateGroundArea;
        hud.Resized += () => { ResizeCamera(); hud.QueueRedraw(); };
        hud.AddChild(actions);
        actions.Alignment = BoxContainer.AlignmentMode.Center;
        actions.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        actions.OffsetLeft = 24-ReportSize.X*.5f;
        actions.OffsetRight = -actions.OffsetLeft;
        actions.GrowHorizontal=Control.GrowDirection.Both;
        actions.AddThemeConstantOverride("separation", 13);
        SetupPolicy();
        ResizeCamera();
        FocusExercise();
        SetClimate();
        if (SavedSlot!=null)
        {
            RestoreView(SavedSlot.Camera);
            landscape.Update(view);
        }
        else if (CanSave)
        {
            // Pay the serializer's one-time metadata cost while opening the
            // briefing, before the first automatic save during combat.
            session.SaveVerdun(Viewpoint,DateTimeOffset.UnixEpoch);
        }
        troops.PrepareModels(view);
        troops.Update(view, false, 0, camera.Size);
        ShowActions();
        if (SavedSlot!=null)
        {
            if (SavedSlot.Camera.Tactical) tabSeconds=.3;
            lastSavedAt=SavedSlot.Saved;
            lastSave=session.SaveVerdun(Viewpoint,lastSavedAt);
        }
        if (benchmark && !args.Contains("--kontextleiste"))
        {
            actions.Hide();
            _ = MeasureRendering(started);
        }
    }

    private void ShowActions()
    {
        heldOrder=null;
        CancelTactical();
        foreach (Node child in actions.GetChildren())
        {
            actions.RemoveChild(child);
            child.QueueFree();
        }
        actions.Visible = Stopped;
        PausePolicy.Root.Visible=Connection==null && Comparison==null && !Location.IsWinter && !Location.IsVerdun && !Location.IsNimy && Stopped && !session.Ended;
        float bottom=DialogOffset+ReportSize.Y*.5f;
        actions.OffsetTop = bottom-75;
        actions.OffsetBottom = actions.OffsetTop+45;
        PausePolicy.Root.OffsetTop=bottom+24;
        PausePolicy.Root.OffsetBottom=bottom+91;
        if (Stopped) PausePolicy.Refresh();
        hud.QueueRedraw();
        if (!Stopped)
            return;
        expanded = null;
        hoveredBuilding = null;
        drag = null;
        CancelPlot();
        blueprint = null;
        troops.Preview(view, null, hover);
        if (Connection!=null && (disconnected!=null || resultCheck!=null || leaveMenu))
        {
            if (leaveMenu) ActionButton("Weiterspielen",Resume);
            ActionButton("Zur Auswahl",()=>Back?.Invoke());
            actions.GetChild<Button>(0).GrabFocus();
            return;
        }
        if (session.Attempt is { AwaitingPrediction:true } quiz)
        {
            for (int i=0;i<quiz.Options.Count;i++)
            {
                int choice=i;
                ActionButton(quiz.Options[i],()=>{ if (quiz.Predict(choice)) Resume(); });
            }
        }
        else if (!session.Ended)
            ActionButton(briefing ? "Losspielen" : "Fortsetzen", Resume);
        if (session.Match.Journal is { Defending:false, Report:not null })
            ActionButton("Zur Verteidigung",()=>NextMission?.Invoke());
        else if (Connection==null && Comparison==null && session.Ended && view.Outcome=="Sieg" && Stage is { Last:false })
            ActionButton("Weiter   →",()=>NextMission?.Invoke());
        if (!briefing && Connection==null)
        {
            ActionButton("Neu starten", RequestRestart);
            if (session.Ended && CanRepeatBattle) ActionButton("Gleiche Lage",RequestRepeat);
        }
        if (session.Attempt is { AwaitingPrediction:false } run && !briefing)
            LessonActions(run);
        ActionButton(Comparison!=null ? "Test beenden" : "Zur Auswahl", () => Back?.Invoke());
        if (!briefing && Connection==null && !session.Ended && session.Attempt?.AwaitingPrediction!=true)
            ActionButton("Befehle planen",BeginPlan);
        if (view.Finished && Connection==null && session.History.Moments.Count>0)
            ActionButton("Rückblick   F7",OpenHistory);
        if (briefing && Coordinated && Archive?.Attack!=null)
        {
            ActionButton("Letzter Bericht",OpenHistory);
            ActionButton("Zur Verteidigung",()=>NextMission?.Invoke());
        }
        if (view.Finished && Exercise==null)
            ActionButton("Schlachtfeld", InspectRuins);
        if (CanSave && !briefing) ActionButton("Speichern",SaveChoices);
        else if (!session.Ended && !briefing) ActionButton("Ton   F4",()=>OpenSound?.Invoke());
        if (Exercise==null && Stage==null && !Location.IsJournal)
            ActionButton("Beenden", () => Quit?.Invoke());
        actions.GetChild<Button>(0).GrabFocus();
    }

    private void ActionButton(string title, Action action)
    {
        bool pause=!session.Ended && !briefing;
        bool compact=pause || session.Ended && CanRepeatBattle;
        var button = new Button { Text = title, CustomMinimumSize = new Vector2(compact ? 125 : 158, 44) };
        button.Pressed += action;
        DialogArt.Style(button,actions.GetChildCount()==0);
        actions.AddChild(button);
    }

    private void Resume()
    {
        if (session.Attempt?.AwaitingPrediction==true) return;
        if (disconnected!=null) return;
        leaveMenu=false;
        bool plan=briefing && Coordinated;
        if (briefing && session.Match.Campaign?.Serre!=null) session.Selection.Clear();
        briefing = false;
        session.Match.Paused = false;
        if (plan) OpenAttack();
        else ShowActions();
    }

    private void InspectRuins()
    {
        Inspecting = true;
        actions.Hide();
        camera.Size = 3.25f;
        Center(Location.TrenchVictory ? Location.Zones[1].Cell :
            Location.Base(view.Outcome == "Sieg" ? Player.Other() : Player));
        hud.QueueRedraw();
    }

    private void EndInspection()
    {
        Inspecting = false;
        ShowActions();
    }

    private void RequestRepeat()
    {
        if (CanRepeatBattle && session.Ended) Restart(true);
    }

    private void Restart(bool repeat=false)
    {
        Inspecting = false;
        bridgesOpen=false;
        attackOpen=false;
        historyOpen=false;
        EndPlaytest("Neustart");
        if (CanRepeatBattle) session.Restart(repeat ? session.Match.Seed : NewSeed(session.Match.Seed));
        else session.Restart();
        if (Comparison!=null || Coordinated)
        {
            session.Match.SetAutonomy(Player,InitialAutonomy);
        }
        lastPreset=null;
        ResetAttempt();
    }

    private void ResetAttempt()
    {
        if (!Location.IsWinter && !Location.IsVerdun && !Location.IsNimy) Policy.Bind(session.Match);
        lastSave=null;
        slow = false;
        recordMessage = "";
        MarchTrials=null;
        marchPlan=null;
        Array.Clear(lastCapture);
        ResetSideView();
        BeginPlaytest();
        elapsed = messageTime = 0;
        yaw = InitialYaw;
        overhead = false;
        overview = 0;
        ResizeCamera();
        FocusExercise();
        if (session.Attempt?.Lesson.Plan!=null || Location.IsJournal || Coordinated)
        {
            session.Match.Paused=true;
            briefing=true;
            ShowActions();
        }
        else Resume();
    }

    private const string SideLocked="Seitenwechsel erst nach „Weiter“ oder „Verwerfen“";

    private void SwitchSide()
    {
        if (session.Planning) { Notify(SideLocked); return; }
        if (!session.SwitchSide()) return;
        StopCamera();
        ResetSideView();
        Notify($"Du steuerst jetzt {Location.Unit(Player)}   ·   H zum Hauptquartier");
    }

    private void ResetSideView()
    {
        proposedWork=null;
        zKey = bKey = Chord.Up;
        expanded = null;
        ResetSounds();
        CancelPlot();
        firstRow = firstBatch = 0;
        scrollDelta = 0;
        collapsedBuilding = hoveredBuilding = null;
        dismissedByClick = false;
        view = session.View;
        drag = null;
        blueprint = null;
        airfieldSite = null;
        previewTrench = [];
        skippedTime = 0;
        SetClimate();
        landscape.Update(view);
        fogView = null;
        if (shakePixels!=Vector2.Zero)
        {
            shakePixels=Vector2.Zero;
            Aim();
        }
        troops.Reset();
        troops.Update(view, false, 0, camera.Size);
        UpdateCursor();
    }

    // Both map and selection bounds are projections of rectangles. Include
    // all four corners even when an axis points west or north.
    private float FitSize(float width, float height, float margin = 0, float relief = 0)
    {
        var axis = RightAxis.Abs();
        float w = width * axis.X + height * axis.Z + margin;
        float sin = overhead ? 1 : .7f;
        float h = (height * axis.X + width * axis.Z) * sin + margin
            + 2 * relief * Mathf.Sqrt(1 - sin * sin);
        return Mathf.Max(w * Size.Y / FieldArea.Size.X, h * Size.Y / FieldArea.Size.Y);
    }

    private void ResizeCamera()
    {
        StopCamera();
        freeFocus=false;
        bool fit = overview == 0 || camera.Size >= overview - .01f;
        var b = Location.Board;
        overview = FitSize(b.Width, b.Height, 2, landscape.VerticalRadius);
        camera.Size = fit ? overview : Mathf.Min(camera.Size, overview);
        Aim();
    }

    private void Aim()
    {
        landscape.Detail(camera.Size);
        var b = Location.Board;
        // At tactical zoom the pivot may reach the outermost tile, even
        // while the projected size of the full map changes during a turn.
        float zoom = freeFocus ? 1 : Mathf.Clamp((1 - camera.Size / overview) / .78f, 0, 1);
        float midX = (b.Width - 1) * .5f, midZ = (b.Height - 1) * .5f;
        float limitX = zoom * midX;
        float limitZ = zoom * midZ;
        focus.X = Mathf.Clamp(focus.X, midX - limitX, midX + limitX);
        focus.Z = Mathf.Clamp(focus.Z, midZ - limitZ, midZ + limitZ);
        focus.Y = Location.SurfaceHeight(focus.X, focus.Z);
        var center = focus - RightAxis * (LeftEdge/(2*Pixels))
            + BackAxis * ((Size.Y - BottomEdge - Header) / (2 * Pixels * Inclination));
        // A tight depth interval improves contact shadows at portrait zoom.
        camera.Near = Mathf.Max(1, 50 - Mathf.Max(9, camera.Size * 1.55f));
        camera.Far = 50 + Mathf.Max(9, camera.Size * 1.55f);
        float sin = Inclination, cos = Mathf.Sqrt(1 - sin * sin);
        var back = BackAxis * cos + Vector3.Up * sin;
        // LookAt with a world-up vector is singular when looking straight down.
        var axes = new Basis(RightAxis, Vector3.Up * cos - BackAxis * sin, back);
        center += (axes.X*shakePixels.X + axes.Y*shakePixels.Y)/Pixels;
        var transform = new Transform3D(axes, center + back * 50);
        if (camera.Transform != transform)
        {
            Motion?.Invoke();
            camera.Transform = transform;
            landscape.BackgroundEye(transform.Origin);
        }
        AimListener();
        UpdateCursor(fieldOnly:true,cameraMoved:true);
    }

    private void Pan(Vector2 shift)
    {
        focus += (RightAxis * shift.X + BackAxis * (shift.Y / Inclination)) / Pixels;
        Aim();
    }

    private void Zoom(float factor, Vector2 center)
    {
        var anchor = GroundPoint(center);
        camera.Size = Mathf.Clamp(camera.Size * factor, .92f, overview);
        if (camera.Size>=overview) freeFocus=false;
        Aim();
        focus += anchor - GroundPoint(center);
        Aim();
    }

    private void Center(Cell cell)
    {
        StopCamera();
        camera.Size = Math.Min(10, camera.Size);
        focus = new Vector3(cell.X, .45f, cell.Y);
        Aim();
    }

    public override void _Process(double delta)
    {
        if (fileDialog!=null) return;
        if (historyOpen) return;
        CheckResult();
        if (heldOrder!=null && !WheelOpen)
        {
            heldSeconds+=delta;
            if (WheelOpen) { Motion?.Invoke(); hud.QueueRedraw(); }
        }
        AdvanceTab(delta);
        if (tabSeconds==null && (!Stopped || Inspecting))
        {
            int turn = (Input.IsKeyPressed(Key.Period) ? 1 : 0) - (Input.IsKeyPressed(Key.Comma) ? 1 : 0);
            if (turn != 0 && !Input.IsKeyPressed(Key.Meta) && !Input.IsKeyPressed(Key.Ctrl))
                RotateMap(turn * Mathf.Min(.06f, (float)delta) * 1.65f);
            var movement = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
            if (movement != Vector2.Zero)
            {
                StopCamera();
                Pan(movement * (float)delta * 650);
            }
            else
                AdvanceCamera((float)delta);
        }
        bool stepped = false;
        bool updateHud = messageTime > 0 && messageTime <= delta;
        if (menuCrossing>0 && (menuCrossing-=delta)<=0 && hoveredBuilding!=null && !Stopped && !Tactical)
        {
            PreviewProduction();
            updateHud=true;
        }
        if (session.Planning) messageTime-=delta;
        if (!Stopped && !session.Planning || duel!=null && !session.Ended && disconnected==null)
        {
            elapsed += slow ? delta*.5 : delta;
            // The current step is still due while both network phases run.
            // Credit up to one more step, matching the 250 ms allowance,
            // without building up a backlog during a longer interruption.
            if (duel!=null) elapsed=Math.Min(elapsed,Session.StepSeconds*2);
            messageTime -= delta;
            while (elapsed >= Session.StepSeconds)
            {
                // Reinforcements follow the selected formation, even if it had
                // just one survivor. Never follow a reused display number.
                var selected=Battle.CompletePlatoons(view,session.Selection);
                string previousReason=Policy.Reason;
                if (duel==null) session.Step();
                else if (!AdvanceNetwork()) break;
                stepped = true;
                elapsed -= Session.StepSeconds;
                if (previousReason!=Policy.Reason && duel==null)
                {
                    Notify(Policy.Status);
                    if (!Location.IsWinter && !Location.IsVerdun && !Location.IsNimy && !Policy.Active) Policy.Bind(session.Match);
                }
                var previous = view;
                view = session.View;
                updateHud |= HudChanged(previous);
                if (expanded is OrderMenu menu && !ShowList(menu)) expanded=null;
                foreach (var group in selected)
                    if (view.Platoons.Any(g=>g.Identity==group.Identity))
                        session.Selection.UnionWith(view.Members(group.Number).Select(p=>p.Id));
                AutoSave();
                if (session.PlanFeedback is string feedback) Notify(feedback);
                if (duel!=null) RefreshNetworkPanels(previous);
                if (Location.TrenchVictory)
                    for (int i=0; i<view.Control.Length; i++)
                        if (view.Control[i] is Side owner && owner!=previous.Control[i])
                        {
                            lastCapture[i] = view.Tick;
                            playtest?.Change(view.Tick,i,previous.Control[i],owner);
                        }
                Listen(previous);
                if (view.Front is { } current && previous.Front is { } old && old.Round!=current.Round)
                    Notify($"Runde {old.Round}   ·   "+(current.Wins(Player)>old.Wins(Player) ? "Gewonnen" :
                        current.Wins(Player.Other())>old.Wins(Player.Other()) ? "Verloren" : "Unentschieden"));
                landscape.Update(view,previous);
                if (session.Attempt?.AwaitingPrediction==true)
                {
                    Pause();
                    break;
                }
                if (session.Ended)
                {
                    if (session.Attempt is { } attempt)
                    {
                        recordMessage = LessonRecords.Finish(attempt,view.Tick);
                        if (attempt.March!=null) CompareMarch(attempt.Lesson);
                    }
                    if (duel==null) RememberResult();
                    if (session.Match.Journal is { Report:not null } entry)
                        recordMessage=FinishJournal?.Invoke(entry) ?? "";
                    else if (duel==null && session.Match.Campaign is { Stars:>0 } completed)
                        recordMessage=FinishMission?.Invoke(completed) ?? "";
                    if (duel!=null)
                    {
                        CloseNetworkPanels();
                        resultCheck=duel.ConfirmResultAsync(Connection!);
                    }
                    EndPlaytest("Ende");
                    ShowActions();
                    break;
                }
                if (special==PlayerAction.AimNest && newNest==null && SelectedNest==null ||
                    special==PlayerAction.OpenPassage && !Commands.Units.Any(p=>p.Kind==Kind.Pioneer) ||
                    plotting is OrderKind kind && !CanPlot(kind,plotList) ||
                    assisting is Kind role && !Commands.Units.Any(p=>p.Kind==role))
                    CancelPlot();
                if (blueprint == Kind.Airfield && (airfieldSite is not Cell suggested ||
                    Battle.PlacementError(view, Kind.Airfield, suggested) != null))
                    airfieldSite = Battle.AirfieldNearHQ(view);
                if (blueprint != null)
                    UpdateCursor();
            }
        }
        if (Location.IsWinter && landscape.Snowfall(view,focus,camera.Size,(float)elapsed) && !Stopped)
            Motion?.Invoke();
        UpdateWeather();
        UpdateDelivery();
        UpdateShock();
        Mix((float)delta);
        // Always inspect fresh simulation states. Between them only animate
        // when drawing, carrying elapsed time into the next visible frame.
        if (Motion != null && !RenderingServer.RenderLoopEnabled && IsProcessing())
        {
            if (!stepped && !updateHud)
            {
                if (!Stopped) skippedTime += delta;
                return;
            }
            RenderingServer.RenderLoopEnabled = true;
        }
        troops.Update(view, !Stopped && !session.Planning, (float)delta, camera.Size, skippedTime);
        skippedTime = 0;
        UpdateRings();
        bool action = drag != null || lineDrag != null || troops.VisibleMotion || troops.ShownShots > 0 ||
            view.Impacts.Length > 0 || view.Throws.Count > 0 || view.Explosions.Count > 0;
        if (Stopped ? view.Finished && troops.EffectsMoving : action || troops.EffectsMoving)
            Motion?.Invoke();
        if (canvasProbe?.Frozen==true) return;
        if ((!Stopped || duel!=null) && updateHud)
            hud.QueueRedraw();
        else if (!Stopped && (troops.MarkersMoving || view.Impacts.Length > 0))
        {
            effects.QueueRedraw();
            if (troops.MarkersMoving) markers.QueueRedraw();
            // The piece under a stationary pointer can change between ticks.
            if (troops.MarkersMoving && OnMap(cursor)) deck.QueueRedraw();
        }
    }

    private void Notify(string text)
    {
        message = text;
        messageTime = 3;
        hud.QueueRedraw();
    }

    private void Choose(Kind? kind)
    {
        pendingMerge=null;
        hoveredBuilding = null;
        expanded = null;
        CancelPlot();
        blueprint = blueprint == kind ? null : kind;
        drag = null;
        messageTime = 0;
        airfieldSite = blueprint == Kind.Airfield ? Battle.AirfieldNearHQ(view) : null;
        if (airfieldSite is Cell site)
        {
            StopCamera();
            // Preserve a local build area (e.g. at a pioneer) when zoomed in.
            if (Pixels < 32 || !OnMap(Screen(site)) && !view.Board.Cells().Any(c =>
                Battle.PlacementError(view,Kind.Airfield,c)==null && OnMap(Screen(c))))
                Center(site);
        }
        UpdateCursor();
    }

    private void PlaceBuilding(Kind type, Cell site, bool repeat)
    {
        if (type==Kind.Nest && view.Options.Sectors && altDown)
        {
            if (Battle.PlacementError(view,type,site) is string failure) { Notify(failure); return; }
            Choose(null);
            newNest=site;
            special=PlayerAction.AimNest;
            return;
        }
        if (type.Barrier())
        {
            if (plotStart is not Cell first)
            {
                if (Battle.SectionError(view,type,site) is string failure)
                {
                    Notify(failure);
                    return;
                }
                plotStart = site;
                lineDrag = cursor;
                UpdateCursor();
                messageTime = 0;
                return;
            }
            var issue = session.Submit(new(PlayerAction.Line,(int)type,Point:first,End:site));
            RecordInput(view.Tick,$"OrderLine {type} {first}",[],issue ?? "OK",site);
            if (issue==null)
            {
                view = session.View;
                CancelPlot();
                if (!repeat) Choose(null);
            }
            Notify(issue ?? $"{type.Info().Name}   ·   {first.Distance(site)+1} Abschnitte beauftragt");
            return;
        }
        var error = session.Submit(new(PlayerAction.Build,(int)type,Point:site));
        RecordInput(view.Tick,$"Build {type}",[],error ?? "OK",site);
        if (error == null)
        {
            view = session.View;
            if (!repeat)
                Choose(null);
            else
            {
                if (type == Kind.Airfield)
                    airfieldSite = Battle.AirfieldNearHQ(view);
                UpdateCursor();
            }
        }
        Notify(error ?? $"{type.Info().Name} in Auftrag gegeben");
    }

    private void RecheckPointer()
    {
        cursor = GetViewport().GetMousePosition();
        followScreenTop = cursor.Y<0 && Lobby.IsFullscreen(GetWindow());
        RearmEdge();
    }

    private void UpdateCursor(bool fieldOnly=false, bool cameraMoved=false)
    {
        hover = OnMap(cursor) ? Pick(cursor) : new Cell(-1, -1);
        if (Battle.EnemyTrench(Location,Player,hover) && !previewTrench.Contains(hover))
            previewTrench = Battle.TrenchSection(Location,Player,hover);
        troops.Preview(view, blueprint, hover, plotStart);
        if (fieldOnly) RefreshField(cameraMoved);
        else hud.QueueRedraw();
    }

    private void GiveOrder(Cell target, bool attackBuilding = false,bool append=false)
    {
        CancelPlot();
        if (AimRequired(target))
        {
            Issue(aimNest);
            Notify("Außerhalb des Sektors · Richtung mit Klick bestätigen");
            return;
        }
        bool barrage=attackBuilding && Commands.Units.Any(p=>p.Kind.Artillery());
        if (barrage && BarrageError(target) is string reason) { Notify(reason); return; }
        string result=session.Command(target,attackBuilding,append);
        var after=session.View;
        ConfirmOrder(after);
        view = after;
        if (!barrage && session.Selection.Any(id => view.Own.Any(p => p.Id == id && p.RepairOrder != null && p.Target == target)))
            result = "Reparatur beauftragt";
        if (barrage) playtest?.Record(view.Tick,"Barrage",Participants(UnitScope.Artillery),result,target);
        else playtest?.Record(view.Tick,attackBuilding ? "AttackBuilding" : "Command",session.Selection,result,target);
        Notify(result);
    }

    private void ExitHouse(Piece unit)
    {
        var site = unit.Cell;
        foreach (var cell in new[] { site with { Y=site.Y+1 }, site with { X=site.X-1 },
            site with { X=site.X+1 }, site with { Y=site.Y-1 } })
        {
            if (!view.Board.Open(cell) || view.Own.Concat(view.Contacts).Any(p=>p.Occupies(cell) && p.Kind!=Kind.Biplane))
                continue;
            GiveOrder(cell);
            return;
        }
        Notify("Alle Ausgänge belegt");
    }

    private void SetPosture(Posture preference)
    {
        Choose(null);
        string? error = session.Submit(new(PlayerAction.Posture,(int)preference,Units:[..session.Selection]));
        RecordInput(view.Tick,$"Posture {preference}",session.Selection,error ?? "OK");
        view = session.View;
        Notify(error ?? $"Haltung   {preference.Label()}");
    }

    internal void PrepareHelp()
    {
        zKey = bKey = Chord.Up;
        firstClick=null;
        heldOrder=null;
        hud.QueueRedraw();
        CancelTactical();
        drag = null;
        lineDrag = null;
    }

    private void Pause()
    {
        if (Connection!=null) leaveMenu=true;
        else session.Match.Paused = true;
        ShowActions();
    }

    private static bool HasCommandModifier(InputEventKey key) => key.MetaPressed || key.CtrlPressed || key.AltPressed;

    public override void _UnhandledInput(InputEvent input)
    {
        if (fileDialog!=null) return;
        if (historyOpen) { HistoryInput(input); return; }
        if (CanSave && input is InputEventKey { Pressed:true,Echo:false,Keycode:Key.F5 })
        {
            SaveChoices();
            return;
        }
        if (SoundOpen || tabSeconds!=null && TacticalInput(input)) return;
        if (PlannerOpen)
        {
            PlannerInput(input);
            return;
        }
        if (input is InputEventWithModifiers modifiers)
        {
            shiftDown=modifiers.ShiftPressed;
            altDown=modifiers.AltPressed;
            if (input is InputEventKey mod && mod.Keycode is Key.Shift or Key.Alt)
            {
                if (mod.Keycode==Key.Shift) shiftDown=mod.Pressed;
                else altDown=mod.Pressed;
                markers.QueueRedraw();
            }
        }
        if (input is InputEventKey { Pressed:true }) firstClick=null;
        if (heldOrder!=null)
        {
            if (input is InputEventMouseMotion motionEvent)
            {
                cursor=motionEvent.Position;
                hud.QueueRedraw();
            }
            else if (input is InputEventMouseButton { Pressed:false } up && up.ButtonIndex==heldOrder.Button)
            {
                cursor=up.Position;
                EndFieldOrder();
                UpdateCursor();
            }
            else if (input is InputEventKey { Pressed:true, Keycode:Key.Escape })
            {
                heldOrder=null;
                hud.QueueRedraw();
            }
            return;
        }
        if (FormationShortcut(input)) return;
        if (!leaveMenu && (!session.Match.Paused || session.Planning && input is InputEventKey { Keycode:Key.J }) && !session.Ended && AutonomyInput(input))
            return;
        if (input is InputEventKey { Pressed: true, Echo: false } key)
        {
            // System shortcuts must never fall through to construction or production.
            if (HasCommandModifier(key)) return;
            hud.QueueRedraw();
            if (Inspecting && key.Keycode is Key.Escape or Key.Enter or Key.Space)
            {
                EndInspection();
                return;
            }
            if (Location.IsNimy && !Stopped && !Inspecting &&
                (key.Keycode==Key.F8 || key.Keycode==Key.Escape && BridgePanelVisible && expanded==null))
            {
                ToggleBridges();
                return;
            }
            if (Connection==null && !Inspecting && !ConfirmationOpen && !AutonomyOpen)
            {
                if (key.Keycode==Key.F7) { OpenHistory(); return; }
                if (key.Keycode==Key.F6 && !briefing && !session.Ended) { OpenAttack(); return; }
            }
            if (key.Keycode == Key.R)
            {
                if (!key.ShiftPressed) RequestRestart();
                return;
            }
            if (key.Keycode==Key.Tab && TacticalInput(input)) return;
            if (key.Keycode==Key.Escape && expanded!=null)
            {
                expanded = null;
                hud.QueueRedraw();
                return;
            }
            if (key.Keycode == Key.Escape && (blueprint != null || drag != null || Targeting))
            {
                DiscardPlot();
                return;
            }
            if (key.Keycode==Key.Escape && session.Planning && attackOpen)
            {
                OpenAttack();
                return;
            }
            if (!Stopped && key.Keycode==Key.Escape && (session.Selection.Count>0 || BuildingMenu!=null))
            {
                ClearSelection();
                return;
            }
            if (key.Keycode is Key.Space or Key.Escape && !session.Ended)
            {
                if (session.Planning && key.Keycode==Key.Escape)
                    RequestDiscard();
                else if (session.Planning)
                    EndPlan(true);
                else if (session.Match.Paused || leaveMenu)
                    Resume();
                else
                    Pause();
                return;
            }
            if (Stopped)
                return;
            if (key.Keycode is Key.Enter or Key.KpEnter && VisibleAirfieldSite is Cell site)
            {
                PlaceBuilding(Kind.Airfield, site, false);
                return;
            }
            if (key.Keycode == Key.E && SelectedOccupant is Piece occupant)
            {
                ExitHouse(occupant);
                return;
            }
            if (CommandKey(key))
                return;
            if (key.Keycode is Key.Backspace or Key.Delete && session.Selection.Count == 1)
            {
                int id = session.Selection.Single();
                string? error = session.DismantleSelected();
                RecordInput(view.Tick,"Dismantle",[id],error ?? "OK");
                if (error == null)
                    view = session.View;
                Notify(error ?? "Bau entfernt");
            }
            if (key.Keycode == Key.N)
                BuildCard(key.ShiftPressed ? Kind.Factory : Kind.Barracks);
            if (key.Keycode==Key.Y)
                BuildCard(Kind.Medic);
            if (key.Keycode == Key.P)
                BuildCard(Kind.Pioneer);
            if (key.Keycode is Key.K or Key.L or Key.A)
                SetPosture(key.Keycode == Key.K ? Posture.Kneel : key.Keycode == Key.L ? Posture.Prone : Posture.Auto);
            if (key.Keycode == Key.W)
                BuildCard(Kind.Wire);
            if (key.Keycode == Key.H)
                Center(blueprint == Kind.Airfield && airfieldSite is Cell strip ? strip : Location.Base(Player));
            if (key.Keycode == Key.Q)
                SelectMobile();
            if (key.Keycode is >= Key.Key0 and <= Key.Key9)
                BuildCard(NumberKeys[(int)key.Keycode-(int)Key.Key0]);
        }
        if (Stopped && !Inspecting)
            return;
        if (input is InputEventMouseMotion motion)
        {
            var previous = cursor;
            bool overField = OnMap(previous) && OnMap(motion.Position);
            cursor = motion.Position;
            if (motion.ButtonMask==0)
            {
                PreviewProduction(previous);
                RearmEdge();
            }
            else
                StopEdge();
            if (motion.ButtonMask.HasFlag(MouseButtonMask.Middle) && (Inspecting || OnMap(cursor)))
            {
                if (motion.ShiftPressed)
                    RotateMap(motion.Relative.X * .006f);
                else
                    DragMap(-motion.Relative*.55f);
            }
            UpdateCursor(fieldOnly:overField);
        }
        if (input is InputEventPanGesture pan)
        {
            if (!Inspecting && InSidebar(pan.Position))
            {
                scrollDelta += pan.Delta.Y;
                if (Mathf.Abs(scrollDelta)>=1)
                {
                    ScrollSidebar((int)scrollDelta);
                    cursor = pan.Position;
                    PreviewProduction();
                    scrollDelta %= 1;
                    hud.QueueRedraw();
                }
            }
            else if (Inspecting || OnMap(pan.Position))
            {
                cursor = pan.Position;
                if (pan.ShiftPressed)
                    RotateMap(pan.Delta.X * .028f);
                else
                    ScrollTrackpad(pan.Delta);
            }
        }
        if (input is InputEventMagnifyGesture pinch && pinch.Factor > 0 && (Inspecting || OnMap(pinch.Position)))
            RequestZoom(-Mathf.Log(pinch.Factor)*.5f,pinch.Position);
        if (input is InputEventMouseButton button)
        {
            cursor = button.Position;
            if (button.Pressed && hoveredBuilding!=null && !OverBuildingMenu(cursor)) hoveredBuilding=null;
            UpdateCursor();
            if (button.Pressed)
                MouseDown(button);
            else if (button.ButtonIndex == MouseButton.Left && lineDrag is Vector2 origin)
            {
                lineDrag = null;
                bool mini = MiniMap.HasPoint(origin);
                var end = PlotHover;
                if (mini==MiniMap.HasPoint(cursor) && origin.DistanceTo(cursor)>(mini ? 1 : 3) &&
                    end!=plotStart && view.Board.Contains(end))
                {
                    if (blueprint is Kind type && type.Barrier())
                        PlaceBuilding(type,end,button.ShiftPressed);
                    else
                        PlotPoint(end);
                }
            }
            else if (button.ButtonIndex == MouseButton.Left && drag is Vector2 start)
            {
                drag = null;
                messageTime = 0;
                if (start.DistanceTo(cursor) > 6)
                {
                    var rect = new Rect2(start, cursor - start).Abs();
                    bool Inside(Vector2 at) => rect.HasPoint(at) && InField(at);
                    session.Select(view.Own.Where(p => p.Kind.Mobile() && p.Ready(view.Tick) &&
                        Inside(Marker(p))).Select(p => p.Id), button.ShiftPressed);
                }
                else if (OnMap(cursor))
                {
                    var piece=AtCursor(view.Own);
                    if (piece==null && Commands.Units.Length>0)
                        firstClick=new(cursor,[..session.Selection]);
                    SelectPiece(piece,button.ShiftPressed);
                }
            }
            // Releasing the minimap click alone is not a request to pan.
            if (!button.Pressed && button.ButtonMask==0 && trip==null)
                RearmEdge();
            hud.QueueRedraw();
        }
    }

    private void MouseDown(InputEventMouseButton button)
    {
        var first=firstClick!=null && firstClick.At.DistanceTo(cursor)<=12 ? firstClick : null;
        firstClick=null;
        if (button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            if (!Inspecting && !OnMap(cursor))
            {
                if (InSidebar(cursor))
                {
                    ScrollSidebar(button.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
                    PreviewProduction();
                }
                return;
            }
            float amount = button.ButtonIndex == MouseButton.WheelUp ? -.08f : .08f;
            RequestZoom(amount * button.Factor,cursor);
            return;
        }
        StopCamera();
        if (Inspecting)
        {
            if (button.ButtonIndex == MouseButton.Left && ResultsButton.HasPoint(cursor))
                EndInspection();
            return;
        }
        if (session.Planning && attackOpen)
        {
            if (OverRouteLabel) return;
            if (button.ButtonIndex==MouseButton.Left && !button.CtrlPressed && AttackClick(button.ShiftPressed)) return;
            if (AttackBox.HasPoint(cursor)) return;
        }
        bool doubleTarget=DoubleTarget(button,first);
        bool right = doubleTarget || button.ButtonIndex == MouseButton.Right || button.ButtonIndex == MouseButton.Left && button.CtrlPressed;
        if (!right && button.ButtonIndex != MouseButton.Left)
            return;
        if (session.Planning && PlanBar.HasPoint(cursor))
        {
            if (!right) PlanClick();
            return;
        }
        if (BridgeClick(right)) return;
        if (!right && FireDrill && RollingClick()) return;
        if (!right && (HollowDrill || LinkDrill) && DrillClick()) return;
        if (right && (blueprint != null || Targeting))
        {
            DiscardPlot();
            return;
        }
        if (!right && Exercise!=null && SlowButton.HasPoint(cursor))
        {
            slow = !slow;
            if (slow) session.Attempt!.Assist();
            hud.QueueRedraw();
            return;
        }
        if (!right && CanSwitch && SideButton.HasPoint(cursor))
        {
            SwitchSide();
            return;
        }
        if (BuildingMenuClick(right,button.DoubleClick) || TrainingClick(right) || PanelClick(button,right) ||
            OrderClick(right) || ReinforcementClick(right))
            return;
        if (!right && AutonomyButton.HasPoint(cursor))
        {
            ToggleAutonomy();
            return;
        }
        if (right && DirectBarrage)
        {
            if (MiniMap.HasPoint(cursor)) GiveOrder(MiniCell(),true,AppendOrder);
            else if (OnMap(cursor)) GiveOrder(RightPoint(),true,AppendOrder);
            return;
        }
        if (WinterClick(right,button.ShiftPressed)) return;
        int? clickedZone=doubleTarget ? first?.Zone ?? ZoneAt(cursor) : ZoneAt(cursor);
        if (clickedZone is int zone && !Targeting)
        {
            if (!right && Commands.Units.Length>0) firstClick=new(cursor,[..session.Selection],zone);
            if (right)
                Issue(ButtonFor(OrderKind.Capture) with { Scope=UnitScope.Ground },zone,AppendOrder);
            else if (MiniMap.HasPoint(cursor))
                MapTrip(Location.Zones[zone].Cell);
            else
                Center(Location.Zones[zone].Cell);
            return;
        }
        if (!right && KeyButton.HasPoint(cursor))
        {
            Help?.Invoke();
            return;
        }
        if (PauseButton.HasPoint(cursor))
        {
            if (session.Planning) EndPlan(true);
            else Pause();
            return;
        }
        if (MiniMap.HasPoint(cursor))
        {
            var cell = MiniCell();
            if (Targeting)
                PlotPoint(cell);
            else if (right)
                GiveOrder(cell,button.AltPressed,AppendOrder);
            else
                MapTrip(cell);
            return;
        }
        if (!right && SelectedOccupant is Piece occupant && ExitHouseButton.HasPoint(cursor))
        {
            ExitHouse(occupant);
            return;
        }
        if (ShowStances && SelectedOccupant == null && !right)
            for (int i = 0; i < Stances.Length; i++)
                if (StanceButton(i).HasPoint(cursor))
                {
                    SetPosture(Stances[i].Mode);
                    return;
                }
        if (!OnMap(cursor))
            return;
        if (!right && !Targeting && HoveredBattery is int batteryNumber)
            PickBattery(batteryNumber,button.ShiftPressed,button.DoubleClick);
        else if (!right && !Targeting && HoveredPlatoon is int number)
            PickPlatoon(number,button.ShiftPressed,button.DoubleClick);
        else if (Targeting)
            PlotPoint(PlotHover);
        else if (blueprint is Kind type)
            PlaceBuilding(type,hover,button.ShiftPressed);
        else if (doubleTarget)
            GiveOrder(RightPoint(),button.AltPressed,AppendOrder);
        else if (right)
            StartFieldOrder(button);
        else if (button.DoubleClick && AtCursor(view.Own) is { PlatoonNumber:int memberOf })
            PickPlatoon(memberOf,button.ShiftPressed,false);
        else
            drag = cursor;
    }

    private System.Collections.Immutable.ImmutableArray<Cell> previewTrench = [];
    private bool TrenchHover => !Stopped && blueprint==null && assisting==null && (plotting is null or OrderKind.Assault || TrenchFire(hover)) && drag==null &&
        Battle.EnemyTrench(Location,Player,hover);
    private bool SelectedAttacker(Piece p) => plotList==UnitScope.Artillery
        ? p.Kind.Artillery() && session.Selection.Contains(p.Id) && p.Commandable(view.Tick)
        : Commands.Assault.Contains(p.Id);
    private bool CanOrderAssault => TrenchHover && (plotList==UnitScope.Artillery
        ? view.Own.Any(SelectedAttacker) : Commands.Assault.Count>0);
    private bool InTrenchRange(Piece p) => !p.Kind.Artillery() ||
        previewTrench.Any(c=>p.Stats.Reaches(p.Cell,c));

    private bool CanAttackHouses => view.Own.Any(p =>
        p.Stats.Power > 0 && p.Ready(view.Tick) && session.Selection.Contains(p.Id));

    private Cell? HouseAtCursor()
    {
        if (!OnMap(cursor))
            return null;
        foreach (var member in view.Own.Concat(view.Contacts))
            if (member.Garrisoned && Screen(member.Cell).Y >= Header-Pixels*.2f &&
                OccupantBadge(member,session.Selection.Contains(member.Id)).HasPoint(cursor))
                return member.Cell;
        if (overhead)
            return view.Houses.ContainsKey(hover) ? hover : null;
        // At an oblique angle the front windows can project onto the next
        // row. Test the occupied facade before falling back to the tile.
        foreach (var member in view.Own.Concat(view.Contacts))
        {
            if (!member.Garrisoned)
                continue;
            var offset = (cursor-Screen(member.Cell))/Pixels;
            if (Mathf.Abs(offset.X) < .41f && offset.Y is > -.32f and < .17f)
                return member.Cell;
        }
        if (view.Houses.ContainsKey(hover))
            return hover;
        Cell? hit = null;
        float best = .45f * Pixels;
        foreach (var (cell, hp) in view.Houses)
        {
            if (hp == 0)
                continue;
            var delta = cursor - Screen(cell);
            float top = hp*3 <= Buildings.HouseHealth ? .31f : .63f;
            float distance = new Vector2(delta.X, delta.Y+Pixels*top*.62f).Length();
            if (distance < best)
            {
                hit = cell;
                best = distance;
            }
        }
        return hit;
    }

    internal Rect2 FieldArea => new(LeftEdge,Header,Size.X-LeftEdge,BottomEdge-Header);
    // Render behind the separate plates. Keep framing centred on the
    // unobstructed rectangle, but allow orders below the last sidebar row.
    private Rect2 RenderArea => new(0,0,Size.X,BottomEdge+5);
    private Rect2 FieldBounds => new(0,Header,Size.X,BottomEdge-Header);
    private bool InField(Vector2 p) => FieldBounds.HasPoint(p) && (p.X>=LeftEdge || !VisibleRail.HasPoint(p));
    private bool OnMap(Vector2 p) => InField(p) && !(BridgePanelVisible && BridgePanel.HasPoint(p)) && !(attackOpen && session.Planning && AttackBox.HasPoint(p)) &&
        (Inspecting || !FoldButton.HasPoint(p) && !MenuArea.HasPoint(p) && !OverBuildingMenu(p));
    internal Vector2 Screen(Cell cell) => camera.UnprojectPosition(new(cell.X, view.Ground(cell), cell.Y));
    internal Vector2 Marker(Piece p) => camera.UnprojectPosition(troops.Position(p, view));

    private Piece? AtCursor(System.Collections.Generic.IEnumerable<Piece> units)
    {
        if (!OnMap(cursor))
            return null;
        if (HouseAtCursor() is Cell cell && view.Occupant(cell) is Piece member &&
            units.Any(p => p.Id == member.Id))
            return member;
        // The envelope projects several tiles away from its mooring at shallow zoom.
        float Distance(Piece p)
        {
            if (p.Garrisoned)
                return float.MaxValue;
            if (p.Flight != null)
                return Marker(p).DistanceTo(cursor);
            if (p.Kind != Kind.Balloon)
            {
                var feet=Marker(p);
                float body=(feet - new Vector2(0, overhead ? 0 : Pixels * .18f)).DistanceTo(cursor);
                // During a passage the other squad's torso can lie over the
                // selection ring. A click at either squad's feet picks it too.
                return p.Kind.GroundTroop() ? Mathf.Min(body,feet.DistanceTo(cursor)) : body;
            }
            // Project the tilted long axis of the envelope into this view.
            var center = troops.Position(p, view);
            var at = camera.UnprojectPosition(center);
            var axis = camera.UnprojectPosition(center + new Vector3(1, .161f, 0)) - at;
            var delta = (cursor - at).Rotated(-axis.Angle());
            float hull = new Vector2(delta.X * .57f / Mathf.Max(.38f, axis.Length() / Pixels),
                delta.Y * 1.56f).Length();
            return Mathf.Min(hull, Screen(p.Cell).DistanceTo(cursor));
        }
        return units.Where(p => !p.Underground(view.Tick) && (p.Flight == null || p.Ready(view.Tick)))
            .Select(p => (Unit: p, Distance: Distance(p)))
            .Where(item => item.Distance < Pixels * (item.Unit.Flight is { OnGround: true } ? .296f : .59f)
                || item.Unit.Occupies(hover) && item.Unit.Flight == null && item.Unit.Kind != Kind.Balloon)
            .OrderBy(item => item.Distance).FirstOrDefault().Unit;
    }

    private Vector3 GroundPoint(Vector2 position, bool detail = false) =>
        landscape.Intersect(camera.ProjectRayOrigin(position),camera.ProjectRayNormal(position),detail);

    private Cell Pick(Vector2 position)
    {
        var board = Location.Board;
        bool construction = blueprint is Kind building && !building.Mobile();
        var point = GroundPoint(position,!construction);
        int column = Mathf.RoundToInt(point.X), row = Mathf.RoundToInt(point.Z);
        var best = board.Contains(new(column,row)) ? new Cell(column,row) : new Cell(-1,-1);
        if (construction) return best;
        // A bank can obscure the floor at shallow angles. Keep a direct
        // click on a cell marker reliable, including after a breach.
        float distance = Pixels*.14f;
        for (int x = column - 2; x <= column + 2; x++)
        for (int y = row - 2; y <= row + 2; y++)
        {
            var cell = new Cell(x, y);
            if (!board.Contains(cell))
                continue;
            float current = position.DistanceTo(Screen(cell));
            if (current < distance)
            {
                best = cell;
                distance = current;
            }
        }
        return best;
    }
}
