using Redoubt;

internal static partial class TrafficChecks
{
    private enum ContactCase
    {
        Free, Pioneer, Medic, Nest, Cover, InCover, SandbagsM, SandbagsR, NewGoal,
        Two, Attack, NearCover, Crater, Trench, House
    }

    // Same 15 layouts, seed and observation windows for both sides and all F2 levels.
    internal static void ContactCourse(bool report)
    {
        if (report) Console.WriteLine("Seite,F2,Lage,ErsterSchritt,Schüsse,Ankunft,Ausfall,Verlassen,LetzterGegnerGefallen");
        foreach (var side in Enum.GetValues<Side>())
        foreach (var level in Enum.GetValues<Autonomy>())
        foreach (var layout in Enum.GetValues<ContactCase>())
            ContactRun(side,level,layout,report);
    }

    private static void ContactRun(Side side,Autonomy level,ContactCase layout,bool report)
    {
        Cell start=new(10,6), end=new(19,6);
        bool covered=layout is ContactCase.InCover or ContactCase.Crater or ContactCase.Trench or ContactCase.House;
        bool seek=covered || layout is ContactCase.Cover or ContactCase.NearCover;
        if (seek) end=layout==ContactCase.InCover ? start : new(11,6);
        var game=Course(side,rows=>
        {
            if (seek) rows[end.Y][end.X]=layout switch
            {
                ContactCase.House=>'#', ContactCase.Trench=>'~', _=>'O'
            };
        });
        game.SetAutonomy(side,level);
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        int id=Place(game,side,start);
        void Enemy(Cell at,Kind kind=Kind.Pioneer)
        {
            int rival=Place(game,side.Other(),at,kind);
            if (kind.GroundTroop()) game.Order(side.Other(),[rival],OrderKind.Hold);
        }
        if (layout!=ContactCase.Free)
        {
            Cell flank=layout==ContactCase.NearCover ? new(10,8) : new(end.X==11 && covered ? 11 : 10,9);
            Enemy(flank,layout switch
            {
                ContactCase.Medic=>Kind.Medic, ContactCase.Nest=>Kind.Nest,
                ContactCase.SandbagsM or ContactCase.SandbagsR=>Kind.Sandbags, _=>Kind.Pioneer
            });
            if (layout==ContactCase.Two) Enemy(new(10,3));
        }
        if (layout==ContactCase.Attack)
        {
            end=new(15,6);
            Enemy(end);
            game.Order(side,[id],OrderKind.Attack,point:end);
        }
        else if (seek) game.Order(side,[id],OrderKind.Cover);
        else if (layout==ContactCase.SandbagsM) game.Order(side,[id],OrderKind.Advance,point:end);
        else Check(game.Command(side,[id],end)==null,"Marschauftrag");
        int move=0,shots=0,arrive=0,dead=0,away=0,kill=0;
        for (int t=1;t<=150;t++)
        {
            if (layout==ContactCase.NewGoal && t==5)
            {
                end=new(1,6);
                Check(game.Command(side,[id],end)==null,"Gegenbefehl");
            }
            Step(game,side);
            var p=game.Observe(side).Own.SingleOrDefault(x=>x.Id==id);
            if (p==null) { dead=t; break; }
            if (p.LastAttack==t) shots++;
            if (p.Cell!=start && move==0) move=t;
            if (p.Cell==end && arrive==0) arrive=t;
            if (arrive!=0 && p.Cell!=end && away==0) away=t;
            if (layout!=ContactCase.Free && kill==0 && game.Observe(side.Other()).Own.Length==1) kill=t;
            if (covered ? t>=12 : layout==ContactCase.Attack ? move!=0 : arrive!=0) break;
        }
        string label=$"{side} · {level} · {layout}";
        Check(dead==0 && away==0,label+" · Ausfall oder Deckung verlassen");
        if (covered) Check(arrive==1 && shots==3,label+" · Stellung und selbstständiges Feuer");
        else if (seek) Check(arrive==1 && (layout!=ContactCase.NearCover || shots==1),label+" · Deckung sofort beziehen");
        else if (layout==ContactCase.Attack)
            Check(move==1 && Unit(game,side,id).Target==end,label+" · Angriffsziel");
        else
        {
            Check(move is >0 and <=2 && arrive>0 && arrive<=(layout==ContactCase.NewGoal ? 33 : 26),label+" · Marschzeit");
            if (layout is ContactCase.Pioneer or ContactCase.Two or ContactCase.Nest)
                Check(shots>0 && kill==0,label+" · feuern und lösen");
            if (layout is ContactCase.Free or ContactCase.Medic or ContactCase.SandbagsM or ContactCase.SandbagsR)
                Check(arrive==25,label+" · unnötiger Halt");
        }
        if (report) Console.WriteLine($"{side},{(int)level+1},{layout},{move},{shots},{arrive},{dead},{away},{kill}");
    }
}
