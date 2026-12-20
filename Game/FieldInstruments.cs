using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    // One layer of instruments in the ordinary trench match. Keep the
    // existing hit boxes for the score, economy, F2 and pause controls.
    private bool Instruments => Location==Somme.TrenchMaps[1] && Stage==null && Exercise==null && !FrontMode;
    private readonly SystemFont displayType = new() { FontNames=["Iowan Old Style","Georgia","Times"] };
    private static readonly StringName MapInk = "map_ink";
    private float mapInk;
    private static readonly Color PrussianBlue = new("163d63"), Vellum = new("f5e1c4");
    private Texture2D? alliedPrint, germanPrint;
    private static readonly Color Bronze = new("bea374"), Burnish = new("745f42");
    private void Title(string text, float x, float y, int size, Color ink, bool center=false)
    {
        if (center) x-=displayType.GetStringSize(text,fontSize:size).X*.5f;
        canvas.DrawString(displayType,new(Mathf.Round(x),Mathf.Round(y)),text,HorizontalAlignment.Left,-1,size,ink);
    }

    private void Plate(Rect2 r, float cut=9)
    {
        var a=r.Position;
        var b=r.End;
        Vector2[] outline = [new(a.X+cut,a.Y),new(b.X-cut,a.Y),new(b.X,a.Y+cut),new(b.X,b.Y-cut),
            new(b.X-cut,b.Y),new(a.X+cut,b.Y),new(a.X,b.Y-cut),new(a.X,a.Y+cut)];
        canvas.DrawColoredPolygon(outline,Ink.Lerp(new Color("172e46"),mapInk));
        Vector2[] edge=[..outline,outline[0]];
        canvas.DrawPolyline(edge,new Color("0d1114"),4,true);
        canvas.DrawPolyline(edge,Bronze.Lerp(Vellum,mapInk),1.3f+2*mapInk,true);
        Line(a+new Vector2(cut,3),new(b.X-cut,a.Y+3),new("70644b"));
        Line(new(a.X+cut,b.Y-3),b-new Vector2(cut,3),Burnish);
    }

    private void DrawInstruments()
    {
        float mid = Size.X/2, stock=Size.X-394, ammo=AmmunitionArea.Position.X;
        if (mapInk>0) Fill(new(0,0,Size.X,Header),new Color(Vellum,mapInk));
        Plate(new(9,6,205,51));
        var origin=new Vector2(49,39);
        for (int i=0;i<19;i++)
        {
            var ray=Vector2.FromAngle(Mathf.Pi+i*Mathf.Pi/18);
            Line(origin+ray*13,origin+ray*(i%2==0 ? 24 : 19),Bronze,i%2==0 ? 1.6f : 1);
        }
        canvas.DrawArc(origin,10,Mathf.Pi,Mathf.Tau,20,Brass,3,true);
        Line(origin-new Vector2(23,-3),origin+new Vector2(23,3),Bronze);
        Line(new(86,15),new(86,48),Burnish);
        Title(Location.Name,101,31,23,Ivory);
        Text(Location.Date,102,48,13,Brass);
        AutonomyStatus();

        Plate(new(mid-262,4,524,54));
        for (int i=0;i<view.Control.Length;i++) HeaderObjective(i);
        void Counter(float left, int total, int rate, Color tint)
        {
            Title(total.ToString(),left+25,39,26,tint,true);
            Text($"/ {Battle.VictoryScore}   +{rate}/s",left+53,29,13,Ivory);
            Fill(new(left+53,36,72,3),Burnish);
            Fill(new(left+53,36,72*Math.Min(1,total/(float)Battle.VictoryScore),3),tint);
        }
        Counter(mid-249,view.Score,view.Control.Count(c=>c==Player),Mine);
        Counter(mid+113,view.RivalScore,view.Control.Count(c=>c==Player.Other()),Enemy);
        Plate(new(stock-11,6,260,51));
        Frame(new Rect2(stock+2,21,26,20),Bronze,2);
        Line(new(stock+3,22),new(stock+27,40),Bronze,2);
        Line(new(stock+3,40),new(stock+27,22),Bronze,2);
        Title(view.Supply.ToString(),stock+38,32,21,Ivory);
        Text($"+{view.Income} / s",stock+39,47,12,Brass);
        Line(new(ammo-12,15),new(ammo-12,48),Burnish);
        for (int i=0;i<3;i++)
        {
            float x=ammo+8*i;
            canvas.DrawColoredPolygon([new(x,39),new(x,24),new(x+2.5f,18),new(x+5,24),new(x+5,39)],Bronze);
            Line(new(x,34),new(x+5,34),Ink);
        }
        Title($"{view.Ammunition}/{Battle.MaxAmmunition}",ammo+32,32,20,
            view.Ammunition<Kind.Heavy.Info().AmmunitionCost ? Enemy : Ivory);
        Text($"+{view.AmmunitionDelivery} in {view.DeliverySeconds} s",ammo+33,47,12,Brass);
        Plate(KeyButton,6);
        Plate(PauseButton,6);
        Text("F1",KeyButton.GetCenter().X,37,16,KeyButton.HasPoint(cursor) ? Mine : Ivory,true);
        var tone=PauseButton.HasPoint(cursor) ? Mine : Ivory;
        if (duel!=null) Text("Esc",PauseButton.GetCenter().X,37,15,tone,true);
        else for (int i=0;i<2;i++) Fill(new(Size.X-49+10*i,23,5,16),tone);
    }

    // Give detached foot squads a larger row of controls. Commands and
    // help still come from the selection, including unavailable actions.
    private bool UseSquadStrip(Piece[] units) => Instruments && units is [{ Kind:Kind.Infantry, PlatoonNumber:null }]
        && TrainingPost==null;
    private bool SquadStrip => UseSquadStrip(Commands.Units);

    private void SquadIcon(OrderKind? kind,Vector2 at,Color tint)
    {
        Vector2 P(float x,float y) => at+new Vector2(x,y);
        var shade=tint.Lerp(Ink,.49f);
        var glint=tint.Lerp(Ivory,.43f);
        switch (kind)
        {
            case OrderKind.Advance:
                foreach (int y in new[]{-12,-1})
                {
                    canvas.DrawColoredPolygon([P(-14,y+13),P(0,y),P(14,y+13),
                        P(8,y+13),P(0,y+6),P(-8,y+13)],tint);
                    Line(P(-14,y+13),P(0,y),glint);
                    Line(P(0,y+6),P(8,y+13),shade,2);
                }
                break;
            case OrderKind.Cover:
                for (int row=0;row<3;row++)
                for (int i=0;i<=row;i++)
                {
                    float x=12*i-6*row,y=7*row-6;
                    canvas.DrawColoredPolygon([P(x-6,y+3),P(x-5,y-2),P(x-3,y-3),
                        P(x+3,y-3),P(x+5,y-1),P(x+6,y+3)],tint);
                    Line(P(x-5,y+2),P(x+5,y+2),shade,2);
                    Line(P(x-4,y-1),P(x+3,y-2),glint);
                }
                break;
            case OrderKind.Hold:
                Line(P(-7,12),P(-7,-14),tint,2);
                canvas.DrawCircle(P(-7,-14),1.6f,glint);
                canvas.DrawColoredPolygon([P(-5,-13),P(14,-7),P(-5,0)],tint);
                canvas.DrawColoredPolygon([P(-5,-8),P(14,-7),P(-5,0)],shade);
                Line(P(-14,12),P(0,12),tint,2);
                break;
            case OrderKind.Stop:
                canvas.DrawPolyline([P(-5,-13),P(5,-13),P(13,-5),P(13,5),P(5,13),
                    P(-5,13),P(-13,5),P(-13,-5),P(-5,-13)],tint,2.8f,true);
                Line(P(-5,-13),P(5,-13),glint);
                break;
            default:
                OrderIcon(kind,at,tint);
                break;
        }
    }

    private void DrawSquadStrip()
    {
        float y=BottomEdge;
        var unit=Commands.Units[0];
        Plate(new(4,y+3,Rail-8,Size.Y-y-8));
        if (BarrageCount>0) DrawBarrageStop();
        else Text("AUSWAHL     1",15,y+24,12,Brass);
        var center=CenterButton;
        if (center.HasPoint(cursor)) Fill(center,Hover);
        OrderIcon(null,center.GetCenter()-Vector2.Right*9,Ivory);
        Text("C",center.End.X-9,center.GetCenter().Y+5,12,Brass,true);

        Plate(new(Rail+4,y+3,Size.X-Rail-12,Size.Y-y-8));
        var print=Player==Redoubt.Side.Blue
            ? alliedPrint ??= GD.Load<Texture2D>("res://Workshop/AlliedProfile.svg")
            : germanPrint ??= GD.Load<Texture2D>("res://Workshop/GermanProfile.svg");
        canvas.DrawTextureRect(print,new(Rail+10,y+9,80,70),false);
        Title(unit.Stats.Name,Rail+99,y+39,22,Ivory);
        Fill(new(Rail+98,y+50,102,11),Burnish);
        Strip(new(Rail+99,y+51),100,unit.Health,unit.Stats.Health,9);
        Line(new(Rail+15,y+80),new(Size.X-23,y+80),Burnish);
        foreach (var section in Commands.Sections)
        {
            var row=OrderLayout[(int)section.Id];
            for (int i=0;i<row.Buttons.Length;i++)
            {
                var order=section.Buttons[i];
                var button=row.Buttons[i];
                bool enabled=Disabled(order)==null;
                bool lit=enabled && (Highlighted(order) || button.HasPoint(cursor));
                bool danger=order.Kind is OrderKind.Attack or OrderKind.Assault;
                var tint=!enabled ? Patina : lit ? Mine : danger ? Enemy : Brass;
                bool primary=section.Id==OrderMenu.General && i<4;
                if (primary) Fill(button,new Color(Bronze,.046f));
                if (lit) Fill(button,Hover);
                Line(button.Position+new Vector2(-2,6),new(button.Position.X-2,button.End.Y-6),Burnish);
                if (i==0 || order==release)
                    Line(button.Position+new Vector2(-3,4),new(button.Position.X-3,button.End.Y-4),Bronze,2);
                var at=button.GetCenter()+Vector2.Up*10;
                if (order==blade)
                {
                    Line(at+new Vector2(-10,10),at+new Vector2(10,-10),tint,3);
                    Line(at+new Vector2(-7,-1),at+new Vector2(1,7),tint,2);
                }
                else if (order==release)
                {
                    canvas.DrawArc(at+new Vector2(1,-4),6,Mathf.Pi,Mathf.Tau,12,tint,2,true);
                    Frame(new Rect2(at+new Vector2(-8,0),new Vector2(14,10)),tint,2);
                }
                else SquadIcon(order.Kind,at,tint);
                Text(Shortcut(order),button.End.X-12,button.Position.Y+15,11,tint,true);
                var label=MeasureCommand(order,button.Size.X,Recipients(order));
                int font=primary ? 18 : 15;
                while (font>11 && displayType.GetStringSize(label.Label,fontSize:font).X>button.Size.X-6) font--;
                Title(label.Label,at.X,button.End.Y-6,font,enabled ? Ivory : Muted,true);
            }
            if (!row.Menu.HasArea()) continue;
            var menu=row.Menu;
            if (expanded==section.Id || menu.HasPoint(cursor)) Fill(menu,Hover);
            var icon=menu.GetCenter()-Vector2.Down*10;
            for (int i=-1;i<=1;i++) canvas.DrawCircle(icon+Vector2.Right*(8*i),2.3f,Brass);
            Title(MenuLabel(section),icon.X,menu.End.Y-8,16,Ivory,true);
        }
    }
}
