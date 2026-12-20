using Godot;
using System;

// All lettering and hit areas share the same 1280 × 800 artwork coordinates.
// In particular, the buttons on the field message turn with the sheet.
internal partial class TitleScreen : TextureRect
{
    internal enum Motif { Somme=1, Meldeblock, Karpaten }
    internal Motif Picture { get; private set; }
    private const string Folder="res://Workshop/Start/";
    private readonly Control print=new() { MouseFilter=MouseFilterEnum.Ignore };
    private readonly Color ivory=new("fff0d3"), brass=new("e8bd7c"), graphite=new("33271d"),
        carmine=new("982d20"), navy=new("102c44"), vermilion=new("cc391c");
    private readonly Font roman=Face(["Baskerville","Iowan Old Style","Georgia"]);
    private readonly Font typewriter=Face(["Courier","Courier New","Menlo"],700);
    private readonly Font condensed=Face(["DIN Condensed","Helvetica Neue","Arial"],700);
    private readonly Font slab=Face(["Superclarendon","Rockwell","Georgia"],800);
    private readonly Font capitals=Face(["Baskerville","Georgia"],600,4);
    private readonly Font dates=Face(["Baskerville","Georgia"],600,3);
    private readonly Font script=Face(["Snell Roundhand","Times"],600);
    private Texture2D? ornament;
    private float topCrop;
    private int selected;
    private (string Text,Action Select)[] entries=[];
    private static readonly int[] Columns=[50,223,434,621,755,1051,1230];
    private static readonly string[] Numbers=["I.","II.","III.","IV.","V.","VI."];

    private static Font Face(string[] names,int weight=400,int tracking=0)
    {
        var face=new SystemFont { FontNames=names,FontWeight=weight };
        return tracking==0 ? face : new FontVariation { BaseFont=face,SpacingGlyph=tracking };
    }

    internal void Setup(Motif motif, (string Text,Action Select)[] actions)
    {
        Picture=motif;
        entries=actions;
        ExpandMode=ExpandModeEnum.IgnoreSize;
        Size=new(1280,800);
        Texture=GD.Load<Texture2D>($"{Folder}{motif}.webp");
        // The origin can lie just outside a non-16:10 window. Give Godot the
        // full print area for visibility checks even though we draw it by hand.
        print.Size=Picture==Motif.Meldeblock ? new(528,720) : Size;
        AddChild(print);
        print.TextureFilter=TextureFilterEnum.LinearWithMipmaps;
        if (Picture!=Motif.Somme)
            print.Material=new ShaderMaterial { Shader=GD.Load<Shader>("res://Letterpress.gdshader") };
        switch (Picture)
        {
            case Motif.Somme:
                ornament=GD.Load<Texture2D>(Folder+"Mohn.svg");
                print.Draw+=PaintSomme;
                break;
            case Motif.Meldeblock:
                print.Position=new(652,30);
                print.Rotation=.038f;
                print.Draw+=PaintPaper;
                break;
            case Motif.Karpaten:
                ornament=GD.Load<Texture2D>(Folder+"Holzschnitt.svg");
                print.Draw+=PaintWinter;
                break;
        }
        var buttons=new TextureButton[entries.Length];
        for (int i=0;i<entries.Length;i++)
        {
            int index=i;
            var rect=Row(i);
            var button=buttons[i]=new TextureButton
            {
                AccessibilityName=entries[i].Text,Position=rect.Position,Size=rect.Size,
                MouseDefaultCursorShape=CursorShape.PointingHand,FocusMode=FocusModeEnum.All
            };
            button.Pressed+=entries[i].Select;
            button.GuiInput+=input=>
            {
                if (input is InputEventMouseMotion && !button.HasFocus()) button.GrabFocus();
            };
            button.FocusEntered+=()=>{ selected=index; print.QueueRedraw(); };
            print.AddChild(button);
        }
        for (int i=0;i<buttons.Length;i++)
        {
            var b=buttons[i];
            b.FocusNeighborTop=b.FocusNeighborLeft=b.GetPathTo(buttons[(i+buttons.Length-1)%buttons.Length]);
            b.FocusNeighborBottom=b.FocusNeighborRight=b.GetPathTo(buttons[(i+1)%buttons.Length]);
        }
        buttons[0].GrabFocus();
    }

    internal void Fit(Vector2 area)
    {
        // Cover up to 16:9 without stretching. The poster has room to crop
        // the sky, the sheet needs both margins, the painting needs its caption.
        float zoom=Math.Max(Math.Min(10f/9,area.X/Size.X),Math.Min(1.04f,area.Y/Size.Y));
        Scale=new(zoom,zoom);
        var space=area-Size*zoom;
        float anchor=Picture switch { Motif.Karpaten=>1, Motif.Somme=>.78f, _=>.5f };
        Position=new(space.X*.5f,space.Y*(space.Y<0 ? anchor : .5f));
        topCrop=Math.Max(0,-Position.Y/zoom);
        print.QueueRedraw();
    }

    private Rect2 Row(int index)
    {
        if (index>=6)
        {
            var origin=Picture switch
            {
                Motif.Somme=>new Vector2(57,708), Motif.Meldeblock=>new Vector2(56,634),
                _=>new Vector2(436,748)
            };
            return new(origin+new Vector2((index-6)*136,0),new(136,46));
        }
        return Picture switch
        {
            Motif.Somme=>new(64,268+index*57+(index==5 ? 41 : 0),370,57),
            Motif.Meldeblock=>new(51,180+index*62,422,62),
            _=>new(Columns[index],687,Columns[index+1]-Columns[index],61)
        };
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
        for (int i=6;i<entries.Length;i++)
        {
            var p=Row(i).GetCenter();
            if (i>6) print.DrawCircle(p-new Vector2(68,0),2,color);
            Text(face,entries[i].Text,p.X,p.Y+6,size,i==selected ? active : color,116);
            if (i==selected) Rule(p.X-45,p.X+45,p.Y+13,active,2);
        }
    }

    private void PaintSomme()
    {
        Text(capitals,"REDOUBT",264,158,78,ivory,410);
        Text(dates,"1914 – 1918",264,203,22,brass,166);
        foreach (int side in new[]{-1,1})
        {
            float x=264+side*94;
            Rule(x,264+side*198,195,brass);
            print.DrawColoredPolygon([new(x-5,195),new(x,192),new(x+5,195),new(x,198)],brass);
        }
        for (int i=0;i<6;i++)
        {
            float y=Row(i).GetCenter().Y;
            if (selected==i) print.DrawTextureRect(ornament,new(63,y-20,40,40),false);
            Text(roman,entries[i].Text,119,y+11,36,selected==i ? brass : ivory,308,false);
        }
        Rule(120,196,573,brass);
        Footer(roman,22,ivory,brass);
        Text(script,"An der Somme, 1916",1095,752,28,ivory,276);
    }

    private void PaintPaper()
    {
        Text(slab,"REDOUBT",263,121,68,graphite,420);
        Rule(52,474,145,graphite,3);
        Rule(52,474,151,graphite);
        for (int i=0;i<6;i++)
        {
            float y=Row(i).GetCenter().Y;
            var tone=selected==i ? carmine : graphite;
            if (i!=selected) Text(typewriter,Numbers[i],91,y+8,22,graphite,65);
            Text(typewriter,entries[i].Text,141,y+9,27,tone,315,false);
            if (i==selected) PencilMark(y,typewriter.GetStringSize(entries[i].Text,fontSize:27).X);
        }
        Rule(52,474,628,new("63412b99"));
        Footer(typewriter,18,graphite,carmine);
        print.DrawSetTransform(new(376,583),-.14f);
        print.DrawRect(new(-94,-23,188,46),new("9f3628c9"),false,3,true);
        print.DrawRect(new(-89,-18,178,36),new("9f3628ad"),false,1,true);
        Text(typewriter,"1914 – 1918",0,8,24,carmine,166);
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
        float middle=94+topCrop*.46f;
        var size=new Vector2(670-topCrop*2.15f,120-topCrop*.62f);
        print.DrawTextureRect(ornament,new(new Vector2(640,middle)-size*.5f,size),false);
        foreach (float x in new[]{153+topCrop,1127-topCrop})
        {
            Rule(x-76,x+76,middle-32,navy,3);
            Text(slab,x<640 ? "1914" : "1918",x,middle+16,46,vermilion,152);
            Rule(x-76,x+76,middle+34,navy,3);
        }
        Rule(0,1280,179,navy);
        Rule(0,1280,185,navy,5);
        for (int i=0;i<6;i++)
        {
            var r=Row(i);
            var p=r.GetCenter();
            if (i==selected) print.DrawRect(r.GrowIndividual(-9,-7,-9,-7),vermilion);
            Text(condensed,entries[i].Text.ToUpperInvariant(),p.X,p.Y+12,35,ivory,r.Size.X-32);
        }
        Rule(73,413,771,ivory);
        Rule(867,1207,771,ivory);
        Footer(roman,22,ivory,brass);
    }
}
