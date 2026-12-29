using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// The label, the two arrows and the keyboard share one focus stop per setting.
internal sealed record MenuItem(string Text, Action? Select=null, string Note="",
    Action<int>? Change=null, Texture2D? Photo=null, string Caption="", string Tip="");

internal sealed record MenuPage(TitleScreen.Motif Picture, MenuItem[] Rows, MenuItem[] Footer,
    string Heading="", string Subtitle="", string Series="", string Unit="", string Order="",
    MenuItem? Start=null, MenuItem[]? Navigation=null, Redoubt.Side Army=Redoubt.Side.Blue, string History="");

internal partial class TitleScreen : TextureRect
{
    internal enum Motif { Meldeblock, Somme, Pozieres, LaBoisselle, Longueval, Serre, Karpaten, Verdun, Nimy }
    internal Motif Picture => page.Picture;
    private const string Folder="res://Workshop/Start/";
    private readonly Control print=new() { MouseFilter=MouseFilterEnum.Ignore };
    private readonly Color ivory=new("fff0d3"), brass=new("e8bd7c"), graphite=new("33271d"),
        carmine=new("982d20"), navy=new("102c44"), vermilion=new("cc391c");
    private readonly Font roman=Face(["Baskerville","Iowan Old Style","Georgia"]);
    private readonly Font typewriter=Face(["Courier","Courier New","Menlo"],700);
    private readonly Font condensed=Face(["DIN Condensed","Helvetica Neue","Arial"],700);
    private readonly Font slab=Face(["Superclarendon","Rockwell","Georgia"],800);
    private readonly Font capitals=Face(["Baskerville","Georgia"],600);
    private readonly Font dates=Face(["Baskerville","Georgia"],600,3);
    private readonly Font script=Face(["Snell Roundhand","Times"],600);
    private readonly Font hand=Face(["Bradley Hand","Noteworthy","Georgia"],600);
    private readonly Font poster=Face(["Impact","Avenir Next Condensed","Helvetica Neue"],900,3);
    private static readonly string[] Numbers=["I.","II.","III.","IV.","V.","VI."];
    private Texture2D? poppy;
    private readonly Control photo=new() { Size=new(350,204),Position=new(254,425),Rotation=.14f,
        MouseFilter=MouseFilterEnum.Ignore,Visible=false };
    private readonly List<TextureButton> buttons=[];
    private ShaderMaterial ink=null!;
    private MenuPage page=null!;
    private MenuItem[] entries=[];
    private float topCrop;
    private int selected;
    private bool Home => Picture==Motif.Meldeblock && page.Heading.Length==0;
    private int FooterStart => entries.Length-page.Footer.Length;
    private int StartIndex => page.Start==null ? -1 : page.Rows.Length;

    private static Font Face(string[] names,int weight=400,int tracking=0)
    {
        var face=new SystemFont { FontNames=names,FontWeight=weight };
        return tracking==0 ? face : new FontVariation { BaseFont=face,SpacingGlyph=tracking };
    }

    // Keep the system fonts alive across page changes and HUD scale changes.
    // Godot refreshes the font caches when the window switches to the game.
    public override void _Ready()
    {
        ExpandMode=ExpandModeEnum.IgnoreSize;
        Size=new(1280,800);
        AddChild(photo);
        photo.Material=new ShaderMaterial { Shader=GD.Load<Shader>("res://FieldPhoto.gdshader") };
        photo.Draw+=PaintPhoto;
        AddChild(print);
        ink=new ShaderMaterial { Shader=GD.Load<Shader>("res://Letterpress.gdshader") };
        print.TextureFilter=TextureFilterEnum.LinearWithMipmaps;
        print.Draw+=()=>
        {
            if (Picture==Motif.Meldeblock) PaintPaper();
            else if (Picture==Motif.Karpaten) PaintWinter();
            else PaintSomme();
        };
    }

    internal static Texture2D Illustration(Motif picture,Redoubt.Side army)
    {
        string suffix=army==Redoubt.Side.Blue ? "" : picture==Motif.Karpaten ? "-Russland" : "-Feldgrau";
        return GD.Load<Texture2D>($"{Folder}{picture}{suffix}.webp");
    }

    internal void Setup(MenuPage model,int focus)
    {
        Hide();
        page=model;
        entries=[..page.Rows,..(page.Start==null ? [] : new[]{page.Start}),..page.Navigation ?? [],..page.Footer];
        Texture=Illustration(Picture,model.Army);
        bool paper=Picture==Motif.Meldeblock;
        print.Size=paper ? new(528,720) : Size;
        print.Position=paper ? new(652,30) : Vector2.Zero;
        print.Rotation=paper ? .038f : 0;
        print.Material=paper || Picture==Motif.Karpaten ? ink : null;
        if (print.Material==null) poppy??=GD.Load<Texture2D>(Folder+"Mohn.svg");
        photo.Visible=page.Rows.Any(r=>r.Photo!=null);
        while (buttons.Count<entries.Length) buttons.Add(AddButton(buttons.Count));
        var active=new List<int>();
        for (int i=0;i<buttons.Count;i++)
        {
            var b=buttons[i];
            b.Visible=i<entries.Length && (entries[i].Select!=null || entries[i].Change!=null);
            if (!b.Visible) continue;
            var rect=Row(i);
            b.Position=rect.Position;
            b.Size=rect.Size;
            b.AccessibilityName=entries[i].Text;
            b.AccessibilityDescription=entries[i].Note;
            b.TooltipText=entries[i].Tip;
            active.Add(i);
        }
        for (int i=0;i<active.Count;i++)
        {
            var b=buttons[active[i]];
            b.FocusNeighborTop=b.FocusNeighborLeft=b.GetPathTo(buttons[active[(i+active.Count-1)%active.Count]]);
            b.FocusNeighborBottom=b.FocusNeighborRight=b.GetPathTo(buttons[active[(i+1)%active.Count]]);
        }
        Show();
        buttons[active.Contains(focus) ? focus : active[0]].GrabFocus();
    }

    private TextureButton AddButton(int index)
    {
        var button=new TextureButton
        {
            MouseDefaultCursorShape=CursorShape.PointingHand,FocusMode=FocusModeEnum.All
        };
        int direction=1;
        button.GuiInput+=input=>
        {
            if (input is InputEventMouseMotion && !button.HasFocus()) button.GrabFocus();
            if (input is InputEventMouseButton { Pressed:true,ButtonIndex:MouseButton.Left } mouse)
                direction=mouse.Position.X<ArrowLeft(button.GetRect())-button.Position.X+22 ? -1 : 1;
            else if (input is InputEventKey) direction=1;
        };
        button.FocusEntered+=()=>
        {
            selected=index;
            print.QueueRedraw();
            if (photo.Visible) photo.QueueRedraw();
        };
        button.Pressed+=()=>
        {
            var item=entries[index];
            if (item.Change!=null) item.Change(direction);
            else item.Select!();
        };
        print.AddChild(button);
        return button;
    }

    internal bool Adjust(int direction)
    {
        if (entries[selected].Change is not { } change) return false;
        change(direction);
        return true;
    }

    internal void Fit(Vector2 area)
    {
        float zoom=Math.Max(Math.Min(10f/9,area.X/Size.X),Math.Min(1.04f,area.Y/Size.Y));
        Scale=new(zoom,zoom);
        var space=area-Size*zoom;
        Position=new(space.X*.5f,space.Y*(Picture==Motif.Karpaten && space.Y<0 ? 1 : .5f));
        topCrop=Math.Max(0,-Position.Y/zoom);
        print.QueueRedraw();
    }

    private Rect2 Row(int index)
    {
        if (index>=FooterStart)
        {
            var (x,y,w)=Picture switch
            {
                Motif.Meldeblock=>(48f,630f,432f),
                Motif.Karpaten=>(48f,750f,1184f),
                _=>(48f,697f,446f)
            };
            int i=index-FooterStart;
            if (Picture==Motif.Karpaten)
            {
                float middle=w-184*(page.Footer.Length-1);
                return i==1 ? new(x+184,y,middle,46) : new(i==0 ? x : x+middle+(i-1)*184,y,184,46);
            }
            float width=w/page.Footer.Length;
            return new(x+i*width,y,width,46);
        }
        if (Picture==Motif.Meldeblock)
        {
            if (Home) return new(51,180+index*62,422,62);
            if (index==StartIndex) return new(48,545,432,66);
            if (index>=page.Rows.Length)
            {
                float width=432f/(FooterStart-page.Rows.Length);
                return new(48+(index-page.Rows.Length)*width,535,width,83);
            }
            float height=286f/page.Rows.Length;
            return new(48,240+index*height,432,height);
        }
        if (Picture==Motif.Karpaten)
        {
            if (index==StartIndex) return new(1000,691,230,51);
            // Give the longer country names more space than the other choices.
            int[] columns=page.Rows.Length==4 ? [48,284,599,779,990] : [48,320,698,990];
            return new(columns[index],687,columns[index+1]-columns[index],58);
        }
        if (index==StartIndex) return new(54,606,430,72);
        float step=248f/page.Rows.Length;
        return new(56,224+step*index,430,step);
    }

    private void Text(Font face,string value,float x,float baseline,int size,Color color,
        float width,bool center=true)
    {
        while (size>12 && face.GetStringSize(value,fontSize:size).X>width) size--;
        if (center) x-=face.GetStringSize(value,fontSize:size).X*.5f;
        print.DrawString(face,new(x,baseline),value,HorizontalAlignment.Left,-1,size,color);
    }

    private void Rule(float left,float right,float y,Color color,float width=1) =>
        print.DrawLine(new(left,y),new(right,y),color,width,true);

    private void Footer(Font face,int size,Color color,Color active)
    {
        for (int i=FooterStart;i<entries.Length;i++)
        {
            var r=Row(i);
            var p=r.GetCenter();
            if (i>FooterStart && Picture!=Motif.Karpaten) print.DrawCircle(new(r.Position.X,p.Y),2,color);
            Text(face,entries[i].Text,p.X,p.Y+6,size,i==selected ? active : color,r.Size.X-16);
            if (i==selected) Rule(p.X-45,p.X+45,p.Y+13,active,2);
        }
    }

    private float ArrowLeft(Rect2 r) => Picture==Motif.Karpaten ? r.Position.X+16 : r.Position.X+151;

    private void Setting(int i)
    {
        var r=Row(i);
        var item=entries[i];
        bool paper=Picture==Motif.Meldeblock, winter=Picture==Motif.Karpaten;
        var normal=paper ? graphite : ivory;
        var mark=paper ? carmine : winter ? new Color("ffa377") : brass;
        float y=r.GetCenter().Y;
        float left=ArrowLeft(r), right=r.End.X-16;
        if (!winter)
            Text(paper ? typewriter : roman,item.Text,r.Position.X+3,y+7,paper ? 20 : 24,normal,132,false);
        if (item.Change!=null)
        {
            foreach (int d in new[]{-1,1})
            {
                float x=d<0 ? left : right;
                print.DrawPolyline([new(x-d*4,y-7),new(x+d*3,y),new(x-d*4,y+7)],
                    paper ? carmine : winter ? ivory : brass,2,true);
            }
        }
        var face=winter ? condensed : paper ? typewriter : capitals;
        Text(face,winter ? item.Note.ToUpperInvariant() : item.Note,(left+right)/2,y+(winter ? 10 : 8),
            winter ? 29 : paper ? 21 : 25,i==selected ? mark : normal,right-left-31);
        if (i==selected) Rule(left+15,right-15,y+20,mark,1.5f);
    }

    private void PaintSomme()
    {
        // Keep the text legible at the irregular edge of the foreground shadow.
        var left=new Color(Picture==Motif.Nimy ? "090a0dd9" : "090a0d66");
        var edge=new Color(Picture==Motif.Nimy ? "090a0dc5" : "090a0d77");
        print.DrawPolygon([new(0,0),new(486,0),new(635,0),new(635,800),new(486,800),new(0,800)],
            [left,edge,Colors.Transparent,Colors.Transparent,edge,left]);
        float top=topCrop*.4f;
        Text(dates,page.Series,271,73+top,20,brass,240);
        Rule(56,144,66+top,brass);
        Rule(398,486,66+top,brass);
        Text(capitals,page.Heading,271,144+top*.5f,55,ivory,430);
        Text(roman,page.Subtitle,271,186,26,ivory,426);
        Rule(56,486,224,new("e8bd7c99"));
        for (int i=0;i<page.Rows.Length;i++)
        {
            Setting(i);
            Rule(56,486,Row(i).End.Y,new("fff0d359"));
        }
        Text(roman,page.Unit,56,511,23,brass,428,false);
        if (page.History.Length>0)
        {
            print.DrawMultilineString(roman,new(56,541),page.Order,HorizontalAlignment.Left,430,21,2,ivory);
            Text(roman,page.History,56,596,19,brass,430,false);
        }
        else print.DrawMultilineString(roman,new(56,545),page.Order,HorizontalAlignment.Left,430,22,3,ivory);
        var p=Row(StartIndex).GetCenter();
        print.DrawTextureRect(poppy,new(55,p.Y-20,40,40),false);
        Text(roman,page.Start!.Text+"  →",109,p.Y+11,36,selected==StartIndex ? brass : ivory,370,false);
        Rule(56,486,692,new("e8bd7c99"));
        Footer(roman,22,ivory,brass);
        string place=Picture switch { Motif.Verdun=>"Verdun, 1916",Motif.Nimy=>"Nimy, 1914",_=>"Somme, 1916" };
        Text(script,place,1102,739,30,new("19120fb0"),250);
        Text(script,place,1100,737,30,ivory,250);
    }

    private void PaintPhoto()
    {
        var item=entries[selected].Photo!=null ? entries[selected] : page.Rows.First(r=>r.Photo!=null);
        for (int i=0;i<10;i++)
            photo.DrawRect(new Rect2(4,7,350,204).Grow(i),new Color("160d0614"));
        photo.DrawRect(new(0,0,350,204),new("e6d3b3"));
        var image=item.Photo!;
        float w=image.GetHeight()*326f/142;
        photo.DrawTextureRectRegion(image,new(12,12,326,142),new((image.GetWidth()-w)/2,0,w,image.GetHeight()));
        int size=22;
        while (size>14 && hand.GetStringSize(item.Caption,fontSize:size).X>325) size--;
        photo.DrawString(hand,new(10,186),item.Caption,HorizontalAlignment.Center,330,size,graphite);
    }

    private void PaintPaper()
    {
        Text(slab,"REDOUBT",263,Home ? 121 : 98,68,graphite,420);
        if (Home)
        {
            Rule(52,474,145,graphite,3);
            Rule(52,474,151,graphite);
            for (int i=0;i<page.Rows.Length;i++)
            {
                float y=Row(i).GetCenter().Y;
                if (i!=selected) Text(typewriter,Numbers[i],91,y+8,22,graphite,65);
                Text(typewriter,entries[i].Text,141,y+9,27,selected==i ? carmine : graphite,315,false);
                if (i==selected) PencilMark(y,typewriter.GetStringSize(entries[i].Text,fontSize:27).X);
            }
            print.DrawSetTransform(new(376,583),-.14f);
            print.DrawRect(new(-94,-23,188,46),new("9f3628c9"),false,3,true);
            print.DrawRect(new(-89,-18,178,36),new("9f3628ad"),false,1,true);
            Text(typewriter,"1914 – 1918",0,8,24,carmine,166);
            print.DrawSetTransform(Vector2.Zero,0);
        }
        else
        {
            foreach (int x in new[]{48,356})
            {
                Rule(x,x+124,123,graphite,3);
                Rule(x,x+124,129,graphite);
            }
            Text(typewriter,"1914 – 1918",264,133,20,graphite,168);
            Text(slab,page.Heading,264,188,31,graphite,425);
            Text(typewriter,page.Subtitle,264,222,19,graphite,425);
            Rule(48,480,240,new("63412b88"));
            for (int i=0;i<page.Rows.Length;i++)
            {
                var r=Row(i);
                float y=r.GetCenter().Y;
                var item=entries[i];
                var tone=i==selected ? carmine : item.Select==null ? new Color("6b5b4b") : graphite;
                if (item.Change!=null) Setting(i);
                else if ((r.Size.Y>=95 || page.Rows.Length==4 && item.Photo!=null) && item.Note!="")
                {
                    Text(slab,item.Text,54,y-4,28,tone,391,false);
                    Text(roman,item.Note,54,y+(r.Size.Y>=95 ? 31 : 23),22,graphite,391,false);
                }
                else
                {
                    Text(typewriter,item.Text,54,y+8,24,tone,item.Note=="" ? 387 : 246,false);
                    Text(roman,item.Note,375,y+7,20,graphite,138);
                }
                if (item.Select!=null)
                    print.DrawPolyline([new(460,y-7),new(467,y),new(460,y+7)],carmine,2,true);
                Rule(48,480,r.End.Y,new("63412b70"));
            }
            if (page.Navigation!=null)
            {
                for (int i=page.Rows.Length;i<FooterStart;i++)
                {
                    var p=Row(i).GetCenter();
                    Text(typewriter,entries[i].Text,p.X,p.Y+7,21,i==selected ? carmine : graphite,Row(i).Size.X-5);
                    if (i==selected) Rule(p.X-65,p.X+65,p.Y+15,carmine,2);
                }
            }
            if (page.Start!=null)
            {
                var r=Row(StartIndex);
                Text(typewriter,page.Start.Text,264,r.GetCenter().Y+7,21,
                    selected==StartIndex ? carmine : graphite,416);
            }
        }
        Rule(48,480,628,new("63412b99"));
        Footer(typewriter,18,graphite,carmine);
    }

    private void PencilMark(float y,float width)
    {
        var points=new Vector2[81];
        for (int i=0;i<points.Length;i++)
        {
            float t=i*.087f+3.99f;
            float x=Mathf.Cos(t)*(width*.5f+25);
            points[i]=new(141+width*.5f+x,y+(23+i*.06f)*Mathf.Sin(t)-.039f*x+Mathf.Sin(3*t));
        }
        print.DrawPolyline(points,new("a73422b8"),2.4f,true);
        print.DrawPolyline([new(72,y-1),new(83,y+10),new(97,y-7),new(110,y-18)],carmine,2.6f,true);
        print.DrawPolyline([new(74,y-2),new(83,y+7),new(99,y-9)],carmine,1.3f,true);
    }

    private void PaintWinter()
    {
        float middle=90+topCrop*.5f;
        Text(poster,"USCHOK-PASS",640,middle+12,92-(int)(topCrop*.45f),navy,712);
        Text(slab,"K A R P A T E N W I N T E R",640,middle+59-topCrop*.32f,23,navy,570);
        foreach (float x in new[]{143,1137})
        {
            Rule(x-76,x+76,middle-32,navy,3);
            Text(slab,x<640 ? page.Heading : "1915",x,middle+16,42,vermilion,152);
            Rule(x-76,x+76,middle+34,navy,3);
        }
        Rule(0,1280,179,navy);
        Rule(0,1280,185,navy,5);
        for (int i=0;i<page.Rows.Length;i++) Setting(i);
        var r=Row(StartIndex);
        print.DrawRect(r,selected==StartIndex ? vermilion : new Color("a4321d"));
        if (selected==StartIndex) print.DrawRect(r.Grow(-4),ivory,false,1);
        Text(condensed,page.Start!.Text.ToUpperInvariant(),r.GetCenter().X,r.GetCenter().Y+10,29,ivory,r.Size.X-16);
        Rule(50,1230,748,new("ffe9c2a8"));
        Footer(roman,21,ivory,brass);
    }
}
