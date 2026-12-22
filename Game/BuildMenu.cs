using Godot;
using Redoubt;
using System;

public partial class Main
{
    // Keep the hit areas and the drawing on the same side of the building row.
    // The thin gap to the sidebar also belongs to the menu, not to the map.
    internal readonly record struct BuildMenuLayout(Piece Site, Rect2 Bounds, float? Anchor)
    {
        internal const float Width = 328, FactoryWidth = 352, HeaderHeight = 34, Step = 48;
        internal int Rows => Site.Kind==Kind.HQ ? Roster.Construction.Count : Products(Site.Kind).Length;
        internal int Buttons => Site.Kind==Kind.HQ ? 0 : Site.Kind==Kind.Airfield ? 1 : Quantities.Length;
        internal Rect2 Close => new(Bounds.End.X-36,Bounds.Position.Y+5,30,24);
        internal Rect2 Plan => new(Bounds.Position.X+6,Bounds.End.Y-38,Width-12,32);
        internal Rect2 Row(int index) =>
            new(Bounds.Position+new Vector2(6,HeaderHeight+index*Step),new(Bounds.Size.X-12,Step-3));
        internal Rect2 Button(int index,int q) =>
            new(Row(index).Position+new Vector2(5+q*43,6),new(Site.Kind==Kind.Airfield ? 124 : 40,33));
        internal bool Contains(Vector2 point) => Bounds.GrowSide(Godot.Side.Left,4).HasPoint(point);

        internal int RowAt(Vector2 point)
        {
            int i=(int)((point.Y-Bounds.Position.Y-HeaderHeight)/Step);
            return i>=0 && i<Rows && Row(i).HasPoint(point) ? i : -1;
        }

        internal int QuantityAt(int row,Vector2 point)
        {
            for (int q=0;q<Buttons;q++)
                if (Button(row,q).HasPoint(point)) return Quantities[q];
            return 0;
        }
    }

    private int? collapsedBuilding;
    private bool dismissedByClick;
    private int? hoveredBuilding;

    private double menuCrossing;

    private void PreviewProduction(Vector2? previous=null)
    {
        menuCrossing=0;
        if (folded || Inspecting || Targeting || blueprint!=null || drag!=null || lineDrag!=null || expanded!=null)
        {
            hoveredBuilding=null;
            return;
        }
        int index=InSidebar(cursor) ? RowAtCursor() : -1;
        int? next=index>=FirstBuilding ? BuildingRows[index-FirstBuilding].Site?.Id : null;
        if (next==hoveredBuilding) return;
        if (hoveredBuilding is int id && BuildingMenu is BuildMenuLayout menu && menu.Site.Id==id)
        {
            // The gap between the row and its menu is part of the preview.
            float gap=menu.Bounds.Position.X-SidebarRow(0).End.X;
            if (menu.Bounds.GrowSide(Godot.Side.Left,gap).HasPoint(cursor)) return;

            // A diagonal path to a menu item can cross the neighbouring row.
            // Switch rows immediately on vertical motion, or briefly wait if
            // the pointer is heading right towards the open menu.
            if (previous is Vector2 start && cursor.X>start.X && cursor.X<Rail)
            {
                float y=start.Y+(cursor.Y-start.Y)*(Rail-start.X)/(cursor.X-start.X);
                if (menu.Contains(new(Rail,y)))
                {
                    menuCrossing=.12;
                    return;
                }
            }
        }
        hoveredBuilding=next;
    }

    private Piece? SelectedBuilding
    {
        get
        {
            if (blueprint!=null || session.Selection.Count!=1) return null;
            foreach (var piece in view.Own)
                if (piece.Kind is Kind.HQ or Kind.Barracks or Kind.Factory or Kind.Airfield &&
                    session.Selection.Contains(piece.Id) && piece.Ready(view.Tick))
                    return piece;
            return null;
        }
    }

    private int BuildingIndex(int id)
    {
        var rows=BuildingRows;
        for (int i=0;i<rows.Count;i++)
            if (rows[i].Site?.Id==id) return FirstBuilding+i;
        return -1;
    }

    internal BuildMenuLayout? BuildingMenu
    {
        get
        {
            if (Location.IsWinter || Location.IsVerdun || Location.IsJournal) return null;
            var site=hoveredBuilding is int id && !folded && blueprint==null && !Targeting
                ? Array.Find(view.Own,p=>p.Id==id && p.Ready(view.Tick)) : null;
            site??=SelectedBuilding;
            if (site==null || collapsedBuilding==site.Id && hoveredBuilding!=site.Id) return null;
            int count=site.Kind==Kind.HQ ? Roster.Construction.Count : Products(site.Kind).Length;
            float height=BuildMenuLayout.HeaderHeight+count*BuildMenuLayout.Step+3;
            if (site.Kind==Kind.Barracks) height+=38;
            int index=BuildingIndex(site.Id);
            int row=index-firstRow;
            float? anchor=!folded && row>=0 && row<RowCount ? SidebarRow(row).GetCenter().Y : null;
            float y=Mathf.Clamp((anchor ?? ListTop)-height/2,Header+(folded ? 36 : 5),BottomEdge-height-5);
            float width=site.Kind==Kind.Factory ? BuildMenuLayout.FactoryWidth : BuildMenuLayout.Width;
            return new(site,new(LeftEdge+(folded ? 12 : 4),y,width,height),anchor);
        }
    }

    private bool OverBuildingMenu(Vector2 point) =>
        point.X<LeftEdge+BuildMenuLayout.FactoryWidth+12 && BuildingMenu is BuildMenuLayout menu && menu.Contains(point);

    private Kind? ConstructionAt(Vector2 point)
    {
        if (BuildingMenu is not { Site.Kind:Kind.HQ } menu) return null;
        int row=menu.RowAt(point);
        return row<0 ? null : Roster.Construction[row];
    }

    private bool BuildingMenuClick(bool right,bool doubleClick)
    {
        // Never place a building under a card that vanished on the first click.
        bool repeat=dismissedByClick && doubleClick;
        dismissedByClick=false;
        if (BuildingMenu is not BuildMenuLayout menu || !menu.Contains(cursor)) return repeat;
        if (right) return true;
        if (menu.Close.HasPoint(cursor))
        {
            hoveredBuilding=null;
            if (SelectedBuilding?.Id==menu.Site.Id) collapsedBuilding=menu.Site.Id;
            dismissedByClick=true;
            return true;
        }
        if (menu.Site.Kind==Kind.Barracks && menu.Plan.HasPoint(cursor))
        {
            if (hoveredBuilding!=null) SelectPiece(menu.Site);
            OpenPlanner(menu.Site);
            return true;
        }
        int row=menu.RowAt(cursor);
        if (row<0) return true;
        if (menu.Site.Kind==Kind.HQ)
        {
            BuildCard(Roster.Construction[row]);
            dismissedByClick=true;
        }
        else
        {
            int count=menu.QuantityAt(row,cursor);
            if (count>0)
            {
                if (hoveredBuilding!=null) SelectPiece(menu.Site);
                Recruit(menu.Site,Products(menu.Site.Kind)[row],count);
            }
        }
        return true;
    }

    private static string BuildKey(Kind kind) => kind switch
    {
        Kind.Wire => "W", Kind.Factory => "⇧N", Kind.Balloon => "B", Kind.Barracks => "N",
        Kind.Medic => "Y", Kind.Pioneer => "P",
        _ => Array.IndexOf(NumberKeys,kind).ToString()
    };

    internal string MenuKey(Piece site,Kind kind) =>
        site.Kind==Kind.HQ || TrainingPost?.Id==site.Id ? BuildKey(kind) : "";

    private void DrawBuildingMenu()
    {
        if (BuildingMenu is not BuildMenuLayout menu) return;
        var site=menu.Site;
        var bounds=menu.Bounds;
        bool hq=site.Kind==Kind.HQ;
        Fill(bounds,Ink);
        Frame(bounds,Mine,1.5f);
        if (menu.Anchor is float anchor)
        {
            var c=new Vector2(bounds.Position.X,Mathf.Clamp(anchor,bounds.Position.Y+9,bounds.End.Y-9));
            canvas.DrawColoredPolygon([c+new Vector2(-5,0),c+new Vector2(1,-6),c+new Vector2(1,6)],Mine);
        }
        string title=hq ? "HQ   ·   Gebäude und Stellungen" : site.Name;
        int index=BuildingIndex(site.Id);
        int number=index<0 ? 0 : BuildingRows[index-FirstBuilding].Number;
        if (number>0) title+=$" {number}";
        Text(title,bounds.Position.X+12,bounds.Position.Y+22,15,Brass);
        Fill(menu.Close,menu.Close.HasPoint(cursor) ? Hover : Slate);
        Frame(menu.Close,Trim);
        Text("×",menu.Close.GetCenter().X,menu.Close.GetCenter().Y+6,18,Ivory,true);

        var types=hq ? Roster.Construction : Products(site.Kind);
        if (site.Kind==Kind.Barracks)
            PlanButton(menu.Plan,"Zug zusammenstellen",true);
        for (int i=0;i<types.Count;i++)
        {
            var kind=types[i];
            var stats=Location.Info(kind);
            var row=menu.Row(i);
            bool over=row.HasPoint(cursor);
            if (kind.Artillery()) stats=stats with { Cost=stats.Cost*Battery.Size(kind),Seconds=stats.Seconds*Battery.Size(kind) };
            bool affordable=view.UnlimitedSupply || view.Supply>=stats.Cost;
            Fill(row,over ? Hover : Slate);
            Frame(row,over ? Brass : Trim);
            float x=row.Position.X+(hq ? 23 : 156), y=row.GetCenter().Y;
            Picture(kind,new(x,y),38,hq && !affordable && !kind.Barrier());
            bool ammo=kind.Artillery() && !view.UnlimitedAmmunition;
            string model = kind.Artillery() ? $"{Battery.Size(kind)} × {Ordnance.For(kind,site.Side).Model}" : Ordnance.Name(kind,site.Side);
            Text(model,x+23,y-(ammo ? 9 : 3),13,Ivory,maxWidth:row.End.X-x-48);
            Text(MenuKey(site,kind),row.End.X-16,y-(ammo ? 9 : 3),12,Muted,true);
            string cost=view.UnlimitedSupply ? "Kostenlos" : $"{stats.Cost} Nachschub";
            Text($"{cost}  ·  {stats.Seconds} s",x+23,y+(ammo ? 5 : 14),12,affordable ? Brass : Enemy);
            if (ammo) Text($"{stats.AmmunitionCost} Munition pro Schuss",x+23,y+18,11,Muted);
            if (hq) continue;
            if (site.Kind==Kind.Airfield)
            {
                var plane=view.Aircraft(site.Cell);
                var button=menu.Button(i,0);
                bool ready=plane==null || plane.Ready(view.Tick);
                string label=plane==null ? "Bauen" : ready ? "Wählen" : "Im Bau";
                Fill(button,ready && button.HasPoint(cursor) ? Hover : Active);
                Frame(button,ready ? Mine : Trim);
                Text(label,button.GetCenter().X,y+5,13,ready ? Mine : Muted,true);
                continue;
            }
            for (int q=0;q<Quantities.Length;q++)
                DrawQuantity(menu.Button(i,q),Quantities[q]);
        }
    }

    private void DrawQuantity(Rect2 rect,int count)
    {
        bool over=rect.HasPoint(cursor);
        Fill(rect,over ? Brass : new("304645"));
        Frame(rect,over ? Brass : new("52706b"));
        Text($"+{count}",rect.GetCenter().X,rect.GetCenter().Y+4,13,over ? Ink : Ivory,true);
    }
}
