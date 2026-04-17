using Microsoft.Xna.Framework;

namespace BreweryGame.Entities.Tanks;

public interface ITank
{
    string Name { get; }
    TankState State { get; }
    string Contents { get; set; }
    float CapacityLiters { get; }
    float CurrentLiters { get; set; }
    void AdvanceState();
    Rectangle GetBounds();
}
