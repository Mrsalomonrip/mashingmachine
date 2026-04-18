using System.Text.Json.Serialization;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.Systems;

public class EquipmentData
{
    public string Id { get; init; } = "";
    public string Type { get; init; } = "";  // maps to EquipmentType enum
    public int Tier { get; init; }
    public string Name { get; init; } = "";
    public float CapacityLiters { get; init; }
    public float BrewingTimeMultiplier { get; init; } = 1.0f;
    public int GridW { get; init; } = 1;
    public int GridH { get; init; } = 1;
    public int Cost { get; init; }
    public int XpRequired { get; init; }
    public float ThroughputLitersPerHour { get; init; }
    public float ReputationBonusPct { get; init; }
    public float SellPriceBonusPct { get; init; }
    public TankType? TankType { get; init; }
    public BrewEquipmentType? BrewEquipmentType { get; init; }

    public EquipmentType AsEquipmentType() =>
        System.Enum.Parse<EquipmentType>(Type, ignoreCase: true);
}

public class RoomData
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int GridW { get; init; }
    public int GridH { get; init; }
    public int Cost { get; init; }
    public int XpRequired { get; init; }
}
