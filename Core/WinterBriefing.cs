namespace Redoubt;

public sealed partial record CampaignMission
{
    // Keep Die Somme independent from winter map construction.
    public static IReadOnlyList<CampaignMission> Winter => WinterChapters.List;
    private static class WinterChapters
    {
        internal static readonly IReadOnlyList<CampaignMission> List =
        [
            new(Chapter.PassAttack,Uschok.Map,"Halte die Passhöhe B 30 s am Stück.",180,120,"Am Ende den Waldkamm C halten"),
            new(Chapter.Supply,Uschok.Map,"Bringe zwei Lasten über A und B nach Sianki.",210,150,"Keinen Versorgungstrupp verlieren"),
            new(Chapter.Withdrawal,Uschok.Map,"Rette beide Trupps ins Ungtal und halte A.",180,120,"Die gesamte Nachhut bewahren")
        ];
    }

    public string Task(Side side) => side==Side.Blue ? Objective : Id switch
    {
        Chapter.PassAttack => "Verhindere 30 s Feindbesitz auf B.",
        Chapter.Supply => "Verhindere die zweite Lieferung nach Sianki.",
        Chapter.Withdrawal => "Erobere A oder stelle einen der zwei Trupps.",
        Chapter.Bridgehead => "Halte D und einen offenen Übergang 20 s.",
        Chapter.MonsRetreat => "Erobere D oder stoppe zwei Rückzügler.",
        _ => Objective
    };

    public string FirstGoal(Side side) => Id==Chapter.Bridgehead && side==Side.Blue ?
        "Die Kreuzung D nie verlieren" : side==Side.Blue ? SpeedGoal : Id switch
    {
        Chapter.PassAttack => "Die Passhöhe B nie verlieren",
        Chapter.Supply => "Keine Lieferung durchlassen",
        Chapter.Withdrawal => "Die Kehre A erobern",
        _ => SpeedGoal
    };

    public string SecondGoal(Side side) => side==Side.Blue ? Bonus : Id switch
    {
        Chapter.Supply => "Am Ende die Passhöhe B halten",
        Chapter.Withdrawal => "Keinen Trupp ins Tal entkommen lassen",
        Chapter.FirstContact => "Am Ende die Drehbrücke C halten",
        Chapter.Bridgehead => "Zwei offene Übergänge sichern",
        Chapter.MonsRetreat => "Höchstens einen Trupp durchlassen",
        _ => Bonus
    };

    public string WinterDate => Id switch
    {
        Chapter.PassAttack => "26. Januar 1915",
        Chapter.Supply => "30.–31. Januar 1915",
        Chapter.Withdrawal => "1.–2. Februar 1915",
        _ => ""
    };

    public string HistorySource => Id switch
    {
        Chapter.LaBoisselle => "Lochnagar Crater Foundation · The Aftermath",
        Chapter.Beaumont => "Regimentsmuseum Neufundland · Karte vom 30. Juli 1916",
        Chapter.Longueval => "Geschichte der 9. schottischen Division, S. 120–124",
        Chapter.Serre when !Training => "Sheffield City Archives, S. 4–5",
        Chapter.Pozieres => "Australian War Memorial · Blatt 38 und Foto EZ0095",
        Chapter.PassAttack => WinterDate+"   /   Pap, S. 82–83",
        Chapter.Supply => WinterDate+"   /   Schnellers Tagebuch",
        Chapter.Withdrawal => WinterDate+"   /   Tominac, S. 503",
        Chapter.FirstContact => "Regimentsgeschichte IR 84, V. Zeska, S. 58–60",
        Chapter.Bridgehead => "H. C. O’Neill, The Royal Fusiliers, S. 37–40",
        Chapter.MonsRetreat => "H. C. O’Neill, The Royal Fusiliers, S. 39–40",
        _ => ""
    };

    public string History => Id switch
    {
        Chapter.LaBoisselle => "Lochnagar · Im Spiel ist der Kraterboden gesperrt.",
        Chapter.Beaumont => "Die Karte verkürzt die Wege zur Y-Schlucht.",
        Chapter.Longueval => "Die Karte zeigt breitere Schneisen im Delville Wood.",
        Chapter.Serre when !Training => "Railway Hollow · Die drei Grabenziele sind frei gesetzt.",
        Chapter.Pozieres => "Straße nach Bapaume · Die Hausschäden sind geschätzt.",
        Chapter.PassAttack => "Russland räumte den Pass wegen drohender Umfassung. Der Kampf um B mit Gebirgskanone ist eine Spielannahme.",
        Chapter.Supply => "Schneller sah Wagen und Pferde auf der verschneiten Straße. Der Überfall auf die Kolonne ist erfunden.",
        Chapter.Withdrawal => "Die Gruppe Szurmay wich zum Pass zurück. Der Weg der Erschöpften ins Tal ist eine Spielannahme.",
        Chapter.FirstContact => "Das Regiment Nr. 84 rückte auf den Kanal vor.",
        Chapter.Bridgehead => "Zwei britische MG sicherten die Bahnbrücke.",
        Chapter.MonsRetreat => "Die Royal Fusiliers wichen nach Mons zurück.",
        _ => ""
    };

    public string Tip(Side side) => (Id,side) switch
    {
        (Chapter.PassAttack,Side.Blue) => "Steige über die Kehre A oder den Waldkamm C auf.",
        (Chapter.PassAttack,_) => "Sichere die Höhe und beobachte den Waldkamm C.",
        (Chapter.Supply,Side.Blue) => "Befiehl den drei Lasttrupps und der Eskorte getrennt.",
        (Chapter.Supply,_) => "Fange zwei Lasttrupps ab oder sperre die Straße bis zum Ende.",
        (Chapter.Withdrawal,Side.Blue) => "T führt die Markierten talwärts. Löse müde Posten an A ab.",
        (Chapter.Withdrawal,_) => "Gehe über C vor. 10 s allein in A genügen zur Einnahme.",
        (Chapter.FirstContact,Side.Blue) => "Besetze die Uferziele, bevor der Dunst weicht.",
        (Chapter.FirstContact,_) => "Öffne C mit einem Pionier oder nimm A und B.",
        (Chapter.Bridgehead,Side.Blue) => "Halte D oder unterbrich den Nachschub vor 20 s.",
        (Chapter.Bridgehead,_) => "Lass am offenen Brückenkopf eine Sicherung zurück.",
        (Chapter.MonsRetreat,Side.Blue) => "Rückzügler wählen, dann T. Die Nachhut sichert D.",
        (Chapter.MonsRetreat,_) => "Die Drehbrücke C ist offen. Die Straße führt zu D.",
        _ => ""
    };

    public string Rule => Id switch
    {
        Chapter.PassAttack => "10 s allein zur Übernahme. Besitz bleibt bestehen. Gebirgskanone als Spielannahme.",
        Chapter.Supply => "Lasttrupps einzeln führen. Nur A → B → Sianki zählt. Zwei Ausfälle entscheiden.",
        Chapter.Withdrawal => "T zum Ungtal. A decken. Bei gleichzeitiger Rettung und Einnahme siegt Russland.",
        Chapter.FirstContact => "6 s allein zur Einnahme. Bei Fristende zählen A, B und C. Bei Gleichstand siegen die Briten.",
        Chapter.Bridgehead => "Deutschland braucht 20 s lang D und einen offenen Brückenkopf. Ein Gegner im Ziel unterbricht die Zeit.",
        Chapter.MonsRetreat => "T führt R nach Mons. Fällt D bei der dritten Rettung, gewinnt Deutschland.",
        _ => ""
    };

    public Zone? Exit => Id switch
    {
        Chapter.Supply => Uschok.Sianki, Chapter.Withdrawal => Uschok.Ungtal,
        Chapter.MonsRetreat => MonsRoad, _ => null
    };
    public string ExitName => Id==Chapter.Supply ? "Sianki" : Id==Chapter.MonsRetreat ? "Mons" : "Ungtal";
}
