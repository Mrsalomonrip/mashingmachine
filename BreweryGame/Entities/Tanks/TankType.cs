namespace BreweryGame.Entities.Tanks;

public enum TankType
{
    MashTun,        // T1–T2 standalone mash tun
    Kettle,         // T1–T2 standalone kettle
    BrewhouseSystem,// T3–T5 integrated multi-vessel brewhouse
    Fermentator,    // Fermentation vessel
    BrightBeerTank, // Aging/maturation vessel
    Other
}
