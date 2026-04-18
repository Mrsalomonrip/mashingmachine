namespace BreweryGame.Entities.Tanks;

/// <summary>
/// Represents the type of tank - determines its role in the production chain.
/// </summary>
public enum TankType
{
    Kettle,         // Brewing vessel - creates wort
    Fermentor,      // Fermentation vessel - converts wort to young beer
    BrightBeerTank, // Aging/maturation vessel - converts young beer to finished beer
    Other           // Generic tank (for future use)
}
