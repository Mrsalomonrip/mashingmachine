namespace BreweryGame.Entities.Tanks;

/// <summary>
/// Represents the type of product in a tank at any given stage of production.
/// </summary>
public enum ProductType
{
    Empty,       // Tank is empty
    Mash,        // Mashed grain (from masher, going to kettle)
    Wort,        // Unfermented beer (from kettle, going to fermentor)
    YoungBeer,   // Fermented but not mature (from fermentor, going to bright beer tank)
    FinishedBeer // Mature, ready-to-bottle beer (final product)
}
