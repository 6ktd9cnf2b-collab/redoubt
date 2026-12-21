using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    private static readonly OrderButton aimNest=new(null,"Ausrichten",Key.None,
        "Richtung auf dem Boden wählen. Das MG hält diesen Sektor bis zur Freigabe.");
    private static readonly OrderButton autoNest=new(null,"Automatisch",Key.None,
        "Bei freiem Sektor selbstständig zum nächsten sichtbaren Gegner schwenken.");
    private static readonly OrderButton openWay=new(null,"Durchgang öffnen",Key.None,
        "Der nächste erreichbare Pionier öffnet einen markierten Abschnitt. Halt bricht ab.");
    private PlayerAction? special;
    private Cell? newNest;
    private Piece? SelectedNest => Commands.Units.FirstOrDefault(p=>p.Mount!=null);
    private BattleView? passageView;
    private readonly HashSet<int> passageSelection=[];
    private readonly Dictionary<Cell,PassageWork> jobs=[];

    private Dictionary<Cell,PassageWork> JobPreview()
    {
        if (ReferenceEquals(passageView,view) && passageSelection.SetEquals(session.Selection)) return jobs;
        passageSelection.Clear();
        passageSelection.UnionWith(session.Selection);
        passageView=view;
        jobs.Clear();
        foreach (var cell in PassageWork.Known(view))
            if (Battle.PreviewPassage(view,session.Selection,cell) is { } plan) jobs[cell]=plan;
        return jobs;
    }

    private bool AimRequired(Cell at) => Commands.Units is [{ Mount:not null } nest] &&
        nest.Stats.Reaches(nest.Cell,at) && !nest.InSector(at) &&
        (view.StandingHouse(at) && !view.FriendlyHouse(at) ||
            view.Contacts.Any(p=>p.Occupies(at) && !p.Kind.Airborne() && view.SeesAnyTile(p)));

    private string SpecialHint()
    {
        if (special==PlayerAction.AimNest)
            return "Ausrichten · Richtung anklicken · 90° · Esc verwirft die Vorschau";
        if (!JobPreview().TryGetValue(PlotHover,out var work))
            return "Durchgang öffnen · Markierten Abschnitt wählen · Esc bricht ab";
        string gain=work.Saving==int.MaxValue ? "neuer Weg" : $"Querung −{work.Saving*.25:0.##} s";
        return $"Arbeit von {work.Workplace} · Anmarsch {work.Approach*.25:0.##} s · Arbeit {work.Duration/4} s · {gain}";
    }

    private void SpecialOrder(Cell? point)
    {
        string? error;
        if (special==PlayerAction.OpenPassage)
        {
            if (point is not Cell at || !JobPreview().ContainsKey(at))
            {
                Notify("Einen erreichbaren Abschnitt wählen");
                return;
            }
            error=session.Submit(new(PlayerAction.OpenPassage,Units:[..session.Selection],Point:at));
        }
        else if (newNest is Cell site)
            error=session.Submit(new(PlayerAction.Build,(int)Kind.Nest,Point:site,End:point));
        else if (SelectedNest is { } nest)
            error=session.Submit(new(PlayerAction.AimNest,Units:[nest.Id],Point:point));
        else error="Ein MG-Nest wählen";
        if (error!=null) { Notify(error); return; }
        string result=special==PlayerAction.OpenPassage ? "Durchgang beauftragt" :
            point==null ? "MG · Automatisch" : "MG · Richtung halten";
        CancelPlot();
        view=session.View;
        routes.Clear();
        Notify(result);
    }

    private void DrawSector(Cell at,Cell direction,Color color)
    {
        if (direction==default) return;
        var centre=Screen(at);
        float angle=Mathf.Atan2(direction.Y,direction.X);
        var points=new Vector2[27];
        points[0]=points[^1]=centre;
        for (int i=0;i<=24;i++)
        {
            var ray=Vector2.FromAngle(angle+(i-12)*Mathf.Pi/48)*Kind.Nest.Info().Range;
            points[i+1]=camera.UnprojectPosition(new(at.X+ray.X,view.Ground(at),at.Y+ray.Y));
        }
        canvas.DrawColoredPolygon(points[..^1],new(color,.09f));
        canvas.DrawPolyline(points,color,1.8f,true);
        Line(centre,points[13],color,1.6f);
    }

    private void DrawVariants()
    {
        if (view.Options==default) return;
        if (special==PlayerAction.AimNest && (newNest ?? SelectedNest?.Cell) is Cell site && view.Board.Contains(PlotHover))
            DrawSector(site,GunMount.Direction(site,PlotHover),Brass);
        foreach (var unit in Commands.Units)
        {
            if (unit.Mount is { } mount)
            {
                DrawSector(unit.Cell,mount.Facing,Mine);
                if (mount.TurningTo is Cell direction)
                {
                    DrawSector(unit.Cell,direction,Brass);
                    Progress(unit.Cell,mount.ReadyAt-view.Tick,GunMount.Duration);
                }
            }
            if (unit.Assignment is PassageWork work) Tile(work.Site,Brass,true);
        }
        if (special==PlayerAction.OpenPassage)
            foreach (var (cell,job) in JobPreview())
            {
                Tile(cell,Brass,true);
                if (cell==PlotHover) Tile(job.Workplace,Mine,true);
            }
        if (view.Options.Passages)
            foreach (var troop in view.Own)
                if (troop.Assignment is PassageWork { Started:int start } work)
                    Progress(work.Site,start+work.Duration-view.Tick,work.Duration);
        foreach (var post in view.Facilities)
        {
            if (!view.StandingHouse(post.Cell)) continue;
            var at=Screen(post.Cell)-new Vector2(0,Mathf.Clamp(Pixels*.72f,16,75));
            if (!OnMap(at)) continue;
            var tint=!post.Active ? Brass : post.Side==Player ? Mine : Enemy;
            Fill(new(at.X-13,at.Y-10,26,20),Ink);
            Frame(new(at.X-13,at.Y-10,26,20),tint);
            Text(post.Function switch { Facility.Lookout=>"SP",Facility.Depot=>"M",_=>"+" },at.X,at.Y+5,14,tint,true);
            if (post.Side==Player && !post.Active) Progress(post.Cell,HousePost.Duration-post.Progress,HousePost.Duration);
        }

        void Progress(Cell cell,int left,int duration)
        {
            var at=Screen(cell)+new Vector2(-24,17);
            if (!OnMap(at)) return;
            Fill(new(at.X,at.Y,48,7),Ink);
            Fill(new(at.X+1,at.Y+1,46*(1-left/(float)duration),5),Brass);
        }
    }

    private string? VariantInfo()
    {
        if (view.Options==default) return null;
        if (SelectedNest?.Mount is { } mount)
            return (mount.Fixed ? "Richtung halten" : "Automatisch")+" · 90° · 4 Felder"+
                (mount.TurningTo!=null ? $" · Schwenkt noch {(mount.ReadyAt-view.Tick)*.25:0.##} s" : "");
        if (view.Options.Facilities)
        {
            var here=HouseAtCursor() ?? SelectedOccupant?.Cell ?? hover;
            foreach (var post in view.Facilities)
            {
                if (here!=post.Cell || !view.StandingHouse(here)) continue;
                var occupant=view.Occupant(here);
                string status=post.Active ? post.Side==Player ? "Eigener Bonus aktiv" : "Gegnerischer Bonus aktiv" :
                    occupant?.Assignment is AmbushOrder ? "Hinterhalt · kein Bonus" :
                    post.Side==Player ? $"Einnahme {post.Progress*.25:0.##} / 5 s" : "Bewaffneter Trupp · 5 s im Haus";
                return $"{post.Name} · {status} · {post.Effect}";
            }
        }
        return null;
    }
}
