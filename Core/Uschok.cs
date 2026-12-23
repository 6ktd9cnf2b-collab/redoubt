namespace Redoubt;

public static class Uschok
{
    // Reduced Terrain Tiles grid, provenance and rotation in docs/Uschok-Gelaende.md.
    private static readonly Relief Profile = new(840,.032f,new float[,]
    {
        {866,914,920,893,876,873,860,850,844,845,847},
        {863,906,897,851,850,855,851,846,839,837,841},
        {832,850,827,799,807,842,855,856,851,848,846},
        {794,778,764,777,783,808,856,874,861,866,868},
        {731,736,724,720,737,780,819,859,864,881,901}
    });
    private const int Width=72, Height=34;
    private static readonly int[,] heights=Sample();
    private static int[,] Sample()
    {
        var grid=new int[Width,Height];
        for(int x=0;x<Width;x++)
        for(int y=0;y<Height;y++)
            grid[x,y]=(int)MathF.Round(Profile.Height(x/(Width-1f),y/(Height-1f))*100);
        return grid;
    }
    public static Zone Sianki { get; } = new(new(66,16));
    public static Zone Ungtal { get; } = new(new(5,26));
    public static IReadOnlyList<Cell> Road { get; } = Array.AsReadOnly<Cell>(
        [new(0,26),new(5,26),new(22,24),new(21,22),new(21,21),new(19,21),new(17,20),
         new(29,18),new(44,16),new(71,16)]);
    public static Scenario Map { get; } = Create();
    public static bool Shelter(Cell at) => at is (20,22) or (41,12) or (55,18);
    public static int Rise(Cell from,Cell to) => heights[to.X,to.Y]-heights[from.X,from.Y];

    private static Scenario Create()
    {
        var rows=Enumerable.Range(0,Height).Select(_=>new string('.',Width).ToCharArray()).ToArray();
        void Line(char symbol,params Cell[] corners)
        {
            foreach(var (a,b) in corners.Zip(corners.Skip(1)))
            {
                int n=Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));
                for(int i=0;i<=n;i++)
                    rows[a.Y+(int)Math.Round((b.Y-a.Y)*i/(double)n)][a.X+(int)Math.Round((b.X-a.X)*i/(double)n)]=symbol;
            }
        }
        // Impassable wooded cuts. Keep gaps between them for the high traverse.
        Line('T',new(9,0),new(10,6),new(14,9));
        Line('T',new(20,12),new(26,12),new(30,14));
        Line('T',new(32,0),new(33,5),new(36,7));
        Line('T',new(39,23),new(42,27),new(40,33));
        Line('T',new(53,8),new(57,9),new(62,7));
        Line('T',new(55,28),new(60,25),new(64,27));
        Line('T',new(23,33),new(27,30),new(33,29));
        Line('T',new(1,16),new(6,14),new(9,15));
        // Broken woodland edges leave the two traverses and their exits open.
        Line('T',new(9,17),new(12,19),new(13,17));
        Line('T',new(3,19),new(6,18),new(5,16));
        Line('T',new(16,14),new(19,16),new(22,15));
        Line('T',new(24,16),new(26,15),new(28,16));
        Line('T',new(29,21),new(32,22),new(33,21));
        Line('T',new(14,32),new(17,29),new(21,30));
        Line('T',new(25,28),new(26,27),new(29,28));
        Line('T',new(42,1),new(45,5),new(49,4));
        Line('T',new(50,11),new(52,13),new(55,12));
        Line('T',new(46,24),new(49,20),new(52,21));
        Line('T',new(60,20),new(62,22),new(66,21));
        Line('T',new(64,3),new(68,4),new(70,8));
        Line('T',new(20,2),new(25,4),new(29,3));
        Line('=',new(8,26),new(14,18),new(17,11),new(27,7),new(35,10),new(44,16));
        Line('=',new(22,24),new(31,24),new(44,16));
        Line('p',[..Road]);
        foreach(var c in new Cell[]{new(20,22),new(41,12),new(55,18),new(7,28),new(60,13)}) rows[c.Y][c.X]='#';
        rows[23][2]='H'; rows[23][3]=rows[24][2]=rows[24][3]='h';
        rows[12][68]='Q'; rows[12][69]=rows[13][68]=rows[13][69]='q';
        for(int i=0;i<3;i++) { rows[22+i][7]='A'; rows[18+i][64]='D'; }
        return new("Uschok-Pass","26. Januar – 2. Februar 1915",
            "Aus dem Ungtal über die Kehre A zur Passhöhe B. Der Pfad über den Waldkamm C umgeht die Straße.",
            "Österreich-Ungarn","Russisches Kaiserreich",rows.Select(r=>new string(r)).ToArray(),
            [new(new(22,24)),new(new(44,16)),new(new(27,7))],Profile)
            { Landscape=Landscapes.Uschok, AlliedFlag=Flag.AustriaHungary, OpposingFlag=Flag.Russia };
    }
}
