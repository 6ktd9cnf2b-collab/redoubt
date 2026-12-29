using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Main
{
    // Geometry fixtures replace only the observed frame. They never advance
    // the mission, alter the crossing orders or write campaign progress.
    internal async Task CheckNimyCanal()
    {
        if (!Location.IsNimy || view.Bridges.Count!=3 || RenderingServer.GetRenderingDevice()==null)
            throw new Exception("Für den Kanaltest fehlen Nimy, Brücken oder Metal");
        CheckWorkshop();
        CheckNimyModels(new Models());
        CheckUnitPictures();
        string? path=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--aufnahme="))?.Split('=',2)[1];
        var old=(view,camera.Size,focus,yaw,freeFocus,hud.Visible,Engine.MaxFps);
        var start=view;
        var targets=new[]{GetViewport().GetViewportRid(),fieldViewport?.GetViewportRid() ?? default}
            .Where(r=>r.IsValid).ToArray();
        async Task Draw() => await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        async Task<Color[]> Shot(string name,Cell site,float size,float bearing)
        {
            focus=new(site.X,0,site.Y);
            yaw=bearing;
            camera.Size=size;
            Aim();
            SetClimate();
            landscape.UpdateCanal(view,1);
            troops.Update(view,false,0,size);
            for (int i=0;i<5;i++) await Draw();
            using var image=GetViewport().GetTexture().GetImage();
            List<Color> samples=[];
            for (int j=0;j<image.GetHeight();j+=12)
            for (int i=0;i<image.GetWidth();i+=12)
                samples.Add(image.GetPixel(i,j));
            if (samples.Distinct().Take(32).Count()<32) throw new Exception($"Leere Kanalansicht {name}");
            if (path!=null && image.SaveWebp($"{path}/Nimy-{name}.webp",true,.95f)!=Error.Ok)
                throw new Exception($"Aufnahme fehlt für {name}");
            return samples.ToArray();
        }
        static void Compare(string name,Color[] before,Color[] after)
        {
            double change=before.Zip(after,(a,b)=>Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)).Average()/3;
            if (change<.001) throw new Exception($"Kaum sichtbarer Wechsel bei {name} ({change:P3})");
            GD.Print($"NIMY BILD · {name} · mittlere Kanaländerung {change:P2}");
        }
        async Task Time(string scene)
        {
            int count=96;
            var times=new double[count];
            double cpu=0,gpu=0;
            for (int i=-24;i<count;i++)
            {
                long t=Stopwatch.GetTimestamp();
                yaw+=.00175f;
                Aim();
                troops.Update(view,true,.016f,camera.Size);
                await Draw();
                if (i<0) continue;
                times[i]=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                cpu+=targets.Sum(RenderingServer.ViewportGetMeasuredRenderTimeCpu);
                gpu+=targets.Sum(RenderingServer.ViewportGetMeasuredRenderTimeGpu);
            }
            Array.Sort(times);
            GD.Print(FormattableString.Invariant($"NIMY-ZEIT {scene} · {GetWindow().Size}, Zoom {camera.Size:F2}, sichtbar {view.Own.Length+view.Contacts.Length}, n={count}, Median={times[47]:F2}, P95={times[91]:F2}, CPU={cpu/count:F2}, GPU={gpu/count:F2} ms"));
        }
        try
        {
            Engine.MaxFps=0;
            freeFocus=true;
            hud.Hide();
            foreach (var target in targets) RenderingServer.ViewportSetMeasureRenderTime(target,true);
            await Shot("Start",new(37,22),overview,InitialYaw);
            await Time("Übersicht");
            await Shot("Nordbahn",new(Nimy.RailX,0),12,InitialYaw);
            await Shot("Westende",new(0,Nimy.CanalY),12,.024f);
            await Shot("Chaussee",new(Nimy.RoadX,45),12,InitialYaw);
            await Shot("Pflaster",new(Nimy.RoadX,34),3,InitialYaw);
            await Shot("Ortsrand",new(55,30),4,-.54f);
            await Shot("Felder",new(19,37),26,-.12f);
            var closed=new BridgeState(false);
            var open=new BridgeState(true) { OpenFraction=1 };
            var half=new BridgeState(false) { OpenFraction=.5f };
            var broken=new BridgeState(false,true);
            var charged=open with { Charge=Side.Gold };
            foreach (var c in Location.Board.Cells().Where(c=>Location.Terrain(c) is 'g' or 'b'))
                if (Math.Abs(landscape.FloorAt(new(c.X,0,c.Y))-Location.Elevation(c))>.001f)
                    throw new Exception($"Begehbare Gleise oder Brücken bei {c} nicht bündig");
            foreach (var side in Enum.GetValues<Side>())
            {
                float angle=-.49f+(side==Side.Gold ? Mathf.Pi : 0);
                var seen=session.Match.Observe(side);
                view=seen with { Mist=0, Bridges=[open,open,open] };
                for (int i=0;i<3;i++)
                {
                    var p=new Cell(Nimy.Axis(i),Nimy.CanalY);
                    var crossing=await Shot($"{side}-{i}-offen",p,8,angle);
                    await Shot($"{side}-{i}-Detail",p,3,angle);
                    if (side==Side.Gold && i==1) await Time("Gleis");
                    var openView=view;
                    var spans=view.Bridges.ToArray();
                    spans[i]=charged;
                    view=view with { Bridges=spans };
                    await Shot($"{side}-{i}-Ladung",new(p.X+(i==0 ? 0 : 1),p.Y+2),3,angle);
                    if (i!=1)
                    {
                        view=view with { Bridges=[half,open,half] };
                        var moving=await Shot($"{side}-{i}-Bewegung",p,7,angle);
                        view=view with { Bridges=[closed,open,closed] };
                        var blocked=await Shot($"{side}-{i}-gesperrt",p,7,angle);
                        Compare($"{side} {Nimy.Name(i)} Bewegung",moving,blocked);
                    }
                    spans=openView.Bridges.ToArray();
                    spans[i]=broken;
                    view=view with { Bridges=spans };
                    var lost=await Shot($"{side}-{i}-Schaden",p,8,angle);
                    Compare($"{side} {Nimy.Name(i)} Schaden",crossing,lost);
                    view=openView;
                }
                await Shot($"{side}-Dorf",new(59,34),10,angle);
                await Shot($"{side}-Schleusenhaus",Nimy.LockHouse,3,angle);
                await Shot($"{side}-Werkstatt",new(66,15),4,angle);
                await Shot($"{side}-Lok",new(Nimy.RailX,Nimy.Height-1),7,angle);
                if (side==Side.Blue) await Time("Rangierlok");
                await Shot($"{side}-Kahn",new(22,20),4,angle);
                var houses=seen.Houses.ToDictionary();
                for (int x=65;x<69;x++) houses[new(x,15)]=(68-x)*40;
                houses[Nimy.LockHouse]=0;
                troops.Reset();
                view=view with { Houses=houses };
                await Shot($"{side}-Werkstattschaden",new(66,15),4,angle);
                await Shot($"{side}-Schleusenruine",Nimy.LockHouse,3,angle);
                troops.Reset();
            }
            // Same camera, sun phase and units. Only visibility changes.
            view=start with { Mist=1 };
            var mist=await Shot("Fruehdunst",new(60,18),10,InitialYaw);
            view=start with { Mist=0 };
            var clear=await Shot("Aufklaren",new(60,18),10,InitialYaw);
            Compare("Dunst",mist,clear);
            await Time("Drehbrücke");
            // Both complete field forces of the second mission, in two
            // ranks either side of the railway with no hidden geometry.
            Piece[] LineUp(Side team,int sign) => session.Match.Observe(team).Own.Where(p=>p.Kind!=Kind.HQ)
                .OrderByDescending(p=>p.Kind==Kind.Nest)
                .Select((p,i)=>p with { Cell=new(Nimy.RailX+((i%7) switch { 0=>-3, 1=>3, _=>i%7-4 }),
                    Nimy.CanalY+sign*(3+i/7)) }).ToArray();
            troops.Reset();
            view=view with { Own=LineUp(Side.Gold,-1),Contacts=LineUp(Side.Blue,1) };
            await Shot("Bahndamm",new(Nimy.RailX,Nimy.CanalY),9,.12f);
            foreach (var unit in view.Own.Concat(view.Contacts))
            {
                float south=troops.InspectionModel(unit.Id).GetParent<Node3D>().Basis.Z.Normalized().Z;
                if (unit.Side==Side.Blue ? south<.98f : south>-.98f)
                    throw new Exception($"Blickrichtung am Bahndamm falsch · {unit.Kind} {unit.Side} {south:F3}");
            }
            await Time("Bahndamm");
            foreach (var kind in new[]{Kind.Pioneer,Kind.Infantry,Kind.Nest})
            foreach (var side in Enum.GetValues<Side>())
                if (view.Own.Concat(view.Contacts).FirstOrDefault(p=>p.Side==side && p.Kind==kind) is {} unit)
                    await Shot($"Bahndamm-{side}-{kind}",unit.Cell,2,side==Side.Gold ? -.52f : 2.67f);
            // A pioneer at the eastern edge of the road must turn towards
            // the span and start working only once the order has begun.
            troops.Reset();
            var bank=new Cell(Nimy.RoadX+2,Nimy.CanalY-3);
            var crew=view.Own.First(p=>p.Kind==Kind.Pioneer) with { Cell=bank };
            var work=new BridgeWork(2,BridgeAction.Open,bank,crew.Id);
            view=view with { Own=[crew with { Assignment=work }],Contacts=[] };
            troops.Update(view,true,.5f,2);
            var body=troops.InspectionModel(crew.Id);
            float Lean() => body.GetInstanceShaderParameter("posture").AsVector4().W;
            float idle=Lean();
            view=view with { Own=[crew with { Assignment=work with { Started=view.Tick } }] };
            troops.Update(view,true,.5f,2);
            if (Lean()-idle<.1f || body.GetParent<Node3D>().Basis.Z.Normalized().X<.4f)
                throw new Exception("Pioniere arbeiten nicht zur Drehbrücke hin");
            await Shot("Pionierarbeit",bank,2,-.87f);
            GD.Print("NIMY KANALTEST OK");
        }
        finally
        {
            foreach (var target in targets) RenderingServer.ViewportSetMeasureRenderTime(target,false);
            (view,camera.Size,focus,yaw,freeFocus,hud.Visible,Engine.MaxFps)=old;
            Aim();
            SetClimate();
            troops.Reset();
            troops.Update(view,false,0,camera.Size);
            hud.QueueRedraw();
        }
    }
}
