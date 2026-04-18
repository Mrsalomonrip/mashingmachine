using Microsoft.Xna.Framework;

namespace BreweryGame.Entities.Tanks;

public interface ITank
{
    string Name { get; }
    TankType Type { get; }
    TankState State { get; }
    ProductType Product { get; set; }
    string Contents { get; set; }  // Beer style (e.g., "Porter Ale")
    float CapacityLiters { get; }
    float CurrentLiters { get; set; }
    bool AdditivesSkipped { get; set; }
    void AdvanceState();
    void SetState(TankState newState);
    Rectangle GetBounds();
}
