using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

// Keep the same font resources across battles. A resize between the lobby
// and the field releases Godot's previous glyph cache on the main thread.
// The outgoing game's fonts must not be finalized during that handover.
internal sealed class FieldFonts
{
    internal readonly Font Interface=new FontVariation { BaseFont=ThemeDB.FallbackFont,VariationEmbolden=-.14f };
    internal readonly Font Platoon=new FontVariation { BaseFont=ThemeDB.FallbackFont,VariationEmbolden=-.32f };
    internal readonly Font Display=new SystemFont { FontNames=["Iowan Old Style","Georgia","Times"] };
}

public partial class Main
{
    private bool PracticeObjectives => Practice && Location.TrenchVictory;
    private bool VerdunPractice => PracticeObjectives && Location.IsVerdun;
    private bool WinterPractice => Practice && Location.IsWinter && !Location.WinterExercise;
    private float Header => FireDrill || HollowDrill || LinkDrill ? 134 : Exercise!=null ? 118 :
        Stage!=null || FrontMode || Location.IsJournal || view.BridgeBattle ? 104 : 62;
    private const float Deck = 94;
    private float DeckTop => Size.Y-Deck;
    internal FieldFonts Fonts { get; init; } = null!;
    private Font interfaceFont => Fonts.Interface;
    private Font platoonFont => Fonts.Platoon;
    private Font displayType => Fonts.Display;
    private static readonly Color Ink = new("151e20");
    private static readonly Color Brass = new("e8bd78");
    private static readonly Color Ivory = new("f4eddc");
    private static readonly Color Muted = new("b2bbb0");
    private static readonly Color Mine = new("71dded");
    private static readonly Color Enemy = new("ff8865");
    private static readonly Color Hairline = new("636656");
    internal Rect2 MiniMap => new(8,DeckTop+6,Rail-16,Deck-12);
    internal Rect2 SideButton => Exercise==null ? new(ObjectivePlate.End.X-195,10,183,42) : new(Size.X-209,66,193,44);
    internal Rect2 KeyButton => new(Size.X-119,12,44,38);
    internal Rect2 AmmunitionArea => new(SupplyPlate.End.X-133,SupplyPlate.Position.Y,133,SupplyPlate.Size.Y);
    private string AmmunitionHint => view.UnlimitedAmmunition ? "In der freien Übung ist die Artilleriemunition unbegrenzt." :
        LinkDrill ? "Alle 30 s 8 plus 1 je eigener Zone. "+(view.Options.Facilities ? "Besetztes Depot +2. " : "")+
            "Bei Sperre wartet eine Lieferung. Umleitung kostet 10 s. Vorrat bleibt nutzbar." :
        $"Alle {Battle.DeliveryTicks/Battle.TicksPerSecond} s kommen {Battle.BaseAmmunitionDelivery} plus 1 je eigener Zone. " +
        (view.Options.Facilities ? "Besetztes Depot +2. " : "")+
        $"Pro Schuss   ·   Leicht {Kind.Light.Info().AmmunitionCost}   ·   Feld {Kind.Field.Info().AmmunitionCost}" +
        $"   ·   Schwer {Kind.Heavy.Info().AmmunitionCost}";
    private Rect2 PauseButton => new(Size.X - 65, 12, 47, 38);
    private const float OrderHeading = 16;
    private float CardDeckTop => DeckTop+OrderHeading;
    private Rect2 DeckButton(float x,float width) => new(x-(SquadStrip ? 9 : 0),
        CardDeckTop+(TrainingAnchor()!=null ? 3 : SquadStrip ? 38 : 28),width,22);

    private void PlatoonText(string text,float x,float y,int size,Color color,bool center=false,float maxWidth=-1)
    {
        if (center) x-=platoonFont.GetStringSize(text,fontSize:size).X/2;
        canvas.DrawString(platoonFont,new(Mathf.Round(x),Mathf.Round(y)),text,HorizontalAlignment.Left,maxWidth,size,color);
    }

    private int FitTextSize(string text,float width,int size,int minimum=12)
    {
        while (size>minimum && interfaceFont.GetStringSize(text,fontSize:size).X>width) size--;
        return size;
    }

    private void Text(string text, float x, float y, int size, Color color, bool center = false, float maxWidth = -1)
    {
        var font = interfaceFont;
        if (center)
            x -= font.GetStringSize(text, fontSize: size).X / 2;
        canvas.DrawString(font, new(Mathf.Round(x), Mathf.Round(y)), text, HorizontalAlignment.Left, maxWidth, size, color);
    }

    private void Fill(Rect2 rect, Color color) => canvas.DrawRect(rect, color);
    private void Frame(Rect2 rect, Color color, float width = 1) => canvas.DrawRect(rect, color, false, width*.73f,true);
    private void Line(Vector2 a, Vector2 b, Color color, float width = 1) => canvas.DrawLine(a, b, color, width, true);

    internal Rect2 ResultsButton => new(Size.X*.5f-112, Size.Y-71, 224, 44);

    // Opaque panels cover the outer edges. Keep a margin for
    // edge filtering and always shade the whole frame in views without HUD.
    private void UpdateGroundArea()
    {
        if (!hud.IsInsideTree()) return;
        var area = RenderArea.Grow(6);
        var size = Size;
        if (fieldRect.HasArea())
        {
            area = (GetViewport().GetFinalTransform()*hud.GetGlobalTransformWithCanvas())*area;
            area.Position -= fieldRect.Position;
            size = fieldRect.Size;
        }
        landscape.ShadeGround(!hud.Visible || Inspecting ? new(0,0,1,1) :
            new(area.Position.X/size.X,area.Position.Y/size.Y,area.End.X/size.X,area.End.Y/size.Y));
    }

    // Keep the draw list on a quiet field. Timers, progress bars and scenario
    // objectives still need updates even when pieces haven't changed.
    private bool HudChanged(BattleView previous) =>
        view.Options!=default || FireDrill || HollowDrill || LinkDrill || Exercise != null || Stage != null || FrontMode || Location.IsJournal || view.Finished ||
        Location.IsNimy && (view.Mist!=previous.Mist || !view.Bridges.SequenceEqual(previous.Bridges)) ||
        view.Training.Count + previous.Training.Count > 0 || view.Lines.Count + previous.Lines.Count > 0 ||
        view.Impacts.Length + previous.Impacts.Length > 0 ||
        view.Supply != previous.Supply || view.Income != previous.Income ||
        view.Ammunition != previous.Ammunition || !view.UnlimitedAmmunition && view.DeliverySeconds != previous.DeliverySeconds ||
        Location.TrenchVictory && (view.Score != previous.Score || view.RivalScore != previous.RivalScore ||
            lastCapture.Any(t => t > 0 && view.Tick - t == CaptureNoticeTicks)) ||
        view.Contacts.Any(p => p.Kind != Kind.HQ) ||
        !view.Control.SequenceEqual(previous.Control) || view.Breaches.Count != previous.Breaches.Count ||
        view.ShellCraters!=previous.ShellCraters ||
        !view.Houses.SequenceEqual(previous.Houses) || !view.Wrecks.SequenceEqual(previous.Wrecks) ||
        !view.BunkerHits.SequenceEqual(previous.BunkerHits) ||
        !view.Captures.SequenceEqual(previous.Captures) || !view.Platoons.SequenceEqual(previous.Platoons) ||
        !view.Contacts.SequenceEqual(previous.Contacts) || !view.Own.SequenceEqual(previous.Own) ||
        view.Own.Any(p => p.ReadyAt >= view.Tick || p.MoveAt >= view.Tick || p.WarningUntil >= view.Tick ||
            p.GrenadeAt >= view.Tick || p.FireAt >= view.Tick || p.Firing(previous.Tick) ||
            p.Response != null || p.Assignment != null ||
            session.Selection.Contains(p.Id) && view.Stance(p) != previous.Stance(p));

    private void Diamond(Vector2 p, float r, Color c)
    {
        Vector2[] path = [p + new Vector2(0, -r), p + new Vector2(r, 0), p + new Vector2(0, r),
            p + new Vector2(-r, 0), p + new Vector2(0, -r)];
        canvas.DrawColoredPolygon(path[..4], Ink);
        canvas.DrawPolyline(path, c, 1.65f, true);
    }

    private Color ZoneColor(int i) => view.Control[i] == null ? Brass : view.Control[i] == Player ? Mine : Enemy;

    // A soft low-resolution mask follows the same per-cell visibility as the simulation.
    private BattleView? fogView;
    private ImageTexture? fog;
    private bool[] visibility = [];
    private byte[] fogPixels = [];

    private void UpdateFog()
    {
        var board = Location.Board;
        const int border = 9;
        int w = board.Width + 2 * border, h = board.Height + 2 * border;
        if (fogView == null || !ReferenceEquals(fogView, view) && !view.SameObservers(fogView))
        {
            Color distant = new("181e1c00"), hidden = new("11202773");
            if (fog == null)
            {
                // Preserve the full visibility mask through the outermost
                // tile. Beyond it the terrain itself fades to the horizon.
                using var background = Image.CreateEmpty(w,h,false,Image.Format.Rgba8);
                background.Fill(distant);
                for (int ring=border-1; ring>=0; ring--)
                {
                    var area = new Rect2I(border-ring,border-ring,board.Width+2*ring,board.Height+2*ring);
                    background.FillRect(area,hidden.Lerp(distant,Mathf.SmoothStep(1,border-1,ring)));
                }
                fogPixels = background.GetData();
                visibility = new bool[board.Width*board.Height];
            }
            // Replace every playable alpha byte, including lost contacts,
            // before a single upload. The RGB channels never change.
            view.FillVisibility(visibility);
            byte shade = (byte)hidden.A8;
            for (int y=0; y<board.Height; y++)
            for (int x=0; x<board.Width; x++)
                fogPixels[4*((y+border)*w+x+border)+3] = visibility[y*board.Width+x] ? (byte)0 : shade;
            using var mask = Image.CreateFromData(w,h,false,Image.Format.Rgba8,fogPixels);
            if (fog == null)
            {
                fog = ImageTexture.CreateFromImage(mask);
                fogLayer.Texture = fog;
                fogLayer.Mesh = FogSurface(w,h,border);
            }
            else
                fog.Update(mask);
        }
        fogView = view;
    }

    private (Transform3D Camera, float Zoom, Vector2 Size) fogProjection;

    private void ProjectFog()
    {
        var projection = (camera.Transform,camera.Size,Size);
        if (projection == fogProjection) return;
        fogProjection = projection;
        // The camera is orthographic. Project the grade as well as the map
        // coordinates, including when a rotated hillside crosses the screen.
        Vector3 ScreenPoint(Vector3 p)
        {
            var point = camera.UnprojectPosition(p);
            return new(point.X,point.Y,0);
        }
        var origin = ScreenPoint(Vector3.Zero);
        fogMaterial.SetShaderParameter("world_to_screen", new Transform3D(
            ScreenPoint(Vector3.Right)-origin, ScreenPoint(Vector3.Up)-origin,
            ScreenPoint(Vector3.Back)-origin, origin));
        RenderingServer.CanvasItemSetCustomRect(fogLayer.GetCanvasItem(),true,new Rect2(Vector2.Zero,Size));
    }

    private ArrayMesh FogSurface(int w, int h, int border)
    {
        var vertices = new Vector2[(w+1)*(h+1)];
        var grades = new float[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var indices = new int[w*h*6];
        int k = 0;
        for (int row=0; row<=h; row++)
        for (int column=0; column<=w; column++)
        {
            int i = row*(w+1)+column;
            float x = column-border-.5f, z = row-border-.5f;
            vertices[i] = new(x,z);
            grades[i] = Location.SurfaceHeight(x,z);
            uv[i] = new((float)column/w,(float)row/h);
            if (row==0 || column==0) continue;
            int above = i-w-1;
            indices[k++] = above-1;
            indices[k++] = above;
            indices[k++] = i;
            indices[k++] = above-1;
            indices[k++] = i;
            indices[k++] = i-1;
        }
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.Custom0] = grades;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,flags:Landscape.ScalarAttribute);
        return mesh;
    }

    private void Tile(Cell cell, Color tint, bool hover)
    {
        Vector2 Corner(float dx, float dz)
        {
            float x = cell.X+dx, z = cell.Y+dz;
            return camera.UnprojectPosition(new(x,Location.Grade(x,z),z));
        }
        Vector2[] corners = [Corner(-.47f,-.47f), Corner(.47f,-.47f), Corner(.47f,.47f), Corner(-.47f,.47f)];
        if (!hover)
            canvas.DrawColoredPolygon(corners, new Color(tint, .17f));
        canvas.DrawPolyline([..corners, corners[0]], tint, hover ? 3 : 1, true);
    }

    private void DrawExits()
    {
        if (Pixels < 35)
            return;
        foreach (var cell in Location.Board.Ladders.Concat(view.Breaches).Distinct())
        {
            var p = Screen(cell) - new Vector2(0, .35f * Pixels + 7);
            if (!OnMap(p))
                continue;
            bool breached = view.Breaches.Contains(cell);
            var tint = breached ? Mine : Brass;
            canvas.DrawCircle(p, 9, Ink);
            if (breached)
            {
                Line(p + new Vector2(-5, 2), p + new Vector2(0, -3), tint, 2);
                Line(p + new Vector2(0, -3), p + new Vector2(5, 2), tint, 2);
                continue;
            }
            foreach (int side in new[] { -3, 3 })
                Line(p + new Vector2(side, -5), p + new Vector2(side, 5), tint, 1.6f);
            for (int i = -3; i <= 3; i += 3)
                Line(p + new Vector2(-3, i), p + new Vector2(3, i), tint, 1.5f);
        }
    }

    private void DrawBunkers()
    {
        foreach (var door in Location.Bunkers)
        {
            if (view.Breaches.Contains(door))
                continue;
            int count = view.Own.Count(p=>p.Shelter?.Door==door);
            if (Pixels<26 && count==0 && hover!=door)
                continue;
            var at = Screen(door)-Vector2.Down*(Pixels*.47f+9);
            if (!OnMap(at))
                continue;
            int hits = view.BunkerHits.GetValueOrDefault(door);
            var tint = count>0 ? Mine : hits>=Battle.BunkerProtection ? Enemy : Brass;
            float w = count>0 ? 43 : 24;
            var tag = new Rect2(at-new Vector2(w*.5f,11),new(w,22));
            Fill(tag,Ink);
            Frame(tag,tint);
            var roof = tag.Position+new Vector2(12,9);
            Line(roof+new Vector2(-7,1),roof+new Vector2(-4,-4),tint,2);
            Line(roof+new Vector2(-4,-4),roof+new Vector2(4,-4),tint,2);
            Line(roof+new Vector2(4,-4),roof+new Vector2(7,1),tint,2);
            Fill(new(roof+new Vector2(-6,1),new(12,4)),tint);
            Fill(new(roof+new Vector2(-2,1),new(4,4)),Ink);
            for (int i=0;i<Battle.BunkerProtection;i++)
                Fill(new(tag.Position+new Vector2(3+i*3.8f,17),new(3,2)),i+hits<Battle.BunkerProtection ? tint : Trim);
            if (count>0)
                Text(count.ToString(),at.X+10,at.Y+5,14,Mine,true);
        }
    }

    private void DrawSites()
    {
        DrawExits();
        DrawBunkers();
        if (TrenchHover)
        {
            foreach (var loop in landscape.Outline(Location,Player,hover))
            {
                var line = loop.Select(p=>camera.UnprojectPosition(new Vector3(p.X,Location.SurfaceHeight(p.X,p.Y)+.04f,p.Y))).ToArray();
                canvas.DrawPolyline(line,new Color("380b0acc"),5,true);
                canvas.DrawPolyline(line,new Color("ff4338"),2.6f,true);
            }
        }
        if (!Targeting && blueprint == null && CanAttackHouses && HouseAtCursor() is Cell house)
            Tile(house, view.Occupant(house)?.Side == Player.Other() ? Enemy :
                view.Houses[house] == 0 || ShowStances ? Mine : Brass, true);
        foreach (var line in view.Lines)
            foreach (var section in line.Pending)
                Tile(section,Brass,true);
        if (blueprint is Kind type)
        {
            for (int y = 0; y < Location.Board.Height; y++)
            for (int x = 0; x < Location.Board.Width; x++)
            {
                var cell = new Cell(x, y);
                if ((type.Barrier() ? Battle.SectionError(view,type,cell) : Battle.PlacementError(view,type,cell)) != null)
                    continue;
                Tile(cell, view.InTerritory(cell) ? new Color("92ffdc5d") : new Color("eabd747a"), false);
            }
            if (Location.Board.Contains(hover))
            {
                var color = Battle.PlacementError(view, type, hover) == null ? new Color("90ffc9") : Enemy;
                if (type.Barrier())
                {
                    foreach (var cell in Battle.ConstructionPath(plotStart ?? hover,hover))
                        Tile(cell,Battle.SectionError(view,type,cell)==null ? Mine : Enemy,true);
                }
                else
                {
                    var siteArea = Footprint.Site(type,hover);
                    foreach (var cell in siteArea.Cells().Where(view.Board.Contains))
                        Tile(cell,color,true);
                    if (type==Kind.Factory)
                        foreach (var door in Battle.Exits(siteArea).Where(view.Board.Contains))
                            Tile(door,Brass,true);
                    Range(hover,type,color);
                }
            }
            if (VisibleAirfieldSite is Cell site)
            {
                Tile(site, Ivory, true);
                var at = Screen(site);
                Fill(new Rect2(at - new Vector2(32,11),new Vector2(64,22)),Ink);
                Text("Eingabe",at.X,at.Y+5,14,Ivory,true);
            }
        }
    }

    private void DrawMarkers()
    {
        GroupMarkers();
        DrawTravelPreview();
        var size = Size;
        float zoom = camera.Size;
        // Allow for the entire compact badge, including the treatment cross.
        var badges = FieldBounds.Grow(40);
        foreach (var p in view.Contacts)
            Token(p,false,size,zoom,badges);
        foreach (var p in view.Own)
            Token(p,true,size,zoom,badges);
        DrawPlatoons();
        if (view.Column is { Count:>0 }) DrawColumnTags();
    }

    private void DrawEffects()
    {
        if (!Stopped)
        {
            float strength = 1f - (float)(elapsed / Session.StepSeconds);
            foreach (var impact in view.Impacts)
            {
                if (impact.Kind.Artillery() || impact.Kind == Kind.Flame && impact.Destroyed) continue;
                var at = impact.Victim is Kind target && target.Airborne()
                    ? camera.UnprojectPosition(troops.AirPosition(view, impact.At, target))
                    : Screen(impact.At) - Vector2.Down * Pixels * .19f;
                if (impact.Melee)
                {
                    Text("Nahkampf",at.X,at.Y-25,14,Brass,true);
                    continue;
                }
                var from = impact.Kind == Kind.Biplane
                    ? camera.UnprojectPosition(troops.AirPosition(view, impact.From, Kind.Biplane))
                    : impact.From != impact.At && impact.Kind.GroundTroop() && view.StandingHouse(impact.From)
                        ? camera.UnprojectPosition(Troops.WindowPoint(view,impact.From,impact.At))
                        : Screen(impact.From) - Vector2.Down * Pixels * .21f;
                var fire = impact.Kind == Kind.Flame ? new Color("ff9640") : new Color("ffdf92");
                if (!impact.Destroyed && impact.From != impact.At && !Troops.Traced(impact))
                    Line(from.Lerp(at, 1 - strength), at, new Color(fire, strength * .91f),
                        impact.Kind == Kind.Flame ? 5 : 1.7f);
                float r = Pixels * (impact.Destroyed ? .59f : .26f) * (1.1f - strength);
                canvas.DrawCircle(at, r, new Color(fire, strength * .42f));
                canvas.DrawCircle(at, r * .49f, new Color(Ivory, strength * .9f));
            }
        }
        foreach (var unit in view.Own)
            if (view.ArtilleryWarning(unit))
            {
                var point = Marker(unit);
                if (!OnMap(point)) continue;
                var badge = point+new Vector2(17,-22);
                canvas.DrawCircle(badge,11,Ink);
                Text("!",badge.X,badge.Y+6,17,Enemy,true);
            }
        DrawVariants();
        DrawWaypoints();
        DrawRouteNumbers();
        if (heldOrder==null) DrawCommandCursor();
        if (drag is Vector2 start && start.DistanceTo(cursor) > 6)
        {
            var box = new Rect2(start, cursor - start).Abs();
            Fill(box, new Color(Mine, .11f));
            Frame(box, Mine, 1.5f);
        }
    }

    private void Ellipse(Vector2 at, float radius, Color color, float width)
    {
        var points = new Vector2[65];
        for (int i = 0; i <= 64; i++)
        {
            float angle = i * Mathf.Tau / 64;
            points[i] = at + new Vector2(Mathf.Cos(angle), Inclination * Mathf.Sin(angle)) * radius;
        }
        canvas.DrawPolyline(points, color, width, true);
    }

    private int BalloonSight => Kind.Balloon.Info().Sight/(view.Weather==Conditions.Fog ? 2 : 1);

    private void Range(Cell cell, Kind kind, Color color)
    {
        var stats = Location.Info(kind);
        int radius = kind switch
        {
            Kind.Balloon => BalloonSight,
            Kind.Medic => Battle.AidRadius,
            Kind.Sandbags => 2,
            _ => stats.Range
        };
        if (radius > 0)
            Ellipse(Screen(cell), Pixels * radius, new Color(color, .48f), 1.5f);
        if (stats.MinimumRange > 0)
            Ellipse(Screen(cell), Pixels * stats.MinimumRange, new Color(Enemy, .86f), 2);
    }

    private void Token(Piece p, bool own, Vector2 size, float zoom, Rect2 badges)
    {
        if (p.Underground(view.Tick))
            return;
        var at = Marker(p);
        bool balloon = p.Kind == Kind.Balloon;
        if (balloon)
        {
            if (own && session.Selection.Contains(p.Id))
                Range(p.Cell, p.Kind, Mine);
            if (!OnMap(at))
                at = Screen(p.Cell);
        }
        float pixels = size.Y/zoom;
        if (p.Garrisoned && at.Y < Header-pixels*.2f)
            return;
        if (at.X < -pixels || at.X > size.X + pixels || at.Y < Header - pixels || at.Y > size.Y - Deck + pixels)
            return;
        bool selected = own && session.Selection.Contains(p.Id);
        var tint = own ? Mine : Enemy;
        if (own && Guide.Unit==p.Id)
        {
            float radius=Mathf.Max(18,pixels*.48f);
            canvas.DrawArc(at,radius,0,Mathf.Tau,40,Ink,5,true);
            canvas.DrawArc(at,radius,0,Mathf.Tau,40,Brass,3,true);
        }
        if (selected)
        {
            if (p.Concealed && !Targeting && blueprint==null)
                foreach (var cell in Battle.AmbushFields(view.Board,p.Cell))
                    Tile(cell,new Color(ShelterTint,.6f),false);
            if (p.Garrisoned)
                Tile(p.Cell,Ivory,true);
            if (session.Selection.Count == 1)
            {
                if (!balloon && p.Flight?.OnGround != true && p is not { Assignment:AmbushOrder, Target:null })
                {
                    var defence = view.Platoons.FirstOrDefault(g=>g.Leader==p.Id)?.Order;
                    Range(defence?.Task==Mission.Defend ? defence.Goal : p.Cell,p.Kind,tint);
                }
                int radius=p.PioneerActive(view.Tick) ? Battle.PioneerRadius : p.BuildRadius(view.Tick);
                if (radius>0 && p.Opposite==null)
                    Ellipse(at, Pixels * radius, Brass, 1.8f);
            }
            if ((p.Response?.Destination ?? p.Target ?? p.Station) is Cell target && target != p.Cell)
            {
                var shade = p.Assignment?.Kind switch
                {
                    OrderKind.Advance => AdvanceTint, OrderKind.Patrol => PatrolTint,
                    OrderKind.Retreat => Mine, OrderKind.Attack or OrderKind.Assault or OrderKind.Barrage => Enemy,
                    OrderKind.Cover or OrderKind.Ambush => ShelterTint, OrderKind.Capture => Brass,
                    null when p.Station==target && p.CanFollowPlatoon && p.Treating==null &&
                        view.Platoons.Any(g=>g.Number==p.PlatoonNumber && g.Order?.Task==Mission.Cover) => ShelterTint,
                    _ => p.Automatic!=null || p.Duty!=null ? ShelterTint : Ivory
                };
                Ellipse(Screen(target), 10, shade, 2);
            }
        }

        if (p.Garrisoned)
        {
            DrawOccupant(p,selected,tint);
            return;
        }
        if (own && clustered.Contains(p.Id))
        {
            if (selected) DrawSelection(at,10);
            else canvas.DrawCircle(at,3,Mine);
            return;
        }
        if (own && zoom>=20 && p.PlatoonNumber is int number)
        {
            var badge=new Rect2(at.X-9,at.Y-9,18,18);
            Fill(badge,new Color(selected ? Ivory : Ink,.84f));
            Frame(badge,selected ? Ink : Mine,selected ? 1.5f : 1);
            PlatoonText(number.ToString(),at.X,at.Y+4,12,selected ? Ink : Mine,true);
            return;
        }
        if (selected) DrawSelection(at,9);
        bool ready = p.Ready(view.Tick);
        bool hq = p.Kind == Kind.HQ;
        bool airBuild = !ready && p.Kind == Kind.Biplane;
        if (ready && !selected && !hq && p.Kind is not (Kind.Barracks or Kind.Factory or Kind.Airfield) && !balloon && p.Health == p.Stats.Health && !p.Kind.Mobile())
        {
            canvas.DrawCircle(at + Vector2.Right * Pixels * .35f, 4, Ink);
            canvas.DrawCircle(at + Vector2.Right * Pixels * .35f, 2.5f, tint);
            return;
        }
        bool compact = ready && !hq && !selected && zoom >= 10;
        float offset = hq || p.Kind==Kind.Factory ? -1.39f : airBuild ? -1.02f : -.61f;
        var origin = at + new Vector2(0, balloon ? -pixels * .49f - 9 :
            compact ? pixels * .28f : pixels * offset - 9);
        if (compact && p.Kind.GroundTroop() && !badges.HasPoint(origin)) return;
        if (hq && Location.TrenchVictory)
        {
            // A lock replaces the health bar for invulnerable headquarters.
            var plate = new Rect2(origin.X-24,origin.Y-21,48,21);
            Fill(plate,Ink);
            Frame(plate,tint);
            var key = origin + new Vector2(-12,-10);
            canvas.DrawArc(key,3.8f,Mathf.Pi,Mathf.Tau,12,tint,1.7f,true);
            Fill(new(key.X-5,key.Y,10,6),tint);
            Text("HQ",origin.X+8,origin.Y-6,13,tint,true);
            return;
        }
        float width = hq ? 52 : compact ? 21 : 34;
        if (compact && (p.Kind.Mobile() || balloon))
        {
            origin.X += 7;
            var badge = origin + new Vector2(-width * .5f - 8, 1);
            DrawBadge(p.Kind,badge,own);
        }
        float progress = ready ? (float)p.Health / p.Stats.Health :
            1f - (p.ReadyAt - view.Tick) / (float)p.Stats.BuildTicks;
        Fill(new(origin.X - width / 2 - 2, origin.Y - 2, width + 4, 8), Ink);
        Fill(new(origin.X - width / 2, origin.Y, progress * width, 4), ready ? tint : Brass);
        if (own && ready && p.Kind is Kind.Barracks or Kind.Factory or Kind.Airfield &&
            !(selected && session.Selection.Count==1) && (p.Kind!=Kind.Airfield || view.Aircraft(p.Cell)==null))
        {
            var badge = origin - new Vector2(0,14);
            Fill(new(badge.X-17,badge.Y-10,34,20),Ink);
            if (view.Training.TryGetValue(p.Id,out var recruits))
                Text(recruits.Count.ToString(),badge.X,badge.Y+5,14,recruits.ReadyAt==null ? Enemy : Brass,true);
            else
                MapIcon(canvas,p.Kind,badge,.48f,Mine);
        }
        if (own && view.Own.Any(unit => unit.Repairing == p.Id || unit.Treating==p.Id && unit.Cell.Within(p.Cell,1)))
        {
            var cross = origin + new Vector2(width * .5f + 10,2);
            canvas.DrawCircle(cross,8,Ink);
            Line(cross - Vector2.Right * 5, cross + Vector2.Right * 5, new Color("84e79a"),3);
            Line(cross - Vector2.Up * 5, cross + Vector2.Up * 5, new Color("84e79a"),3);
        }
        if (!own)
            canvas.DrawColoredPolygon([origin + new Vector2(-5, -8), origin + new Vector2(5, -8),
                origin + new Vector2(0, -3)], Enemy);
        if (own && p.Exhausted)
        {
            var badge=origin+new Vector2(width*.5f+10,1);
            canvas.DrawCircle(badge,8,Ink);
            Text("!",badge.X,badge.Y+5,14,Brass,true);
        }
        if (hq || !ready || selected && session.Selection.Count == 1 && view.Column?.ContainsKey(p.Id)!=true)
        {
            string label = !ready ? $"{(p.ReadyAt - view.Tick + 3) / 4} s" : hq ? "HQ" : p.Name;
            float w = ThemeDB.FallbackFont.GetStringSize(label, fontSize: 13).X + 14;
            Fill(new(origin.X - w / 2, origin.Y - 22, w, 20), Ink);
            Text(label, origin.X, origin.Y - 7, 13, ready ? tint : Brass, true);
        }
    }

    private string HouseHint(Cell cell, int health)
    {
        string info = $"Haus   {health}/{Buildings.HouseHealth}   ·   {Buildings.Protection(health)} % Schutz";
        if (view.Occupant(cell) is Piece p)
        {
            if (p.Side != Player)
                return $"{info}   ·   Gegner im Haus   ·   Rechtsklick zum Angreifen";
            if (p.Assignment is AmbushOrder)
                return $"{info}   ·   {Activity(p,view.Tick)}";
            return $"{info}   ·   {p.Stats.Name} {p.Health}/{p.Stats.Health}   ·   " +
                (session.Selection.Contains(p.Id) ? "Ziel im Freien zum Verlassen" : "Klick zum Auswählen");
        }
        if (view.Own.Any(p => p.Entering && p.Target == cell))
            return $"{info}   ·   Trupp unterwegs";
        if (view.Own.Any(p => session.Selection.Contains(p.Id) && p.Kind.Outpost() &&
            !p.Stats.Reaches(p.Cell,cell)))
            return $"{info}   ·   Außer Reichweite";
        if (ShowStances)
            return Size.X < 1200
                ? $"{health}/{Buildings.HouseHealth} · {Buildings.Protection(health)} % · Rechtsklick besetzt · Alt + Rechtsklick greift an"
                : $"{info}   ·   Rechtsklick besetzt   ·   Alt + Rechtsklick greift an";
        return info + (CanAttackHouses ? "   ·   Rechtsklick zum Angreifen" : "   ·   Ein Trupp kann einziehen");
    }

    private Rect2 OccupantBadge(Piece p, bool selected)
    {
        float offset = view.Houses[p.Cell]*3 <= Buildings.HouseHealth ? .61f : .91f;
        var pos = Screen(p.Cell) - new Vector2(0,Pixels*offset+11);
        pos.Y = Mathf.Max(Header+(selected ? 38 : 14),pos.Y);
        float w = selected || camera.Size < 9 ? 82 : 48;
        return new(pos.X-w/2,pos.Y-11,w,23);
    }

    private void DrawOccupant(Piece p, bool selected, Color tint)
    {
        int hp = view.Houses[p.Cell];
        var rect = OccupantBadge(p,selected);
        var pos = rect.GetCenter();
        float w = rect.Size.X;
        Fill(rect,Ink);
        Frame(rect,selected ? Ivory : tint);
        var icon = pos+new Vector2(12-w/2,0);
        Line(icon+new Vector2(-7,0),icon+new Vector2(0,-6),tint,2);
        Line(icon+new Vector2(0,-6),icon+new Vector2(7,0),tint,2);
        Frame(new(icon.X-4,icon.Y,8,6),tint,1.6f);
        float length = w-27;
        float x = icon.X+10;
        Fill(new(x,pos.Y-5,length,4),Hairline);
        Fill(new(x,pos.Y+2,length,4),Hairline);
        Fill(new(x,pos.Y-5,length*p.Health/p.Stats.Health,4),tint);
        Fill(new(x,pos.Y+2,length*hp/Buildings.HouseHealth,4),hp<=50 ? Enemy : Brass);
        if (selected)
        {
            Fill(new(pos.X-89,pos.Y-33,178,22),Ink);
            Text($"{p.Stats.Name} im Haus",pos.X,pos.Y-17,13,tint,true);
        }
    }

    private static readonly (Posture Mode, string Caption)[] Stances =
        [(Posture.Auto, "A  Auto"), (Posture.Kneel, "K  Knien"), (Posture.Prone, "L  Liegen")];

    internal Rect2 StanceButton(int i) => DeckButton(Size.X-267+86*i,81);

    private bool ShowStances => blueprint == null && view.Own.Any(p =>
        session.Selection.Contains(p.Id) && p.Kind.GroundTroop() && p.Ready(view.Tick));

    internal Rect2 ExitHouseButton => DeckButton(Size.X-186,172);
    private Piece? SelectedOccupant => session.Selection.Count == 1 && blueprint == null ?
        view.Own.FirstOrDefault(p=>p.Garrisoned && session.Selection.Contains(p.Id)) : null;

    private void ToggleBayonet()
    {
        var infantry=SelectedTroops().Where(p=>p.Kind==Kind.Infantry && !p.Carrier).ToArray();
        if (infantry.Length==0) { Notify("Infanterie wählen"); return; }
        bool enabled=infantry.Any(p=>!session.ManualBayonet(p));
        var error=session.Submit(new(PlayerAction.Bayonet,enabled ? 1 : 0,Units:[..infantry.Select(p=>p.Id)]));
        RecordInput(view.Tick,$"Bayonet {enabled}",session.Selection,error ?? "OK");
        view = session.View;
        expanded = null;
        Notify(error ?? (session.Planning ? $"Geplant · Bajonett manuell {(enabled ? "an" : "aus")}" :
            enabled ? "Bajonett manuell aktiviert" : "Bajonett automatisch im Graben, beim Sturm und im Hinterhalt"));
    }

    private void DrawStances()
    {
        if (SelectedOccupant != null)
        {
            var button = ExitHouseButton;
            Fill(button,button.HasPoint(cursor) ? new("46544f") : new("293636"));
            Frame(button,Brass);
            Text("E    Gebäude verlassen",button.GetCenter().X,button.GetCenter().Y+4,12,Ivory,true);
            return;
        }
        for (int i = 0; i < Stances.Length; i++)
        {
            var (stance, title) = Stances[i];
            var rect = StanceButton(i);
            bool active = view.Own.Where(p => session.Selection.Contains(p.Id) && p.Kind.GroundTroop())
                .All(p => p.Preference == stance);
            Fill(rect, active ? Brass : rect.HasPoint(cursor) ? new("46544f") : new("293636"));
            Frame(rect, active ? Brass : Hairline);
            Text(title,rect.GetCenter().X,rect.GetCenter().Y+4,12,active ? Ink : Ivory,true);
        }
    }

    internal string DeckText { get; private set; } = "";

    private void DrawDeck()
    {
        float y = CardDeckTop;
        ExerciseMarkers(true);
        var guide = TrainingAnchor();
        var hovering = ConstructionAt(cursor);
        bool showNext=false;
        string info;
        var color = Ivory;
        if (Targeting)
        {
            info = messageTime > 0 ? message : PlotHint();
            color = messageTime > 0 ? Enemy : plotting == OrderKind.Patrol ? PatrolTint :
                plotting == OrderKind.Ambush ? ShelterTint : AdvanceTint;
        }
        else if (messageTime>0 && (OnOrderBar(cursor) || InSidebar(cursor) || ZoneAt(cursor)!=null))
            info = message;
        else if (PanelHint() is string hintText)
            info = hintText;
        else if (hovering is Kind k)
        {
            var data = Location.Info(k);
            string hint = k.Barrier() ? "Je Abschnitt   ·   Linie ziehen oder zwei Felder wählen" :
                k==Kind.Nest ? $"Erweitert den Baubereich um {Battle.NestRadius} Felder" : data.Hint;
            string cost = view.UnlimitedSupply ? "Kostenlos" : $"{data.Cost} Nachschub";
            info = $"{Ordnance.Name(k,Player)}   ·   {cost}   ·   {data.Seconds} s     {hint}";
            color = (view.UnlimitedSupply || view.Supply >= data.Cost) ? Ivory : Enemy;
        }
        else if (blueprint is Kind barrier && barrier.Barrier())
        {
            bool over = view.Board.Contains(hover);
            string action = plotStart==null ? "Linie ziehen oder Anfang anklicken" : "Endpunkt anklicken";
            string? error = null;
            string price = "";
            if (over)
            {
                var path = Battle.ConstructionPath(plotStart ?? hover,hover);
                error = path.Select(c=>Battle.SectionError(view,barrier,c)).FirstOrDefault(e=>e!=null);
                if (path.Length>1)
                    price = view.UnlimitedSupply ? $"{path.Length} Abschnitte   ·   " :
                        $"{path.Length} × {barrier.Info().Cost} = {path.Length*barrier.Info().Cost} Nachschub   ·   ";
            }
            color = error==null ? Mine : Enemy;
            info = $"{barrier.Info().Name}   ·   {price}{error ?? action}   ·   Esc bricht ab";
        }
        else if (blueprint is Kind type)
        {
            var error = Battle.PlacementError(view, type, hover);
            string hint = view.Ruin(hover) && !type.Mobile() ? "Linksklick räumt die Ruine und startet den Bau" :
                type==Kind.Nest && view.Options.Sectors ? "Klick für Automatisch · Alt + Klick zum Ausrichten" :
                type == Kind.Balloon ? $"Sichtweite {BalloonSight} Felder   ·   Linksklick zum Platzieren" :
                "Linksklick zum Platzieren";
            info = $"{Ordnance.Name(type,Player)}     {error ?? hint}    ·    Esc zum Abbrechen";
            color = error == null ? Mine : Enemy;
            if (type == Kind.Airfield && airfieldSite != null)
            {
                string shortcut = VisibleAirfieldSite != null ? "Eingabe baut am markierten Platz" : "H zeigt den Platz am HQ";
                string action = Location.Board.Contains(hover) && error != null ? error : "Freies Feld anklicken";
                info = $"Flugplatz    ·    {shortcut}    ·    {action}    ·    Esc bricht ab";
                color = Ivory;
            }
        }
        else if (messageTime<=0 && VariantInfo() is string variant)
            info=variant;
        else if (SingleMedic is Piece medic && AtCursor(view.Own.Where(p=>view.CanTreat(medic,p))) is Piece patient)
            info = $"Rechtsklick zum Versorgen   ·   {patient.Name}   ·   {patient.Health} / {patient.Stats.Health}";
        else if (view.Own.Any(p => p.Kind == Kind.Pioneer && session.Selection.Contains(p.Id)) &&
            AtCursor(view.Own.Where(p => p.Damaged(view.Tick))) is Piece repair)
        {
            string action = view.Own.Any(p => p.Repairing == repair.Id) ? "Reparatur läuft" :
                view.Own.Any(p => p.RepairOrder == repair.Id) ? "Pionier unterwegs" : "Rechtsklick zum Reparieren";
            info = $"{action}   ·   {repair.Stats.Name}   ·   {repair.Health} / {repair.Stats.Health}";
            color = new Color("84e79a");
        }
        else if (session.Selection.Count == 1 && view.Own.FirstOrDefault(p =>
            session.Selection.Contains(p.Id) && p.Flight != null && p.Ready(view.Tick)) is Piece plane)
        {
            var flight = plane.Flight!;
            string hint = flight.OnGround ? "Rechtsklick auf neues Ziel" : "S   Rückkehr   ·   Rechtsklick   Neues Ziel";
            info = $"Doppeldecker   ·   {flight.Label}   ·   {hint}";
        }
        else if (SelectedGuns() is { Length:>0 } battery && !ShowStances)
        {
            showNext=true;
            string title = battery.Length==1 ? Ordnance.Name(battery[0].Kind,battery[0].Side,Location.IsWinter,Location.IsVerdun)+"   ·   " : "";
            if (battery.Any(p=>p.Packed)) title+="Abbau / Transport / Aufbau   ·   ";
            info = messageTime>0 ? message : title+"Rechtsklick   Verlegen     Umschalt + F   Trommelfeuer auch ohne Sicht     I   Sperrfeuer     S   Halt";
        }
        else if (CanOrderAssault && AtCursor(view.Own)==null)
        {
            var participants = view.Own.Where(SelectedAttacker).Where(InTrenchRange).ToArray();
            int posts = participants.Count(p=>p.Kind.Artillery());
            info = messageTime>0 ? message : participants.Length==0 ? "Graben außerhalb der Reichweite" :
                $"{(Targeting ? "Linksklick" : "Rechtsklick")} auf die Grabenlinie   ·   {participants.Length-posts} Trupps   ·   {posts} im Trommelfeuer";
            color = Enemy;
        }
        else if (HouseAtCursor() is Cell house)
        {
            int hp = view.Houses[house];
            info = hp == 0 ? WinterPractice ? "Hausruine   ·   20 % Deckung" :
                "Hausruine   ·   20 % Deckung   ·   Neubau räumt die Trümmer" :
                (Location.IsWinter && Uschok.Shelter(house) ? "Wärmestube   ·   12 % Erholung/s   ·   " : "")+HouseHint(house,hp);
        }
        else if (view.WreckAt(hover) is Wreck wreck)
            info = $"Trümmer   ·   {Ordnance.Name(wreck.Kind,wreck.Side,verdun:Location.IsVerdun)}   ·   20 % Deckung   ·   Neubau räumt die Trümmer";
        else if (Location.Landmark is { } crater && crater.Contains(hover))
            info = crater.Basin(hover) ? "Lochnagar   ·   Kratermulde gesperrt" :
                "Lochnagar   ·   Begehbarer Kreiderand   ·   Kein Bauplatz";
        else if (view.Crater(hover))
            info = "Granattrichter   ·   20 % Deckung   ·   Ausstieg dauert 0,5 s länger";
        else if (Location.Bunkers.Contains(hover) && !view.Breaches.Contains(hover))
        {
            int hits = view.BunkerHits.GetValueOrDefault(hover);
            string damage = hits==Battle.BunkerProtection ? "Nächster direkter Treffer zerstört den Bunker" :
                $"{hits} von {Battle.BunkerProtection} Treffern abgefangen";
            info = $"Bunker   ·   {damage}";
            if (!Battle.EnemyTrench(Location,Player,hover))
                info += $"   ·   {view.Own.Count(p=>p.Shelter?.Door==hover)}/{Battle.BunkerCapacity} belegt";
        }
        else if (Location.ObjectiveTrench(hover))
        {
            int zone = Enumerable.Range(0,Location.Zones.Count).First(i=>Location.Zones[i].Contains(hover));
            info = $"{(Location.IsVerdun ? Verdun.Names[zone] : Location.IsNimy ? Nimy.Name(zone) : Location.IsWinter ? "Ziel" : "Graben")} {Letter(zone)}   ·   {ZoneStatus(zone)}   ·   Rechtsklick auf die Raute zum Einnehmen";
        }
        else if (Location.Board.Trenches.Contains(hover))
        {
            info = view.Breaches.Contains(hover) ? "Verschütteter Abschnitt   ·   Hier können Trupps herausklettern" :
                Location.Board.Ladders.Contains(hover) ? "Leiter   ·   Ausstieg aus dem Graben" :
                "Schützengraben   ·   Einstieg überall, Ausstieg an Leitern und Einbruchstellen";
            if (session.Selection.Any(id => view.Own.Any(p => p.Id == id && p.Kind.Artillery())) && !view.Breaches.Contains(hover))
                info = "Geschütze können Gräben nicht überqueren   ·   Umschalt + F für Trommelfeuer";
        }
        else if (messageTime > 0)
            info = message;
        else if (session.Selection.Count == 1 &&
            view.Own.FirstOrDefault(p => session.Selection.Contains(p.Id)) is Piece selected &&
            selected.Kind != Kind.HQ && (!selected.Kind.Mobile() || !selected.Ready(view.Tick)))
            info = $"{Ordnance.Name(selected.Kind,selected.Side,verdun:Location.IsVerdun)}    {selected.Health} / {selected.Stats.Health}    ·    {selected.Stats.Hint}"+(Location.FixedRoster ? "" : "    ·    Löschtaste   Rückbau");
        else if (session.Selection.Count == 1 && ShowStances)
        {
            showNext=true;
            var unit = view.Own.Single(p => session.Selection.Contains(p.Id));
            var state = unit.Shelter!=null ? Activity(unit,view.Tick) :
                unit.Response is {Shell:true} ? "Artillerie! Deckung suchen" :
                unit.Halted || unit.Advancing || unit.Assignment != null || unit.Duty != null || unit.Station!=null || unit.Treating!=null ? Activity(unit,view.Tick) :
                unit.Entering ? "Besetzt Gebäude" : unit.Garrisoned ?
                $"Im Haus   ·   {Buildings.Protection(view.Houses[unit.Cell])} % Schutz" :
                unit.Automatic != null ? $"Automatisch   ·   {Activity(unit,view.Tick)}" :
                unit.MoveAt > view.Tick ? "Unterwegs" : view.Stance(unit).Label();
            string extra = Location.IsNimy && unit.Kind==Kind.Pioneer ? "   ·   F8   Brücken" :
                unit.PioneerActive(view.Tick) ? "   ·   Bau und Reparatur aktiv" : "";
            if (view.Own.FirstOrDefault(b => b.Id == (unit.Repairing ?? unit.RepairOrder)) is Piece site)
            {
                state = unit.Repairing != null ? "Repariert" : "Auf dem Weg zu";
                extra = $" {site.Stats.Name}   ·   {site.Health} / {site.Stats.Health}";
            }
            if (!Location.IsWinter && !Location.IsNimy && unit.Kind==Kind.Infantry && unit.Assignment is not AmbushOrder)
            {
                int seconds = Mathf.CeilToInt((unit.GrenadeAt-view.Tick)/(float)Battle.TicksPerSecond);
                extra = seconds>0 ? $"   ·   Handgranate in {seconds} s" : "   ·   Handgranate bereit";
            }
            if (unit.Garrisoned)
                extra = "   ·   Rechtsklick ins Freie zum Verlassen";
            else if (view.Cover(unit.Cell))
                extra += "   ·   In Deckung";
            if (unit.PlatoonNumber is int n) extra += $"   ·   {n}. Zug";
            if (session.Match.Journal?.Member(unit.Id) is { } member)
                extra=$"   ·   {member.Mark}   ·   "+(member.Tours>0 ? "Zweiter Einsatz" :
                    member.Relief ? "Ablösung" : member.Replacement ? "Ersatz" : "Erster Einsatz");
            if (Location.IsWinter)
            {
                string rest=unit.Garrisoned && Uschok.Shelter(unit.Cell) ? "warm · 12 %/s" : view.Whiteout ? "Rast · 1 %/s" : "Rast · 3 %/s";
                extra=$"   ·   Erschöpfung {unit.Fatigue} %   ·   {(unit.Exhausted ? "Marsch & Feuer langsamer" : rest)}";
            }
            if (unit.UnderArtilleryFire(view.Tick)) state="Niedergehalten · "+state;
            info = $"{((Location.IsWinter || Location.IsVerdun) && !unit.Carrier ? Ordnance.Name(unit.Kind,unit.Side,Location.IsWinter,Location.IsVerdun) : unit.Name)}   ·   {unit.Health} / {unit.Stats.Health}   ·   {state}{extra}" +
                (unit.CanRelease ? $"   ·   J   {Caption(release)}" : "");
        }
        else if (view.Lines.FirstOrDefault() is ConstructionLine plan && session.Selection.Count==0)
            info = $"{plan.Kind.Info().Name}   ·   {plan.Cells.Length-plan.Next} Abschnitte offen" +
                (!view.UnlimitedSupply && view.Supply<plan.Kind.Info().Cost ? "   ·   Wartet auf Nachschub" : "");
        else if (AtCursor(view.Own.Concat(view.Contacts)) is Piece p)
            info = p.Kind==Kind.HQ && PracticeObjectives ?
                $"{p.Stats.Name}   ·   Geschützt   ·   {(WinterPractice ? "Feste Einsatzgruppe" : "Freie Übung ohne Wertung")}" :
                p.Kind==Kind.HQ && Location.TrenchVictory ? $"{p.Stats.Name}   ·   {p.Stats.Hint}" :
                $"{(p.Carrier ? p.Stats.Name : Ordnance.Name(p.Kind,p.Side,Location.IsWinter,Location.IsVerdun))}    {p.Health} / {p.Stats.Health}    ·    {p.Stats.Hint}";
        else if (session.Selection.Count > 0)
        {
            showNext=true;
            info = $"{session.Selection.Count} ausgewählt     Rechtsklick   Auftrag      S   Halt      Q   Alle Trupps";
        }
        else
            info = "Klick oder Rahmen   Auswahl      Rechtsklick oder Doppelklick   Ziel      Q   Alle Trupps      H   Hauptquartier";
        if (guide!=null)
        {
            info = DrawPlatoonRecruits(guide,info);
            if (messageTime>0) info = message;
        }
        else y+=SquadStrip ? 35 : 25;
        float right = SelectedOccupant!=null ? ExitHouseButton.Position.X : ShowStances ? StanceButton(0).Position.X : Size.X;
        // Ground commands fill the usual artillery status space in a mixed selection.
        if (Commands.HasGround && SelectedGuns() is {Length:>0} guns)
        {
            string reserve = GunReserve(guns);
            right -= interfaceFont.GetStringSize(reserve,fontSize:13).X+10;
            Text(reserve,right,y+19,13,Brass);
        }
        float left=Rail+(SquadStrip ? 18 : 2);
        var strip=new Rect2(left,y,right-left-8,25);
        int infoSize=13;
        if (guide==null && !Targeting && blueprint==null && (OnMap(cursor) || strip.HasPoint(cursor)) &&
            FollowHint(cursor,Screen,strip,showNext && messageTime<=0) is string follow)
        {
            info=follow;
            color=Brass;
            infoSize=FitTextSize(info,strip.Size.X,infoSize,11);
        }
        DeckText=info;
        Text(info,left,y+19,infoSize,color,maxWidth:strip.Size.X);
        if (ShowStances)
            DrawStances();
    }

    private void DrawMiniBase()
    {
        if (Tactical) DrawTacticalBase();
        var board = Location.Board;
        var rect = Tactical ? TacticalRect : MiniMap;
        var tile = rect.Size / new Vector2(board.Width, board.Height);
        Vector2 At(Cell c) => rect.Position + new Vector2(c.X + .5f, c.Y + .5f) * tile;
        if (Tactical)
        {
            DrawTopography(rect,tile,At);
            return;
        }
        Fill(rect, new("4b5143"));
        for (int y = 0; y < board.Height; y++)
        for (int x = 0; x < board.Width; x++)
        {
            var c = new Cell(x, y);
            var terrain = view.ShellCraters.Contains(c) ? 'O' : Location.Terrain(c);
            if (Location.Landmark is { } crater && crater.Contains(c))
                Fill(new(At(c)-tile/2,tile),crater.Basin(c) ? new("281f1b") : new("dbc49b"));
            else if (view.Ruin(c))
                Fill(new(At(c) - tile / 2, tile), new("876a55"));
            else if (terrain is '~' or 'L' or 'v' or '=' or 'p' or 'O' || !view.Board.Open(c))
                Fill(new(At(c) - tile / 2, tile), board.Exit(c, view.Breaches) ? Brass : terrain is '=' or 'p' ? new("938163") : new("313830"));
        }
    }

    private void DrawMiniMap()
    {
        bool large = Tactical;
        var board = Location.Board;
        var rect = large ? TacticalRect : MiniMap;
        var tile = rect.Size / new Vector2(board.Width, board.Height);
        Vector2 At(Cell c) => rect.Position + new Vector2(c.X + .5f, c.Y + .5f) * tile;
        if (Location.IsNimy) DrawNimyCrossings(tile,At,view.Bridges);
        if (large)
        {
            DrawMapLayers(rect,tile,At);
            DrawPlaces(At);
        }
        Cell? observation = blueprint == Kind.Balloon && board.Contains(hover) ? hover :
            view.Own.FirstOrDefault(p => p.Kind == Kind.Balloon && session.Selection.Contains(p.Id))?.Cell;
        if (observation is Cell center)
        {
            var circle = new Vector2[72];
            for (int i = 0; i < circle.Length; i++)
                circle[i] = At(center) + Vector2.FromAngle(i * Mathf.Tau / circle.Length) * tile * BalloonSight;
            var bounds = new[] { rect.Position, rect.Position + Vector2.Right * rect.Size.X, rect.End,
                rect.Position + Vector2.Down * rect.Size.Y };
            foreach (var polygon in Geometry2D.IntersectPolygons(circle, bounds))
            {
                canvas.DrawColoredPolygon(polygon, new Color(Mine, .16f));
                canvas.DrawPolyline([..polygon, polygon[0]], new Color(Mine, .82f), 1.4f, true);
            }
        }
        if (Location.IsWinter)
        {
            foreach(var place in view.Houses.Where(h=>h.Value>0 && Uschok.Shelter(h.Key)))
                canvas.DrawCircle(At(place.Key),large ? 5 : 2,Brass);
        }
        if (Location.TrenchVictory && !Location.IsNimy && (!Location.IsWinter || Location.WinterExercise))
            for (int i=0; i<Location.Zones.Count; i++)
                canvas.DrawPolyline(Location.Zones[i].Section.Select(At).ToArray(),ZoneColor(i),3,true);
        foreach (var p in view.Own.Concat(view.Contacts))
        {
            if (p.Underground(view.Tick)) continue;
            var c = p.Side == Player ? Mine : Enemy;
            if (large)
                DrawSymbol(p,p.Kind==Kind.HQ ? (At(p.Cell)+At(p.Area.Opposite))*.5f : At(p.Cell),c);
            else if (p.Kind == Kind.HQ)
                Diamond((At(p.Cell)+At(p.Area.Opposite))*.5f, 7, c);
            else if (p.Kind == Kind.Balloon)
            {
                canvas.DrawCircle(At(p.Cell), 4, Ink);
                canvas.DrawCircle(At(p.Cell), 3.5f, c, false, 1.6f, true);
            }
            else
                Fill(new(At(p.Cell) - Vector2.One * 2, Vector2.One * 4), c);
        }
        mapWarnings.Clear();
        warnedMiniBadges.Clear();
        foreach (var p in view.Own)
            if (view.ArtilleryWarning(p))
            {
                canvas.DrawCircle(At(p.Cell),large ? 12 : 5,Enemy,false,1.6f,true);
                PlaceMapWarning(At(p.Cell),rect,large,At);
            }
        Vector2 Project(float x, float y)
        {
            var point = GroundPoint(new(x, y));
            return rect.Position + new Vector2(point.X + .5f, point.Z + .5f) * tile;
        }
        if (plotting is OrderKind.Barrage or OrderKind.Salvo && board.Contains(PlotHover) &&
            (OnMap(cursor) || MiniMap.HasPoint(cursor)))
        {
            var guns=SelectedGuns();
            var fields=TrenchFire(PlotHover) ? Battle.TrenchSection(Location,Player,PlotHover) : [PlotHover];
            foreach (var cell in fields)
                canvas.DrawCircle(At(cell),3,!view.FriendlyHouse(cell) && guns.Any(g=>Battle.CanBombard(g,Location,cell)) ? Brass : Enemy);
        }
        if (plotting==OrderKind.FireLine && plotStart is Cell start && board.Contains(PlotHover))
        {
            Line(At(start),At(PlotHover),Ink,4);
            Line(At(start),At(PlotHover),Brass,2);
        }
        Frame(rect, Hairline, 2);
        var corners = new[] { Project(LeftEdge, Header), Project(Size.X, Header),
            Project(Size.X, BottomEdge), Project(LeftEdge, BottomEdge) };
        if (large && tripTarget is Cell jump)
        {
            var shift=new Vector2(jump.X-focus.X,jump.Y-focus.Z)*tile;
            for (int i=0;i<corners.Length;i++) corners[i]+=shift;
            canvas.DrawArc(At(jump),18,0,Mathf.Tau,40,Brass,3,true);
        }
        var clipped = Geometry2D.IntersectPolygons(corners, new Vector2[] { rect.Position,
            rect.Position + Vector2.Right * rect.Size.X, rect.End, rect.Position + Vector2.Down * rect.Size.Y });
        foreach (var polygon in clipped)
            canvas.DrawPolyline([..polygon, polygon[0]], Ivory, 1.3f, true);
        foreach (var unit in view.Own)
            if (session.Selection.Contains(unit.Id) && !unit.Underground(view.Tick))
                if (large) Frame(new(At(unit.Cell)-Vector2.One*10,Vector2.One*20),Ivory,2);
                else DrawSelection(At(unit.Cell),6);
        if (!large && Guide.Unit is int guided && view.Own.FirstOrDefault(p=>p.Id==guided) is Piece suggested)
            canvas.DrawCircle(At(suggested.Cell),7,Brass,false,2,true);
        if (Stage?.Exit is { } exit) DrawWinterExit(At(exit.Cell),!large);
        for (int i=0; i<Location.Zones.Count; i++)
        {
            var spot = At(Location.Zones[i].Cell);
            if (large)
            {
                var place=SectorMarker(i,spot);
                Line(spot,place,ZoneColor(i),2);
                ZoneMarker(i,place,17);
                continue;
            }
            var badge = MiniBadge(i);
            Line(badge,spot,ZoneColor(i),1.4f);
            if (warnedMiniBadges.Contains(i)) canvas.DrawCircle(badge,10,Enemy);
            canvas.DrawCircle(badge,8,Ink);
            canvas.DrawCircle(badge,7,ZoneColor(i));
            Text(Letter(i),badge.X,badge.Y+4,11,Ink,true);
        }
        if (!large && Stage?.Id==Chapter.PassAttack && session.Match.Campaign is { } run)
        {
            string action=view.Control[1]==Player ? "B halten" : "B nehmen";
            int remaining=run.Mission.Limit-view.Tick/Battle.TicksPerSecond;
            Fill(new(rect.Position.X,rect.End.Y-16,rect.Size.X,16),Ink);
            Text($"{action}  ·  {run.Held/Battle.TicksPerSecond}/30  ·  {remaining} s",rect.GetCenter().X,rect.End.Y-4,12,Brass,true);
        }
        foreach (var warning in mapWarnings) DrawMapWarning(warning.Badge,large);
    }

    private void DrawDialog()
    {
        var c=DrawReport();
        if (session.Attempt is { } run)
        {
            DrawLessonDialog(c,run);
            return;
        }
        Text($"{Location.Name}     /     {Location.Date}     /     {ModeName}", c.X, c.Y - 122, 15, Brass, true);
        if (disconnected!=null || resultCheck!=null || leaveMenu)
        {
            DrawNetworkDialog(c);
            return;
        }
        if (session.Match.Journal is { } journal)
        {
            DrawJournal(c,journal);
            return;
        }
        if (FrontMode || Stage!=null)
        {
            DrawModeDialog(c);
            return;
        }
        if (Location.IsNimy)
        {
            DrawNimyDialog(c);
            return;
        }
        string title = briefing ? HollowDrill ? $"{Location.Name}   ·   Durch die Mulde" : LinkDrill ? $"{Location.Name}   ·   Verbindung zu B" :
            FireDrill ? $"Feuerwalze   ·   {Location.Name}" : Practice ? "Du steuerst beide Seiten" :
            Location.IsVerdun ? "Verdun · 7 Uhr · Zermürbung" :
            Location.TrenchVictory ? $"Grabenherrschaft   ·   {Battle.VictoryScore} Punkte" :
            "Zerstöre das gegnerische Hauptquartier" : view.Finished ? view.Outcome : "Pause";
        Title(title, c.X, c.Y - 75, 33, Ivory, true);
        Line(c + new Vector2(-305, -54), c + new Vector2(305, -54), Hairline);
        if (view.Finished)
        {
            if (view.VerdunStatus is { } result)
            {
                Text(result.Reason,c.X,c.Y-27,17,Ivory,true);
                Text($"Eigene Stellungen {view.Control.Count(s=>s==Player)}/7   ·   Verluste {result.Losses}   ·   Reserve {result.Reserves}",c.X,c.Y-3,17,Brass,true);
                var latest=result.Recent.Select(e=>$"{Verdun.Names[e.Zone]} → {(e.Owner==Redoubt.Side.Blue ? "FR" : "DE")}");
                Text($"{result.Changes} Wechsel   ·   "+string.Join("   ·   ",latest),c.X,c.Y+23,15,Ivory,true);
                Text($"{Location.Unit(Player)}   ·   Dauer {TimeSpan.FromSeconds(view.Tick*Session.StepSeconds):hh\\:mm\\:ss}",
                    c.X,c.Y+49,16,Muted,true);
                return;
            }
            string reason = Location.TrenchVictory ?
                $"Grabenherrschaft   ·   {view.Score} zu {view.RivalScore} Punkten   ·   Ziel {Battle.VictoryScore}" :
                view.Outcome switch
            {
                "Sieg" => "Das gegnerische Hauptquartier wurde zerstört.",
                "Niederlage" => "Dein Hauptquartier wurde zerstört.",
                _ => "Beide Hauptquartiere wurden gleichzeitig zerstört."
            };
            Text(reason,c.X,c.Y-(Location.TrenchVictory ? 24 : 7),18,Ivory,true);
            if (Location.TrenchVictory)
                DrawObjectiveScores(c,view.Points.Length);
            Text($"{Location.Unit(Player)}   ·   Dauer {TimeSpan.FromSeconds(view.Tick * Session.StepSeconds):hh\\:mm\\:ss}",
                c.X, c.Y + (Location.TrenchVictory ? 68 : 34), 16, Muted, true);
        }
        else if (Location.IsVerdun)
        {
            Text(Location.Unit(Player),c.X,c.Y-27,17,Brass,true);
            if (!briefing && CanSave && view.VerdunStatus is { } status)
            {
                Text($"Spielzeit {TimeSpan.FromSeconds(view.Tick*Session.StepSeconds):hh\\:mm\\:ss}   ·   Eigene Stellungen {view.Control.Count(s=>s==Player)}/7",c.X,c.Y-3,16,Ivory,true);
                Text($"Verluste {status.Losses}   ·   Reserve {status.Reserves}",c.X,c.Y+21,16,Ivory,true);
                Text("F5 speichern   ·   Automatisch alle 15 Spielminuten",c.X,c.Y+44,16,Brass,true);
                return;
            }
            Text(Practice ? "F3 wechselt die Seite. Freie Übung ohne Wertung und Spielstände." :
                Player==Redoubt.Side.Blue ? "Verteidige Souville gegen den Vorstoß aus Douaumont und Vaux." :
                "Stoße von Douaumont und Vaux über Fleury gegen Souville vor.",c.X,c.Y-3,16,Ivory,true);
            Text(Practice ? "A Froideterre   ·   B Thiaumont   ·   C Fleury   ·   D Vaux-Chapitre" :
                "Halte alle sieben Orte oder erschöpfe die gegnerische Infanterie.",c.X,c.Y+21,16,Ivory,true);
            Text("Tab halten für Wege und Ablösung   ·   Ersatz über E und F bzw. G",c.X,c.Y+44,16,Brass,true);
            Text($"A–D 10 s allein halten   ·   E–G {Location.CaptureDuration(Verdun.Souville)/Battle.TicksPerSecond} s   ·   Ohne Zeitlimit",c.X,c.Y+69,14,Muted,true);
        }
        else if (HollowDrill || LinkDrill) DrawDrillBriefing(c);
        else if (FireDrill)
        {
            Text("Fiktive Übung. Die Startseite greift mit einem Zug B an.",c.X,c.Y-27,17,Brass,true);
            Text("Wähle Start, Richtung und Takt. Prüfe die vier Linien und gib das Feuer frei.",c.X,c.Y-3,16,Ivory,true);
            Text("Rauch nimmt beiden Seiten die Sicht. Eigene Granaten können dich treffen.",c.X,c.Y+21,16,Ivory,true);
            Text("Unter Druck feuern Trupps langsamer. In Sicherheit klingt der Druck ab.",c.X,c.Y+44,16,Ivory,true);
            Text("Zug wählen, dann Rechtsklick auf B     ·     F3   Seite wechseln     ·     R   Neustart",c.X,c.Y+69,14,Muted,true);
        }
        else if (PracticeObjectives)
        {
            string layout=WinterPractice ? $"Aufstellung {CampaignMission.Winter[PracticeSetup].Name}" : "Drei Züge je Seite";
            Text($"{layout}   ·   Ohne Wertung und Zeitlimit",c.X,c.Y-27,17,Brass,true);
            Text("F3 wechselt die Seite. Bereits erteilte Aufträge bleiben bestehen.",c.X,c.Y-3,16,Ivory,true);
            Text(WinterPractice ? "Rechtsklick auf ein Ziel oben. Halte die Kehre A, den Pass B oder den Kamm C." :
                "Rechtsklick auf A, B oder C. Besetze den Graben 10 Sekunden lang allein.",c.X,c.Y+21,16,Ivory,true);
            Text(WinterPractice ? "Die Trupps sind fest vorgegeben. In Wärmestuben erholen sie sich schneller." :
                "Beide Hauptquartiere sind geschützt. Nachschub und Munition sind unbegrenzt.",c.X,c.Y+44,16,Ivory,true);
            Text("F1   Tasten      F2   Autonomie      H   Eigenes HQ      R   Neu starten",c.X,c.Y+69,14,Muted,true);
        }
        else if (Location.TrenchVictory)
        {
            Text("Halte einen Graben 10 Sekunden allein. Beide HQs bleiben geschützt.",c.X,c.Y-27,17,Ivory,true);
            Text("Bis zur Rückeroberung bringt er 1 Punkt pro Sekunde, Nachschub und Munition.",c.X,c.Y-3,16,Ivory,true);
            Text("Trupps wählen, dann Rechtsklick auf A, B oder C oben.",c.X,c.Y+21,16,Ivory,true);
            Text(view.DefaultAutonomy==Autonomy.Independent
                ? "Neue Trupps wählen selbst Ziele. Bau und Ausbildung bleiben bei dir."
                : "Gib auch neuen Trupps ein Ziel. Erst Stufe 4 wählt Gräben selbst.",
                c.X,c.Y+44,16,Brass,true);
            Text($"F2   Vorgabe   ·   {view.DefaultAutonomy.Title()}       J   Freigeben       F1   Tasten",c.X,c.Y+69,14,Muted,true);
        }
        else
        {
            Text(Practice ? "Wähle links einen der drei Züge. Ein Doppelklick zeigt ihn auf der Karte." :
                "Wähle Einheiten per Klick, Rahmen oder über die Seitenleiste.", c.X, c.Y - 19, 17, Ivory, true);
            Text(Practice ? "F3 wechselt die Seite. Aufträge bleiben. Nachschub und Munition ohne Limit." :
                "Halte A oder B mit Bodentruppen für Nachschub, Munition und Baufläche.", c.X, c.Y + 10, 17, Ivory, true);
            Text(Practice ? "Rechtsklick gibt ein Ziel vor. X schaltet das Bajonett der Infanterie um." :
                "Rechtsklick gibt ein Ziel vor. Links beim HQ findest du das Baumenü.", c.X, c.Y + 39, 17, Ivory, true);
            Text($"F1   Tasten      F2   Autonomie   ·   {view.DefaultAutonomy.Title()}      Leertaste   Pause      H   HQ",
                c.X, c.Y + 69, 14, Muted, true);
        }
    }
}
