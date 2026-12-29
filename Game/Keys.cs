using Godot;
using Redoubt;
using System.IO;
using System.Linq;

public partial class Lobby
{
    private readonly Control reference = new() { Visible=false, MouseFilter=MouseFilterEnum.Stop };
    private bool resumeAfterKeys, allKeys;
    private Rect2 SwitchKeys => new(SheetOrigin+new Vector2(719,28),new Vector2(281,42));
    private static readonly string[][] bindings = ReadKeys();
    private static string[][] ReadKeys()
    {
        using var stream = typeof(Lobby).Assembly.GetManifestResourceStream("Tasten")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").Trim().Split("\n\n")
            .Select(block=>block.Split('\n')).ToArray();
    }

    // Keep the shared controls in Tasten.txt. The pass has no platoons,
    // construction or production. Only one starting force fields a gun.
    private static string[] FootCamera() => ["Kamera",..bindings[4].Skip(1).Where(row=>row.Split('|')[0] is not
        ("B + Ziffer" or "Shift + B + Nr." or "Feuerstoß" or "Alt + Rechtsklick"))];

    private static string[] FootSelection(bool bayonet) =>
        [..bindings[1].Where(row=>(bayonet || !row.StartsWith("X|")) && row.Split('|')[0] is not
            ("Doppelklick" or "Z + Ziffer" or "Zugmenü" or "Shift + Rechtsklick" or "Rechtsklick")),
            "Doppelklick|Ziel wie mit Rechtsklick wählen","Rechtsklick|Ziel wählen, halten für Kreismenü"];

    private static string[][] PassKeys(bool gun)
    {
        string[] commands=[..bindings[0].Where(row=>row.Split('|')[0] is not
            ("G" or "Umschalt + G" or "I" or "T" or "Umschalt + T" or "E"))
            .Select(row=>!gun && row.StartsWith("F|") ? "F|Feind angreifen" : row),
            "T|Rückzug", "Umschalt + T|Rückzug aller Fußtrupps"];
        string[] sites=["Ziele am Pass", "Raute A|Kehre", "Raute B|Passhöhe", "Raute C|Waldkamm",
            "Klick|Zum Ziel springen", "Rechtsklick|Ziel einnehmen"];
        string[] shelter=["Erholung", "Goldener Punkt|Wärmestube auf der Karte",
            "Rechtsklick|Freies Haus besetzen", "E|Gebäude verlassen"];
        if (gun)
            commands=[..commands,"Rechtsklick|Gebirgskanone verlegen","Umschalt + F|Trommelfeuer auch ohne Sicht",
                "I|Sperrfeuer, Linie ziehen"];
        string[] camera=gun ? bindings[4] : FootCamera();
        return [commands,FootSelection(bayonet:false),sites,shelter,camera,bindings[5]];
    }

    private Vector2 SheetOrigin => (reference.Size-new Vector2(1240,754))*.5f;
    private Rect2 CloseKeys => new(SheetOrigin+new Vector2(1020,28),new Vector2(182,42));

    private void SetupKeys()
    {
        var layer = new CanvasLayer { Layer=20 };
        GetParent().CallDeferred(Node.MethodName.AddChild,layer);
        layer.AddChild(reference);
        reference.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        reference.Draw += DrawKeys;
    }

    private void ToggleKeys()
    {
        if (reference.Visible)
        {
            reference.Hide();
            if (resumeAfterKeys && game!=null)
                game.Current.Match.Paused = false;
            return;
        }
        resumeAfterKeys = game is { Connection:null } && !game.Current.Match.Paused && !game.Current.Match.Finished;
        game?.PrepareHelp();
        if (resumeAfterKeys)
            game!.Current.Match.Paused = true;
        reference.Show();
        reference.QueueRedraw();
    }

    private bool HandleKeys(InputEvent input)
    {
        if (input is InputEventKey {Pressed:true,Echo:false,Keycode:Key.F1})
            ToggleKeys();
        else if (!reference.Visible)
            return false;
        else if (input is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Tab} ||
            input is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} change &&
            SwitchKeys.HasPoint(change.Position))
        {
            allKeys=!allKeys;
            reference.QueueRedraw();
        }
        else if (input is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape or Key.Enter} ||
            input is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click &&
            CloseKeys.HasPoint(click.Position))
            ToggleKeys();
        GetViewport().SetInputAsHandled();
        return true;
    }

    private void DrawKeys()
    {
        bool winter=game is { Location.IsWinter:true };
        bool verdun=game is { Location.IsVerdun:true };
        bool nimy=game is { Location.IsNimy:true };
        bool toMons=game is { Stage.Id:Chapter.MonsRetreat,Player:Redoubt.Side.Blue };
        bool online=game?.Connection!=null;
        var keys=allKeys && winter ? PassKeys(game!.Current.View.Own.Any(p=>p.Kind.Artillery())) : bindings;
        if (nimy && allKeys)
        {
            string[] infantry=[..bindings[0].Where(row=>row.Split('|')[0] is not
                ("G" or "Umschalt + G" or "I" or "F" or "T" or "S" or "J")),
                "F|Angreifen",toMons ? "T|Rückzug oder nach Mons" : "T|Rückzug",
                "S|Aufträge stoppen","J|Trupps wieder freigeben"];
            string[] sites=["Ziele am Kanal","Raute A|Schleuse 6","Raute B|Bahnbrücke","Raute C|Drehbrücke",
                "Raute D|Kreuzung nach Mons","Klick|Zum Ziel springen","Rechtsklick|Ziel einnehmen"];
            string[] bridges=["Pioniere","F8|Brückenleiste öffnen","Pionier wählen|Zum Trupp springen",
                "Brückenname|Zum Übergang springen","Sperren|Schleuse oder Drehbrücke",
                "Ladung legen|Sprengung vorbereiten","Entschärfen|Fremde Ladung entfernen",
                "Reparieren|Übergang wiederherstellen"];
            string[] actions=[..bindings[5].Where(k=>!k.StartsWith("F8|") && (game!.Practice || !k.StartsWith("F3|")))];
            keys=[infantry,FootSelection(bayonet:true),sites,bridges,FootCamera(),actions];
        }
        else if (game!=null && allKeys)
            keys=[..keys[..5],[..keys[5].Where(k=>!k.StartsWith("F8|"))]];
        if (verdun && allKeys)
        {
            string[] sites=["Schlüsselstellungen",..Verdun.Names.Select((name,i)=>$"Raute {(char)('A'+i)}|{name}"),
                "Klick|Zum Ziel springen","Rechtsklick|Ziel einnehmen"];
            string[] relief=["Nachschub und Ablösung","Tab halten|Lagekarte öffnen","Depot wählen|Munitionsweg auswählen",
                "Umleiten|Zweiten Weg nutzen","Ablösen|Zug zum Fort zurückschicken","Umschalt + F|Trommelfeuer auf ein Feld"];
            string[] actions=online || game!.Practice ? keys[5] :
                [..keys[5].Where(k=>!k.StartsWith("F3|")),"F5|Verdun speichern"];
            keys=[keys[0],keys[1],sites,relief,keys[4],actions];
        }
        if (online && allKeys)
        {
            string[] sessionKeys=[..keys[5].Where(row=>row.Split('|')[0] is not ("F3" or "F6" or "F7" or "R" or "Leertaste" or "Esc")),
                "Leertaste|Verlassen oder weiterspielen","Esc|Abbrechen, abwählen oder Menü"];
            string[] selection=[..keys[1].Where(row=>!row.StartsWith("Umschalt + Ziel|"))];
            keys=[keys[0],selection,..keys[2..5],sessionKeys];
        }
        var o = SheetOrigin;
        var muted = new Color("b8c5c0");
        var rule = new Color("41534f");
        void Text(string value,float x,float y,int size,Color tone,bool strong=false) =>
            reference.DrawString(strong ? bold : ThemeDB.FallbackFont,o+new Vector2(x,y),value,
                HorizontalAlignment.Left,-1,size,tone);
        reference.DrawRect(new Rect2(Vector2.Zero,reference.Size),new Color("071110e6"));
        var sheet = new Rect2(o,new(1240,754));
        SelectDialogArt();
        reference.DrawRect(sheet,DialogArt.Ink);
        dialogArt.Banner(reference,new(o+new Vector2(254,0),new(456,90)));
        DialogArt.Fade(reference,new(o+new Vector2(626,0),new(84,90)),0,1,true);
        reference.DrawLine(o+new Vector2(0,90),o+new Vector2(1240,90),accent);
        DialogArt.Frame(reference,sheet);
        Text(nimy ? "REDOUBT     /     NIMY 1914" : verdun ? "REDOUBT     /     VERDUN 1916" : winter ? "REDOUBT     /     USCHOK 1915" : "REDOUBT     /     SOMME 1916",38,36,14,accent,true);
        reference.DrawString(dialogArt.Heading,o+new Vector2(37,74),allKeys ? "Tastenbelegung" : "Erste Handgriffe",
            HorizontalAlignment.Left,-1,35,light);
        reference.DrawRect(SwitchKeys,new Color("374746"));
        Text(allKeys ? "Erste Handgriffe     Tab" : "Alle Tasten     Tab",740,55,17,accent,true);
        reference.DrawRect(CloseKeys,new Color("374746"));
        Text("Schließen    F1 / Esc",1035,55,15,light,true);
        if (!allKeys)
        {
            void Row(int y,string action,string meaning)
            {
                Text(action,51,y,20,light,true);
                Text(meaning,402,y,20,muted);
            }
            void Heading(int y,string heading)
            {
                Text(heading,50,y,22,accent,true);
                reference.DrawLine(o+new Vector2(51,y+12),o+new Vector2(1186,y+12),rule,2);
            }
            Heading(135,"01     Auswählen und beauftragen");
            Row(192,"Klick oder Rahmen ziehen",winter || nimy ? "Wähle Einheiten auf der Karte oder in der Seitenleiste." :
                "Klick wählt einen Trupp, Doppelklick seinen ganzen Zug.");
            Row(236,"Rechtsklick oder Ctrl-Klick","Auch per Doppelklick aufs Feld. Rechts halten öffnet das Kreismenü.");
            Row(280,nimy ? "Rauten A bis D" : verdun ? "Rauten A bis G" : game is { Location.Zones.Count:2 } ? "Rauten A und B" : "Rauten A, B und C","Klick zentriert die Kamera. Rechtsklick oder Ctrl-Klick gibt den Auftrag.");
            if (game is { Practice:true, Location.TrenchVictory:true })
                Row(324,"F3   ·   Seite wechseln","In der Planung erst „Weiter“ oder „Verwerfen“ wählen.");
            else if (nimy) Row(324,"F8   ·   Brücken","Wähle einen Pionier. Klicke neben dem Übergang auf den Auftrag.");
            else Row(324,"Zielbuchstaben","Klicke die Raute an. Die Buchstaben sind keine Befehlstasten.");
            Heading(393,"02     Orientieren und korrigieren");
            Row(448,"Trackpad","Mit zwei Fingern wischen verschiebt die Karte. Spreizen zoomt.");
            Row(492,"C   /   H   /   Tab","C zeigt die Auswahl, H das HQ. Halte Tab für die ganze Karte.");
            Row(536,"Esc   /   S   /   J",nimy ? "Esc bricht ab. S stoppt Aufträge, J gibt die Trupps wieder frei." :
                "Esc bricht ab. S pausiert den Zug, J setzt ihn fort oder gibt Trupps frei.");
            Row(580,"Leertaste   /   F4",online ? "Menü öffnen. Die Zeit läuft weiter. F4 öffnet die Tonregler." :
                "In der Pause „Befehle planen“ wählen. F4 öffnet die Tonregler.");
            if (toMons) Row(624,"T   ·   Rückzug","Schicke die mit R markierten britischen Trupps nach Mons.");
            else if (online) Row(624,"Zur Auswahl","Trennt die Verbindung für beide. Zum Neustart erneut einladen.");
            else if (nimy && game!.Practice) Row(624,"F8   ·   Brücken","Wähle einen Pionier. Klicke neben dem Übergang auf den Auftrag.");
            else if (nimy) Row(624,"T   ·   Rückzug","Schicke ausgewählte Trupps zurück zum Gefechtsstand.");
            else Row(624,"Umschalt + Rechtsklick","Ein Plus markiert Folgeziele. Auf Zugzeilen unterstellst du freie Trupps.");
        }
        else for (int col=0;col<3;col++)
        {
            float x=38+col*397, y=116;
            int rows=keys[2*col].Length+keys[2*col+1].Length-2;
            float spacing=Mathf.Min(24,(670-y-50)/rows);
            for (int part=0;part<2;part++)
            {
                var block = keys[2*col+part];
                Text(block[0],x,y,18,accent,true);
                reference.DrawLine(o+new Vector2(x,y+10),o+new Vector2(x+367,y+10),rule);
                for (int i=1;i<block.Length;i++)
                {
                    var pair = block[i].Split('|');
                    y+=spacing;
                    Text(pair[0],x,y+3,14,light,true);
                    Text(pair[1],x+(col==2 ? 146 : 134),y+3,14,muted);
                }
                y+=50;
            }
        }
        if (allKeys && !online) Text("R im Gefecht bestätigen, sonst sofort neu starten.",831,686,12,muted);
        Text(online ? "1 gegen 1   ·   Die Zeit läuft auch im Menü weiter. F2 regelt die Autonomie. Seitenwechsel und Neustart sind gesperrt." :
            nimy ? "Nimy   ·   Ein Weg über den Kanal bleibt immer offen. Zum Sperren oder Sprengen muss die Brücke frei sein." :
            verdun ? game!.Practice ? "Verdun   ·   F3 wechselt die Seite. Freie Übung ohne Wertung und ohne Spielstände." :
                "Verdun   ·   F5 speichert die Partie. Alle 15 Spielminuten sichert das Spiel automatisch. Über Gefecht → Spielstände setzt du sie fort." :
            winter && game!.Stage is { } stage ? stage.Name+"   ·   "+stage.Task(game.Player) :
            winter ? "Freie Übung   ·   Beide Seiten haben feste Trupps. Übe ohne Zeitlimit und Wertung. F2 regelt die Autonomie der Fußtrupps." :
            "Gelernte KI   ·   Aus lässt F2 unverändert. Ein nutzt das Modell für Gegner und freie Trupps auf Stufe 4. Automatisch / CPU / GPU in der Pause.",38,707,14,accent);
        Text("Mac    ·    Cmd = Befehlstaste     /     Alt = Wahltaste     /     Shift = Umschalt     /     Ctrl + Klick = Rechtsklick",38,730,14,muted);
    }
}
