using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class Main
{
    internal Rect2 BuildingSlot(int index) => SidebarRow(FirstBuilding+index-firstRow);
    internal bool BuildMenuVisible => cards.IsVisibleInTree();
    internal string ChosenPreset => PresetName;
    internal int PlannedSquads => draft.Roster.Length;

    internal void CheckPresetStorage()
    {
        const string path="user://zugvorlagen-test.cfg";
        if (!Sounds.IsTest) throw new Exception("Testlauf erwartet");
        var saved=new PlatoonPreset("Eigener Zug",draft.Roster);
        var book=new PlatoonBook();
        book.Presets.Add(saved);
        if (!book.Save(path)) throw new Exception("Zugvorlage speichern");
        var loaded=new PlatoonBook();
        loaded.Load(path);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
        if (loaded.Presets.Last().Name!=saved.Name ||
            !loaded.Presets.Last().Roster.SequenceEqual(saved.Roster)) throw new Exception("Zugvorlage laden");
    }

    internal void EnterPresetName(string text)
    {
        if (!planName.Visible || !planName.HasFocus()) throw new Exception("Namensfeld ohne Fokus");
        planName.Text=text;
    }

    internal BuildMenuLayout CheckBuildMenu(Kind kind)
    {
        if (BuildingMenu is not BuildMenuLayout menu || menu.Site.Kind!=kind ||
            !FieldArea.Encloses(menu.Bounds) || menu.Bounds.Intersects(MiniMap) ||
            OnMap(menu.Bounds.GetCenter()) || OnMap(menu.Bounds.Position))
            throw new Exception($"Baumenü für {kind} fehlt oder überlappt bei {Size}");
        for (int i=0;i<menu.Rows;i++)
        {
            var row=menu.Row(i);
            if (!menu.Bounds.Encloses(row) || menu.Close.Intersects(row) ||
                i>0 && menu.Row(i-1).Intersects(row))
                throw new Exception($"Baumenü {kind} · Zeile {i}");
            for (int q=0;q<menu.Buttons;q++)
                if (!row.Encloses(menu.Button(i,q)) || q>0 && menu.Button(i,q-1).Intersects(menu.Button(i,q)))
                    throw new Exception($"Baumenü {kind} · Menge {q} in Zeile {i}");
        }
        return menu;
    }

    internal Rect2 RecruitButton(int i,int q)
    {
        if (TrainingAnchor()!=null) return ReinforcementButton(i,q);
        if (TrainingPost is not Piece post) throw new Exception("Kein Produktionsgebäude gewählt");
        return CheckBuildMenu(post.Kind).Button(i,q);
    }

    // Let two production lines run for five ticks. Extra rendered frames
    // between ticks must not rebuild the sidebar.
    internal async Task CheckProductionFrames()
    {
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        int draws=0, menus=0, start=view.Tick;
        void Count() => draws++;
        void CountMenu() => menus++;
        bool input=IsProcessingUnhandledInput();
        SetProcessUnhandledInput(false);
        groups.Draw+=Count;
        cards.Draw+=CountMenu;
        try
        {
            for (int i=0; i<80; i++)
            {
                // Keep the display awake without sending mouse events to the HUD.
                Motion?.Invoke();
                _Process(Session.StepSeconds/16);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
        }
        finally
        {
            groups.Draw-=Count;
            cards.Draw-=CountMenu;
            SetProcessUnhandledInput(input);
        }
        if (draws!=5 || menus>draws || view.Tick-start!=5)
            throw new Exception($"Produktionsanzeige · {draws} Leiste, {menus} Menü in {view.Tick-start} Schritten");
        GD.Print($"PRODUKTIONSANZEIGE OK · {draws} Leiste, {menus} Menü in 80 Bildern");
    }
}

public partial class Lobby
{
    private async Task CheckBuildings(Main active,bool capture)
    {
        var match=active.Current;
        Vector2 Row(int index) => active.BuildingSlot(index).GetCenter();
        Vector2 Icon(int index) => active.BuildingSlot(index).Position+new Vector2(21,19);
        void Move(Vector2 point)
        {
            using var motion=new InputEventMouseMotion { Position=point, GlobalPosition=point };
            GetViewport().PushInput(motion,true);
        }
        Piece Site(Kind kind) => match.View.Own.Single(p=>p.Kind==kind);
        Cell Ground(Kind kind) => active.Location.Board.Cells().OrderBy(c=>c.Distance(active.Location.Base(match.Player)))
            .First(c=>Battle.PlacementError(match.View,kind,c)==null);

        Move(Row(0));
        await Drawn();
        Require(active.BuildMenuVisible && active.CheckBuildMenu(Kind.HQ).Anchor==Row(0).Y &&
            match.Selection.Count==0,"HQ-Menü über der Zeile ohne Klick");
        if (capture) await Capture($"{active.Location.Name}-HQ-Vorschau");
        Move(Row(1));
        await Drawn();
        Require(!active.BuildMenuVisible && active.BuildingMenu==null && match.Selection.Count==0,
            "Leerer Bauplatz ohne Menü und ohne Auswahl");
        Click(active.Marker(match.View.Own.First(p=>p.Kind.GroundTroop())));
        Move(Icon(0));
        Require(active.BuildingMenu?.Site.Kind==Kind.HQ && match.Selection.Count==1,"Vorschau bei ausgewähltem Trupp");
        Press(Key.Escape);
        Require(active.BuildingMenu==null && match.Selection.Count==0 && !match.Match.Paused,
            "Esc hebt die Truppauswahl auch über dem HQ auf");
        Click(Row(0));
        Require(match.Selection.SetEquals([Site(Kind.HQ).Id]),"HQ aus der Seitenleiste");
        Click(active.FoldButton.GetCenter());
        var folded=active.CheckBuildMenu(Kind.HQ);
        Require(folded.Anchor==null && !folded.Bounds.Intersects(active.FoldButton),"Baumenü bei eingeklappter Leiste");
        Click(active.FoldButton.GetCenter());
        Click(active.CheckBuildMenu(Kind.HQ).Close.GetCenter());
        Require(active.BuildingMenu==null && !match.Match.Paused,"Baumenü schließen");
        Click(Row(0));
        var card=active.CheckBuildMenu(Kind.HQ).Row(0).GetCenter();
        Click(card);
        Click(card,twice:true);
        Require(active.BuildingMenu==null && !match.View.Own.Any(p=>p.Kind==Kind.Barracks),
            "Doppelklick auf Baukarte platziert nichts unter dem Menü");
        Click(active.Screen(Ground(Kind.Barracks)));
        Click(Row(2));
        Click(Row(2),twice:true);
        Click(active.Screen(Ground(Kind.Factory)));
        Require(match.View.Own.Count(p=>p.Kind==Kind.Factory)==1,"Bauvorschau nach Doppelklick");
        var barracks=Site(Kind.Barracks);
        active._Process(4);
        Move(Icon(1));
        Require(active.BuildingMenu==null,"Keine Vorschau während des Baus");
        Click(Row(1));
        Press(Key.Key1);
        Require(active.BuildingMenu==null && match.View.Training.Count==0 && active.Progress(barracks) is { Seconds:4,Fraction:.5f },
            "Baustelle ohne Produktion");
        active._Process(8);
        var factory=Site(Kind.Factory);
        Move(Row(2));
        await Drawn();
        var menu=active.CheckBuildMenu(Kind.Factory);
        Require(active.BuildMenuVisible && match.Selection.SetEquals([barracks.Id]),"Vorschau verändert keine Auswahl");
        Move(Icon(2));
        Move(new(active.BuildingSlot(1).End.X-12,Row(1).Y));
        active._Process(.15);
        Require(active.BuildingMenu?.Site.Id==barracks.Id,"Zeiger bleibt auf der benachbarten Zeile stehen");
        Move(Icon(2));
        var target=menu.Button(0,0).GetCenter();
        Move(Icon(2).Lerp(target,.75f));
        Move(target);
        Require(active.BuildingMenu==menu,"Diagonal von der Fabrik über die Kasernenzeile zum ersten Angebot");
        Move(active.BuildingSlot(2).End-Vector2.One);
        Move(new(active.BuildingSlot(2).End.X+1,Row(2).Y));
        Move(new(menu.Bounds.Position.X-2,Row(2).Y));
        Move(menu.Button(2,0).GetCenter());
        Require(active.BuildingMenu==menu,"Weg von der Fabrik ins Baumenü");
        var camera=active.CameraState;
        Click(menu.Row(0).GetCenter(),MouseButton.WheelUp);
        active.AdvanceCamera(.055f);
        Click(menu.Button(1,1).GetCenter(),MouseButton.Right);
        Click(menu.Row(1).GetCenter());
        Require(match.Selection.SetEquals([barracks.Id]) && active.CameraState==camera && match.View.Training.Count==0,
            "Keine Kartenbewegung und keine Bestellung neben den Mengen oder im alten Baubereich");
        Click(menu.Button(2,0).GetCenter());
        Move(Row(1));
        await Drawn();
        Require(active.BuildMenuVisible && active.BuildingMenu?.Site.Id==barracks.Id,"Kaserne über der Zeile");
        Move(Icon(1));
        Require(active.CheckBuildMenu(Kind.Barracks).Rows==2 && match.Selection.SetEquals([factory.Id]),
            "Kaserne mit zwei Einzelangeboten bei ausgewählter Fabrik");
        Move(menu.Bounds.End+Vector2.Right*12);
        Click(active.MiniMap.End+new Vector2(115,-10));
        Require(active.BuildingMenu==menu,"Zurück zur ausgewählten Fabrik");
        Require(active.Progress(factory) is { TicksLeft:null,Fraction:0 } heavy && heavy.Product==Kind.Heavy.Info(),
            "Warten auf Nachschub");
        if (capture) await Capture($"{active.Location.Name}-Waffenfabrik");
        Click(menu.Close.GetCenter());
        Require(active.BuildingMenu==null && match.Selection.SetEquals([factory.Id]),"Nur das Baumenü schließen");
        Click(active.BatchRect(0).GetCenter(),MouseButton.Right);
        Require(active.Progress(factory)==null,"Storno bei geschlossenem Baumenü");
        AdvanceWithoutAttack(active,35);
        Click(Row(2));
        Click(active.RecruitButton(0,0).GetCenter());
        Click(Row(1));
        Click(active.RecruitButton(0,1).GetCenter());
        Click(Row(0));
        if (capture) await active.CheckProductionFrames();
        else active._Process(1.25);
        Require(match.Selection.SetEquals([Site(Kind.HQ).Id]) &&
            active.Progress(barracks) is { Seconds:4,Fraction:.25f } pioneer && pioneer.Product==Kind.Pioneer.Info() &&
            active.Progress(factory) is { Seconds:6 } light && light.Product==Kind.Light.Info() &&
            match.View.Training[barracks.Id].Count==5,
            "Zwei unabhängige Fortschrittsanzeigen bei gewähltem HQ");
        Press(Key.Space);
        var paused=active.Progress(factory);
        active._Process(5);
        Require(active.Progress(factory)==paused,"Produktion in Pause");
        Press(Key.Space);
        if (capture) await Capture($"{active.Location.Name}-Produktion");
        active._Process(3.75);
        Require(active.Progress(barracks) is { Seconds:5,Fraction:0 } && match.View.Training[barracks.Id].Count==4,
            "Nächste Einheit startet mit leerem Balken");
        Click(Row(1));
        Click(active.BatchRect(0).GetCenter()+Vector2.Right*36);
        Require(active.Progress(barracks)==null,"Balken nach Storno");
        active._Process(3);
        Require(active.Progress(factory)!=null && match.View.Batteries is [{ Kind:Kind.Light,Pending:3 }],
            "Erste Ausfahrt der leichten Batterie");
        Require(match.Match.CancelTraining(match.Player,factory.Id,0,true),"Rest der Batterie stornieren");
        int supply=match.View.Supply;
        Press(Key.Key1,ctrl:true);
        Press(Key.O,meta:true);
        Press(Key.P,alt:true);
        Require(match.View.Training.Count==0 && match.View.Supply==supply,"Keine Bestellung über Systemkürzel");

        Press(Key.Backspace,meta:true);
        Require(match.Selection.SetEquals([barracks.Id]) && Site(Kind.Barracks).Id==barracks.Id,
            "Kein Abriss mit Cmd + Rückschritt");
        Press(Key.Delete);
        Require(!match.View.Own.Any(p=>p.Kind==Kind.Barracks),"Kaserne abgerissen");
        int missing=Kind.Barracks.Info().Cost-match.View.Supply;
        if (missing>0) AdvanceWithoutAttack(active,(missing+Battle.BaseIncome-1)/Battle.BaseIncome);
        Require(!match.Ended && match.View.Supply>=Kind.Barracks.Info().Cost,"Nachschub für den Neubau");
        Click(Row(1));
        var spot=Ground(Kind.Barracks);
        Click(active.Screen(spot));
        var rebuilt=Site(Kind.Barracks);
        Require(rebuilt.Id!=barracks.Id && rebuilt.Cell==spot,"Neubau über freie Kasernenzeile");
        active._Process(Kind.Barracks.Info().Seconds);
        Require(Site(Kind.Barracks).Id==rebuilt.Id && rebuilt.Ready(match.View.Tick),"Neue Kaserne fertig");
        Click(Row(1),twice:true);
        for (int i=0;i<=active.BatchSlots;i++) Press(i%2==0 ? Key.P : Key.Y);
        Click(Row(2));
        int orders=Math.Min(Battery.Limit-match.View.Batteries.Length,active.BatchSlots+1);
        for (int i=0;i<orders;i++) Press(i%2==0 ? Key.Key6 : Key.Key7);
        await Drawn();
        Require(match.View.Training[rebuilt.Id].Batches.Length==active.BatchSlots+1 &&
            match.View.Training[factory.Id].Batches.Length==orders,"Unabhängige Warteschlangen bis zum Batterielimit");
        Click(active.Marker(rebuilt));
        await Drawn();
        Require(match.Selection.SetEquals([rebuilt.Id]),"Kaserne auf der Karte nach Fabrikauswahl");
        Click(active.BatchRect(0).GetCenter(),MouseButton.Right);
        Require(match.View.Training[rebuilt.Id].Current==Kind.Medic &&
            match.View.Training[factory.Id].Batches.Length==orders,
            "Storno am Anfang der neu gewählten Warteschlange");
        await CheckPlans(active,rebuilt,capture);
        GD.Print($"GEBÄUDE UND PRODUKTION OK {active.Location.Name} {match.Player}");
    }

    private async Task CheckPlans(Main active,Piece school,bool capture)
    {
        var match=active.Current;
        TrainingLine Line()=>match.View.Training[school.Id];
        int tick=match.View.Tick, count=Line().Count;
        Click(active.CheckBuildMenu(Kind.Barracks).Plan.GetCenter());
        Press(Key.Key1);
        active._Process(1);
        Require(active.PlannerOpen && match.View.Tick==tick && Line().Count==count,"Zugplanung hält das Spiel an");
        if (capture) await Capture($"{active.Location.Name}-Zugvorlage");
        Click(active.PresetButton.GetCenter());
        Click(active.NewRoster.GetCenter());
        Click(active.PlanSubmit.GetCenter());
        Require(active.PlannerOpen && Line().Count==count,"Leere Aufstellung nicht als Einzelauftrag ausführen");
        Click(active.AdjustButton(1,true).GetCenter());
        Click(active.AdjustButton(1,true).GetCenter());
        Click(active.AdjustButton(3,true).GetCenter());
        Click(active.PlanFill.GetCenter());
        Click(active.AdjustButton(2,true).GetCenter());
        Click(active.AdjustButton(2,true).GetCenter());
        Click(active.PlanFree.GetCenter());
        Click(active.PlanSave.GetCenter());
        await Frame();
        active.EnterPresetName("Grabenzug");
        Click(active.NameSave.GetCenter());
        active.CheckPresetStorage();
        Click(active.PlanSubmit.GetCenter());
        Require(active.PlannerOpen && Line().Batches.Last().Plan is { TakeFree:true } plan &&
            plan.Roster.Length==12 && plan.Roster.Count(k=>k==Kind.Infantry)==7 &&
            plan.Roster.Count(k=>k==Kind.Pioneer)==2,"Spezialisten ersetzen Infanterie im Plan");
        Click(active.PlanSubmit.GetCenter());
        active._Process(1);
        Require(active.PlannerOpen && match.View.Tick==tick && Line().Count==count+2 &&
            Line().Batches[^1].Plan==Line().Batches[^2].Plan,"Gleichen Zug erneut in Pause bestellen");
        Press(Key.Escape);
        await Drawn();
        Click(active.BatchRect(active.BatchSlots-1).GetCenter(),MouseButton.Right);
        await Drawn();
        Click(active.CheckBuildMenu(Kind.Barracks).Plan.GetCenter());
        Require(active.ChosenPreset=="Grabenzug" && active.PlannedSquads==12,"Vorlage der laufenden Partie");
        Press(Key.Escape);
        int? deadline=Line().ReadyAt;
        Click(active.BatchRect(active.BatchSlots-1).GetCenter());
        Click(active.PresetButton.GetCenter());
        Click(active.PresetRow(1).GetCenter());
        Click(active.PlanSubmit.GetCenter());
        Require(Line().ReadyAt==deadline && Line().Batches.Last().Plan is { Roster.Length:12 } updated && updated.Roster.Count(k=>k==Kind.Pioneer)==1,
            "Auftrag auf Schützenzug umstellen");
        Click(active.BatchRect(active.BatchSlots-1).GetCenter());
        Click(active.PresetButton.GetCenter());
        Click(active.PresetRow(PlatoonBook.FirstCustom).GetCenter());
        Click(active.PlanSubmit.GetCenter());
        Require(Line().Batches.Last().Plan?.Roster.Count(k=>k==Kind.Pioneer)==2,"Gespeicherte Vorlage abrufen");
        Click(active.BatchRect(active.BatchSlots-1).GetCenter(),MouseButton.Right);
        Require(Line().Count==count,"Zugplan per Rechtsklick stornieren");
        GD.Print("ZUGVORLAGEN OK");
    }

    private async Task CheckLine(Main active, bool capture)
    {
        var match = active.Current;
        var view = match.View;
        var home = view.Map.Base(view.Side);
        var path = view.Board.Cells().Where(c=>c.Within(home,Battle.BaseRadius))
            .OrderBy(c=>c.Distance(home))
            .Select(c=>Battle.ConstructionPath(c,new(c.X+2,c.Y+3)))
            .First(cells=>cells.All(c=>Battle.SectionError(view,Kind.Sandbags,c)==null));
        if (capture) ScrollMap(active,path[2],MouseButton.WheelUp,14);
        Press(Key.Key4);
        Click(active.Screen(path[0]));
        Press(Key.Escape);
        if (match.View.Supply!=view.Supply || match.View.Lines.Count!=0 || match.Match.Paused)
            throw new Exception("Abbruch der Baulinie");
        Press(Key.Key4);
        var from=active.Screen(path[0]);
        var to=active.Screen(path[^1]);
        using var down=new InputEventMouseButton { ButtonIndex=MouseButton.Left, Pressed=true, Position=from, GlobalPosition=from };
        GetViewport().PushInput(down,true);
        using var drag=new InputEventMouseMotion { Position=to, GlobalPosition=to,
            Relative=to-from, ButtonMask=MouseButtonMask.Left };
        GetViewport().PushInput(drag,true);
        await Frame();
        if (capture) await Capture($"{active.Location.Name}-Baulinie");
        using var up=new InputEventMouseButton { ButtonIndex=MouseButton.Left, Position=to, GlobalPosition=to };
        GetViewport().PushInput(up,true);
        if (match.View.Supply!=view.Supply-Kind.Sandbags.Info().Cost ||
            match.View.Lines.SingleOrDefault()?.Pending.SequenceEqual(path.Skip(1))!=true)
            throw new Exception("Abschnitte oder Preis nach Ziehen der Baulinie");
        active._Process(Kind.Sandbags.Info().Seconds*path.Length);
        if (match.View.Own.Count(p=>p.Kind==Kind.Sandbags && p.Ready(match.View.Tick))!=path.Length)
            throw new Exception("Unvollständige Baulinie");
        GD.Print($"BAULINIE OK {active.Location.Name} {match.Player}");
    }

    private async Task CheckTraining(Main active, Cell site, bool capture)
    {
        var match = active.Current;
        Press(Key.N);
        Click(active.Screen(site));
        active._Process(Kind.Barracks.Info().Seconds);
        int id = match.View.Own.Single(p=>p.Kind==Kind.Barracks && p.Cell==site).Id;
        Click(active.Screen(site));
        int supply = match.View.Supply;
        foreach (var key in new[]{Key.G,Key.Key1,Key.Key2,Key.Key3}) Press(key);
        Require(match.Selection.SetEquals([id]) && match.View.Supply==supply && !match.View.Training.ContainsKey(id),
            "Keine Einzelaufträge für Kampftrupps oder Ausrückwahl in der Kaserne");
        void Add(int row, int column) => Click(active.RecruitButton(row,column).GetCenter());
        Add(0,2);
        Add(1,1);
        Add(0,0);
        Add(0,0);
        if (!match.View.Training.TryGetValue(id,out var line) || !line.Batches.SequenceEqual(
            [new Batch(Kind.Pioneer,10),new Batch(Kind.Medic,5),new Batch(Kind.Pioneer,2)]) ||
            match.View.Supply!=supply-Kind.Pioneer.Info().Cost)
            throw new Exception("Ausbildung über die Kasernenleiste fehlgeschlagen");
        active._Process(1.5);
        if (capture)
        {
            Press(Key.C);
            ScrollMap(active,site,MouseButton.WheelUp,10);
            active._Process(0);
            await Frame();
            await Capture($"{active.Location.Name}-Kaserne");
        }
        Click(active.BatchRect(2).GetCenter(),MouseButton.Right);
        if (match.View.Training[id].Count!=16)
            throw new Exception("Einzelstorno");
        Click(active.BatchRect(2).GetCenter()+Vector2.Right*36);
        if (match.View.Training[id].Count!=15)
            throw new Exception("Sammelstorno");
        Press(Key.Escape);
        Press(Key.Y);
        if (match.View.Training[id].Count!=15) throw new Exception("Bestellung ohne eigene Auswahl");
        Click(active.Screen(site));
        Press(Key.Y);
        if (match.View.Training[id].Batches[^1]!=new Batch(Kind.Medic,6))
            throw new Exception("Sanitäter über Kurztaste");
        Press(Key.Escape);
        GD.Print($"KASERNE OK {active.Location.Name} {match.Player}");
    }

    private async Task CheckPlatoon(Main active, Cell site)
    {
        var match = active.Current;
        Press(Key.H);
        Press(Key.N);
        Click(active.Screen(site));
        active._Process(8);
        Click(active.Screen(site));
        PickByNumber(Key.Key2);
        Require(match.Selection.SetEquals(match.View.Members(2).Select(p=>p.Id)) && match.View.Training.Count==0,
            "Z + 2 in der Kaserne");
        Click(active.Screen(site));
        int barracks=match.View.Own.Single(p=>p.Kind==Kind.Barracks).Id;
        Require(match.Match.PlanPlatoon(match.Player,barracks,new([Kind.Infantry,Kind.Medic]))==null,
            "Zug mit Infanterie und Sanitäter bestellen");
        active._Process(Session.StepSeconds);
        Require(active.Progress(match.View.Own.Single(p=>p.Id==barracks)) is { } preparation &&
            preparation.Product==Batch.Preparation && preparation.TicksLeft==Batch.Preparation.BuildTicks-1,
            "Die laufende Zugaufstellung muss in beiden Leisten erscheinen");
        await Frame();
        await Capture("Ausbildung-Zug");
        Press(Key.Escape);
        active._Process(22);
        Require(match.Match.Disband(match.Player,4)==null,"Ausgebildete Trupps freigeben");
        active._Process(Session.StepSeconds);
        Press(Key.Q);
        for (int i=0;i<3;i++)
            Click(active.SidebarRow(i).GetCenter(),shift:true);
        void Menu() => Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
        Menu();
        Click(active.ManagementEntry(Main.Management.Enlist).GetCenter());
        if (match.View.Platoons.Length!=4 || match.View.Members(4).Count()!=2)
            throw new Exception("Zugbildung per Menü");
        Press(Key.Z);
        active._Process(3);
        if (match.View.Platoons[3].Order?.Task!=Mission.Capture)
            throw new Exception("Zugauftrag per Z");
        Menu();
        await Frame();
        await Capture("Zug");
        Click(active.ManagementEntry(Main.Management.Disband).GetCenter());
        if (match.View.Platoons.Length!=3 || match.View.Own.Count(p=>p.Kind.GroundTroop() && p.PlatoonNumber==null)!=2)
            throw new Exception("Zug auflösen");
        Vector2 Free(Kind kind) => active.Marker(match.View.Own.Single(p=>p.Kind==kind && p.PlatoonNumber==null));
        await Frame();
        Click(Free(Kind.Infantry));
        Menu();
        Click(active.ManagementEntry(Main.Management.Enlist).GetCenter());
        var group=match.View.Platoons.Last();
        Require(group.Number==4 && match.View.Members(4).Count()==1,"Zug mit einem Trupp bilden");
        Click(active.RecruitButton(0,2).GetCenter());
        Require(match.View.Pending(4,Kind.Infantry)==11 && match.Match.CancelTraining(match.Player,barracks,0,true),
            "Elf freie Plätze bestellen und stornieren");
        active._Process(Session.StepSeconds);
        Press(Key.Key1);
        Click(active.RecruitButton(3,1).GetCenter());
        Require(match.View.Pending(4,Kind.Infantry)==1 && match.View.Pending(4,Kind.Pioneer)==5,
            "Ausbildung für einen Zug");
        await Frame();
        await Capture("Zugauftrag");
        Require(active.BuildingMenu==null,"Zugauftrag ohne Gebäudeauswahl");
        var fourth=active.SidebarRow(3).GetCenter();
        Click(Free(Kind.Medic));
        Click(fourth,MouseButton.Right,shift:true);
        Require(match.View.Members(group.Number).Count()==2,"Zuweisung über Zugzeile");
        Click(fourth,twice:true);
        active.CheckSection(Main.OrderMenu.General,"Vorrücken","Angreifen","Deckung","Halten","Rückzug");
        Click(active.ListButton(Main.OrderMenu.General).GetCenter());
        Click(active.ManagementEntry(Main.Management.Defend).GetCenter());
        active._Process(32);
        if (match.View.Platoons.Last().Order?.Task!=Mission.Defend ||
            match.View.Members(group.Number).Count()!=8 || !match.Selection.SetEquals(match.View.Members(group.Number).Select(p=>p.Id)))
            throw new Exception("Zugverteidigung mit Nachschub");
        Click(fourth,twice:true);
        await Frame();
        await Capture("Verteidigung");

        // Four remaining slots, then the original full platoon case in area A.
        Click(active.RecruitButton(0,1).GetCenter());
        var zone = active.Location.Zones[0].Cell;
        match.Command(zone);
        active._Process(110);
        Click(active.ListButton(Main.OrderMenu.General).GetCenter());
        Click(active.ManagementEntry(Main.Management.Defend).GetCenter());
        active._Process(30);
        var defenders = match.View.Members(group.Number).ToArray();
        int craters = defenders.Count(p=>active.Location.Crater(p.Cell));
        if (defenders.Length!=12 || defenders.Select(p=>p.Cell).Distinct().Count()!=12 ||
            match.View.Platoons.Last().Order is not { Task:Mission.Defend } defence || defence.Goal!=zone ||
            match.View.Control[0]!=match.Player || craters<7)
            throw new Exception($"Gebiet A · {craters} Trichter · "+string.Join(" ",defenders.Select(p=>$"{p.Kind}{p.Cell}>{p.Station}")));
        Click(fourth,twice:true);
        await Frame();
        await Capture("Verteidigung-A");
        var edge = new Cell(37,29);
        match.Command(edge);
        active._Process(80);
        // A single subordinate has no direct defence button. The explicit
        // platoon menu must still address the entire formation.
        match.Select([defenders.Last().Id],false);
        Menu();
        Click(active.ManagementEntry(Main.Management.Defend).GetCenter());
        active._Process(30);
        var posts = match.View.Members(group.Number).ToDictionary(p=>p.Id,p=>p.Cell);
        if (match.View.Platoons.Last().Order is not { Task:Mission.Defend } order || order.Goal!=edge ||
            posts.Count!=12 || posts.Values.Count(active.Location.Crater)!=4)
            throw new Exception("Stellungen am südlichen Kartenrand");
        for (int tick=0;tick<20*Battle.TicksPerSecond;tick++)
        {
            active._Process(Session.StepSeconds);
            if (match.View.Members(group.Number).Any(p=>p.Cell!=posts[p.Id] || p.Station!=p.Cell))
                throw new Exception($"Wechsel der Verteidigungsstellung nach {tick} Schritten");
        }
        Click(fourth,twice:true);
        await Frame();
        await Capture("Verteidigung-Kartenrand");
        GD.Print($"ZUGMENÜ OK · Gebiet A · {craters} Trichter · Kartenrand 20 s stabil");

        for (int i=5;i<=10;i++)
            Require(match.Match.PlanPlatoon(match.Player,barracks,new([Kind.Infantry,Kind.Infantry]))==null,
                $"Zug {i} aufstellen");
        active._Process(110);
        var before=match.View;
        PickByNumber(Key.Key0);
        Require(match.Selection.Count==2 && match.Selection.SetEquals(before.Members(10).Select(p=>p.Id)) &&
            before.Platoons.SequenceEqual(match.View.Platoons) && match.View.Training.Count==0,
            "Z + 0 wählt den zehnten Zug ohne Einnahmebefehl");
        GD.Print("ZUGAUSWAHL OK · Z + 0");

        // Fill the sidebar with real buildings and scroll without zooming the field.
        for (int i=0;i<active.RowCount;i++)
        {
            var cell=match.View.Board.Cells().First(c=>Battle.PlacementError(match.View,Kind.Barracks,c)==null);
            Require(match.Match.Build(match.Player,Kind.Barracks,cell)==null,"Weitere Kaserne");
        }
        active._Process(8);
        var at=active.CameraState;
        var last=match.View.Own.Where(p=>p.Kind==Kind.Barracks).MaxBy(p=>p.Id)!;
        var bottom=active.SidebarRow(active.RowCount-1).GetCenter();
        for (int i=0;i<15;i++) Click(bottom,MouseButton.WheelDown);
        var row=active.SidebarRow(active.RowCount-2).GetCenter();
        Click(row,MouseButton.WheelUp);
        Require(active.BuildingMenu?.Site is {Kind:Kind.Barracks} previous && previous.Id!=last.Id,
            "Vorschau der vorletzten Kaserne nach Scrollen");
        Click(row,MouseButton.WheelDown);
        var preview=active.CheckBuildMenu(Kind.Barracks);
        Require(preview.Site.Id==last.Id && match.Selection.Count==2,"Vorschau folgt dem Mausrad");
        Click(preview.Button(0,0).GetCenter());
        Require(match.Selection.SetEquals([last.Id]) && match.View.Training.ContainsKey(last.Id) &&
            active.CameraState==at,"Letzte Kaserne nach Scrollen");
        Press(Key.F3);
        Click(active.SidebarRow(3).GetCenter());
        Require(match.Selection.SetEquals([match.View.Own.Single(p=>p.Kind==Kind.HQ).Id]) &&
            match.View.Training.Count==0,"Gebäude und Warteschlangen nach Seitenwechsel");
    }

    private async Task CheckForwardBarracks(Main active)
    {
        var match = active.Current;
        var unit = match.View.Members(1).First(p=>p.Kind==Kind.Infantry);
        match.Match.Detach(match.Player,1,[unit.Id]);
        match.Match.Order(match.Player,[unit.Id],OrderKind.Capture,0);
        active._Process(55);
        var zone = active.Location.Zones[0].Cell;
        var site = new Cell(zone.X-2,zone.Y+1);
        Press(Key.N);
        Click(active.Screen(site));
        active._Process(Kind.Barracks.Info().Seconds);
        var post = match.View.Own.Single(p=>p.Kind==Kind.Barracks);
        Require(post.Cell==site && match.Match.PlanPlatoon(match.Player,post.Id,
            new([..Enumerable.Repeat(Kind.Infantry,5)]))==null,"Zug in vorgeschobener Kaserne");
        Click(active.Screen(site));
        active._Process(Batch.Preparation.Seconds+Kind.Infantry.Info().Seconds*5+10);
        Require(match.View.Members(4).Count()==5 && match.View.Own.Where(p=>p.Id>post.Id).All(p=>p.PlatoonNumber==4),
            "Neue Trupps gehören zum bestellten Zug");
        Press(Key.C);
        ScrollMap(active,site,MouseButton.WheelUp,10);
        active._Process(0);
        await Frame();
        await Capture("Kaserne-Niemandsland");
        Require(match.Match.Disband(match.Player,4)==null,"Freie Trupps für neue Führung");
        active._Process(Session.StepSeconds);
        Require(match.Match.PlanPlatoon(match.Player,post.Id,
            new([..Enumerable.Repeat(Kind.Infantry,8),Kind.Sniper,Kind.Sniper,Kind.Pioneer,Kind.Medic]))==null,
            "Schützenzug aufstellen");
        active._Process(2);
        int? ready=match.View.Training[post.Id].ReadyAt;
        Click(active.BatchRect(0).GetCenter());
        Click(active.PlanFree.GetCenter());
        await Capture("Zug-bilden");
        Click(active.PlanSubmit.GetCenter());
        Require(match.View.Training[post.Id].ReadyAt==ready,"Laufenden Zugplan ohne Zeitverlust ändern");
        active._Process(6);
        int enlisted=match.View.Members(4).Count(p=>p.Kind==Kind.Infantry);
        Require(enlisted>0 && match.View.Training[post.Id].Count==12-enlisted && match.View.Pending(4,Kind.Sniper)==2 &&
            match.View.Pending(4,Kind.Pioneer)==1 && match.View.Pending(4,Kind.Medic)==1,
            "Übernommene Infanterie beim Bilden des Schützenzugs anrechnen");
        GD.Print("KASERNE IM NIEMANDSLAND OK");
    }
}
