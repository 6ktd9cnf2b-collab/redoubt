namespace Redoubt;

public enum Facility { Lookout, Depot, Hospital }

public readonly record struct HousePost(Facility Function, Cell Cell, Side? Side=null, int Progress=0)
{
    public const int Duration=5*Battle.TicksPerSecond;
    public bool Active => Progress==Duration;
    public string Name => Function switch
    {
        Facility.Lookout=>"Beobachtungsposten", Facility.Depot=>"Munitionsdepot", _=>"Feldlazarett"
    };
    public string Effect => Function switch
    {
        Facility.Lookout=>"Besatzung sieht 2 Felder weiter",
        Facility.Depot=>"+2 Munition je Lieferung",
        _=>"Sanitäter und Patient bis 3 Felder · 8 LP/s"
    };
}

public partial record BattleView
{
    public IReadOnlyList<HousePost> Facilities { get; init; }=[];
    public bool UnlimitedAmmunition => UnlimitedSupply && !Options.Facilities;
}

public sealed partial class Battle
{
    private HousePost[] posts=[];

    private void CreateFacilities()
    {
        var sites=Map.Sites;
        posts=[new(Facility.Lookout,sites.Lookout),new(Facility.Depot,sites.Depot),new(Facility.Hospital,sites.Hospital)];
        foreach (var post in posts) houses.TryAdd(post.Cell,Buildings.HouseHealth);
    }

    private readonly Dictionary<Cell,(int Id,int Since)> occupants=[];

    private bool HoldsPost(Piece p,Cell at) => p.Garrisoned && p.Cell==at && p.Kind.Captures() && !p.Carrier &&
        p.Assignment is not AmbushOrder && houses.GetValueOrDefault(at)>0;

    private HousePost PostState(HousePost post)
    {
        if (!occupants.TryGetValue(post.Cell,out var seat) ||
            !pieces.TryGetValue(seat.Id,out var unit) || !HoldsPost(unit,post.Cell)) return post;
        return post with { Side=unit.Side, Progress=Math.Min(HousePost.Duration,Tick-seat.Since) };
    }

    private HousePost[] VisibleFacilities(Side side,Piece[] contacts)
    {
        if (!Options.Facilities) return [];
        var result=new HousePost[posts.Length];
        foreach (var post in posts)
        {
            var state=PostState(post);
            result[(int)post.Function]=state.Side==side || contacts.Any(p=>p.Garrisoned && p.Cell==post.Cell)
                ? state : post;
        }
        return result;
    }

    private void CheckFacilities()
    {
        foreach (var (cell,seat) in occupants)
            if (!pieces.TryGetValue(seat.Id,out var p) || !HoldsPost(p,cell))
            {
                occupants.Remove(cell);
                if (p?.Lookout==true) pieces[p.Id]=p with { Lookout=false };
            }
    }

    private void UpdateFacilities()
    {
        CheckFacilities();
        foreach (var post in posts)
        {
            if (!occupants.ContainsKey(post.Cell) &&
                pieces.Values.FirstOrDefault(p=>HoldsPost(p,post.Cell)) is { } unit)
                occupants.Add(post.Cell,(unit.Id,Tick));
            if (post.Function==Facility.Lookout && PostState(post).Active)
            {
                var guard=pieces[occupants[post.Cell].Id];
                if (!guard.Lookout) pieces[guard.Id]=guard with { Lookout=true };
            }
        }
    }

    private bool Controls(Facility facility,Side side) => Options.Facilities &&
        PostState(posts[(int)facility]) is { Active:true } post && post.Side==side;

    private bool AtHospital(Piece medic,Piece patient)
    {
        if (!Controls(Facility.Hospital,medic.Side)) return false;
        var site=posts[(int)Facility.Hospital].Cell;
        return medic.Cell.Within(site,3) && patient.Cell.Within(site,3);
    }
}
