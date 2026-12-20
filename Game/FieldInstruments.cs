using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    // Only the header, sidebar and field framing are specific to Pozières.
    // The bottom strip follows the selection in BuildCommands on every map.
    private bool Instruments => Location==Somme.TrenchMaps[1] && Stage==null && Exercise==null && !FrontMode;
    private readonly SystemFont displayType = new() { FontNames=["Iowan Old Style","Georgia","Times"] };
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
        canvas.DrawColoredPolygon(outline,Ink);
        Vector2[] edge=[..outline,outline[0]];
        canvas.DrawPolyline(edge,new Color("0d1114"),4,true);
        canvas.DrawPolyline(edge,Bronze,1.3f,true);
        Line(a+new Vector2(cut,3),new(b.X-cut,a.Y+3),new("70644b"));
        Line(new(a.X+cut,b.Y-3),b-new Vector2(cut,3),Burnish);
    }

    private void DrawInstruments()
    {
        float mid = Size.X/2, stock=Size.X-394, ammo=AmmunitionArea.Position.X;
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

    private void SquadIcon(OrderButton order,Vector2 at,Color tint)
    {
        Vector2 P(float x,float y) => at+new Vector2(x,y);
        var shade=tint.Lerp(Ink,.49f);
        var glint=tint.Lerp(Ivory,.43f);
        switch (order.Kind)
        {
            case OrderKind.Stop when order==cease:
                OrderIcon(OrderKind.Barrage,at,tint);
                Line(P(-11,11),P(11,-11),Ink,5);
                Line(P(-11,11),P(11,-11),tint,2.5f);
                break;
            case OrderKind.Assault when order==drum:
                for (int i=-1;i<=1;i++)
                {
                    float x=9*i;
                    canvas.DrawColoredPolygon([P(x-2,-10),P(x+2,-10),P(x+2,0),P(x,4),P(x-2,0)],tint);
                    Line(P(x-2,-7),P(x+2,-7),shade);
                    Line(P(x-3,6),P(x,9),glint,2);
                    Line(P(x+3,6),P(x,9),glint,2);
                }
                Line(P(-14,12),P(14,12),tint,2);
                break;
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
                OrderIcon(order.Kind,at,tint);
                break;
        }
    }

    private int StripFont(string label,float width,int size)
    {
        while (size>11 && displayType.GetStringSize(label,fontSize:size).X>width) size--;
        return size;
    }

    // Keep the battlefield insignia on both the portrait and recruiting row.
    private void RoleBadge(Kind role,Vector2 at,float radius)
    {
        canvas.DrawCircle(at,radius,Ink);
        canvas.DrawCircle(at,radius,Bronze,false,1.3f,true);
        MapIcon(canvas,role,at,radius/24,Brass);
    }

    private void DrawSelectionPortrait(OrderContext current,bool compact)
    {
        var units=current.Units;
        var kind=units[0].Kind;
        bool same=units.All(p=>p.Kind==kind);
        var gun=units.FirstOrDefault(p=>p.Kind.Artillery());
        bool mixed=current.HasGround && gun!=null;
        var group=current.Platoon;
        string title=same ? Ordnance.Role(kind) : !current.HasGround ? "Artillerie" : mixed ? "Mischgruppe" : "Fußtrupps";
        string detail="";
        if (group is { Direct:true })
        {
            title=$"{group.Group.Number}. Zug"+(mixed ? " + Artillerie" : same ? " · Offizier" : "");
            detail=group.Officer.HasHouseOrder ? "Im Gebäude" : $"{group.Following}/{group.Total} · {group.Group.TacticLabel}";
        }
        else if (mixed)
        {
            int n=units.Count(p=>p.Kind.Artillery());
            detail=$"{units.Length-n} zu Fuß · {n} "+(n==1 ? "Geschütz" : "Geschütze");
        }
        else if (units[0].PlatoonNumber is int number && units.All(p=>p.PlatoonNumber==number))
            detail=$"{number}. Zug";

        float y=BottomEdge;
        var print=Player==Redoubt.Side.Blue
            ? alliedPrint ??= GD.Load<Texture2D>("res://Workshop/AlliedProfile.svg")
            : germanPrint ??= GD.Load<Texture2D>("res://Workshop/GermanProfile.svg");
        canvas.DrawTextureRect(print,compact ? new(Rail+14,y+6,52,45) : new(Rail+10,y+9,80,70),false);
        var role=group is { Direct:true } ? Kind.Officer : mixed ? units.First(p=>p.Kind.GroundTroop()).Kind : kind;
        if (mixed) RoleBadge(role,new(Rail+44,y+62),15);
        RoleBadge(gun?.Kind ?? role,new(Rail+(compact ? 63 : 76),y+(compact ? 37 : 62)),compact ? 12 : 15);
        float x=Rail+(compact ? 82 : 96), width=Rail+211-x;
        float bar=y+(compact ? 28 : detail.Length>0 ? 41 : 50);
        float h=compact ? 6 : 9;
        Title(title,x,bar-(compact ? 5 : 10),StripFont(title,width,compact ? 18 : 22),Ivory);
        Fill(new(x-1,bar-1,width+2,h+2),Burnish);
        Strip(new(x,bar),width,units.Sum(p=>p.Health),units.Sum(p=>p.Stats.Health),h);
        if (detail.Length>0) Title(detail,x,y+(compact ? 48 : 68),StripFont(detail,width,12),Brass);
    }

    private void DrawSquadStrip()
    {
        float y=BottomEdge;
        var current=Commands;
        bool compact=CompactStrip;
        var layout=OrderLayout;
        Plate(new(4,y+3,Rail-8,Size.Y-y-8));
        if (BarrageCount>0) DrawBarrageStop();
        else Text($"AUSWAHL    {current.Units.Length}",15,y+24,12,Brass);
        var center=CenterButton;
        if (center.HasPoint(cursor)) Fill(center,Hover);
        OrderIcon(null,center.GetCenter()-Vector2.Right*9,Ivory);
        Text("C",center.End.X-9,center.GetCenter().Y+5,12,Brass,true);

        Plate(new(Rail+4,y+3,Size.X-Rail-12,Size.Y-y-8));
        DrawSelectionPortrait(current,compact);
        float divider=OrderBar.End.Y;
        Line(new(Rail+15,divider),new(Size.X-23,divider),Burnish);
        if (!current.HasGround)
        {
            float x=Size.X-BatteryWidth-5;
            Line(new(x-12,y+16),new(x-12,y+68),Bronze,2);
            DrawArtilleryStatus(current.Units,x,y+38,Size.X-x-18);
        }
        foreach (var section in current.Sections)
        {
            var row=layout[(int)section.Id];
            for (int i=0;i<row.Buttons.Length;i++)
            {
                var order=section.Buttons[i];
                var button=row.Buttons[i];
                bool enabled=Disabled(order)==null;
                bool lit=enabled && (Highlighted(order) || button.HasPoint(cursor));
                bool danger=order.Kind is OrderKind.Attack or OrderKind.Assault or OrderKind.Barrage or OrderKind.FireLine;
                var tint=!enabled ? Patina : lit ? Mine : danger ? Enemy : Brass;
                bool primary=section.Id==OrderMenu.General && i<4;
                if (primary) Fill(button,new Color(Bronze,.046f));
                if (lit) Fill(button,Hover);
                Line(button.Position+new Vector2(-2,6),new(button.Position.X-2,button.End.Y-6),Burnish);
                if (i==0 || order==release)
                    Line(button.Position+new Vector2(-3,4),new(button.Position.X-3,button.End.Y-4),Bronze,2);
                var at=button.GetCenter()+Vector2.Up*(compact ? 7 : 10);
                CommandIcon(order,at,tint,large:true);
                float keys=button.Position.Y+(compact ? 12 : 15);
                Text(Shortcut(order),button.End.X-10,keys,11,tint,true);
                int count=Recipients(order);
                float badge=BadgeWidth(order,count);
                if (badge>0 && badge+12<=button.Size.X/2)
                    Text(count.ToString(),button.Position.X+badge/2,keys,11,enabled ? Mine : Muted,true);
                string label=order==blade ? BayonetLabel() : Caption(order);
                int font=StripFont(label,button.Size.X-6,compact ? 14 : primary ? 18 : 15);
                Title(label,at.X,button.End.Y-(compact ? 4 : 6),font,enabled ? Ivory : Muted,true);
            }
            if (!row.Menu.HasArea()) continue;
            var menu=row.Menu;
            if (expanded==section.Id || menu.HasPoint(cursor)) Fill(menu,Hover);
            var icon=menu.GetCenter()-Vector2.Down*(compact ? 7 : 10);
            for (int i=-1;i<=1;i++) canvas.DrawCircle(icon+Vector2.Right*(8*i),2.3f,Brass);
            string caption=MenuLabel(section);
            Title(caption,icon.X,menu.End.Y-(compact ? 4 : 6),StripFont(caption,menu.Size.X-6,compact ? 14 : 15),Ivory,true);
        }
    }
}
