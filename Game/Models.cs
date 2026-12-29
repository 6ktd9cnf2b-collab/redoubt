using Godot;
using Redoubt;
using System.Collections.Generic;
using Side = Redoubt.Side;

// Static structures and aircraft share one vertex-coloured mesh for each type and side.
internal sealed partial class Models
{
    // Matches the centre of the envelope in art/works.py and Field.gdshader.
    internal const float Altitude = 2.37f;
    private readonly record struct ModelKey(Kind? Type, Side Team, FigureMesh.Quality Quality,
        int Variant, Condition Damage, bool Occupied, bool Winter, bool Packed, bool French, bool NimyModel);
    private readonly Dictionary<ModelKey, Mesh> cache = [];
    private readonly ShaderMaterial finish = FieldMaterial();
    private readonly ShaderMaterial gold = FieldMaterial(german:true);
    private readonly ShaderMaterial garrison = FieldMaterial(open:true);

    internal static ShaderMaterial FieldMaterial(bool german=false,bool open=false)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Field.gdshader") };
        material.SetShaderParameter("gold_team",german);
        material.SetShaderParameter("open_windows",open);
        material.SetShaderParameter("wood_map",Workshop.Bake("Timber"));
        material.SetShaderParameter("cloth_map",Workshop.Bake("Linen"));
        return material;
    }

    // A null kind selects an unowned village house. Variant is the facade
    // style for houses and the bit mask of connected edges for barriers.
    public Mesh Get(Kind? type, Side side, FigureMesh.Quality quality, int variant = 0,
        Condition damage = Condition.Intact, bool occupied = false, bool winter = false, bool packed = false,
        bool french = false, bool nimy = false)
    {
        var team = type?.Barrier() == true || type == null ? Side.Blue : side;
        bool nimyModel = nimy && (type==null || type==Kind.Nest && damage!=Condition.Ruin);
        var key = new ModelKey(type,team,quality,variant,damage,occupied,winter,packed,french,nimyModel);
        if (cache.TryGetValue(key, out var existing))
            return existing;
        if (type==Kind.Barracks)
            return cache[key] = Barracks(side,quality,damage);
        // A single surface per LOD. Window glass is folded away by the vertex
        // shader, keeping the opening aligned with Garrison.Window.
        int level = (int)quality;
        string asset = type switch
        {
            null when nimyModel => $"NimyHouse{variant}L{level}_{(int)damage}",
            null when winter => $"LogHut{variant}L{level}_{(int)damage}",
            null => $"House{variant}L{level}_{(int)damage}",
            Kind.Field when french => (damage==Condition.Ruin ? "French75Ruin" : "French75")+level,
            Kind.Light when winter => (packed ? "GunSledge" : "MountainGun")+level,
            Kind.HQ => $"Staff{level}_{(int)damage}",
            Kind.Factory => $"Factory{level}_{(int)damage}",
            Kind.Airfield => $"Hangar{level}_{(int)damage}",
            Kind.Biplane => $"Biplane{side}{level}",
            Kind.Nest when nimyModel => $"NimyNest{side}{level}",
            Kind.Light or Kind.Field or Kind.Heavy or Kind.Nest =>
                $"{type}{side}{(damage==Condition.Ruin ? "Ruin" : "")}{level}",
            Kind.Balloon => damage==Condition.Ruin ? $"BalloonRuin{level}" : $"Balloon{side}{level}",
            Kind.Wire or Kind.Sandbags =>
                damage==Condition.Ruin ? $"{type}Ruin{level}" : $"{type}{variant}L{level}",
            _ => throw new System.ArgumentException($"Unbekanntes Modell {type}")
        };
        return cache[key] = Workshop.WithMaterial(asset,occupied ? garrison :
            team==Side.Gold ? gold : finish);
    }
}
