using Godot;
using Redoubt;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main
{
    // One immutable sheet per relief setting and match. Plot in cell space
    // so rescaling the sheet never changes the pick transform.
    private readonly Dictionary<bool,ImageTexture> sheets=[];

    private ImageTexture Sheet(bool relief)
    {
        if (sheets.TryGetValue(relief,out var sheet)) return sheet;
        var board=Location.Board;
        int w=board.Width,h=board.Height;
        int scale=Math.Clamp(1480/w,7,18);
        var heights=board.Cells().Select(c=>Location.SurfaceHeight(c.X,c.Y)).ToArray();
        float minimum=heights.Min(),span=heights.Max()-minimum;
        var dyes=new Color[w*h];
        Array.Fill(dyes,new Color("b4a779"));
        foreach (var m in Location.Landscape.Active(Location))
        {
            if (m.Kind>=GroundCover.Revetment) continue;
            var colour=m.Kind switch
            {
                GroundCover.Grove or GroundCover.Hedge or GroundCover.Orchard=>new Color("65785b"),
                GroundCover.Chalk or GroundCover.Drift=>new("cfc6a2"),
                GroundCover.Scar or GroundCover.Plough=>new("a08867"),
                GroundCover.Lane or GroundCover.Clearing or GroundCover.Cartway=>new("e6d6a5"),
                GroundCover.GreenGrain or GroundCover.Pasture or GroundCover.Margin=>new("9ca266"),
                _=>new("c5a669")
            };
            foreach (var c in m.Cells())
            {
                float weight=m.Kind is GroundCover.Scar or GroundCover.Chalk or GroundCover.Drift ?
                    .19f+.27f*m.Density : .42f+.52f*m.Density;
                dyes[c.Y*w+c.X]=dyes[c.Y*w+c.X].Lerp(colour,weight);
            }
        }
        byte[] rgb=new byte[w*h*scale*scale*3];
        int offset=0;
        float At(int x,int y) => heights[Math.Clamp(y,0,h-1)*w+Math.Clamp(x,0,w-1)];
        static byte Channel(float c) => (byte)Math.Clamp(c*255,0,255);
        for (int j=0;j<h*scale;j++)
        for (int i=0;i<w*scale;i++)
        {
            float x=(i+.5f)/scale-.5f,y=(j+.5f)/scale-.5f;
            int u=(int)MathF.Floor(x),v=(int)MathF.Floor(y);
            float a=At(u,v),b=At(u+1,v),c=At(u,v+1),d=At(u+1,v+1);
            float dx=Mathf.Lerp(b-a,d-c,y-v),dy=Mathf.Lerp(c-a,d-b,x-u);
            float z=Mathf.Lerp(a,c,y-v)+(x-u)*dx;
            float grain=(((i*193+j*139+i*j*17)&255)/255f-.5f)*.046f;
            float value=1+grain;
            if (relief && span>.00001f)
            {
                // Bilinear sampling gives a consistent saddle and clamps the
                // outside half-cell. A truly flat plateau gets no contour.
                float level=(z-minimum)*10/span;
                float gradient=MathF.Sqrt(dx*dx+dy*dy)*10/span;
                value+=.021f*(level-5)+Math.Clamp((dx+dy)*.44f,-.13f,.13f);
                if (gradient>.001f)
                {
                    float distance=Math.Abs(level-MathF.Round(level))*scale/gradient;
                    value-=(1-Mathf.SmoothStep(.25f,1.15f,distance))*.34f;
                    if ((i+j*2)%11<2) value-=.13f*Math.Min(1,gradient);
                }
            }
            Color Dye(int col,int row) => dyes[Math.Clamp(row,0,h-1)*w+Math.Clamp(col,0,w-1)];
            var tint=Dye(u,v).Lerp(Dye(u+1,v),x-u).Lerp(Dye(u,v+1).Lerp(Dye(u+1,v+1),x-u),y-v)*value;
            rgb[offset++]=Channel(tint.R);
            rgb[offset++]=Channel(tint.G);
            rgb[offset++]=Channel(tint.B);
        }
        using var image=Image.CreateFromData(w*scale,h*scale,false,Image.Format.Rgb8,rgb);
        image.GenerateMipmaps();
        return sheets[relief]=ImageTexture.CreateFromImage(image);
    }

    private void DrawTopography(Rect2 rect,Vector2 tile,Func<Cell,Vector2> at)
    {
        canvas.DrawTextureRect(Sheet(showRelief),rect,false);
        var board=Location.Board;
        float r=Math.Max(1.3f,tile.X*.36f);
        static IEnumerable<Cell> Roads(Cell c)
        {
            yield return new(c.X+1,c.Y);
            yield return new(c.X-1,c.Y+1);
            yield return new(c.X,c.Y+1);
            yield return new(c.X+1,c.Y+1);
        }
        static bool OnAvenue(Cell c) => c.X is Nimy.RoadX or Nimy.RoadX+1;
        foreach (var c in board.Cells())
        {
            var p=at(c);
            var what=Location.Terrain(c);
            if (Location.Landmark is {} crater && crater.Contains(c))
                Fill(new(p-tile*.5f,tile),crater.Basin(c) ? new("42372b") : new("e3d6af"));
            if (what is 'p' or '=' or '~' or 'L')
            {
                bool road=what is 'p' or '=';
                foreach (var to in road ? Roads(c) : board.TrenchLinks(c))
                {
                    if (!board.Contains(to) || to.Y<c.Y || to.Y==c.Y && to.X<c.X ||
                        road && Location.Terrain(to) is not ('p' or '=')) continue;
                    // Draw the two lanes as a single road. Links between
                    // their centres would look like railway sleepers.
                    if (Location.IsNimy && OnAvenue(c) && OnAvenue(to)) continue;
                    if (road && c.X!=to.X && c.Y!=to.Y &&
                        (Location.Terrain(new(c.X,to.Y)) is 'p' or '=' || Location.Terrain(new(to.X,c.Y)) is 'p' or '=')) continue;
                    Line(p,at(to),road ? new("846e51") : new("3b3028"),r*1.52f);
                    Line(p,at(to),road ? new("ead8a8") : new("706050"),r*.75f);
                }
                if (board.Exit(c,view.Breaches)) Diamond(p,r,view.Breaches.Contains(c) ? new("8d4531") : new("f7df95"));
            }
            if (what=='T')
            {
                canvas.DrawCircle(p,r,new("304833"));
                Line(p,p+Vector2.Down*r*1.35f,new("293824"),1);
            }
            else if (what=='r' || view.Houses.GetValueOrDefault(c,-1)==0 || view.Wrecks.ContainsKey(c))
            {
                Line(p-Vector2.One*r,p+Vector2.One*r,new("734439"),1.8f);
                Line(p+new Vector2(r,-r),p+new Vector2(-r,r),new("734439"),1.8f);
            }
            else if (what=='f') Fill(new(p-tile*.47f,tile*.94f),new("4f4940"));
            else if (view.StandingHouse(c) || what=='#') Fill(new(p-tile*.35f,tile*.7f),new("753f2e"));
            else if (what=='O' || view.ShellCraters.Contains(c))
                canvas.DrawCircle(p,r,new("463729a8"),false,1,true);
            else if (what=='w') Fill(new(p-tile*.5f,tile),new("597272"));
            else if (view.Obstacles.ContainsKey(c)) Frame(new(p-tile*.42f,tile*.84f),Ink,2);
        }
        for (float x=rect.Position.X;x<rect.End.X;x+=tile.X*5)
            Line(new(x,rect.Position.Y),new(x,rect.End.Y),new("372c2236"));
        for (float y=rect.Position.Y;y<rect.End.Y;y+=tile.Y*5)
            Line(new(rect.Position.X,y),new(rect.End.X,y),new("372c2236"));
    }

    // Both maps keep the public bridge state above the cached ground layer.
    // A cut in the line denotes a closed crossing, a cross a destroyed one.
    private void DrawNimyCrossings(Vector2 tile,Func<Cell,Vector2> at,IReadOnlyList<BridgeState> spans)
    {
        var step=Vector2.Down*tile.Y;
        Vector2 Start(int x) => at(new(x,0))+Vector2.Right*(tile.X*.5f)-step*.5f;
        var street=Start(Nimy.RoadX);
        var length=step*Nimy.Height;
        Line(street,street+length,new("846e51"),Math.Max(3,tile.X*1.47f));
        Line(street,street+length,new("ead8a8"),Math.Max(2,tile.X*1.19f));
        var track=Start(Nimy.RailX);
        var end=track+length;
        Line(track,end,new("484233"),Math.Max(2,tile.X*.8f));
        if (Tactical)
            for (int i=0;i<Nimy.Height*2;i++)
            {
                var middle=track+step*(.25f+i*.5f);
                var cross=Vector2.Right*(.73f*tile.X);
                Line(middle-cross,middle+cross,new("484233"),1.4f);
            }
        Line(track,end,new("e4d7b4"),Math.Max(1,tile.X*.34f));
        var origin=at(new(0,Nimy.CanalY))-tile*.5f-step*2;
        Fill(new(origin,new(tile.X*Nimy.Width,tile.Y*5)),new("507b82"));
        for (int i=0;i<spans.Count;i++)
        {
            var bridge=spans[i];
            var centre=at(new(Nimy.Axis(i),Nimy.CanalY))+Vector2.Right*(i==0 ? 0 : tile.X*.5f);
            float width=Math.Max(4,tile.X*(i==0 ? 1 : 2));
            var colour=bridge.Prepared ? new Color("ffc45c") : new Color("f6e5bb");
            void Deck(Vector2 from,Vector2 to)
            {
                Line(from,to,new("302d27"),width+1.6f);
                Line(from,to,colour,width);
            }
            if (bridge.Open)
                Deck(centre-step*2.6f,centre+step*2.6f);
            else
            {
                for (int s=-1;s<=1;s+=2) Deck(centre+s*step*2.6f,centre+s*step*1.77f);
                if (!bridge.Destroyed) continue;
                var d=Vector2.One*(width*.52f);
                var e=new Vector2(d.X,-d.Y);
                Line(centre-d,centre+d,new("ffe1bb"),2);
                Line(centre-e,centre+e,new("ffe1bb"),2);
            }
        }
    }

    private void DrawPlaces(Func<Cell,Vector2> at)
    {
        // Use the shared typeface. Skew only the canvas commands, so changing
        // the viewport scale never has to retire a map-specific font cache.
        var mapScript=ThemeDB.FallbackFont;
        var occupied=new List<Rect2>();
        for (int i=0;i<Location.Zones.Count;i++)
        {
            var p=at(Location.Zones[i].Cell);
            occupied.Add(new Rect2(p,Vector2.Zero).Expand(SectorMarker(i,p)).Grow(23));
        }
        foreach (var unit in view.Own.Concat(view.Contacts))
            if (!unit.Underground(view.Tick)) occupied.Add(new Rect2(at(unit.Cell),Vector2.Zero).Grow(10));
        foreach (var caption in Location.Landscape.Active(Location).Where(m=>m.Kind==GroundCover.Caption)
                     .OrderByDescending(m=>m.Priority))
        {
            int size=Size.X<1250 ? 14 : 16;
            var dim=mapScript.GetStringSize(caption.Id,fontSize:size)+new Vector2(8,2);
            foreach (var delta in new[]{0,-1,1,-2,2})
            {
                var centre=at(caption.Points[0])+Vector2.Down*dim.Y*delta;
                var area=new Rect2(centre-dim*.5f,dim);
                if (!TacticalRect.Encloses(area) || occupied.Any(other=>other.Intersects(area))) continue;
                var pos=area.Position+new Vector2(4,1+mapScript.GetAscent(size));
                Fill(area,new("f3e7c77a"));
                canvas.DrawSetTransformMatrix(new Transform2D(Vector2.Right,new(-.17f,1),pos));
                canvas.DrawStringOutline(mapScript,Vector2.Zero,caption.Id,HorizontalAlignment.Left,-1,size,3,new("f3e7c7df"));
                canvas.DrawString(mapScript,Vector2.Zero,caption.Id,HorizontalAlignment.Left,-1,size,Ink);
                canvas.DrawSetTransform(Vector2.Zero);
                occupied.Add(area.Grow(3));
                break;
            }
        }
    }
}
