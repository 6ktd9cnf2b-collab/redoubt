namespace Redoubt;

// North at the top. The bend and the intervals between the three crossings
// are compressed into one navigable front. See docs/Mons-1914.md.
public static class Nimy
{
    public const int Width=76, Height=46, CanalY=21, LockX=12, RailX=37, RoadX=60;
    public static readonly Cell Exit=new(RoadX,44), LockHouse=new(9,18);
    public static bool Industrial(Cell cell) => cell.Y==15 && cell.X is >=65 and <=68;
    public static int Axis(int index) => index switch
    {
        0=>LockX, 1=>RailX, 2=>RoadX, _=>throw new ArgumentOutOfRangeException(nameof(index))
    };

    public static string Name(int index) => index switch
    {
        0=>"Schleuse 6", 1=>"Bahnbrücke", 2=>"Drehbrücke", 3=>"Kreuzung",
        _=>throw new ArgumentOutOfRangeException(nameof(index))
    };

    public static Cell Bank(int index,Side side) => new(Axis(index),CanalY+(side==Side.Blue ? 3 : -3));
    public static int Crossing(Cell cell) => Math.Abs(cell.Y-CanalY)>2 ? -1 : cell.X switch
    {
        LockX=>0, RailX or RailX+1=>1, RoadX or RoadX+1=>2, _=>-1
    };

    internal static float Grade(float x,float y)
    {
        float bank=Math.Clamp((MathF.Abs(y-CanalY)-4)/7,0,1);
        float rail=Math.Clamp((MathF.Abs(x-RailX-.5f)-1.5f)/4,0,1);
        return bank*rail*(.065f*MathF.Sin(.26f*x+.17f*y)+.045f*MathF.Cos(.23f*y)-.06f);
    }

    public static Scenario Map { get; }=Create();

    private static Scenario Create()
    {
        var grid=Enumerable.Range(0,Height).Select(_=>new string('.',Width).ToCharArray()).ToArray();
        void Line(char sign,params Cell[] corners)
        {
            foreach (var c in Motif.Line("Nimy",GroundCover.Lane,corners).Cells()) grid[c.Y][c.X]=sign;
        }
        // The towpaths and the road to Mons connect all three southern exits.
        Line('p',new(0,17),new(75,17));
        Line('p',new(0,25),new(75,25));
        Line('p',new(2,1),new(11,8),new(12,18));
        Line('p',new(12,24),new(13,33),new(21,45));
        Line('p',new(9,8),new(36,9),new(60,7),new(75,12));
        Line('=',new(0,37),new(13,33),new(38,34),new(61,34),new(75,38));
        Line('p',new(42,45),new(47,34),new(48,25));
        Line('p',new(69,12),new(69,17));
        Line('p',new(67,25),new(67,45));
        for (int i=0;i<2;i++)
        {
            Line('=',new(RoadX+i,0),new(RoadX+i,45));
            Line('g',new(RailX+i,0),new(RailX+i,45));
        }
        for (int y=CanalY-2;y<=CanalY+2;y++)
        for (int x=0;x<Width;x++)
            grid[y][x]=Crossing(new(x,y))>=0 ? 'b' : 'W';

        Line('T',new(2,4),new(6,7),new(5,12));
        Line('T',new(17,0),new(19,5),new(23,6));
        Line('T',new(14,10),new(17,12),new(16,16));
        Line('T',new(23,11),new(26,15),new(29,15));
        Line('T',new(31,6),new(27,4),new(27,1));
        Line('T',new(40,10),new(40,12));
        Line('T',new(40,29),new(40,31));
        Line('T',new(46,12),new(49,14));
        Line('T',new(4,27),new(7,29),new(6,34));
        Line('T',new(17,26),new(24,28));
        Line('T',new(24,40),new(31,37));
        Line('T',new(27,32),new(32,29));
        Line('T',new(72,26),new(69,30));
        Line('T',new(45,5),new(50,5));
        for (int x=0;x<Width;x++)
            if (Industrial(new(x,15))) grid[15][x]='#';
        foreach (var house in new Cell[]{
            LockHouse,
            new(55,4),new(57,5),new(56,10),new(58,12),new(64,5),new(65,5),
            new(70,8),new(71,8),new(72,14),new(54,16),new(53,16),
            new(42,29),new(43,29),new(46,32),new(49,27),new(51,30),new(52,30),
            new(55,28),new(56,28),new(58,31),new(57,31),new(63,28),new(64,28),
            new(63,32),new(65,31),new(70,33),new(71,33),new(72,40),new(69,41),
            new(63,38),new(64,38),new(63,42),new(64,43),new(57,38),new(56,39),
            new(56,43),new(55,43),new(51,37),new(49,37),new(45,39),new(42,36)})
            grid[house.Y][house.X]='#';
        grid[2][34]='Q'; grid[2][35]=grid[3][34]=grid[3][35]='q';
        grid[42][50]='H'; grid[42][51]=grid[43][50]=grid[43][51]='h';
        return new("Die Brücken von Nimy","23. August 1914",
            "Am Kanal bei Mons liegen Schleuse A, Bahnbrücke B und Drehbrücke C. Hinter den Brückenköpfen führt die Straße über D nach Mons.",
            "4th Royal Fusiliers","Infanterie-Regiment Nr. 84",grid.Select(r=>new string(r)).ToArray(),
            [new(new(LockX,25)),new(new(RailX,25)),new(new(RoadX,25)),new(new(RoadX,34))],nimy:true)
            { Landscape=Landscapes.Nimy };
    }
}
