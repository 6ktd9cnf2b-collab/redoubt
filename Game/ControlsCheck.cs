using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Main
{
    internal (Vector3,float) CameraState => (focus,camera.Size);
    internal bool Advancing => plotting==OrderKind.Advance;
    internal bool PlottingAmbush => plotting==OrderKind.Ambush;
    internal bool CommandsOpen => expanded!=null;
    internal Rect2 MenuFor(OrderKind? kind) =>
        ListButton(Commands.Sections.First(s=>s.Entries.Any(o=>o.Kind==kind)).Id);
    internal Rect2 OrderRect(OrderKind? kind)
    {
        if (expanded!=null)
        {
            int index=Array.FindIndex(OpenList,o=>o.Kind==kind);
            if (index>=0) return Entry(index);
        }
        return BarOrders().FirstOrDefault(b=>b.Order.Kind==kind && b.Order!=cease).Rect;
    }
    internal Rect2 KeyRect(Key key)
    {
        if (expanded!=null && Array.FindIndex(OpenList,o=>o.Key==key) is int index && index>=0)
            return Entry(index);
        return BarOrders().FirstOrDefault(b=>b.Order.Key==key).Rect;
    }
    internal Rect2 KeyMenu(Key key) => ListButton(Commands.Sections.First(s=>s.Entries.Any(o=>o.Key==key)).Id);
    internal Rect2 Special(string caption) => BarOrders().Single(b=>b.Order.Caption==caption).Rect;
    internal bool ActiveOrder(Key key) => key==Key.S && Commands.Units.Any(p=>p.Halted) ||
        Commands.All.Any(o=>o.Key==key && Highlighted(o));
    internal int OrderRecipients(Key key) => Recipients(BarOrders().Single(b=>b.Order.Key==key).Order);
    internal int AttackOptions => Commands.All.Count(o=>o.Kind==OrderKind.Attack);
    internal Rect2 GunAttackEntry => Entry(Array.FindIndex(OpenList,o=>o.Kind==OrderKind.Attack && o.Scope==UnitScope.Artillery));
    internal void CheckMissionButtons(int expected)
    {
        var commands=Commands;
        var missions=commands.All.Where(o=>CommandedPlatoon(o)!=null).ToArray();
        if (missions.Length!=8 || missions.Select(CommandMission).Distinct().Count()!=8 ||
            missions.Any(o=>Recipients(o)!=expected) ||
            commands.Section(OrderMenu.Platoon).Entries.Any(o=>o.Action==Management.Defend) ||
            commands.Section(OrderMenu.General).Entries.Count(o=>o.Kind==OrderKind.Capture)!=1)
            throw new Exception($"Zugbefehle oder Empfänger für {expected} Mitglieder");
    }
    internal Rect2 ManagementEntry(Management action)
    {
        int index=Array.FindIndex(OpenList,o=>o.Action==action);
        if (index<0) throw new Exception($"Fehlender Zugbefehl {action}");
        return Entry(index);
    }
    internal Vector2 PlanControl(int i) => PlanButtonAt(i).GetCenter();
    internal bool ShowingWheel => WheelOpen;
    internal string CursorLabel => CursorCommand(out _).Text;
    internal void CheckSection(OrderMenu section,params string[] labels)
    {
        var actual=Commands.Section(section).Buttons.Select(Caption).ToArray();
        if (!actual.SequenceEqual(labels))
            throw new Exception($"Direktbefehle {string.Join(", ",actual)} statt {string.Join(", ",labels)}");
        CheckOrderLayout();
    }

    internal void CheckOrderLayout()
    {
        foreach (var group in Commands.Sections)
        {
            var header=OrderLayout[(int)group.Id].Header;
            if (!SquadStrip && group.Buttons.Length+group.Entries.Length>0 &&
                (!OrderBar.Encloses(header) || header.Size.X<interfaceFont.GetStringSize(SectionTitle(group.Id),fontSize:12).X+10))
                throw new Exception($"Überschrift {group.Id} abgeschnitten bei {Size}");
            if (SquadStrip && ShowList(group.Id))
                CheckCaption(MenuLabel(group),ListButton(group.Id));
            foreach (var order in group.Buttons.Concat(group.Entries))
            {
                bool skill=order.Helper!=null || order==blade || order==cease || order==rejoin ||
                    order==aimNest || order==autoNest || order==openWay ||
                    order.Kind is OrderKind.Assault or OrderKind.Barrage or OrderKind.Salvo or OrderKind.FireLine;
                var expected=order.Action!=null && !(group.Id==OrderMenu.General &&
                    order.Action is Management.Defend or Management.Tactic) ? OrderMenu.Platoon :
                    skill ? OrderMenu.Skills : OrderMenu.General;
                if (group.Id!=expected)
                    throw new Exception($"{order.Caption} in {group.Id} statt {expected}");
            }
        }
        void CheckCaption(string label,Rect2 r)
        {
            if (displayType.GetStringSize(label,fontSize:11).X>r.Size.X-6)
                throw new Exception($"Beschriftung {label} abgeschnitten bei {Size}");
        }
        foreach (var (rect,order) in BarOrders())
        {
            if (order.Key==Key.C) continue;
            if (SquadStrip)
            {
                CheckCaption(order==blade ? BayonetLabel() : Caption(order),rect);
                continue;
            }
            var text=MeasureCommand(order,rect.Size.X,Recipients(order));
            float width=interfaceFont.GetStringSize(text.Label,fontSize:text.Font).X;
            if (width>text.Width)
                throw new Exception($"Befehl {text.Label} abgeschnitten · {width} von {text.Width} bei {Size} · "+
                    string.Join(", ",Commands.Units.Select(p=>p.Kind).Distinct()));
        }
        var buttons=BarOrders().Select(b=>b.Rect).Concat(OrderMenus.Where(ShowList).Select(ListButton)).Append(BarrageStop)
            .OrderBy(r=>r.Position.X).ToArray();
        if (buttons.Any(r=>!OrderBar.Encloses(r) || MiniMap.Intersects(r)) ||
            buttons.Zip(buttons.Skip(1)).Any(pair=>pair.First.Intersects(pair.Second)))
            throw new Exception($"Befehle überlappen bei {Size}");
    }
    internal bool MenuFits(OrderMenu menu) => expanded==menu && ShowList(menu) && FieldArea.Encloses(MenuArea) &&
        OpenList.Select((_,i)=>Entry(i)).All(r=>MenuArea.Encloses(r)) &&
        (!OpenList.Any(o=>o.Kind==OrderKind.Capture) ||
            Enumerable.Range(0,Location.Zones.Count).All(i=>OrderRect(OrderKind.Capture).Encloses(ZoneButton(i))));

    internal void CheckPanelLayout()
    {
        CheckInstruments();
        if (FieldArea.Position.X!=176 || Size.Y-FieldArea.End.Y!=130 ||
            !Sidebar.Encloses(SidebarRow(RowCount-1)) || MiniMap.Intersects(ReinforcementCard(0)) ||
            ReinforcementCard(Recruits.Length-1).End.X>Size.X)
            throw new Exception($"Leisten überlappen oder verdecken die Karte bei {Size}");
        for (int i=0;i<Recruits.Length;i++)
        for (int q=0;q<Quantities.Length;q++)
            if (!ReinforcementCard(i).Encloses(ReinforcementButton(i,q)) || ReinforcementCard(i).Intersects(MiniMap))
                throw new Exception($"Ausbildung außerhalb der Karte für {Recruits[i]}");
        GD.Print($"LEISTEN {Size} · Spielfeld {FieldArea.Size} · {RowCount} Zeilen");
    }

    // Run before selecting units, with the sidebar expanded, in every scenario.
    internal void CheckInstruments()
    {
        Rect2[] panels=[LocationPlate,AutonomyButton,ObjectivePlate,SupplyPlate,KeyButton,PauseButton];
        var top=new Rect2(0,0,Size.X,62);
        if (panels.Any(p=>!top.Encloses(p) || OnMap(p.GetCenter())) ||
            panels.Zip(panels.Skip(1)).Any(pair=>pair.First.End.X>pair.Second.Position.X) ||
            !SupplyPlate.Encloses(AmmunitionArea))
            throw new Exception($"Kopfzeile bei {Size} überlappt");
        if (Header>62 && !new Rect2(0,62,Size.X,Header-62).Encloses(MissionPlate) ||
            Exercise!=null && (!MissionPlate.Encloses(SlowButton) || CanSwitch && SlowButton.Intersects(SideButton)) ||
            CanSwitch && !(Exercise==null ? ObjectivePlate : MissionPlate).Encloses(SideButton))
            throw new Exception("Auftrag, Zeitlupe oder Seitenwechsel außerhalb der Kopfzeile");
        for (int i=0;i<view.Control.Length;i++)
        {
            var center=ZoneBadge(i);
            // Include the progress stroke even before either side starts capturing.
            int radius=HeaderRadius+(view.Front?.Active==i ? 6 : 4);
            var badge=new Rect2(center,Vector2.Zero);
            if (!ObjectivePlate.Encloses(badge.Grow(radius)) ||
                !ObjectivePlate.Encloses(new Rect2(center+HeaderContestOffset,Vector2.Zero).Grow(8)) ||
                ZoneAt(center)!=i ||
                Location.TrenchVictory && ZoneAt(new(center.X,52))!=i)
                throw new Exception($"Ziel {Letter(i)} außerhalb der Kopfleiste oder nicht erreichbar");
        }
        var previous=cursor;
        cursor=LocationPlate.GetCenter();
        if (PanelHint()?.Contains(ModeName)!=true) throw new Exception("Spielweise im Ortshinweis fehlt");
        cursor=SupplyPlate.Position+new Vector2(30,25);
        string stock=Location.IsNimy ? "F8   Übergänge" : Location.IsWinter ? WinterConditions : "Nachschub";
        string? hint=PanelHint();
        if (hint?.StartsWith(stock)!=true) throw new Exception("Hinweis zur Versorgung oder Sicht fehlt");
        cursor=AmmunitionArea.GetCenter();
        string ammo=Location.IsWinter && !view.Own.Any(p=>p.Kind.Artillery()) ? Location.Unit(Player)+"   ·   1915" : AmmunitionHint;
        if (PanelHint()!=(Location.IsNimy ? hint : ammo)) throw new Exception("Munitions- oder Seitenhinweis fehlt");
        cursor=previous;

        var rail=VisibleRail;
        if (!rail.Encloses(FoldButton) || !rail.Encloses(AllButton) ||
            InField(AllButton.GetCenter()) || !RenderArea.Encloses(FieldBounds))
            throw new Exception("Karte oder Seitenleiste verdeckt");
        for (int row=0;row<Math.Min(EntryCount,RowCount);row++)
            if (!rail.Encloses(SidebarRow(row)) || !InSidebar(SidebarRow(row).GetCenter()))
                throw new Exception($"Zeile {row+1} der Seitenleiste nicht erreichbar");
        var below=new Vector2(Rail/2,rail.End.Y+4);
        if (EntryCount<RowCount && (InSidebar(below) || !OnMap(below)))
            throw new Exception("Freies Gelände unter der Seitenleiste gesperrt");
    }

    internal void CheckUnitPictures()
    {
        using var atlas=unitPictures.GetImage();
        foreach (var flag in Enum.GetValues<Flag>())
        foreach (var kind in Enum.GetValues<Kind>())
        {
            var region=(Rect2I)UnitPictures.Region(kind,flag);
            using var picture=atlas.GetRegion(region);
            if (!picture.GetUsedRect().HasArea())
                throw new Exception($"Leeres Einheitenbild für {kind} / {flag}");
        }
        using var nimy=Workshop.Bake("NimyUnits").GetImage();
        foreach (var (kind,flag) in UnitPictures.NimyTiles)
        {
            using var picture=nimy.GetRegion((Rect2I)UnitPictures.Region(kind,flag,nimy:true));
            // Lanczos downsampling leaves a faint halo around the spike.
            if (!picture.GetUsedRect().HasArea() ||
                Enumerable.Range(0,picture.GetWidth()).Any(x=>picture.GetPixel(x,0).A>.1f))
                throw new Exception($"Leeres oder oben beschnittenes Bild in Nimy für {kind} / {flag}");
        }
    }

    // Also used on the live selection in the loopback match.
    internal void CheckStripSelection()
    {
        if (!SquadStrip || Commands.All.Contains(release)!=Commands.HasGround ||
            Commands.All.Any(o=>o.Kind==OrderKind.Capture)!=Commands.Units.Any(p=>p.Kind.Captures()))
            throw new Exception("Falsche Leiste, Freigabe oder Zielwahl");
        if (Commands.HasGround && Commands.Section(OrderMenu.General).Buttons.Select(b=>b.Key).ToArray()
            is not [Key.M,Key.F,Key.D,Key.S or Key.J,Key.T])
            throw new Exception("Abweichende Reihenfolge der fünf Grundbefehle");
        if (SelectedGuns().Length>0)
            CheckSection(OrderMenu.Skills,"Trommelfeuer","Feuerstoß","Sperrfeuer","Feuer einstellen");
        else CheckOrderLayout();
        if (ShowStances && (StanceButton(0).Position.Y<OrderBar.End.Y || StanceButton(0).Position.X<MiniMap.End.X ||
            StanceButton(Stances.Length-1).End.X>Size.X || CompactStrip && StanceButton(0).End.Y>ReinforcementCard(0).Position.Y))
            throw new Exception("Befehle verdecken Haltung oder Ausbildung");

        var previous=cursor;
        foreach (var menu in OrderMenus.Where(ShowList))
        {
            expanded=menu;
            if (!MenuFits(menu)) throw new Exception($"{menu} überragt das Feld");
            if (OpenList.Any(o=>o.Kind==OrderKind.Capture))
                for (int i=0;i<view.Control.Length;i++)
                {
                    cursor=ZoneButton(i).GetCenter();
                    if (PointedOrder().Zone!=i || PanelHint()?.StartsWith(Letter(i))!=true)
                        throw new Exception($"Ziel {Letter(i)} fehlt im Menü {menu}");
                }
            expanded=null;
        }
        cursor=previous;
    }

    internal readonly record struct StripTarget(string Label,Key Key,Rect2 Rect);

    // Compare the same types across maps, even if a platoon has several
    // squads of a given type or they were recruited in a different order.
    private void CheckStripChoices(Piece[] force,Dictionary<int,StripTarget[]>? reference)
    {
        var groups=force.GroupBy(p=>p.Kind).OrderBy(g=>g.Key).ToArray();
        if (groups.Length==0 || reference!=null && !groups.Select(g=>g.Key).ToHashSet().SetEquals(Recruits.Concat(Guns)))
            throw new Exception("Testaufstellung für die Kontextleiste unvollständig");
        foreach (var other in view.Own.Where(p=>!p.Kind.GroundTroop() && !p.Kind.Artillery()))
        {
            session.Select([other.Id],false);
            if (SquadStrip) throw new Exception($"Kontextleiste mit {other.Kind}");
            if (!other.Commandable(view.Tick)) continue;
            session.Select([force[0].Id],true);
            if (SquadStrip) throw new Exception($"Gemischte Kontextleiste mit {other.Kind}");
        }
        for (int mask=1;mask<1<<groups.Length;mask++)
        {
            session.Select(groups.Where((_,i)=>(mask & 1<<i)!=0).SelectMany(g=>g).Select(p=>p.Id),false);
            CheckStripSelection();
            if (reference==null) continue;
            var targets=BarOrders().Select(b=>new StripTarget(Caption(b.Order),b.Order.Key,b.Rect))
                .Concat(Commands.Sections.Where(s=>ShowList(s.Id))
                    .Select(s=>new StripTarget(MenuLabel(s),Key.None,ListButton(s.Id)))).ToArray();
            if (!reference.TryAdd(mask,targets) && !reference[mask].SequenceEqual(targets))
                throw new Exception($"Abweichende Befehle oder Klickflächen bei Auswahl {mask} in {Location.Name}");
        }
        int count=(1<<groups.Length)-1;
        GD.Print($"KONTEXTLEISTE · {Location.Name} · {Player} · {view.Control.Length} Ziele · {count} {(count==1 ? "Auswahl" : "Auswahlen")} · {Size}");
    }

    internal async Task CheckSquadStrip(string? output,string prefix,Dictionary<int,StripTarget[]> reference)
    {
        SetProcess(false);
        bool full=Stage==null && Exercise==null;
        if (full) PrepareBenchmark(true);
        if (session.Attempt is { AwaitingPrediction:true } quiz) quiz.Predict(0);
        Resume();
        CheckPanelLayout();
        int top=Exercise!=null ? 118 : Stage!=null || FrontMode ? 104 : 62;
        if (Stopped || Size.Y-FieldArea.End.Y!=130 || FieldArea.Position.Y!=top)
            throw new Exception("Spielstart oder Spielfeldgrenze der Kontextleiste");

        var guns=view.Own.Where(p=>p.Kind.Artillery()).ToArray();
        var foot=full ? view.Members(view.Platoons[0].Number).ToArray() :
            view.Own.Where(p=>p.Kind.GroundTroop()).ToArray();
        var force=foot.Concat(guns).ToArray();
        CheckStripChoices(force,full ? reference : null);

        async Task Shot(string name,params Piece[] pieces)
        {
            session.Select(pieces.Select(p=>p.Id),false);
            CheckStripSelection();
            cursor=Vector2.Zero;
            if (Exercise==null) Center(pieces[0].Cell);
            troops.Update(view,false,0,camera.Size);
            UpdateRings();
            hud.QueueRedraw();
            if (output!=null) await SaveFigures(output,prefix+name);
            else for (int i=0;i<3;i++)
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if (!SquadStrip || !Commands.HasGround && ArtilleryStatus?.Contains(
                view.UnlimitedSupply ? "Munition unbegrenzt" : "Munition")!=true)
                throw new Exception($"Kontextleiste oder Munition fehlt für {name}");
        }

        foreach (var unit in force.DistinctBy(p=>p.Kind)) await Shot(unit.Kind.ToString(),unit);
        if (guns.Length>1) await Shot("Artillerie",guns);
        if (foot.Length>0 && guns.Length>0) await Shot("Gemischt",force);
        foreach (var group in view.Platoons.Skip(1))
        {
            session.Select(view.Members(group.Number).Select(p=>p.Id),false);
            CheckStripSelection();
        }
        if (view.Platoons.Length>0) await Shot("Zug",view.Members(view.Platoons[0].Number).ToArray());
        if (!full) return;

        CheckMissionButtons(foot.Length);
        void ClickOrder(OrderButton order)
        {
            var rect=BarOrders().SingleOrDefault(b=>b.Order==order).Rect;
            if (!rect.HasArea())
            {
                expanded=Commands.Sections.Single(s=>s.Entries.Contains(order)).Id;
                rect=Entry(Array.IndexOf(OpenList,order));
            }
            cursor=rect.GetCenter();
            if (PointedOrder().Order!=order || PanelHint()==null || !OrderClick(false))
                throw new Exception($"Befehl {order.Caption} nicht erreichbar");
        }
        var position=Commands.Section(OrderMenu.General).Buttons.Single(o=>o.Key==Key.M);
        ClickOrder(position);
        if (!Advancing || CompactStrip) throw new Exception("Zugziel fehlt");
        CheckOrderLayout();
        DiscardPlot();
        if (!CompactStrip || OrderLayout.Any(row=>row.Buttons.Any(r=>r.Intersects(StanceButton(0)))))
            throw new Exception("Zugleiste nach Zielwahl");
        if (!Practice)
        {
            cursor=ReinforcementButton(0,0).GetCenter();
            int number=view.Platoons.Single().Number;
            if (OrderClick(false) || !ReinforcementClick(false) || view.Pending(number,Kind.Infantry)!=1)
                throw new Exception("Ausbildung über die Zugleiste");
        }
        Choose(null);
        var goal=Location.Zones[view.Front?.Active ?? (Location.Zones.Count-1)].Cell;
        ClickOrder(position);
        PlotPoint(goal);
        if (view.Platoons[0].Order?.Goal!=goal || !Highlighted(position))
            throw new Exception("Zugziel nicht bestätigt");
        session.Select([foot.First(p=>p.Kind==Kind.Infantry).Id],false);
        ClickOrder(Commands.All.Single(o=>o.Key==Key.V));
        if (!ActiveOrder(Key.V) || Recipients(release)!=1) throw new Exception("Stellung fehlt");
        ClickOrder(release);
        if (ActiveOrder(Key.V) || Disabled(release)==null) throw new Exception("Stellung nicht freigegeben");

        var gun=guns.First(p=>p.Kind==Kind.Heavy);
        session.Select(force.Select(p=>p.Id),false);
        ClickOrder(bombard);
        PlotPoint(goal);
        await Shot("Trommelfeuer",gun);
        if (Recipients(cease)!=SelectedGuns().Count(p=>p.Assignment is FireOrder) || !Highlighted(bombard))
            throw new Exception("Trommelfeuer fehlt");
        ClickOrder(cease);
        if (Recipients(cease)!=0 || Disabled(cease)==null) throw new Exception("Feuer nicht eingestellt");
        // The previous stop applied only to the heavy battery. Other batteries
        // may also have reached the zone, depending on the side and map.
        if (view.Own.Any(p=>p.Assignment is FireOrder)) StopFire(false);
        ResetSounds();
        Choose(null);
        var field=guns.First(p=>p.Kind==Kind.Field);
        var fieldGuns=guns.Where(p=>p.Kind==Kind.Field).ToArray();
        session.Select([field.Id],false);
        if (!Practice && Location==Somme.Maps[0])
        {
            // Halt the battery and start the salvo just after a delivery.
            ClickOrder(Commands.All.Single(o=>o.Key==Key.S));
            int untilDelivery=Battle.DeliveryTicks-view.Tick%Battle.DeliveryTicks;
            for (int i=0;i<untilDelivery;i++) session.Match.Advance();
            view=session.View;
            fieldGuns=view.Own.Where(p=>p.Kind==Kind.Field).ToArray();
            var edge=view.Board.Cells().First(c=>!view.FriendlyHouse(c) &&
                fieldGuns.Count(p=>Battle.CanBombard(p,Location,c))==2);
            ClickOrder(salvo);
            cursor=MiniMap.Position+MiniMap.Size*new Vector2((edge.X+.5f)/view.Board.Width,(edge.Y+.5f)/view.Board.Height);
            if (!PlotHint().Contains("2/3 in Reichweite · 2 bereit · 2 Schuss · 4 Munition"))
                throw new Exception($"Vorschau Feuerstoß · {PlotHint()}");
            int stock=view.Ammunition;
            PlotPoint(MiniCell());
            if (view.Ammunition!=stock || Recipients(cease)!=2)
                throw new Exception("Teilreichweite oder Abrechnung vor Abschuss");
            for (int i=0;i<field.Stats.Cooldown;i++) session.Match.Advance();
            view=session.View;
            if (view.Own.Any(p=>p.Assignment is FireOrder) || view.Own.Count(p=>p.LastAim==edge)!=2 ||
                view.Ammunition!=stock-4)
                throw new Exception("Feuerstoß · Abschuss, Verbrauch oder Ende");
            GD.Print("FEUERSTOSS OK · 2/3 · 4 Munition · Minikarte");
        }
        var target=view.Board.Cells().Where(c=>!view.FriendlyHouse(c) && fieldGuns.All(p=>Battle.CanBombard(p,Location,c)))
            .MinBy(c=>c.Distance(goal));
        session.Order(fieldGuns.Select(p=>p.Id),OrderKind.Barrage,point:target);
        for (int i=0;i<3*Battle.DeliveryTicks && session.View.HasAmmunition(field);i++) session.Match.Advance();
        view=session.View;
        if (Practice)
        {
            await Shot("Unbegrenzt",field);
            if (!view.UnlimitedSupply || !Highlighted(bombard)) throw new Exception("Unbegrenzte Munition fehlt");
            SwitchSide();
            if (Player==InitialSide || SquadStrip) throw new Exception("Leiste nach Seitenwechsel");
            await Shot("Seitenwechsel",view.Members(1).ToArray());
            return;
        }
        await Shot("Feuerpause",field);
        if (ArtilleryStatus!=$"Trommelfeuer · Feld · Warte auf Munition · {view.DeliverySeconds} s")
            throw new Exception($"Feuerpause fehlt · {ArtilleryStatus}");
        int delivery=Battle.DeliveryTicks-view.Tick%Battle.DeliveryTicks;
        for (int i=0;i<=delivery;i++) session.Match.Advance();
        view=session.View;
        await Shot("Lieferung",field);
        if (!view.Own.Any(p=>p.Kind==Kind.Field && p.LastAttack==view.Tick) || !Highlighted(bombard) ||
            ArtilleryStatus?.Contains("Munition für ca.")!=true)
            throw new Exception($"Feuer nicht wieder aufgenommen · {ArtilleryStatus}");
    }
}

// --bedienung uses the exported game's viewport, clock and real command paths.
public partial class Lobby
{
    // --benchmark --kontextleiste keeps the single-map invocation for
    // individual captures. --alle-karten reuses the actual lobby launches.
    private async Task CheckContextMaps()
    {
        var args=OS.GetCmdlineUserArgs();
        string? output=args.FirstOrDefault(a=>a.StartsWith("--aufnahme="))?.Split('=',2)[1];
        var window=GetWindow();
        var expected=(window.Mode,window.Size);
        var reference=new Dictionary<int,Main.StripTarget[]>();
        async Task Run(string prefix,Lesson? lesson=null)
        {
            GD.Print($"KONTEXTTEST {(prefix.Length==0 ? Map.Name : prefix.TrimEnd('-'))}");
            Launch(lesson);
            var active=game ?? throw new Exception("Testpartie fehlt");
            await active.CheckSquadStrip(output,prefix,reference);
            using var frame=window.GetTexture().GetImage();
            if ((window.Mode,window.Size)!=expected || frame.GetSize()!=window.Size)
                throw new Exception($"Bildausgabe geändert · {window.Mode} {frame.GetSize()}");
            Return();
            await Frame();
        }

        if (!args.Contains("--alle-karten"))
        {
            if (args.Contains("--wechselnde-front")) SetMode(3);
            await Run("");
        }
        else
        {
            // Start with the reference layout in the Pozières trench match.
            foreach (var (mode,maps) in new[]{ (1,Somme.TrenchMaps), (0,Somme.Maps),
                                                (3,Somme.TrenchMaps), (2,Somme.PracticeMaps) })
            {
                SetMode(mode);
                for (int i=maps.Count-1;i>=0;i--)
                {
                    Choose(i);
                    await Run($"{modes[mode].Text}-{Map.Name}-");
                }
            }
            SetMode(4);
            foreach (var mission in CampaignMission.All)
            {
                missionIndex=(int)mission.Id;
                Refresh();
                await Run($"Kampagne-{mission.Id}-");
            }
            SetMode(2);
            foreach (var entry in LessonBook.Entries)
            foreach (var mode in Enum.GetValues<LessonMode>())
            {
                int seed=mode==LessonMode.Challenge ? LessonBook.FirstVariant+1 : LessonBook.ReferenceSeed;
                var lesson=LessonBook.Open(new(entry.Id,entry.Version,side,seed,mode,Source:RunSource.Check));
                await Run($"{entry.Id}-{mode}-",lesson);
            }
        }
        GD.Print($"KONTEXTLEISTE OK · {side} · {window.Mode} {window.Size}");
    }

    private Vector2 BarKey(Main active,Key key)
    {
        if (!active.KeyRect(key).HasArea()) Click(active.KeyMenu(key).GetCenter());
        return active.KeyRect(key).GetCenter();
    }

    private void CheckPointer(Main active,Vector2 point,string expected,bool alt=false)
    {
        using var motion=new InputEventMouseMotion { Position=point, GlobalPosition=point, AltPressed=alt };
        GetViewport().PushInput(motion,true);
        Require(active.CursorLabel==expected,$"Zeiger bei {point} · {active.CursorLabel} statt {expected}");
    }

    private static void Require(bool ok,string detail)
    {
        if (!ok) throw new Exception($"Bedienung · {detail}");
    }

    private async Task Drawn() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);

    private async Task LeaveMatch(Main active)
    {
        if (!active.Current.Match.Paused && !active.Current.Ended) Press(Key.Space);
        // A pause rebuilds the HBox. Frame() can fire before Godot has
        // assigned separate rectangles to the new buttons.
        await Frame();
        await Drawn();
        var back=active.DialogButton("Zur Auswahl");
        if (!active.Current.Ended && active.Current.View.Tick>0)
            Require(back.DistanceTo(active.DialogButton("Ton   F4"))>=125,"Getrennte Pausenknöpfe");
        Click(back);
        await Frame();
        await Drawn(); // The lobby uses a different canvas size from the game.
        Require(game==null,$"Rückkehr · {back} · Ton {soundShade.Visible}");
    }

    private async Task CheckControls()
    {
        try
        {
            await CheckStartSize();
            bool small=OS.GetCmdlineUserArgs().Contains("--klein");
            if (small) await TestWindow();
            await Capture("Einstieg");
            Click(network.GetGlobalRect().GetCenter());
            await Frame();
            Require(pairing.Visible && link==null && !accept.Visible,"Netzwerk ohne automatische Verbindung");
            interfaces.Clear();
            interfaces.AddItem("192.0.2.1");
            await Capture("Netzwerk");
            Click(join.GetGlobalRect().GetCenter());
            Require(link==null && !accept.Visible,"Kein Beitritt ohne Code");
            Press(Key.Escape);
            Require(!pairing.Visible && link==null && panel.Visible,"Netzwerkmenü verlassen");
            places[0].GrabFocus();
            await CheckIntro(!small);
            Press(Key.F1);
            Require(reference.Visible && !allKeys,"Erste Handgriffe");
            await Capture("Kurzhilfe");
            Click(SwitchKeys.GetCenter());
            Require(allKeys,"Alle Tasten per Maus");
            await Capture("Alle-Tasten");
            Press(Key.Escape);
            Click(places[1].GetGlobalRect().GetCenter());
            Click(sides[1].GetGlobalRect().GetCenter());
            Click(modes[1].GetGlobalRect().GetCenter());
            Click(levels[0].GetGlobalRect().GetCenter());
            Click(autonomy[0].GetGlobalRect().GetCenter());
            await CheckIntro(false);
            foreach (int mode in new[]{1,0})
            {
                Click(modes[mode].GetGlobalRect().GetCenter());
                Click(start.GetGlobalRect().GetCenter());
                await Frame();
                var active=game!;
                active.SetProcess(false);
                Press(Key.Enter);
                Require(active.Location.TrenchVictory==(mode==1) && active.Current.View.DefaultAutonomy==Autonomy.Manual,
                    $"Normales Gefecht · Modus {mode} · Grabenherrschaft {active.Location.TrenchVictory} · {active.Current.View.DefaultAutonomy}");
                await CheckMenu(active,mode==1);
                await CheckRestartDialog(active,mode==1);
                await CheckFieldOrders(active,mode==1);
                await LeaveMatch(active);
            }
            GD.Print("BEDIENUNG OK");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }

    private async Task CheckIntro(bool keyboard)
    {
        var settings=(Map,side,practice,book,trenches,difficulty,defaultAutonomy);
        bool first=!repeatIntro;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        if (keyboard)
        {
            Press(Key.Up);
            Require(learn.HasFocus(),"Steuerung lernen per Pfeil hoch");
            Press(Key.Enter);
        }
        else Click(learn.GetGlobalRect().GetCenter());
        await Frame();
        var active=game ?? throw new Exception("Steuerung lernen fehlt");
        active.SetProcess(false);
        var session=active.Current;
        var run=session.Attempt!;
        active._Process(5);
        Require(run.Lesson.Start is {Id:LessonBook.Sections,Mode:LessonMode.Guided,Level:Autonomy.Support,Opponent:null}
            && session.Player==side && session.Match.Paused && session.View.Tick==0,"Einweisung");
        if (keyboard) Press(Key.Enter);
        else Click(active.DialogButton("Losspielen"));
        await Drawn();
        var units=session.View.Own.Where(p=>p.Kind==Kind.Infantry).ToArray();
        Require(active.Guide.Unit==units[0].Id && active.Guide.Text.Contains("Linksklick"),"Gold markierter Trupp");
        Click(active.Marker(units[0]));
        await Drawn();
        Require(active.Guide.Zone==1 && active.Guide.Text.Contains("Ctrl-Klick"),"Raute B");
        Click(active.ZoneBadge(1),MouseButton.Right);
        await Drawn();
        Require(run.Inputs==1 && active.DeckText.Contains("1 von 1 bestätigt") &&
            active.Guide.Text.Contains("Unterwegs zu B") && session.View.Own.Any(p=>p.Assignment?.ReferenceId==1),
            "Erster Auftrag "+active.DeckText+" / "+active.Guide.Text);
        clock.Stop();
        if (first) active.CheckUnitPictures();
        if (first) GD.Print($"EINSTIEG automatisiert · {GetWindow().Size} · {(keyboard ? "Tastatur" : "Maus")} · "+
            $"{clock.Elapsed.TotalSeconds:F2} s bis Bestätigung · direkter Start, 0 falsche Menüwechsel");
        await Capture("Unterwegs-"+side);
        active._Process(5);
        Click(active.Marker(units[1]));
        await Drawn();
        Require(active.Guide.Zone==0,"Früher zweiter Auftrag");
        Click(active.ZoneBadge(0),ctrl:true);
        Click(active.SlowButton.GetCenter());
        bool progress=false, second=false;
        while (!session.Ended)
        {
            active._Process(.5);
            if (!progress && session.View.Captures[1].Claimant==side)
            {
                await Drawn();
                Require(active.Countdown(1)=="Du 10 s" && active.Guide.Text.Contains("noch 10 s"),"Beginn Einnahme");
                await Capture("Einnahme-"+side,true);
                progress=true;
            }
            if (!second && run.Completed==1)
            {
                await Drawn();
                Require(active.Guide.Zone==null && active.Guide.Text.Contains("A") &&
                    !active.Guide.Text.Contains("Rechtsklick"),"A bereits unterwegs");
                second=true;
            }
        }
        Require(progress && second && run is {State:AttemptState.Solved,Inputs:2,Assisted:true} && !run.Comparable,"Wertung ohne Wiederholung");
        await Frame();
        await Drawn(); // Wait for the new result buttons to be laid out, as in LeaveMatch.
        Click(active.DialogButton("Nur Ziel 2"));
        await Frame();
        Press(Key.Enter);
        await Drawn();
        session=active.Current;
        await Capture("Teilaufgabe-"+side);
        Require(session.Attempt!.Required==1 && active.Guide.Unit==units[1].Id,
            $"Nur Ziel 2 · {session.Attempt.Required} Ziel(e) · {active.Guide} · erwartet {units[1].Id}");
        Press(Key.F3);
        await Drawn();
        Require(session.Player!=side && active.Guide==default,"F3 verrät Hinweise");
        Press(Key.F3);
        Press(Key.R);
        await Drawn();
        Require(session.Match.Tick==0 && !active.ConfirmingRestart && active.Guide.Unit==units[1].Id,"Teilaufgabe neu");
        await LeaveMatch(active);
        Require(settings==(Map,side,practice,book,trenches,difficulty,defaultAutonomy) &&
            independent.Visible && learn.HasFocus(),"Reguläre Einstellungen");
        if (!first) return;
        await Capture("Wiederholen");
        Click(independent.GetGlobalRect().GetCenter());
        await Frame();
        Require(game!.Current.Attempt!.Lesson.Start.Mode==LessonMode.Independent && game.Guide==default,"Selbstständig");
        await LeaveMatch(game);
        Press(Key.Enter);
        await Frame();
        active=game!;
        active.SetProcess(false);
        Press(Key.Enter);
        await CheckObjectiveInput(active);
        await CheckMenu(active,false);
        await LeaveMatch(active);
    }

    private async Task CheckObjectiveInput(Main active)
    {
        var session=active.Current;
        var run=session.Attempt!;
        foreach (var target in new Func<int,Vector2>[] {active.ZoneBadge,active.MapBadge,active.MiniBadge})
        foreach (bool ctrl in new[]{false,true})
        {
            int zone=ctrl ? 2 : 1;
            var at=target(zone);
            int before=run.Inputs;
            Click(at,ctrl ? MouseButton.Left : MouseButton.Right,ctrl:ctrl);
            await Drawn();
            Require(active.DeckText.Contains("zuerst einen Trupp") && run.Inputs==before+1,
                "Ohne Auswahl "+at+" "+active.DeckText);
        }
        active._Process(2.75);
        await Drawn();
        Require(active.DeckText.Contains("zuerst einen Trupp"),"Meldung zu kurz");
        active._Process(.25);
        await Drawn();
        Require(active.DeckText.Contains("Zentrieren"),"Hinweis fehlt nach 3 s");
        Click(active.Marker(session.View.Own.First(p=>p.Kind==Kind.Infantry)));
        int count=run.Inputs;
        foreach (var target in new Func<int,Vector2>[] {active.ZoneBadge,active.MapBadge,active.MiniBadge})
        foreach (bool ctrl in new[]{false,true})
        foreach (int zone in new[]{0,1,2})
        {
            Click(target(zone),ctrl ? MouseButton.Left : MouseButton.Right,ctrl:ctrl);
            await Drawn();
            Require(active.DeckText.Contains($"Graben {(char)('A'+zone)}") && active.DeckText.Contains("1 von 1 bestätigt") &&
                run.Inputs==++count && session.View.Own.Single(p=>session.Selection.Contains(p.Id)).Assignment is
                {Kind:OrderKind.Capture} job && job.ReferenceId==zone,"Zielauftrag "+target(zone)+" "+active.DeckText);
        }
        Click(active.ZoneBadge(0));
        Require(active.CameraState.Item2<=10 && run.Inputs==count,"Linksklick zentriert");
        Press(Key.S);
        await Drawn();
        Require(active.Guide.Zone==1,"Hinweis nach Abbruch");
        Press(Key.R);
        await Drawn();
        Require(!active.ConfirmingRestart && active.Guide.Unit!=null,"Schneller Neustart");
    }

    private async Task CheckMenu(Main active,bool toggle)
    {
        active.CheckPanelLayout();
        var match=active.Current;
        var troop=match.View.Own.First(p=>p.Kind==Kind.Infantry);
        Click(active.Marker(troop));
        int id=match.Selection.Single();
        if (match.Attempt==null)
        {
            var referenceMatch=new Session(active.Location,match.Match.Seed,match.Player,
                match.Difficulty,match.View.Options,active.FrontMode).Match;
            foreach (var (key,kind) in new[]{ (Key.D,OrderKind.Cover), (Key.V,OrderKind.Hold) })
            {
                referenceMatch.Order(match.Player,[id],kind);
                var expected=referenceMatch.Observe(match.Player).Own.Single(p=>p.Id==id);
                Click(InfantryOrder(active,kind));
                Require(match.View.Own.Contains(expected),"Direktbefehl "+key);
                Press(key);
                Require(match.View.Own.Contains(expected),"Tastenkürzel "+key);
            }
            if (!active.Location.TrenchVictory) Require(active.Countdown(0)=="","Countdown im HQ-Gefecht");
        }
        void Open() => Click(active.ListButton(Main.OrderMenu.General).GetCenter());
        void Check()
        {
            Require(active.MenuFits(Main.OrderMenu.General) && match.Selection.SetEquals([id]),"Befehlsliste neben Seitenleiste");
        }
        Open();
        Check();
        await Capture("Befehle-"+(match.Attempt!=null ? "Heft" : active.Location.TrenchVictory ? "Graben" : "HQ"));
        Click(active.FoldButton.GetCenter());
        Check();
        if (toggle && TestSize("--randlos")==null &&
            (GetWindow().Mode==Window.ModeEnum.Windowed || TestSize("--vollbild")==null))
        {
            var initial=GetWindow().Mode;
            var size=GetWindow().Size;
            Press(Key.F11);
            if (initial==Window.ModeEnum.Fullscreen) await WaitFor(Window.ModeEnum.Windowed);
            else await WaitFor(Window.ModeEnum.Fullscreen);
            Check();
            var point=active.ZoneButton(0).GetCenter();
            using var move=new InputEventMouseMotion {Position=point,GlobalPosition=point};
            GetViewport().PushInput(move,true);
            await Drawn();
            Require(active.DeckText.Contains("Ziel einnehmen"),"Maushinweis nach F11");
            Click(point);
            Require(!active.CommandsOpen && match.View.Own.Single(p=>p.Id==id).Assignment?.Kind==OrderKind.Capture,
                "Klick nach F11");
            Open();
            Press(Key.F11);
            await WaitFor(initial,size);
            Check();
        }
        Click(active.FoldButton.GetCenter());
        Check();
        Press(Key.Escape);
        Require(!active.CommandsOpen && !match.Match.Paused,"Esc zuerst Menü");
        Open();
        Click(active.BuildingSlot(0).GetCenter());
        Require(!active.CommandsOpen && match.Selection.SetEquals([match.View.Own.Single(p=>p.Kind==Kind.HQ).Id]),
            "Wechsel zum HQ im geöffneten Menü");
        Click(active.Marker(troop));
        Open();
        Click(active.OrderRect(OrderKind.Patrol).GetCenter());
        Require(!active.CommandsOpen && !active.Advancing && match.Selection.Count==1,"Patrouille über Mehr");
        Press(Key.Escape);
        Open();
        var before=match.View.Own;
        Click(active.ZoneButton(0).GetCenter(),MouseButton.Right);
        Require(!active.CommandsOpen && before.SequenceEqual(match.View.Own),"Rechtsklick durch Menü");
        Open();
        Click(active.ZoneButton(0).GetCenter());
        Require(!active.CommandsOpen && match.View.Own.Any(p=>p.Assignment is {Kind:OrderKind.Capture,ReferenceId:0}),
            "Zielbuchstabe im Menü");
        Click(active.DirectButton(Key.M).GetCenter());
        Require(active.Advancing,"M Zielwahl");
        Press(Key.Escape);
        Require(!active.Advancing && !match.Match.Paused,"M verwerfen");
        Press(Key.M);
        Click(active.FieldArea.GetCenter(),MouseButton.Right);
        Require(!active.Advancing && match.Selection.SetEquals([id]),"M Rechtsklick");
        Press(Key.Q);
        Require(match.Selection.Count>1,"Mehrfachauswahl");
        Press(Key.Escape);
        Require(match.Selection.Count==0 && !match.Match.Paused,"Mehrfachauswahl mit Esc aufheben");
        if (!toggle) return;
        Click(active.Marker(troop));
        var order=match.View.Own;
        var units=match.Selection.ToArray();
        Click(active.DirectButton(Key.M).GetCenter());
        Click(active.KeyButton.GetCenter());
        Require(reference.Visible && allKeys && match.Match.Paused,"Merken der Hilfeansicht");
        Press(Key.Tab);
        Press(Key.R);
        Press(Key.S);
        Click(active.ZoneBadge(0),MouseButton.Right);
        active._Process(5);
        Click(CloseKeys.GetCenter());
        Require(!reference.Visible && !allKeys && !match.Match.Paused && active.Advancing &&
            match.Selection.SetEquals(units) && order.SequenceEqual(match.View.Own),"Hilfe während Zielwahl");
        Click(active.Screen(active.Location.Zones[0].Cell));
        Require(!active.Advancing && match.View.Own.Any(p=>p.Assignment?.Kind==OrderKind.Advance),"M Ziel");
    }

    private void CheckDoubleTarget(Main active)
    {
        var session=active.Current;
        var view=session.View;
        var previous=session.Selection.ToArray();
        var group=view.Members(1).Select(p=>p.Id).ToArray();
        var squad=view.Members(1).First(p=>p.Kind==Kind.Infantry);
        var field=view.Board.Cells().Where(c=>view.Board.Open(c) && !view.Shelter(c) &&
            active.FieldArea.HasPoint(active.Screen(c)) && view.Own.All(p=>p.Cell.Distance(c)>2) &&
            active.Location.Zones.All(z=>z.Cell.Distance(c)>3)).MinBy(c=>c.Distance(squad.Cell));
        var point=active.Screen(field);
        active.BeginPlan();
        foreach (var selection in new int[][] { [squad.Id],group })
        {
            session.Select(selection,false);
            Click(point,MouseButton.Right);
            Require(session.Waypoints.SequenceEqual([field]),"Rechtsklick auf freies Feld");
            session.UndoDraft();
            Click(point);
            Click(point,twice:true);
            Require(session.Selection.SetEquals(selection) && session.DraftCount==1 &&
                session.Waypoints.SequenceEqual([field]),"Doppelklick wie Rechtsklick für Trupp und Zug");
            session.UndoDraft();
        }
        Click(active.PlanControl(2));
        session.Select(previous,false);
    }

    private async Task CheckFieldOrders(Main active,bool ctrl)
    {
        var session=active.Current;
        var unit=session.View.Own.First(p=>p.Kind==Kind.Infantry);
        Click(active.Marker(unit));
        var origin=active.FieldArea.GetCenter()+new Vector2(63,-18);
        void Hold(bool pressed,Vector2 point)
        {
            using var input=new InputEventMouseButton { ButtonIndex=ctrl ? MouseButton.Left : MouseButton.Right,
                Position=point,GlobalPosition=point,Pressed=pressed,CtrlPressed=ctrl };
            GetViewport().PushInput(input,true);
        }
        Hold(true,origin);
        active._Process(.4);
        Require(active.ShowingWheel,"Kreismenü nach Halten");
        using var motion=new InputEventMouseMotion { Position=origin+Vector2.Left*70,ButtonMask=MouseButtonMask.Right };
        GetViewport().PushInput(motion,true);
        await Drawn();
        await Capture("Kreismenü");
        Hold(false,origin+Vector2.Left*122);
        Require(!active.ShowingWheel && session.View.Own.Single(p=>p.Id==unit.Id).Halted,"Halten über Kreismenü");
        Click(active.DirectButton(Key.J).GetCenter());
        Require(!session.View.Own.Single(p=>p.Id==unit.Id).Halted,"Fortsetzen am gleichen Platz");
        Hold(true,origin);
        active._Process(.4);
        Press(Key.Escape);
        Hold(false,origin+Vector2.Left*122);
        Require(!active.ShowingWheel && !session.View.Own.Single(p=>p.Id==unit.Id).Halted,"Kreismenü verwerfen");
        Press(Key.Space);
        await Drawn();
        Click(active.DialogButton("Befehle planen"));
        var before=session.View;
        Click(active.ZoneBadge(0),MouseButton.Right);
        Click(active.ZoneBadge(1),MouseButton.Right,shift:true);
        active._Process(2);
        Require(session.Planning && session.DraftCount==2 && before.Tick==session.View.Tick &&
            session.View.Own.SequenceEqual(before.Own),"Taktische Pause");
        Click(active.PlanControl(1));
        Click(active.PlanControl(0));
        Click(active.ZoneBadge(1),MouseButton.Right);
        Require(session.DraftCount==2,"Anhängen per Maus");
        await Capture("Taktische-Pause");
        Click(active.PlanControl(3));
        Require(!session.Planning && !session.Match.Paused && session.Waypoints.Count()==1 &&
            session.View.Own.Single(p=>p.Id==unit.Id).Assignment is { Kind:OrderKind.Capture, ReferenceId:0 },
            "Geplante Einnahme und Folgeziel");
        Press(Key.S);
        Require(!session.Waypoints.Any(),"Folge mit S löschen");
    }

    private async Task CheckRestartDialog(Main active,bool mouse)
    {
        var session=active.Current;
        Press(Key.Q);
        Press(Key.Key1,meta:true);
        Click(InfantryOrder(active,OrderKind.Hold));
        active._Process(1);
        var match=session.Match;
        int tick=match.Tick;
        var units=session.View.Own;
        var selected=session.Selection.ToArray();
        var camera=active.CameraState;
        void Unchanged(bool paused)
        {
            Require(!active.ConfirmingRestart && session.Match==match && match.Tick==tick && match.Paused==paused &&
                selected.Length>0 && session.Selection.SetEquals(selected) &&
                session.View.Own.SequenceEqual(units) && active.CameraState==camera,"Stand nach Abbruch");
        }
        Press(Key.R,meta:true);
        Press(Key.R,alt:true);
        Press(Key.R,ctrl:true);
        Press(Key.R,shift:true);
        Unchanged(false);
        Press(Key.R);
        Press(Key.R);
        Press(Key.F1);
        active._Process(5);
        Require(active.ConfirmingRestart && !reference.Visible && match.Paused,"R und Wiederholung");
        await Capture("Neustart");
        Press(Key.Enter);
        Unchanged(false);
        Press(Key.R);
        Press(Key.Escape);
        Unchanged(false);
        Press(Key.Space);
        await Frame();
        Press(Key.F1);
        Press(Key.Space);
        Press(Key.Escape);
        Unchanged(true);
        Click(active.DialogButton("Neu starten"));
        Require(active.ConfirmingRestart,"Pause · Neu starten");
        Click(active.ConfirmationButton(0).GetCenter());
        Unchanged(true);
        await Frame();
        if (mouse)
        {
            Click(active.DialogButton("Neu starten"));
            Click(active.ConfirmationButton(1).GetCenter());
        }
        else
        {
            Press(Key.Space);
            RestartGame();
        }
        Require(session.Match!=match && !active.ConfirmingRestart && session.View.Tick==0 &&
            session.Selection.Count==0,"Neustart bestätigt");
    }
}
