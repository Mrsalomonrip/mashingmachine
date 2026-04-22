using System.Collections.Generic;
using BreweryGame.Entities.Tanks;
using Microsoft.Xna.Framework;

namespace BreweryGame.Systems;

public class BreweryLayout
{
    /// <summary>
    /// Full snapshot of all brewery tanks. Saved on scene exit, restored on entry.
    /// Empty = first visit, BreweryScene will populate with defaults.
    /// </summary>
    public List<SavedTank> SavedTanks { get; } = new();

    public bool HasSavedState => SavedTanks.Count > 0;

    public void Save(IEnumerable<SavedTank> tanks)
    {
        SavedTanks.Clear();
        SavedTanks.AddRange(tanks);
    }
}

public record SavedTank(
    string     TankClass,
    Vector2    Position,
    TankState  State,
    ProductType Product,
    string     Contents,
    float      CurrentLiters,
    float      StateTimer,
    bool       AdditivesSkipped
);
