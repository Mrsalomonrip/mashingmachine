namespace BreweryGame.Entities.Tanks;

/// <summary>
/// Identifies the role of a tank or piece of brewing equipment in the production chain.
/// MashTun/Kettle are T1–T2 standalone vessels; BrewhouseSystem covers T3–T5 integrated units.
/// </summary>
public enum TankType
{
    MashTun,        // T1–T2 standalone mash tun
    Kettle,         // T1–T2 standalone kettle
    BrewhouseSystem, // T3–T5 integrated multi-vessel brewhouse
    Fermentator,    // Fermentation vessel
    BrightBeerTank, // Aging/maturation vessel
    Other
}
