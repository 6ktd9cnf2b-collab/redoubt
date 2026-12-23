namespace Redoubt;

public static class Verdun
{
    // A–G are stable across the briefing, commands, ownership and recordings.
    public const int Douaumont=4, Vaux=5, Souville=6;
    public static readonly string[] Names=["Froideterre","Thiaumont","Fleury","Vaux-Chapitre",
        "Douaumont","Vaux","Souville"];
    private static readonly Cell[] sites=[new(30,58),new(59,33),new(76,57),new(119,54),
        new(95,5),new(151,51),new(95,85)];

    // Relative heights, north to south. See docs/Verdun-1916.md.
    private static readonly Relief heights=new(0,.085f,new float[,]
    {
        { 4, 8,14,21,30,40,47,38,28,21,17,14,10 },
        { 5,10,19,29,37,35,42,27,19,12,10,10, 7 },
        { 6,16,24,31,38,24,22,12, 9, 6, 3, 5, 6 },
        { 7,21,30,19,12,28,15,12,25,18,28,20,10 },
        { 8,15,19,12, 8,20,25,22,29,27,31,23,10 },
        { 5, 8,11, 6,11,28,38,31,18,15,19,12, 8 }
    });

    // The control strip is in the open at the gorge. Widths are half-spans
    // of the solid rampart, counted from south to north in whole cells.
    public sealed record Work(int Zone,int[] Widths,Condition Damage)
    {
        internal int Radius { get; }=Widths.Max();
        public Cell Center => sites[Zone] with { Y=sites[Zone].Y-(Widths.Length+1)/2 };
        public float Offset => Widths.Length%2==0 ? -.5f : 0;
    }

    public static readonly Work[] Forts=[
        new(0,[2,2,1],Condition.Damaged),new(1,[1,1,1],Condition.Gutted),
        new(Douaumont,[3,3,3,2,0],Condition.Damaged),new(Vaux,[2,2,2,1],Condition.Broken),
        new(Souville,[2,3,3,2],Condition.Broken)
    ];

    // Keep the glacis level under the masonry and blend its apron into
    // the surrounding grade. The renderer and line of sight use this surface.
    internal static float Grade(float x,float y)
    {
        static float Hill(float a,float b) => heights.Height(a/179,b/89);
        float ground=Hill(x,y);
        foreach (var work in Forts)
        {
            var c=work.Center;
            float dx=Math.Abs(x-c.X);
            if (dx>6) continue;
            float dz=Math.Abs(y-c.Y-work.Offset);
            float edge=Math.Max(dx-work.Radius-.45f,dz-work.Widths.Length*.5f);
            if (edge>=1.8f) continue;
            float t=Math.Clamp(edge/1.8f,0,1);
            return float.Lerp(Hill(c.X,c.Y)+.14f,ground,t*t*(3-2*t));
        }
        return ground;
    }

    public static Scenario Map { get; }=CreateMap();

    // Overlapping belts of bombardment, broken woodland and surviving turf.
    public static float Scars(float x,float y)
    {
        float arc=49+11*MathF.Cos(x*.055f)+5*MathF.Sin(x*.14f);
        float d=Math.Min(Math.Abs(y-arc),Math.Abs(y-73+x*.57f)*1.3f);
        return Math.Clamp(1.13f-d*.055f+.14f*MathF.Sin(.34f*x+.48f*y),0,1);
    }

    private static Scenario CreateMap()
    {
        var grid=Enumerable.Range(0,90).Select(_=>new string('.',180).ToCharArray()).ToArray();
        void Path(params Cell[] bends)
        {
            for (int i=1;i<bends.Length;i++)
                foreach (var c in Battle.FireLine(bends[i-1],bends[i])) grid[c.Y][c.X]='p';
        }
        Path(new(76,89),new(87,73),new(76,57),new(78,39),new(95,5));
        Path(new(87,73),new(104,62),new(132,37),new(151,51),new(176,63));
        Path(new(8,78),new(30,58),new(59,33),new(95,5));
        Path(new(21,83),new(52,68),new(76,57),new(119,54),new(151,51));
        Path(new(95,85),new(87,73),new(48,50),new(59,33));
        var rng=new Random(23061916);
        for (int y=2;y<88;y++)
        for (int x=2;x<178;x++)
        {
            if (grid[y][x]!='.') continue;
            bool woods=new Cell(x,y).Within(sites[3],15) || new Cell(x,y).Within(new(95,29),12);
            int roll=rng.Next(100);
            int density=Scars(x,y)>.58f ? 12 : 2;
            if (roll<density) grid[y][x]='O';
            else if (woods && roll<density+11) grid[y][x]='T';
        }
        foreach (var c in new Cell[]{new(73,54),new(78,55),new(80,57),new(72,58),new(75,61),new(78,60)})
            grid[c.Y][c.X]='r';
        foreach (var (y,start,length) in new[]{(22,51,18),(43,69,18),(39,108,14),(65,25,16),
            (47,52,10),(68,70,12),(64,113,19),(76,87,16)})
            for (int i=0;i<length;i++) grid[y][start+i]=i%4==0 || i==length-1 ? 'L' : '~';
        // Traverses break the approach trenches into short fire bays.
        void Traverse(int x,int y,int length,int slope)
        {
            for (int i=0;i<length;i++)
            {
                if (i%5==4) y+=i%10==4 ? slope : -Math.Sign(slope);
                if (grid[y][x+i]=='p') continue;
                // A road or traverse may split off a single firing bay.
                // Give every new stretch its own way back out.
                bool entry=i%5 is 0 or 4 || grid[y][x+i-1]=='p';
                grid[y][x+i]=entry || i%3==0 || i==length-1 ? 'L' : '~';
            }
        }
        Traverse(14,47,29,-2);
        Traverse(40,39,22,-2);
        Traverse(65,30,26,2);
        Traverse(92,45,33,-2);
        Traverse(126,60,30,-2);
        Traverse(39,70,25,-2);
        Traverse(85,65,21,2);
        foreach (var fort in Forts)
        {
            var entrance=sites[fort.Zone];
            for (int row=0;row<fort.Widths.Length;row++)
            for (int x=-fort.Widths[row];x<=fort.Widths[row];x++)
                grid[entrance.Y-row-1][entrance.X+x]='f';
        }
        var zones=sites.Select((c,index)=>
        {
            bool gorge=Forts.Any(f=>f.Zone==index);
            Cell[] cells=[..Enumerable.Range(-2,5).Select(i=>gorge ? c with { X=c.X+i } : c with { Y=c.Y+i })];
            for (int i=0;i<cells.Length;i++) grid[cells[i].Y][cells[i].X]=i%2==0 ? 'L' : '~';
            return new Zone(c) { Section=[..cells] };
        }).ToArray();
        // Étang de Vaux and the remains of the village downstream.
        for (int x=125;x<=131;x++)
        {
            grid[32][x]='w';
            if (x>125 && x<131) grid[33][x]='w';
        }
        foreach (var c in new Cell[]{new(136,31),new(139,32),new(142,31)}) grid[c.Y][c.X]='r';
        grid[86][89]='H';
        grid[4][101]='Q';
        return new("Verdun","23. Juni 1916","Der Angriff auf den Höhenzug vor Souville beginnt.",
            "Frankreich · 407e RI und Jäger","Deutsches Reich · Alpenkorps und 103. Division",
            grid.Select(row=>new string(row)).ToArray(),zones,extended:true,verdun:heights)
            { Landscape=Landscapes.Verdun, AlliedFlag=Flag.France };
    }
}
