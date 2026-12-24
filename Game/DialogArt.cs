using Godot;
using Redoubt;
using Side = Redoubt.Side;
using Motif = TitleScreen.Motif;

// Keep only the current illustration alive. The same painting supplies a wide
// landscape above a report and a portrait beside the larger forms.
internal sealed class DialogArt
{
    internal static readonly Color Ink=new("14181c"), Gold=new("e8bd7c");
    private Font? heading;
    internal Font Heading => heading??=new SystemFont { FontNames=["Baskerville","Iowan Old Style","Georgia"],FontWeight=600 };
    internal Texture2D? Texture { get; private set; }
    private Motif picture;
    private Side army;

    internal void Select(Scenario? map,Side side)
    {
        var motif=map==null ? Motif.Meldeblock : Lobby.Artwork(map);
        if (map==null) side=Side.Blue;
        if (Texture!=null && picture==motif && army==side) return;
        picture=motif;
        army=side;
        Texture=TitleScreen.Illustration(picture,army);
    }

    private void Paint(CanvasItem canvas,Rect2 area)
    {
        var size=Texture!.GetSize();
        // The group photograph occupies only the left half of the desk.
        float width=picture==Motif.Meldeblock ? size.X*.47f : size.X;
        var crop=area.Size/Mathf.Max(area.Size.X/width,area.Size.Y/size.Y);
        // Keep the horizon and faces in the crop, including the mirrored winter column.
        var focus=picture switch
        {
            Motif.Meldeblock=>new Vector2(.21f,.39f),
            Motif.Karpaten=>new Vector2(army==Side.Blue ? .72f : .23f,.51f),
            Motif.LaBoisselle=>new Vector2(.78f,army==Side.Blue ? .35f : .48f),
            Motif.Longueval=>new Vector2(.73f,.51f),
            Motif.Pozieres=>new Vector2(.83f,.45f),
            _=>new Vector2(.78f,.38f)
        };
        var origin=(size*focus-crop*.5f).Clamp(Vector2.Zero,(size-crop).Max(Vector2.Zero));
        canvas.DrawTextureRectRegion(Texture,area,new(origin,crop));
    }

    internal static void Fade(CanvasItem canvas,Rect2 rect,float from,float to,bool horizontal=false)
    {
        var a=rect.Position;
        var b=rect.End;
        var start=new Color(Ink,from);
        var end=new Color(Ink,to);
        canvas.DrawPolygon([a,new(b.X,a.Y),b,new(a.X,b.Y)],
            [start,horizontal ? end : start,end,horizontal ? start : end]);
    }

    internal static void Frame(CanvasItem canvas,Rect2 area)
    {
        canvas.DrawRect(area,Gold,false,1.5f);
        canvas.DrawRect(area.Grow(-6),new Color(Gold,.52f),false);
    }

    internal void Panorama(CanvasItem canvas,Rect2 area)
    {
        Paint(canvas,area);
        float height=area.Size.Y*.42f;
        Fade(canvas,new(area.Position.X,area.End.Y-height,area.Size.X,height),0,1);
    }

    internal void Portrait(CanvasItem canvas,Rect2 area,float width)
    {
        canvas.DrawRect(area,Ink);
        var image=new Rect2(area.End.X-width,area.Position.Y,width,area.Size.Y);
        Paint(canvas,image);
        Fade(canvas,new(image.Position,new(width*.32f,area.Size.Y)),1,0,true);
        Frame(canvas,area);
    }

    internal void Banner(CanvasItem canvas,Rect2 area)
    {
        Paint(canvas,area);
        Fade(canvas,new(area.Position,new(area.Size.X*.6f,area.Size.Y)),1,0,true);
        canvas.DrawLine(new(area.Position.X,area.End.Y),area.End,Gold);
    }

    internal static void Style(Button button,bool primary=false)
    {
        button.AddThemeStyleboxOverride("normal",Lobby.Box(primary ? Gold : new("303337"),1));
        button.AddThemeStyleboxOverride("hover",Lobby.Box(new("f5d399")));
        button.AddThemeStyleboxOverride("pressed",Lobby.Box(new("d7a663")));
        button.AddThemeStyleboxOverride("focus",Lobby.Box(Colors.Transparent,3));
        button.AddThemeColorOverride("font_color",primary ? Ink : new("fff0d3"));
        button.AddThemeColorOverride("font_focus_color",primary ? Ink : new("fff0d3"));
        button.AddThemeColorOverride("font_hover_color",Ink);
        button.AddThemeColorOverride("font_pressed_color",Ink);
    }
}

public partial class Lobby
{
    private readonly DialogArt dialogArt=new();

    private void SelectDialogArt()
    {
        if (game!=null) dialogArt.Select(game.Location,game.Player);
        else if (panel.Visible || page==Page.Setup)
            dialogArt.Select(book ? SelectedLesson.Map : Map,side);
        else dialogArt.Select(null,Side.Blue);
    }
}

public partial class Main
{
    private readonly DialogArt dialogArt=new();

    // Center the entire report, including its illustration and optional AI controls.
    private float ReportPictureHeight => Exercise!=null ? 164 : 175;
    private float PolicyHeight => PausePolicy.Root.Visible ? 114 : 0;
    private float DialogOffset => (ReportPictureHeight-PolicyHeight)*.5f;
    private Vector2 ReportSize => Exercise!=null ? new(1024,410) : new(900,330);

    private Vector2 DrawReport()
    {
        var center=Size*.5f+Vector2.Down*DialogOffset;
        var body=new Rect2(center-ReportSize*.5f,ReportSize+Vector2.Down*PolicyHeight);
        DrawReport(body,ReportPictureHeight);
        return center;
    }

    private void DrawReport(Rect2 body,float height)
    {
        if (!Location.IsVerdun) dialogArt.Select(Location,Player);
        Fill(new(Vector2.Zero,Size),new("06090bb8"));
        Fill(body,DialogArt.Ink);
        var area=body.GrowSide(Godot.Side.Top,height);
        if (Location.IsVerdun)
        {
            // Schematic of the same seven control areas with current ownership.
            Fill(new(area.Position,new(area.Size.X,height)),new("252e2c"));
            var origin=area.Position+new Vector2(48,20);
            Vector2 Point(Cell c) => origin+new Vector2(c.X*4.45f,c.Y*1.52f);
            foreach (var c in Location.Board.Cells())
                if (Location.Terrain(c)=='p') Fill(new(Point(c),new(4.5f,1.8f)),Burnish);
            for (int i=0;i<Location.Zones.Count;i++)
            {
                var point=Point(Location.Zones[i].Cell);
                Diamond(point,6,ZoneColor(i));
                Text($"{Letter(i)}  {Verdun.Names[i]}",point.X+12,point.Y+5,15,Ivory);
            }
            Text("N ↑",area.Position.X+25,area.Position.Y+34,15,Brass);
        }
        else dialogArt.Panorama(canvas,new(area.Position,new(area.Size.X,height+12)));
        DialogArt.Frame(canvas,area);
    }
}
