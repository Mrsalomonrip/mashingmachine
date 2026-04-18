using System.Text.Json.Serialization;

namespace BreweryGame.Systems;

/// <summary>
/// Brewing equipment types (mashing/boiling equipment, not fermentation tanks).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BrewEquipmentType
{
    MashTun,
    Kettle,
    BrewhouseSystem
}
