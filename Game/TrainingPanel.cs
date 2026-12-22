using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private static readonly Kind[] Recruits = [Kind.Infantry,Kind.Sniper,Kind.Flame,Kind.Pioneer,Kind.Medic];
    private static readonly Kind[] IndividualRecruits = Recruits.Where(k=>!k.PlatoonOnly()).ToArray();
    private static readonly Kind[] Guns = [Kind.Light,Kind.Field,Kind.Heavy];
    private static readonly Kind[] Aircraft = [Kind.Biplane];
    private static Kind[] Products(Kind building) => building switch
    {
        Kind.Factory => Guns, Kind.Airfield => Aircraft, _ => IndividualRecruits
    };
    private static readonly int[] Quantities = [1,5,10];
    private static readonly Kind[] PlatoonRecruits = Recruits;
    private int firstBatch;
    private Piece? TrainingAnchor()
    {
        if (Location.IsWinter || Location.IsVerdun || Location.IsJournal || blueprint!=null || Targeting || session.Selection.Count==0) return null;
        var group=Battle.SelectedPlatoon(view,session.Selection);
        return group==null ? null : view.Own.Single(p=>p.Id==group.Leader);
    }

    private static int BatchSize(int button, int places) =>
        button>0 && Quantities[button-1]>=places ? 0 :
        button==Quantities.Length-1 ? places : Math.Min(places,Quantities[button]);

    private void TrainFor(Piece guide, Kind kind, int count)
    {
        var error = session.Submit(PlayerCommand.Recruit(guide.PlatoonNumber!.Value,kind,count));
        RecordInput(view.Tick,$"TrainForPlatoon {count} {kind}",[guide.Id],error ?? "OK",training:true);
        view = session.View;
        var group = view.Own.Single(p=>p.Id==guide.Id).PlatoonNumber;
        Notify(error ?? (duel!=null ? $"{count} × {kind.Info().Name} vorgemerkt" :
            $"{group}. Zug   ·   {count} × {kind.Info().Name} bestellt"));
    }

    private bool ReinforcementClick(bool right)
    {
        if (right || cursor.Y<CardDeckTop || TrainingAnchor() is not Piece guide) return false;
        if (cursor.Y<ReinforcementCard(0).Position.Y || MiniMap.HasPoint(cursor))
            return false;
        for (int i=0;i<PlatoonRecruits.Length;i++)
        for (int q=0;q<Quantities.Length;q++)
            if (ReinforcementButton(i,q).HasPoint(cursor))
            {
                var kind = PlatoonRecruits[i];
                int count = BatchSize(q,view.PlacesFor(FocusedPlatoon(),kind));
                if (count>0) TrainFor(guide,kind,count);
                return true;
            }
        return true;
    }

    private Piece? TrainingPost => SelectedBuilding is { Kind:not Kind.HQ } post ? post : null;

    // Both panels use the current item, even for a batch of several units.
    // Simulation ticks already refresh the HUD. No animation clock is needed.
    internal readonly record struct Production(Kind Product, int? TicksLeft)
    {
        internal float Fraction => TicksLeft is int left ?
            Math.Clamp(1f-left/(float)Product.Info().BuildTicks,0,1) : 0;
        internal string? Delay => TicksLeft switch
        {
            null => "Wartet auf Nachschub", <=0 => "Ausgang blockiert", _ => null
        };
        internal int Seconds => (Math.Max(0,TicksLeft ?? 0)+Battle.TicksPerSecond-1)/Battle.TicksPerSecond;
    }

    internal Production? Progress(Piece site)
    {
        if (!site.Ready(view.Tick)) return new(site.Kind,site.ReadyAt-view.Tick);
        return view.Training.TryGetValue(site.Id,out var line) ? new(line.Current,line.ReadyAt-view.Tick) : null;
    }

    private void ProgressBar(Vector2 start,float width,Production job)
    {
        Fill(new(start,new(width,3)),Trim);
        float filled=width*job.Fraction;
        if (filled>0) Fill(new(start,new(filled,3)),job.Delay==null ? Mine : Enemy);
    }

    private Rect2 CloseSchool => BarButton(Size.X-108,96);
    internal int BatchSlots => Math.Max(1,(int)((Size.X-634)/100));
    private Rect2 QueueArrow(bool forward) => BarButton(forward ? 494+BatchSlots*100 : 460,29);
    internal Rect2 BatchRect(int i) => BarButton(494+i*100,95);
    private int ReinforcementCardCount => PlatoonRecruits.Length;
    private Rect2 ReinforcementCard(int i)
    {
        float margin=SquadStrip ? 15 : 0;
        float step=(Size.X-Rail-4-2*margin)/ReinforcementCardCount;
        float y=CardDeckTop+(SquadStrip ? 27 : 28);
        return new(Rail+margin+i*step,y,step-5,Size.Y-(SquadStrip ? 10 : 5)-y);
    }

    private Rect2 ReinforcementButton(int i,int q)
    {
        var card=ReinforcementCard(i);
        float w=(card.Size.X-64)/3;
        return new(card.Position.X+62+q*w,card.End.Y-(SquadStrip ? 17 : 21),w-4,SquadStrip ? 16 : 18);
    }

    private void BuildCard(Kind kind)
    {
        if (Location.IsVerdun)
        {
            Notify("Verstärkungen kommen über die Forts.");
            return;
        }
        if (Location.IsJournal)
        {
            Notify("Die Einsatzgruppe ist im Zugbuch festgelegt.");
            return;
        }
        if (Location.IsWinter)
        {
            Notify("Am Uschok-Pass sind Trupps und Gebäude fest vorgegeben.");
            return;
        }
        if (!kind.Mobile())
        {
            if (SelectedBuilding!=null)
                ClearSelection();
            Choose(kind);
            return;
        }
        if (kind.Trained() && TrainingAnchor() is Piece guide)
        {
            TrainFor(guide,kind,1);
            return;
        }
        if (kind.PlatoonOnly())
            Notify(Battle.NeedsPlatoon);
        else if (TrainingPost is Piece post && Products(post.Kind).Contains(kind))
            Recruit(post,kind,1);
        else
            Notify(kind.Artillery() ? "Zuerst eine eigene Waffenfabrik auswählen" :
                kind==Kind.Biplane ? "Zuerst einen eigenen Flugplatz auswählen" : "Zuerst eine eigene Kaserne auswählen");
    }

    private void Recruit(Piece post,Kind kind,int count)
    {
        if (post.Kind==Kind.Airfield)
        {
            if (view.Aircraft(post.Cell) is Piece plane)
            {
                if (!plane.Ready(view.Tick)) return;
                session.Select([plane.Id],false);
                messageTime = 0;
            }
            else
                PlaceBuilding(Kind.Biplane,post.Cell,false);
            return;
        }
        string? error = session.Submit(new(PlayerAction.Train,(int)kind,count,[post.Id]));
        RecordInput(view.Tick,$"Train {count} {kind}",[post.Id],error ?? "OK",training:true);
        view = session.View;
        if (error != null)
            Notify(error);
        else
        {
            if (duel==null)
            {
                var batches=view.Training[post.Id].Batches;
                int index=batches.Length-1;
                if (kind is Kind.Pioneer or Kind.Medic)
                    while (index>0 && (batches[index].Kind!=kind || batches[index].PlatoonNumber!=null)) index--;
                firstBatch=Math.Max(0,index+1-BatchSlots);
            }
            messageTime = 0;
        }
    }

    private bool TrainingClick(bool right)
    {
        if (TrainingPost is not Piece post || cursor.Y<BottomEdge || MiniMap.HasPoint(cursor) ||
            BarrageStop.HasPoint(cursor) && BarrageCount>0)
            return false;
        if (CloseSchool.HasPoint(cursor))
            ClearSelection();
        else if (!right && QueueArrow(false).HasPoint(cursor))
            firstBatch = Math.Max(0,firstBatch-1);
        else if (!right && QueueArrow(true).HasPoint(cursor))
            firstBatch++;
        else
        {
            for (int i=0;i<BatchSlots;i++)
                if (BatchRect(i).HasPoint(cursor))
                {
                    bool entire = !right && cursor.X>BatchRect(i).End.X-24;
                    if (!right && !entire && view.Training.TryGetValue(post.Id,out var orders) &&
                        firstBatch+i<orders.Batches.Length && orders.Batches[firstBatch+i].CanPlan)
                    {
                        OpenPlanner(post,firstBatch+i);
                        return true;
                    }
                    if ((right || entire) && session.Submit(new(PlayerAction.Cancel,firstBatch+i,entire ? 1 : 0,[post.Id]))==null)
                    {
                        RecordInput(view.Tick,$"CancelTraining {firstBatch+i} {entire}",[post.Id],"OK",training:true);
                        view = session.View;
                    }
                    return true;
                }
        }
        return true;
    }

    private void DrawTraining(Piece post)
    {
        var line = view.Training.GetValueOrDefault(post.Id);
        float y = BottomEdge;
        Fill(new(0,y,Size.X,Bar+Deck),Ink);
        Fill(new(0,y,Size.X,2),Brass);
        Fill(new(0,y+Bar,Size.X,2),Trim);
        bool showStop = BarrageCount>0;
        if (showStop)
            DrawBarrageStop();
        else
            Picture(post.Kind,new(24,y+Bar/2),32);
        float label = showStop ? 119 : 49;
        string name = showStop && post.Kind==Kind.Factory ? "FABRIK" : post.Name.ToUpperInvariant();
        Text(name,label,y+15,showStop ? 11 : 13,Ivory,maxWidth:199-label);
        Text($"{post.Health} / {post.Stats.Health}",label,y+29,11,Mine);
        Line(new(201,y+5),new(201,y+Bar-5),Trim);
        bool school = post.Kind==Kind.Barracks;
        var plane = post.Kind==Kind.Airfield ? view.Aircraft(post.Cell) : null;
        string title = school ? "Bereit zur Ausbildung" : post.Kind==Kind.Factory ? "Bereit zur Produktion" :
            plane==null ? "Hangar frei" : plane.Ready(view.Tick) ? plane.Flight!.Label : "Im Bau";
        Text(line==null ? title : $"WARTESCHLANGE    {line.Count}",217,y+14,11,Brass);
        if (Progress(post) is Production current)
        {
            string state = current.Delay ?? $"{(line?.Batches[0].Stats ?? current.Product.Info()).Name}    ·    {current.Seconds} s";
            Text(state,217,y+27,12,current.Delay==null ? Ivory : Enemy);
            ProgressBar(new(217,y+Bar-5),221,current);
        }
        else
            Text(school ? "Trupp und Anzahl wählen" : post.Kind==Kind.Factory ?
                "Batterietyp und Anzahl wählen" : plane==null ? "Ein Platz verfügbar" : "Ein Platz belegt",217,y+28,12,Muted);
        string hint = school ? "Infanterie, Scharfschützen und Flammenwerfer nur im Zug ausbilden." :
            post.Kind==Kind.Factory ? "Batterien sammeln sich hinter dem Graben   ·   Rechtsklick verlegt die ganze Batterie" :
            "Jeder Flugplatz hat einen festen Stellplatz. Der Doppeldecker kehrt nach dem Einsatz hierher zurück.";
        if (line != null)
        {
            firstBatch = Math.Clamp(firstBatch,0,Math.Max(0,line.Batches.Length-BatchSlots));
            if (line.Batches.Length>BatchSlots)
            {
                Arrow(QueueArrow(false).GetCenter(),-1,firstBatch>0 ? Brass : Patina);
                Arrow(QueueArrow(true).GetCenter(),1,firstBatch+BatchSlots<line.Batches.Length ? Brass : Patina);
            }
            for (int i=0; i<BatchSlots && i+firstBatch<line.Batches.Length;i++)
            {
                var job = line.Batches[i+firstBatch];
                var rect = BatchRect(i);
                bool first = i+firstBatch==0;
                bool over = rect.HasPoint(cursor);
                Fill(rect,over ? Hover : first ? Active : Slate);
                Frame(rect,first ? Mine : Trim);
                var c = rect.GetCenter();
                Picture(job.Kind,c-Vector2.Right*28,26);
                if (job.BatteryNumber>0)
                {
                    Text($"B{job.BatteryNumber%10}",c.X+5,c.Y-2,11,Mine,true);
                    Text($"×{job.Count}",c.X+5,c.Y+11,11,Ivory,true);
                }
                else if (job.PlatoonNumber is int n && view.Platoons.Any(g=>g.Number==n))
                {
                    Text($"Zug {n}",c.X+5,c.Y-2,11,Mine,true);
                    Text($"×{job.Count}",c.X+5,c.Y+11,11,Ivory,true);
                }
                else if (job.CanPlan)
                {
                    Text(job.Plan==null ? "Planen" : "Ändern",c.X+4,c.Y-2,11,Mine,true);
                    Text($"×{job.Count}",c.X+5,c.Y+11,11,Ivory,true);
                }
                else Text($"×{job.Count}",c.X+6,c.Y+4,13,Ivory,true);
                Text("×",rect.End.X-12,c.Y+5,15,over && cursor.X>rect.End.X-24 ? Enemy : Muted,true);
                if (over)
                    hint = job.CanPlan ? "Klick   ·   Zugvorlage ändern" :
                        $"{job.Count} × {Ordnance.Name(job.Kind,post.Side)}   ·   {job.Stats.Hint}";
            }
        }
        var close = CloseSchool;
        Fill(close,close.HasPoint(cursor) ? Hover : Slate);
        Frame(close,Hairline);
        Text("Zurück  Esc",close.GetCenter().X,close.GetCenter().Y+4,12,Ivory,true);
        if (line!=null)
            Text(post.Kind==Kind.Factory ? "Rechtsklick oder × storniert den Rest der Bestellung · Abrechnung je Geschütz" : CancelHint,Rail+2,DeckTop+19,13,Brass);
        if (post.Kind==Kind.Airfield)
        {
            string status=plane==null ? "0   ·   Doppeldecker bauen" : plane.Ready(view.Tick) ? "0   ·   Flugzeug auswählen" :
                $"Fertig in {Mathf.CeilToInt((plane.ReadyAt-view.Tick)/(float)Battle.TicksPerSecond)} s   ·   Ersatz erst nach Verlust";
            Text(status,Rail+2,DeckTop+19,13,Brass);
        }
        if (RecruitHint(post) is string product) hint=product;
        if ((cursor.Y<Header || InSidebar(cursor)) && PanelHint() is string panel) hint=panel;
        if (showStop && BarrageStop.HasPoint(cursor))
            hint = "Alle eigenen Feueraufträge der Artillerie beenden";
        DeckText = PlannerOpen ? "Nach der Aufstellung schließt sich erreichbare freie Infanterie aus der Nähe an." :
            messageTime>0 ? message : hint;
        Text(DeckText,Rail+2,DeckTop+56,14,Ivory,maxWidth:Size.X-Rail-14);
    }

    private const string CancelHint = "Rechtsklick −1     ·     × Auftrag löschen     ·     Nachschub bei Produktionsbeginn";

    private string? RecruitHint(Piece post)
    {
        if (BuildingMenu is not BuildMenuLayout menu || menu.Site.Id!=post.Id) return null;
        if (post.Kind==Kind.Barracks && menu.Plan.HasPoint(cursor))
            return "Zug nach Vorlage aufstellen und bei Bedarf freie Infanterie übernehmen.";
        int row=menu.RowAt(cursor);
        if (row<0) return null;
        var kind=Products(post.Kind)[row];
        var stats=Location.Info(kind);
        if (kind==Kind.Biplane && view.Aircraft(post.Cell)!=null) return stats.Hint;
        int count=menu.QuantityAt(row,cursor);
        string destination=kind.Artillery() || kind==Kind.Biplane ? stats.Hint : view.DefaultAutonomy switch
        {
            < Autonomy.Support => "Wartet bei der Kaserne.",
            _ when kind.SupportRole() => stats.Description,
            Autonomy.Independent when Location.TrenchVictory => "Wählt selbstständig einen Graben.",
            Autonomy.Independent when Practice => "Sichert selbstständig A oder B.",
            Autonomy.Independent => "Sichert Ziele und das eigene HQ.",
            _ => "Wartet mit Abstand zur Kaserne."
        };
        string title=kind.Artillery() ? $"{Battery.Name(kind)} · {Battery.Size(kind)} × {Ordnance.Name(kind,post.Side)}" : stats.Name;
        if (kind.Artillery()) stats=stats with { Cost=stats.Cost*Battery.Size(kind),Seconds=stats.Seconds*Battery.Size(kind) };
        if (count==0) return $"{title}   ·   {destination}";
        string cost=view.UnlimitedSupply ? "Kostenlos" : $"{count*stats.Cost} Nachschub";
        return $"{count} × {title}   ·   {cost}   ·   {count*stats.Seconds} s Bauzeit   ·   {destination}";
    }

    private string DrawPlatoonRecruits(Piece post,string hint)
    {
        var types=PlatoonRecruits;
        var group=FocusedPlatoon();
        bool strip=SquadStrip;
        for (int i=0; i<types.Length; i++)
        {
            var card = ReinforcementCard(i);
            var kind = types[i];
            int places = view.PlacesFor(group,kind);
            var stats = Location.Info(kind);
            var pos = card.Position;
            if (strip)
            {
                if (i>0) Line(pos,pos+Vector2.Down*card.Size.Y,Burnish);
                RoleBadge(kind,new(pos.X+31,card.GetCenter().Y),16);
                Title(stats.Name,pos.X+62,pos.Y+12,14,Ivory);
            }
            else
            {
                Fill(card,Slate);
                Frame(card,Trim);
                Picture(kind,new(pos.X+31,card.GetCenter().Y),42);
                Text(stats.Name,pos.X+62,pos.Y+12,13,Ivory);
            }
            string cost = view.UnlimitedSupply ? "Kostenlos" : $"{stats.Cost} Nachschub";
            Text($"{cost}  ·  {stats.Seconds} s",pos.X+62,pos.Y+23,11,strip ? Bronze : Muted);
            for (int j=0;j<Quantities.Length;j++)
            {
                var r = ReinforcementButton(i,j);
                int count = BatchSize(j,places);
                if (count==0)
                {
                    if (j==0 && group!=null)
                    {
                        int members = view.Members(group.Number).Count(p=>p.Kind==kind);
                        int pending = view.Pending(group.Number,kind);
                        Text($"{members} im Zug  ·  {pending} bestellt",pos.X+62,r.GetCenter().Y+4,11,Muted);
                    }
                    break;
                }
                DrawQuantity(r,count);
                if (r.HasPoint(cursor))
                    hint = $"{count} × {stats.Name}   ·   Für {post.Name} ausbilden und automatisch unterstellen.";
            }
        }
        return hint;
    }
}
