using Microsoft.Xna.Framework;

namespace BreweryGame.Entities.Tanks;

public interface ITank
{
    string Name { get; }
    TankState State { get; }
    string Contents { get; set; }
    float CapacityLiters { get; }
    float CurrentLiters { get; set; }
    bool AdditivesSkipped { get; set; }
    void AdvanceState();
    void SetState(TankState newState);
    Rectangle GetBounds();
}
