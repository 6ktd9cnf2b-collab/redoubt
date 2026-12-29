using Godot;
using Redoubt;
using System;
using System.Linq;

public partial class Main
{
    // One entry supplies the button, keyboard binding, and help text.
    private sealed record OrderButton(OrderKind? Kind, string Caption, Key Key, string Hint,
        Management? Action = null, UnitScope? Scope = null, Kind? Helper = null);
    private static readonly Color ShelterTint = new("abe3ab");
    private static readonly Color AdvanceTint = new("ffc179"), PatrolTint = new("c9b8ff");
    private static readonly OrderButton[] Orders =
    [
        new(OrderKind.Attack,"Angreifen",Key.F,"Sichtbaren Gegner angreifen. Das gewählte Ziel hat Vorrang, solange es sichtbar bleibt."),
        new(OrderKind.Advance,"Vorrücken",Key.M,"Ziel wählen. Unterwegs feuern und weiterziehen, ohne Gegner zu verfolgen."),
        new(OrderKind.Patrol,"Patrouille",Key.U,"Zwei Punkte wählen. Die Trupps laufen zwischen ihnen hin und her."),
        new(OrderKind.Hold,"Stellung",Key.V,"Hier verteidigen. Sanitäter versorgen am Platz. J gibt die Stellung frei."),
        new(OrderKind.Cover,"Deckung",Key.D,"Deckung beziehen und selbstständig feuern. Zugmitglieder bleiben bis zum nächsten Zugauftrag oder J."),
        new(OrderKind.Ambush,"Hinterhalt",Key.H,"Der nächste erreichbare Infanterietrupp wartet nach 3 s unbeobachtet im Haus oder Trichter."),
        new(OrderKind.Capture,"Einnehmen",Key.Z,"Nächstes freies oder gegnerisches Ziel einnehmen. Buchstaben wählen das Ziel direkt."),
        new(OrderKind.Retreat,"Rückzug",Key.T,"Eigene Gräben von vorne auffüllen. Flugzeuge kehren um. Umschalt + T ruft alle Fußtrupps zurück."),
        new(OrderKind.Stop,"Halten",Key.S,"Aufträge, Versorgung und Reparatur stoppen. Bodentrupps bleiben bis J oder zum Folgebefehl hier."),
        new(null,"Zentrieren",Key.C,"Kamera auf die ausgewählten Einheiten richten.")
    ];
    private bool SquadStrip => Commands.Strip;
    private bool CompactStrip => SquadStrip && TrainingAnchor()!=null;
    private Rect2 OrderBar => new(0,BottomEdge,Size.X,SquadStrip && !CompactStrip ? 80 : Bar+OrderHeading);
    private bool OnOrderBar(Vector2 point) => OrderBar.HasPoint(point) && !MiniMap.HasPoint(point);
    private void OrderIcon(OrderKind? kind, Vector2 center, Color color)
    {
        void Stroke(float a,float b,float c,float d,float w=2) =>
            Line(center+new Vector2(a,b),center+new Vector2(c,d),color,w);
        switch (kind)
        {
            case OrderKind.FireLine:
                Stroke(-10,6,10,-6);
                foreach (int i in new[]{-1,0,1})
                {
                    var dot = center+new Vector2(i*10,-i*6);
                    canvas.DrawCircle(dot,4,Slate);
                    canvas.DrawCircle(dot,3,color,false,1.8f,true);
                }
                break;
            case OrderKind.Salvo:
                canvas.DrawCircle(center,4,color);
                canvas.DrawArc(center,9,0,Mathf.Tau,24,color,2,true);
                break;
            case OrderKind.Barrage:
                canvas.DrawArc(center,8,0,Mathf.Tau,24,color,2,true);
                Stroke(-11,0,-4,0);
                Stroke(4,0,11,0);
                Stroke(0,-11,0,-4);
                Stroke(0,4,0,11);
                break;
            case OrderKind.Assault:
                Stroke(-10,6,10,6,3);
                foreach (int i in new[]{-7,0,7})
                {
                    Stroke(i,-10,i,1);
                    Stroke(i-3,-3,i,1);
                    Stroke(i+3,-3,i,1);
                }
                break;
            case OrderKind.Attack:
                canvas.DrawArc(center,9,.03f,Mathf.Pi*1.49f,24,color,2,true);
                Stroke(-3,3,11,-11,2.4f);
                Stroke(4,-11,11,-11);
                Stroke(11,-11,11,-4);
                break;
            case OrderKind.Advance:
                for (int i=-6; i<=3; i+=9)
                {
                    Stroke(i-2,-9,i+6,0,3);
                    Stroke(i+6,0,i-2,9,3);
                }
                break;
            case OrderKind.Patrol:
                Stroke(-10,-5,9,-5);
                Stroke(4,-10,9,-5);
                Stroke(4,0,9,-5);
                Stroke(10,5,-9,5);
                Stroke(-4,0,-9,5);
                Stroke(-4,10,-9,5);
                break;
            case OrderKind.Hold:
                canvas.DrawPolyline([center+new Vector2(-9,-8),center+new Vector2(0,-11),
                    center+new Vector2(9,-8),center+new Vector2(8,3),center+new Vector2(0,11),
                    center+new Vector2(-8,3),center+new Vector2(-9,-8)],color,2,true);
                Stroke(-3,-4,-3,4,2.6f);
                Stroke(3,-4,3,4,2.6f);
                break;
            case OrderKind.Cover:
                canvas.DrawCircle(center+new Vector2(0,-5),4,color);
                Stroke(-11,-1,-7,-1);
                Stroke(-7,-1,-5,7);
                Stroke(-5,7,5,7);
                Stroke(5,7,7,-1);
                Stroke(7,-1,11,-1);
                Stroke(-2,3,2,3,3);
                break;
            case OrderKind.Ambush:
                canvas.DrawPolyline([center+new Vector2(-11,0),center+new Vector2(-5,-6),
                    center+new Vector2(4,-6),center+new Vector2(11,0),center+new Vector2(5,6),
                    center+new Vector2(-4,6),center+new Vector2(-11,0)],color,2,true);
                canvas.DrawCircle(center,3,color);
                Stroke(-9,10,9,-10,2.6f);
                break;
            case OrderKind.Capture:
                Stroke(-6,11,-6,-10);
                Stroke(-10,11,0,11);
                canvas.DrawColoredPolygon([center+new Vector2(-6,-10),center+new Vector2(10,-10),
                    center+new Vector2(6,-5),center+new Vector2(10,0),center+new Vector2(-6,0)],color);
                break;
            case OrderKind.Retreat:
                for (int i=-4; i<6; i+=9)
                {
                    Stroke(i+4,-9,i-4,0,3);
                    Stroke(i+4,9,i-4,0,3);
                }
                break;
            case OrderKind.Stop:
                Fill(new(center-Vector2.One*7,new(14,14)),color);
                break;
            default:
                foreach (int x in new[]{-9,9})
                foreach (int y in new[]{-9,9})
                {
                    Stroke(x,y,x*.4f,y);
                    Stroke(x,y,x,y*.4f);
                }
                canvas.DrawCircle(center,3,color);
                break;
        }
    }

    private Rect2 BarButton(float x,float width) => new(x,BottomEdge+4,width,Bar-8);
    internal Rect2 BarrageStop => BarButton(8,104);
    private int BarrageCount => view.Own.Count(p=>p.Assignment is FireOrder);
    private enum UnitScope { Ground, Artillery, Other }
    internal enum OrderMenu { General, Skills, Platoon }
    private OrderMenu? expanded;
    private static UnitScope Category(Piece p) => p.Kind.GroundTroop() ? UnitScope.Ground :
        p.Kind.Artillery() ? UnitScope.Artillery : UnitScope.Other;
    private static readonly OrderButton assault = new(OrderKind.Assault,"Graben stürmen",Key.G,
        "Graben anklicken. G stürmt die nächste Linie, Umschalt + G schickt alle Züge.",Scope:UnitScope.Ground);
    private static readonly OrderButton gunAttack = ButtonFor(OrderKind.Attack) with
    {
        Scope=UnitScope.Artillery,
        Hint="Sichtbaren Gegner angreifen. Ohne Kontakt ein Feld wählen. Umschalt + F öffnet immer die freie Zielwahl."
    };
    private static readonly OrderButton bombard = new(OrderKind.Barrage,"Trommelfeuer",Key.F,
        "Grabenabschnitt oder einzelnes Feld fortlaufend beschießen. Umschalt + F und Alt + Rechtsklick zielen immer auf ein Feld.",Scope:UnitScope.Artillery);
    private static readonly OrderButton salvo = new(OrderKind.Salvo,"Feuerstoß",Key.None,
        "Pro Geschütz in Reichweite einen Schuss abgeben. Danach endet der Auftrag.",Scope:UnitScope.Artillery);
    private static readonly OrderButton fireLine = new(OrderKind.FireLine,"Sperrfeuer",Key.I,
        "Linie ziehen oder zwei Punkte wählen. Das Ziel wechselt zwischen erreichbaren Feldern.",Scope:UnitScope.Artillery);
    private static readonly OrderButton cease = new(OrderKind.Stop,"Feuer einstellen",Key.None,
        "Nur laufende Feueraufträge der markierten Artillerie beenden. Verlegungen laufen weiter.",Scope:UnitScope.Artillery);
    private static readonly OrderButton aid = new(null,"Versorgen",Key.None,
        "Verwundeten eigenen Trupp wählen. Auch direkt per Rechtsklick mit einem Sanitäter.",Helper:Kind.Medic);
    private static readonly OrderButton repair = new(null,"Reparieren",Key.None,
        "Beschädigtes eigenes MG-Nest, Geschütz oder Ballon wählen. Auch direkt per Rechtsklick.",Helper:Kind.Pioneer);
    private static readonly OrderButton blade = new(null,"Bajonett",Key.X,
        "Automatisch im Graben, beim Sturm und im Hinterhalt. Mit Bajonett verfehlen 10 % der Gewehrschüsse.");
    private static readonly OrderButton rejoin = new(null,"Zurück zum Zug",Key.None,
        "Persönlichen Auftrag beenden und wieder dem Zug folgen.");
    private static readonly OrderButton release = new(null,"Freigeben",Key.J,
        "Pausierten Zugauftrag fortsetzen oder persönliche Stellung, Halt und Rückzugsposten freigeben.",Scope:UnitScope.Ground);
    private static OrderButton ButtonFor(OrderKind? kind) => Orders.Single(o=>o.Kind==kind);
    private OrderButton[] OpenList => expanded is OrderMenu menu ? Commands.Section(menu).Entries : [];
    private bool ShowList(OrderMenu list) => Commands.Section(list).Entries.Length>0;
    private static readonly Key[] directKeys = [Key.M,Key.D,Key.V,Key.J];
    private int MenuHeight => OpenList.Length*37+8+(expanded==OrderMenu.Platoon ? StrengthHeight : 0);
    private Rect2 MenuArea => expanded is OrderMenu list && ShowList(list)
        ? new(Mathf.Clamp(ListButton(list).End.X-316, Rail, Size.X-322),BottomEdge-MenuHeight,316,MenuHeight)
        : default;
    private Rect2 Entry(int index) => new(MenuArea.Position+new Vector2(4,4+index*37),new Vector2(MenuArea.Size.X-8,36));
    internal Rect2 ZoneButton(int i)
    {
        var row=Entry(Array.FindIndex(OpenList,o=>o.Kind==OrderKind.Capture));
        return new(row.End.X-30-(Location.Zones.Count-i)*33,row.Position.Y+3,30,30);
    }

    private int[] Participants(UnitScope? list) => Commands.Units.Where(p=>list==null || Category(p)==list)
        .Select(p=>p.Id).ToArray();

    private static string Shortcut(OrderButton order) => order.Kind switch
    {
        OrderKind.Barrage=>"⇧F", OrderKind.Ambush=>"⇧H", _=>order.Key==Key.None ? "" : order.Key.ToString()
    };

    private string Caption(OrderButton order) =>
        order==release && Commands.Resume ? "Fortsetzen" :
        order.Action==Management.Defend ? "Verteidigen" : order.Caption;

    private static float KeySpace(OrderButton order) => Shortcut(order).Length switch { 0=>5, 1=>22, _=>28 };

    private float BadgeWidth(OrderButton order,int count)
    {
        if (order==blade || CommandedPlatoon(order)!=null) return 0;
        if (order==cease || count>0 && (order==release || count!=Commands.Units.Length || order.Key==Key.S && count>1))
            return count>99 ? 31 : count>9 ? 23 : 16;
        return 0;
    }

    private string BayonetLabel()
    {
        var infantry=Commands.Units.Where(p=>p.Kind==Kind.Infantry).ToArray();
        if (session.Planning)
        {
            int manual=infantry.Count(session.ManualBayonet);
            string planned=manual==0 ? "Aus" : manual==infantry.Length ? "An" : $"{manual}/{infantry.Length}";
            return $"Bajonett {planned}";
        }
        int active=infantry.Count(view.BayonetActive);
        string state=active==0 ? "Aus" : infantry.All(p=>p.ManualBayonet) ? "An" :
            active==infantry.Length && infantry.All(p=>!p.ManualBayonet) ? "Auto" : $"{active}/{infantry.Length}";
        return $"Bajonett {state}";
    }

    private readonly record struct ButtonText(string Label, int Font, float Width, float KeySpace,
        float Badge, bool Icon);

    private ButtonText MeasureCommand(OrderButton order, float width, int count, bool menu=false)
    {
        string label=order==blade ? BayonetLabel() :
            menu && order.Kind==OrderKind.Capture ? (Location.IsWinter || Location.IsNimy ? "Ziel einnehmen" :
                Location.TrenchVictory ? "Graben einnehmen" : "Zone einnehmen") :
            menu && order==mergeBatteries && messageTime>0 && pendingMerge!=null ? mergeCaption! :
            menu ? order.Caption : Caption(order);
        int font=menu ? 14 : 13;
        float reserve=KeySpace(order);
        float badge=menu ? 0 : BadgeWidth(order,count);
        float available=width-reserve-(menu ? 42 : badge+8);
        if (badge>0 && interfaceFont.GetStringSize(label,fontSize:11).X>available)
        {
            available+=badge;
            badge=0;
        }
        float measured=interfaceFont.GetStringSize(label,fontSize:font).X;
        bool icon=menu || badge==0 && measured+28<=available;
        if (icon && !menu) available-=27;
        if (measured>available)
            font=interfaceFont.GetStringSize(label,fontSize:12).X<=available ? 12 : 11;
        return new(label,font,available,reserve,badge,icon);
    }

    private void CommandIcon(OrderButton order,Vector2 at,Color tint,bool large=false)
    {
        if (order==blade)
        {
            Line(at+new Vector2(-9,9),at+new Vector2(-3,3),tint,4);
            Line(at+new Vector2(-7,-1),at+new Vector2(1,7),tint,2);
            canvas.DrawColoredPolygon([at+new Vector2(-4,1),at+new Vector2(10,-10),at+new Vector2(-1,4)],tint);
        }
        else if (order==refillBattery)
        {
            Line(at-Vector2.Right*8,at+Vector2.Right*8,tint,3);
            Line(at-Vector2.Down*8,at+Vector2.Down*8,tint,3);
        }
        else if (order==mergeBatteries)
        {
            Arrow(at-Vector2.Right*6,1,tint);
            Arrow(at+Vector2.Right*6,-1,tint);
        }
        else if (order==rejoin) Arrow(at,-1,tint);
        else if (order==release)
        {
            canvas.DrawArc(at+new Vector2(1,-4),6,Mathf.Pi,Mathf.Tau,12,tint,2,true);
            Line(at+new Vector2(-5,-4),at-Vector2.Right*5,tint,2);
            Frame(new Rect2(at+new Vector2(-8,0),new Vector2(14,10)),tint,2);
        }
        else if (order==openWay) SupportIcon(Kind.Pioneer,at,tint);
        else if (order==aimNest || order==autoNest) OrderIcon(OrderKind.Attack,at,tint);
        else if (order.Action==Management.Defend) OrderIcon(OrderKind.Hold,at,tint);
        else if (order.Action!=null) Arrow(at,1,tint);
        else if (order.Helper is Kind role) SupportIcon(role,at,tint);
        else if (large) SquadIcon(order,at,tint);
        else OrderIcon(order.Kind,at,tint);
    }

    private void DrawCommand(Rect2 r,OrderButton order,bool menu)
    {
        bool enabled=Disabled(order)==null;
        bool active=enabled && Highlighted(order);
        var tint=!enabled ? Patina : order.Kind switch
        {
            OrderKind.Advance=>AdvanceTint, OrderKind.Patrol=>PatrolTint, OrderKind.Cover or OrderKind.Ambush=>ShelterTint,
            OrderKind.Attack or OrderKind.Assault or OrderKind.Barrage or OrderKind.Salvo or OrderKind.FireLine=>Enemy,
            _ when order==cease || order.Action==Management.Disband=>Enemy,
            _ when order.Helper!=null=>ShelterTint, _=>Brass
        };
        var mid=r.GetCenter();
        Fill(r,enabled && r.HasPoint(cursor) ? Hover : active ? Active : Slate);
        if (!menu) Frame(r,active ? Mine : Trim);
        int count=Recipients(order);
        var text=MeasureCommand(order,r.Size.X,count,menu);
        if (text.Badge>0)
        {
            var badge=new Rect2(r.Position.X+4,mid.Y-9,text.Badge,18);
            Fill(badge,Ink);
            Text(count.ToString(),badge.GetCenter().X,mid.Y+4,12,enabled ? Mine : Patina,true);
        }
        if (text.Icon) CommandIcon(order,new(r.Position.X+18,mid.Y),tint);
        Text(text.Label,r.End.X-text.KeySpace-text.Width,mid.Y+4,text.Font,enabled ? Ivory : Patina,maxWidth:text.Width);
        if (order.Key!=Key.None)
        {
            if (!menu) Fill(new(r.End.X-text.KeySpace,mid.Y-9,text.KeySpace-4,18),Ink);
            Text(Shortcut(order),r.End.X-text.KeySpace*.5f-2,mid.Y+4,12,tint,true);
        }
        if (!menu || order.Kind!=OrderKind.Capture) return;
        for (int zone=0;zone<Location.Zones.Count;zone++)
        {
            var button=ZoneButton(zone);
            Fill(button,button.HasPoint(cursor) ? Active : Ink);
            Frame(button,ZoneColor(zone));
            Text(Letter(zone),button.GetCenter().X,mid.Y+5,13,ZoneColor(zone),true);
        }
    }

    private string GunReserve(Piece[] guns)
    {
        if (view.UnlimitedAmmunition) return "Munition unbegrenzt";
        var active=guns.Where(p=>p.Assignment is FireOrder).ToArray();
        if (active.Length>0) guns=active;
        int waiting = guns.Count(g=>!view.HasAmmunition(g));
        if (waiting==guns.Length)
            return guns[0].Assignment is FireOrder first &&
                guns.All(g=>g.Assignment is FireOrder order && order.Mode==first.Mode)
                ? Activity(guns[0],view.Tick) : view.DeliveryBlocked ? "Keine Munition · Lieferweg gesperrt" :
                    $"Keine Munition · Lieferung in {view.DeliverySeconds} s";
        if (guns.All(g=>g.Assignment is FireOrder {Mode:OrderKind.Salvo}))
            return $"Feuerstoß · noch {guns.Length} Schuss · {guns.Sum(g=>g.Stats.AmmunitionCost)} Munition";
        string estimate = $"Munition für ca. {view.ReserveSeconds(active.Length>0 ? null : session.Selection)} s";
        return waiting==0 ? estimate : $"{estimate}   ·   {waiting} ohne Munition";
    }

    internal string? ArtilleryStatus { get; private set; }

    private void DrawOrders()
    {
        ArtilleryStatus=null;
        if (SquadStrip) DrawSquadStrip();
        else
        {
            Fill(OrderBar,Ink);
            Fill(new(0,BottomEdge,Size.X,1),PozieresTrenchMatch ? Bronze : Hairline);
            DrawOrderSections();
        }
        if (expanded==null || !MenuArea.HasArea()) return;
        Fill(MenuArea,Ink);
        Frame(MenuArea,SectionColor(expanded.Value));
        if (expanded==OrderMenu.Platoon) DrawStrength();
        for (int i=0;i<OpenList.Length;i++) DrawCommand(Entry(i),OpenList[i],true);
    }

    private void DrawBarrageStop()
    {
        var stop=BarrageStop;
        Fill(stop,stop.HasPoint(cursor) ? new("91352b") : new("662d28"));
        Frame(stop,Enemy);
        var center=stop.GetCenter();
        Text("Alle Geschütze",center.X,center.Y-2,11,Ivory,true);
        Text($"Feuer aus · {BarrageCount}",center.X,center.Y+11,11,Ivory,true);
    }

    private void StopFire(bool selectedOnly)
    {
        Choose(null);
        var result=session.StopBarrage(selectedOnly);
        playtest?.Record(view.Tick,"StopBarrage",view.Own.Where(p=>p.Assignment is FireOrder &&
            (!selectedOnly || session.Selection.Contains(p.Id))).Select(p=>p.Id),result);
        var after=session.View;
        ConfirmOrder(after);
        view=after;
        Notify(result);
    }

    private void Issue(OrderButton order, int? zone = null,bool append=false)
    {
        if (Disabled(order)!=null) return;
        if (order==mergeBatteries || order==refillBattery) { ManageBatteries(order==mergeBatteries); return; }
        pendingMerge=null;
        if (order==cease) { StopFire(true); return; }
        if (order==release) { ReleaseSelection(); return; }
        if (order==rejoin)
        {
            Choose(null);
            Notify(session.Submit(new(PlayerAction.Rejoin,Units:[..session.Selection])) ??
                (session.Planning ? "Rückkehr geplant" : "Zurück zum Zug"));
            view=session.View;
            return;
        }
        if (order==blade) { ToggleBayonet(); return; }
        Choose(null);
        if (order==aimNest || order==autoNest || order==openWay)
        {
            special=order==openWay ? PlayerAction.OpenPassage : PlayerAction.AimNest;
            if (order==autoNest) SpecialOrder(null);
            return;
        }
        var list=order.Scope;
        if (list==UnitScope.Artillery)
        {
            var guns=SelectedGuns();
            if (guns.Length>0 && guns.All(p=>p.Packed))
            {
                Notify(guns.Any(p=>p.Target!=null) ? "Gebirgskanone im Transport   ·   S zum Anhalten und Aufbauen" :
                    "Gebirgskanone wird aufgebaut   ·   Aufbau abwarten");
                return;
            }
            if (order.Kind==OrderKind.Attack && !session.Match.HasArtilleryTarget(view,guns))
            {
                order=bombard;
                fieldOnlyFire=true;
            }
        }
        if (order.Helper is Kind helper)
        {
            assisting=helper;
            return;
        }
        if (order.Action is Management action)
        {
            Manage(action);
            return;
        }
        if (order.Kind is OrderKind.Advance or OrderKind.Patrol or OrderKind.Barrage or OrderKind.Salvo or OrderKind.FireLine
            or OrderKind.Assault or OrderKind.Ambush)
        {
            if (!CanPlot(order.Kind.Value,list))
                Notify(list==UnitScope.Artillery ? "Einsatzbereite Artillerie wählen" :
                    order.Kind==OrderKind.Ambush ? "Infanterie wählen" :
                    order.Kind==OrderKind.Assault ? "Infanterie oder Flammenwerfer wählen" :
                    "Einsatzbereite Trupps wählen");
            else
            {
                plotting = order.Kind;
                session.Attempt?.PreviewStarted();
                plotList = list;
            }
        }
        else if (order.Kind is OrderKind kind)
        {
            Notify(IssueOrder(Participants(list),kind,zone,append:append || session.Planning && appendDraft));
            view = session.View;
        }
        else if (session.Selection.Count == 0)
            Notify("Zuerst eine Einheit wählen");
        else
            CenterSelection();
    }
    private bool CommandKey(InputEventKey key)
    {
        if (key.Keycode==Key.T && key.ShiftPressed)
        {
            Choose(null);
            var result=session.RetreatAll();
            playtest?.Record(view.Tick,"RetreatAll",view.Own.Where(p=>p.Kind.GroundTroop() && p.Ready(view.Tick))
                .Select(p=>p.Id),result);
            var after=session.View;
            ConfirmOrder(after);
            view=after;
            Notify(result);
            return true;
        }
        if (key.Keycode==Key.F3 && CanSwitch)
        {
            SwitchSide();
            return true;
        }
        if (key.Keycode==Key.X)
        {
            if (Location.IsWinter) Notify("Dieser Befehl ist am Uschok-Pass nicht verfügbar.");
            else ToggleBayonet();
            return true;
        }
        if (key.Keycode==assault.Key)
        {
            if (!Battle.HasEnemyTrenches(Location,Player))
            {
                Notify("Grabenangriff nicht verfügbar · Keine gegnerischen Gräben");
                return true;
            }
            Choose(null);
            var ids=key.ShiftPressed ? view.Own.Where(p=>p.PlatoonNumber!=null).Select(p=>p.Id).ToArray()
                : Participants(UnitScope.Ground);
            Notify(ids.Length>0 ? IssueOrder(ids,OrderKind.Assault) :
                key.ShiftPressed ? "Keine geführten Züge" : "Infanterie, Flammenwerfer oder Zug wählen");
            view=session.View;
            return true;
        }
        if (directKeys.Contains(key.Keycode))
        {
            if (Commands.All.FirstOrDefault(o=>o.Key==key.Keycode) is OrderButton ground)
                Issue(ground);
            else Notify("Einen Bodentrupp wählen");
            return true;
        }
        if (key.Keycode==bombard.Key && key.ShiftPressed)
        {
            Issue(bombard);
            fieldOnlyFire=true;
            return true;
        }
        if (key.Keycode==fireLine.Key)
        {
            Issue(fireLine);
            return true;
        }
        foreach (var order in Orders)
            if (order.Key == key.Keycode && (order.Kind!=OrderKind.Ambush || key.ShiftPressed))
            {
                var button=Commands.All.FirstOrDefault(o=>o.Kind==order.Kind && o.Key==order.Key);
                Issue(button ?? order);
                return true;
            }
        return false;
    }

    private (OrderButton? Order,int? Zone) PointedOrder()
    {
        if (MenuArea.HasPoint(cursor))
        {
            for (int i=0;i<OpenList.Length;i++)
                if (Entry(i).HasPoint(cursor))
                {
                    if (OpenList[i].Kind==OrderKind.Capture)
                        for (int j=0;j<Location.Zones.Count;j++)
                            if (ZoneButton(j).HasPoint(cursor)) return (OpenList[i],j);
                    return (OpenList[i],null);
                }
        }
        if (OnOrderBar(cursor))
            foreach (var (rect,order) in BarOrders())
                if (rect.HasPoint(cursor)) return (order,null);
        return (null,null);
    }

    private bool OrderClick(bool right)
    {
        if (!right && BarrageStop.HasPoint(cursor) && BarrageCount>0)
        {
            StopFire(false);
            return true;
        }
        if (!right && TrainingPost==null)
        {
            foreach (var list in OrderMenus)
                if (ListButton(list).HasPoint(cursor) && ShowList(list))
                {
                    bool open=expanded!=list;
                    Choose(null);
                    if (open) expanded=list;
                    return true;
                }
            var (order,zone)=PointedOrder();
            if (order!=null)
            {
                Issue(order,zone);
                return true;
            }
        }
        // A click on the menu only closes it. A right click on exposed
        // terrain begins the order gesture without swallowing its press.
        bool consumed=OnOrderBar(cursor) || MenuArea.HasPoint(cursor) || !right && expanded!=null && OnMap(cursor);
        expanded=null;
        return consumed;
    }

    private string OrderHint(OrderButton order,bool platoon)
    {
        if ((!Location.IsWinter && !Location.IsNimy) || order.Scope==UnitScope.Artillery) return order.Hint;
        return order switch
        {
            { Action:Management.Disband } when Location.IsNimy => "Alle Trupps dieses Zugs freigeben.",
            { Key:Key.X } when Location.IsNimy => "Automatisch im Hinterhalt. Mit Bajonett verfehlen 10 % der Gewehrschüsse.",
            { Helper:Kind.Pioneer } when Location.IsNimy => "Beschädigtes eigenes MG-Nest wählen. Auch direkt per Rechtsklick.",
            { Kind:OrderKind.Retreat } when ColumnButtons && Location.IsNimy =>
                "Markierte R ziehen nach Mons. Die übrigen Trupps ziehen sich zum HQ zurück.",
            { Kind:OrderKind.Capture } when Location.IsNimy => "A, B, C oder D wählen. Sechs Sekunden ohne Gegner sichern das Ziel.",
            _ when platoon => order.Hint,
            { Kind:OrderKind.Hold } => "Hier verteidigen. J gibt die Stellung frei.",
            { Kind:OrderKind.Cover } => "Freie Deckung aufsuchen. Danach gilt wieder die gewählte F2-Stufe.",
            { Kind:OrderKind.Retreat } => "Zurückziehen. Umschalt + T ruft alle Fußtrupps zurück.",
            { Kind:OrderKind.Stop } when Commands.Formations==0 => "Anhalten bis zur Freigabe mit J oder zum nächsten Befehl.",
            _ => order.Hint
        };
    }

    private string? PanelHint()
    {
        if (session.Planning && PlanBar.HasPoint(cursor))
        {
            if (PlanButtonAt(0).HasPoint(cursor)) return "Neue Befehle nach dem laufenden Auftrag ausführen   ·   Umschalt + Rechtsklick";
            if (PlanButtonAt(1).HasPoint(cursor)) return "Letzten geplanten Befehl zurücknehmen";
            if (PlanButtonAt(2).HasPoint(cursor)) return "Plan verwerfen und weiterspielen";
            return "Plan ausführen und weiterspielen   ·   Leertaste";
        }
        if (LocationPlate.HasPoint(cursor)) return LocationHint;
        if (CanSwitch && SideButton.HasPoint(cursor))
            return session.Planning ? SideLocked : "F3   Seite wechseln   ·   H zum eigenen HQ";
        if (AutonomyButton.HasPoint(cursor))
            return "F2   Autonomie für die Auswahl oder als Vorgabe ändern   ·   J   Fortsetzen oder freigeben";
        if (Location.IsNimy && !folded)
            for (int i=0;i<NimyGroups.Length;i++)
                if (RosterButton(i).HasPoint(cursor) && view.Own.Any(p=>p.Kind==NimyGroups[i]))
                    return $"{Location.Info(NimyGroups[i]).Name}   ·   Alle wählen   ·   Umschalt ändert die Auswahl";
        if (Location.IsNimy && SupplyPlate.HasPoint(cursor))
            return "F8   Übergänge prüfen · Pionier wählen · Öffnen, sperren, sprengen oder reparieren";
        if (Location.IsJournal && SupplyPlate.HasPoint(cursor))
            return "Einsatzstärke   ·   Trupps im Feld von allen für diesen Einsatz vorgesehenen Einheiten";
        if (Location.IsWinter && !LinkDrill && SupplyPlate.HasPoint(cursor))
        {
            if (AmmunitionArea.HasPoint(cursor))
                return view.Own.Any(p=>p.Kind.Artillery()) ? AmmunitionHint : Location.Unit(Player)+"   ·   1915";
            return view.Whiteout ? "Schneetreiben   ·   Sicht bis zwei Felder   ·   Langsamere Erholung im Freien" :
                WinterConditions+"   ·   In Wärmestuben erholen sich erschöpfte Trupps schneller.";
        }
        if (AmmunitionArea.HasPoint(cursor))
            return AmmunitionHint;
        if (SupplyPlate.HasPoint(cursor) && view.VerdunStatus is { } status)
            return Practice ? "Nachschub   ·   Freie Übung ohne Ersatzwellen" :
                $"Nachschub   ·   Reserve {status.Reserves}   ·   Verluste {status.Losses}   ·   Tab für die Lagekarte";
        if (SupplyPlate.HasPoint(cursor))
            return view.UnlimitedSupply ? "Nachschub unbegrenzt" :
                $"Nachschub   ·   {view.Supply} verfügbar   ·   +{view.Income} pro Sekunde";
        if (ZoneAt(cursor) is int index)
            return $"{Letter(index)}   ·   {ZoneStatus(index)}   ·   Klick zum Zentrieren   ·   Rechtsklick zum Einnehmen";
        if (BarrageStop.HasPoint(cursor) && BarrageCount>0)
            return "Alle eigenen Feueraufträge beenden. Bereits abgefeuerte Geschosse schlagen noch ein.";
        var (order,zone)=PointedOrder();
        if (zone is int z) return $"{Letter(z)}   ·   {ZoneStatus(z)}   ·   Ziel einnehmen";
        if (order!=null)
        {
            if (Disabled(order) is string reason) return reason;
            if (order.Action==Management.Tactic && FocusedPlatoon() is { } platoon)
            {
                if (platoon.Order?.Task==Mission.Retreat)
                    return platoon.Tactic switch
                    {
                        MarchTactic.Closed => "Der Zug bleibt zusammen. Bei Beschuss sichert eine kleine Nachhut.",
                        MarchTactic.Flexible => "Bei Beschuss wählt der Zug eine Nachhut oder wechselt die Sicherung ab.",
                        MarchTactic.Objective => "Ein Trupp sichert kurz. Der schnelle Rückzug hat Vorrang.",
                        _ => "Unter Beschuss wechseln sich zwei Gruppen mit der Sicherung ab."
                    };
                if (platoon.Decision?.Choice.Action==MarchAction.Regroup)
                    return "Der Zug wartet kurz auf die Sicherung, bevor er den bedrohten Weg weitergeht.";
                if (platoon.Bound is { CheckingRoute:true } checking)
                    return $"Sprung {checking.Number} beendet. Bleibt der Weg eine Sekunde frei, marschiert der Zug gemeinsam weiter.";
                if (platoon.Decision is { Choice:var chosen, Alternative:MarchOption other })
                {
                    string costs=$"Aufwand   ·   {chosen.Label} {chosen.Cost}   ·   {other.Label} {other.Cost}";
                    return platoon.Bound is { } leap ? $"Sprung {leap.Number}   ·   {costs}" : costs+"   ·   Klick wechselt Taktik";
                }
                if (platoon.Bound is { } bound)
                    return $"Sprung {bound.Number}   ·   {bound.MovingName} rückt vor, {bound.CoverName} sichert bis zur Ankunft. Klick wechselt Taktik.";
                return platoon.Tactic switch
                {
                    MarchTactic.Closed => "Der Zug bleibt zusammen. Klick wechselt zu Flexibel.",
                    MarchTactic.Flexible => "Zug wählt Umgehen, Binden oder Sprünge. Klick wechselt zu Auftragsorientiert.",
                    MarchTactic.Objective => "Der Zug gewichtet das Tempo stärker. Klick wechselt zu Überschlagend.",
                    _ => "Ab vier freien Kampftrupps sichern zwei Gruppen abwechselnd. Klick wechselt zu Geschlossen."
                };
            }
            var formation=CommandedPlatoon(order);
            string hint=OrderHint(order,formation!=null);
            if (formation is { } target)
            {
                int others=AdditionalUnits(order);
                string extra=others==0 ? "" : order.Kind==OrderKind.Retreat ? $" + {others} im Rückflug" : $" + {others} weitere";
                return $"{target.Group.Number}. Zug · {target.Following} von {target.Total}{extra}   ·   {hint}";
            }
            string scope=order switch
            {
                { Helper:Kind.Medic }=>"Sanitäter", { Helper:Kind.Pioneer }=>"Pioniere",
                { Key:Key.X } or { Kind:OrderKind.Ambush }=>"Infanterie",
                { Scope:UnitScope.Ground }=>"Bodentrupps", { Scope:UnitScope.Artillery }=>"Geschütze",
                { Scope:UnitScope.Other }=>"MG / Flugzeuge", _=>"Auswahl"
            };
            if (order.Action!=null || order.Key==Key.C) return hint;
            return $"{scope} ({Recipients(order)})   ·   {hint}";
        }
        foreach (var list in OrderMenus)
            if (ListButton(list).HasPoint(cursor) && ShowList(list))
                return list switch
                {
                    OrderMenu.General => "Weitere allgemeine Befehle für die Auswahl",
                    OrderMenu.Skills => "Weitere Spezialfähigkeiten der ausgewählten Trupps",
                    _ => "Zug führen, Taktik wechseln und Mitglieder verwalten"
                };
        if (FoldButton.HasPoint(cursor))
            return folded ? "Seitenleiste einblenden" : "Seitenleiste ausblenden";
        if (!InSidebar(cursor))
            return null;
        if (CanConsolidate && ConsolidateButton.HasPoint(cursor))
            return "Alle eigenen Züge automatisch zusammenlegen · kleinste zuerst · Auftrag des Zielzugs bleibt · 0 Nachschub";
        if (AllButton.HasPoint(cursor))
            return "Alle einsatzbereiten mobilen Einheiten auswählen";
        int row=RowAtCursor();
        if (row<0) return null;
        if (row>=FirstBattery && row<FirstBuilding)
        {
            var b=BatteryRows[row-FirstBattery];
            string pending=b.Pending>0 ? $" · {b.Pending} in Auftrag" : "";
            return $"{b.Number}. {Battery.Name(b.Kind)} · {b.Strength}{pending} · {b.Task} · {b.Key} auswählen · Doppelklick zentriert";
        }
        if (row<FirstBattery)
        {
            var group=view.Platoons[row];
            if (ReinforceButton(SidebarRow(row-firstRow)).HasPoint(cursor) && CanReinforce(group))
            {
                var missing=view.Missing(group).ToArray();
                return $"Zug {group.Number} auffüllen · {ReplacementUnits(missing)} · {ReplacementCost(missing)} · {group.Order?.Label ?? "Sammeln"}";
            }
            if (group.Leader!=null && CanEnlist)
                return "Umschalt + Rechtsklick   ·   Gewählte Trupps diesem Zug unterstellen";
            return PlatoonDetail(group);
        }
        var entry=BuildingRows[row-FirstBuilding];
        if (entry.Site is not Piece site)
            return $"{entry.Kind.Info().Name} bauen   ·   Klick zum Platzieren auf der Karte";
        string action=site.Ready(view.Tick) ? entry.Action : "Baustelle auswählen";
        return $"{site.Name}   ·   {site.Health}/{site.Stats.Health}   ·   {action}   ·   Doppelklick zentriert";
    }
}
