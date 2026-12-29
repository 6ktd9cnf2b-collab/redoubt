using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private static readonly OrderMenu[] OrderMenus=Enum.GetValues<OrderMenu>();
    private const float BatteryWidth=275;
    private static Color SectionColor(OrderMenu id) => id switch
    {
        OrderMenu.General=>Mine, OrderMenu.Skills=>ShelterTint, _=>Brass
    };
    private static string SectionTitle(OrderMenu id) => id switch
    {
        OrderMenu.General=>"ALLGEMEIN", OrderMenu.Skills=>"SPEZIALFÄHIGKEITEN", _=>"ZUG"
    };
    private static string MenuLabel(OrderSection section) => section.Id switch
    {
        OrderMenu.General=>"Mehr", OrderMenu.Skills=>"Weitere",
        _=>"Zug"
    };

    // Drawing, tooltips and input share the same rectangles, including after F11.
    private sealed record SectionLayout(Rect2 Header, Rect2[] Buttons, Rect2 Menu);
    private OrderContext? layoutContext;
    private Vector2 layoutSize;
    private bool layoutCompact;
    private SectionLayout[] orderLayout=[];
    private SectionLayout[] OrderLayout
    {
        get
        {
            var current=Commands;
            // Targeting hides the guide's recruiting row between ticks.
            bool compact=CompactStrip;
            if (!ReferenceEquals(layoutContext,current) || layoutSize!=Size || layoutCompact!=compact)
            {
                layoutContext=current;
                layoutSize=Size;
                layoutCompact=compact;
                orderLayout=ArrangeOrders(current,compact);
            }
            return orderLayout;
        }
    }

    private SectionLayout[] ArrangeOrders(OrderContext current,bool compact)
    {
        const float gap=4, divide=16;
        var sections=current.Sections;
        var layout=new SectionLayout[sections.Length];
        var widths=new float[sections.Length][];
        int items=0;
        bool strip=current.Strip;
        float offset=strip ? 224 : 0;
        float spare=Size.X-Rail-8+divide-offset-(strip ? 12 : 0);
        if (!current.HasGround && current.Units.Any(p=>p.Kind.Artillery())) spare-=BatteryWidth;
        // In the strip the shortcut and count flank the icon, above the
        // caption. Only the classic panel has section headings.
        Font font=strip ? displayType : interfaceFont;
        float Width(string label) => font.GetStringSize(label,fontSize:11).X;
        foreach (var section in sections)
        {
            int n=section.Buttons.Length+(section.Entries.Length>0 ? 1 : 0);
            var row=widths[(int)section.Id]=new float[n];
            if (n==0) continue;
            for (int i=0;i<section.Buttons.Length;i++)
            {
                var order=section.Buttons[i];
                string label=order==blade ? "Bajonett Auto" : Caption(order);
                float labelWidth=Width(label);
                if (order==release || order.Key==Key.S) labelWidth=Math.Max(labelWidth,Width("Fortsetzen"));
                if (order==blade)
                {
                    int count=Recipients(order);
                    labelWidth=Math.Max(labelWidth,Width($"Bajonett {count}/{count}"));
                }
                row[i]=strip ? Math.Max(Shortcut(order).Length>1 ? 62 : 54,labelWidth+8) :
                    Math.Max(58,labelWidth+KeySpace(order)+8);
            }
            if (section.Entries.Length>0)
                row[^1]=strip ? Math.Max(48,displayType.GetStringSize(MenuLabel(section),fontSize:12).X+8) :
                    interfaceFont.GetStringSize(MenuLabel(section),fontSize:12).X+32;
            float minimum=section.Id==OrderMenu.Skills ? 158 : 134;
            if (!strip && n==1) row[0]=Math.Max(row[0],minimum);
            items+=n;
            spare-=divide+row.Sum()+gap*(n-1);
        }
        // Labels and keys take priority over counts. Reserve for the largest
        // possible count so a change of orders cannot shift the next click.
        if (!strip)
        {
            foreach (var section in sections)
            for (int i=0;i<section.Buttons.Length;i++)
            {
                var order=section.Buttons[i];
                int count=order==release ? current.Units.Count(p=>p.Kind.GroundTroop()) :
                    order==cease ? current.Units.Count(p=>p.Kind.Artillery()) : Recipients(order);
                float badge=BadgeWidth(order,count);
                if (badge>spare) continue;
                widths[(int)section.Id][i]+=badge;
                spare-=badge;
            }
        }
        // Reserve the same six slots for infantry and platoons regardless
        // of the number of specialist actions. Leave room for a full battery.
        var common=widths[(int)OrderMenu.General];
        bool fixedRow=strip && current.HasGround && common.Length==6;
        if (fixedRow)
        {
            float slot=Mathf.Floor((Size.X-Rail-offset-474)/6);
            float needed=slot*6-common.Sum();
            fixedRow=slot>=common.Max() && needed<=spare;
            if (fixedRow)
            {
                Array.Fill(common,slot);
                spare-=needed;
                items-=common.Length;
            }
        }
        float extra=items==0 ? 0 : strip ? spare/items : Math.Min(50,spare/items);
        float x=Rail+offset;
        foreach (var section in sections)
        {
            int index=(int)section.Id;
            float start=x;
            var buttons=new Rect2[section.Buttons.Length];
            Rect2 menu=default;
            for (int i=0;i<widths[index].Length;i++)
            {
                float width=widths[index][i]+(fixedRow && section.Id==OrderMenu.General ? 0 : extra);
                var r=new Rect2(Mathf.Round(x),BottomEdge+(compact ? 6 : strip ? 10 : 19),
                    Mathf.Round(x+width)-Mathf.Round(x),compact ? 45 : strip ? 64 : 30);
                if (i<buttons.Length) buttons[i]=r;
                else menu=r;
                x+=width+gap;
            }
            var title=new Rect2(Mathf.Round(start),BottomEdge,Math.Max(0,Mathf.Round(x-gap)-Mathf.Round(start)),18);
            layout[index]=new(title,buttons,menu);
            if (title.HasArea()) x+=divide-gap;
        }
        return layout;
    }

    internal Rect2 ListButton(OrderMenu list) => OrderLayout[(int)list].Menu;
    internal Rect2 DirectButton(Key key) => BarOrders().Single(b=>b.Order.Key==key).Rect;
    private Rect2 CenterButton => BarButton(118,50);
    private IEnumerable<(Rect2 Rect,OrderButton Order)> BarOrders()
    {
        if (session.Selection.Count>0) yield return (CenterButton,ButtonFor(null));
        var layout=OrderLayout;
        foreach (var section in Commands.Sections)
        {
            var rects=layout[(int)section.Id].Buttons;
            for (int i=0;i<rects.Length;i++) yield return (rects[i],section.Buttons[i]);
        }
    }

    private void DrawOrderSections()
    {
        if (BarrageCount>0) DrawBarrageStop();
        else
        {
            Text("AUSWAHL",10,BottomEdge+15,11,Brass);
            Text($"{session.Selection.Count} gewählt",10,BottomEdge+31,13,Ivory);
        }
        var current=Commands;
        if (session.Selection.Count>0)
        {
            var r=CenterButton;
            Fill(r,r.HasPoint(cursor) ? Hover : Slate);
            Frame(r,Trim);
            OrderIcon(null,r.GetCenter()-Vector2.Right*8,Ivory);
            Text("C",r.End.X-9,r.GetCenter().Y+4,12,Brass,true);
        }
        if (current.Units.Length==0)
        {
            string hint=Location.IsNimy && session.Selection.Count==0 ? "Z + Ziffer wählt einen Zug   ·   F8 öffnet die Brückenleiste" :
                Location.IsNimy && SelectedBuilding is {Kind:Kind.HQ} ? "Gefechtsstand   ·   Keine Verstärkungen am Kanal" :
                Location.IsWinter && session.Selection.Count==0 ? "Einheiten auf der Karte oder links wählen" :
                Location.IsWinter && SelectedBuilding is {Kind:Kind.HQ} ? "HQ   ·   Feste Einsatzgruppe am Uschok-Pass" :
                session.Selection.Count==0 ? "Trupps, Züge oder Batterien wählen" :
                SelectedBuilding is {Kind:Kind.HQ} ? BuildingMenu==null ? "HQ   ·   Zum Bauen das HQ erneut auswählen" :
                    "HQ   ·   Baukarte wählen und auf der Karte platzieren" :
                "Keine taktischen Befehle für diese Auswahl";
            Text(hint,Rail+4,BottomEdge+31,14,Muted);
            return;
        }

        float end=Rail;
        var layout=OrderLayout;
        foreach (var section in current.Sections)
        {
            var row=layout[(int)section.Id];
            var header=row.Header;
            if (!header.HasArea()) continue;
            var color=SectionColor(section.Id);
            float x=header.Position.X;
            end=header.End.X;
            string title=SectionTitle(section.Id);
            if (section.Id==OrderMenu.Platoon && current.Platoon is { } p)
            {
                title+=$"   ·   {p.Group.Number}. Zug";
                if (p.Direct)
                {
                    string detail=title+(p.Anchor.HasHouseOrder ? "   ·   Im Gebäude" :
                        $"   ·   {p.Following} von {p.Total}   ·   {p.Group.TacticLabel}");
                    if (interfaceFont.GetStringSize(detail,fontSize:12).X<=header.Size.X-10) title=detail;
                }
            }
            Fill(new(x,BottomEdge+5,3,10),color);
            Text(title,x+9,BottomEdge+14,12,color,maxWidth:header.Size.X-10);
            float edge=x+interfaceFont.GetStringSize(title,fontSize:12).X+18;
            if (edge+8<end) Line(new(edge,BottomEdge+10),new(end,BottomEdge+10),color with { A=.35f });
            for (int i=0;i<row.Buttons.Length;i++) DrawCommand(row.Buttons[i],section.Buttons[i],false);
            if (!row.Menu.HasArea()) continue;
            var r=row.Menu;
            bool open=expanded==section.Id;
            Fill(r,open ? Active : r.HasPoint(cursor) ? Hover : Slate);
            Frame(r,open ? color : Trim);
            Text(MenuLabel(section),r.GetCenter().X-9,r.GetCenter().Y+4,12,color,true);
            var arrow=new Vector2(r.End.X-14,r.GetCenter().Y);
            var peak=arrow+Vector2.Up*(open ? -3 : 3);
            Line(arrow-Vector2.Right*5,peak,color,1.5f);
            Line(peak,arrow+Vector2.Right*5,color,1.5f);
        }
        if (!current.HasGround && SelectedGuns() is { Length:>0 } guns)
            DrawArtilleryStatus(guns,end+14,BottomEdge+19,Size.X-end-18);
    }

    private string? GunStatus(Piece[] guns)
    {
        bool firing=guns.Any(p=>p.Assignment is FireOrder);
        int moving=guns.Count(p=>p.InTransit(view.Tick) || p.Packed || p.Assignment is GunMove);
        int? next=guns.Where(p=>(!firing || p.Assignment is FireOrder) && view.HasAmmunition(p) &&
            !p.Packed && p.Assignment is not GunMove && (firing || !p.InTransit(view.Tick))).Min(p=>(int?)Math.Max(p.MoveAt,p.NextShot));
        if (next is int at)
        {
            int secs=Mathf.CeilToInt((at-view.Tick)/(float)Battle.TicksPerSecond);
            return secs>0 ? (firing ? $"Nächster Schuss in {secs} s" : $"Nachladen · {secs} s") :
                $"{guns.Count(p=>(!firing || p.Assignment is FireOrder) && view.GunReady(p))}/{guns.Length} Geschütze bereit";
        }
        if (moving!=guns.Length) return null;
        if (guns.Any(p=>p.Assignment is GunMove && p.Target!=null)) return "Verlegung";
        if (guns.All(p=>p.Assignment is GunMove)) return "Wartet auf Fahrweg";
        int earliest=guns.Where(p=>p.Assignment is not GunMove).Min(p=>Math.Max(p.MoveAt,p.NextShot));
        int seconds=Mathf.CeilToInt((earliest-view.Tick)/(float)Battle.TicksPerSecond);
        string phase=guns.Any(p=>p.Packed) ? "Aufbau" : "Verlegung";
        return seconds>0 ? $"{phase} · frühestens in {seconds} s" : phase;
    }

    private void DrawArtilleryStatus(Piece[] guns,float x,float y,float width)
    {
        string reserve=GunReserve(guns);
        var status=GunStatus(guns);
        ArtilleryStatus=status==null ? reserve : status+"   ·   "+reserve;
        if (status!=null)
        {
            if (SquadStrip && displayType.GetStringSize(status,fontSize:17).X<=width) Title(status,x,y,17,Ivory);
            else Text(status,x,y,12,Brass,maxWidth:width);
        }
        else if (SquadStrip) Title(guns.Any(p=>p.Assignment is FireOrder) ? "Feuerpause" : "Nachschub nötig",x,y,17,Ivory);
        int size=SquadStrip && interfaceFont.GetStringSize(reserve,fontSize:12).X>width ? 11 : 12;
        Text(reserve,x,y+18,size,status==null ? Enemy : Brass,maxWidth:width);
    }
}
