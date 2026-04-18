using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class InventoryManagerTests
{
    [Fact]
    public void ConsumeIngredient_ReturnsFalseWhenInsufficient()
    {
        var inventory = new InventoryManager();
        inventory.AddIngredient(IngredientType.Slod, 5);

        // Try to consume more than available
        bool result = inventory.ConsumeIngredient(IngredientType.Slod, 10);

        Assert.False(result);
        Assert.Equal(5, inventory.GetIngredient(IngredientType.Slod)); // stock unchanged
    }

    [Fact]
    public void AddFinishedBeer_AccumulatesCorrectly()
    {
        var inventory = new InventoryManager();

        // Add same style twice
        inventory.AddFinishedBeer("Porter", 10.5f);
        inventory.AddFinishedBeer("Porter", 15.3f);

        // Verify total liters
        Assert.Equal(25.8f, inventory.GetFinishedBeer("Porter"), precision: 1);
    }

    [Fact]
    public void ConsumeFinishedBeer_DeductsCorrectly()
    {
        var inventory = new InventoryManager();

        // Add and then consume
        inventory.AddFinishedBeer("IPA", 50f);
        bool result = inventory.ConsumeFinishedBeer("IPA", 20f);

        Assert.True(result);
        Assert.Equal(30f, inventory.GetFinishedBeer("IPA"));
    }
}
