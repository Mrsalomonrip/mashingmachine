using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class BuildingSystemTests
{
    private static RoomData GarageRoom => new()
    {
        Id = "garage", Name = "Garaż", GridW = 6, GridH = 5, Cost = 0, XpRequired = 0
    };

    private static EquipmentData SmallTank => new()
    {
        Id = "fermentator_t1", Type = "Fermentator", Tier = 1,
        Name = "Wiaderko", CapacityLiters = 25, BrewingTimeMultiplier = 3.0f,
        GridW = 1, GridH = 1, Cost = 50, XpRequired = 0
    };

    private static EquipmentData BigTank => new()
    {
        Id = "brewhouse_t3", Type = "BrewhouseSystem", Tier = 3,
        Name = "System 2-naczyniowy", CapacityLiters = 1000, BrewingTimeMultiplier = 1.5f,
        GridW = 2, GridH = 2, Cost = 2000, XpRequired = 150
    };

    [Fact]
    public void NewSystem_HasNoPlacedItems()
    {
        var sys = new BuildingSystem(GarageRoom);
        Assert.Empty(sys.PlacedItems);
    }

    [Fact]
    public void CanPlace_ReturnsTrueForEmptyCell()
    {
        var sys = new BuildingSystem(GarageRoom);
        Assert.True(sys.CanPlace(SmallTank, 0, 0));
    }

    [Fact]
    public void CanPlace_ReturnsFalseOutsideBounds()
    {
        var sys = new BuildingSystem(GarageRoom);
        Assert.False(sys.CanPlace(SmallTank, 6, 0));  // x == GridW
        Assert.False(sys.CanPlace(SmallTank, 0, 5));  // y == GridH
    }

    [Fact]
    public void CanPlace_ReturnsFalseWhenCellOccupied()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        Assert.False(sys.CanPlace(SmallTank, 0, 0));
    }

    [Fact]
    public void Place_AddsItemToPlacedList()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        bool ok = sys.Place(SmallTank, 1, 2, economy);
        Assert.True(ok);
        Assert.Single(sys.PlacedItems);
        Assert.Equal(1, sys.PlacedItems[0].GridX);
        Assert.Equal(2, sys.PlacedItems[0].GridY);
    }

    [Fact]
    public void Place_DeductsMoney()
    {
        var economy = new EconomyManager(500f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        Assert.Equal(450f, economy.Wallet);
    }

    [Fact]
    public void Place_ReturnsFalseWhenInsufficientFunds()
    {
        var economy = new EconomyManager(10f);
        var sys = new BuildingSystem(GarageRoom);
        bool ok = sys.Place(SmallTank, 0, 0, economy);
        Assert.False(ok);
        Assert.Empty(sys.PlacedItems);
    }

    [Fact]
    public void Place_MultiCellEquipment_BlocksAllCells()
    {
        var economy = new EconomyManager(5000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(BigTank, 0, 0, economy);
        // All 4 cells (0,0), (1,0), (0,1), (1,1) should be occupied
        Assert.False(sys.CanPlace(SmallTank, 0, 0));
        Assert.False(sys.CanPlace(SmallTank, 1, 0));
        Assert.False(sys.CanPlace(SmallTank, 0, 1));
        Assert.False(sys.CanPlace(SmallTank, 1, 1));
        // Cell (2,0) should be free
        Assert.True(sys.CanPlace(SmallTank, 2, 0));
    }

    [Fact]
    public void Remove_FreesGridCells_AndRefundsHalfCost()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy); // costs 50 → wallet 950
        int id = sys.PlacedItems[0].Id;
        sys.Remove(id, economy);             // refunds 25 → wallet 975
        Assert.Empty(sys.PlacedItems);
        Assert.Equal(975f, economy.Wallet);
        Assert.True(sys.CanPlace(SmallTank, 0, 0));
    }

    [Fact]
    public void Move_RelocatesItemToNewPosition()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        int id = sys.PlacedItems[0].Id;
        bool ok = sys.Move(id, 3, 3);
        Assert.True(ok);
        Assert.Equal(3, sys.PlacedItems[0].GridX);
        Assert.Equal(3, sys.PlacedItems[0].GridY);
    }

    [Fact]
    public void Move_ReturnsFalseWhenTargetOccupied()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 0, 0, economy);
        sys.Place(SmallTank, 2, 2, economy);
        int id = sys.PlacedItems[0].Id;
        bool ok = sys.Move(id, 2, 2);
        Assert.False(ok);
        Assert.Equal(0, sys.PlacedItems[0].GridX); // unchanged
    }

    [Fact]
    public void SaveAndLoad_RestoresLayout()
    {
        var economy = new EconomyManager(1000f);
        var sys = new BuildingSystem(GarageRoom);
        sys.Place(SmallTank, 1, 2, economy);

        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "layout_test.json");
        sys.SaveLayout(path);

        var registry = CreateRegistryWithSmallTank();
        var sys2 = new BuildingSystem(GarageRoom);
        sys2.LoadLayout(path, registry);

        Assert.Single(sys2.PlacedItems);
        Assert.Equal("fermentator_t1", sys2.PlacedItems[0].Equipment.Id);
        Assert.Equal(1, sys2.PlacedItems[0].GridX);
        Assert.Equal(2, sys2.PlacedItems[0].GridY);
    }

    private static EquipmentRegistry CreateRegistryWithSmallTank()
    {
        var eqJson = """
            [{ "id": "fermentator_t1", "type": "Fermentator", "tier": 1,
               "name": "Wiaderko", "capacity_liters": 25, "brewing_time_multiplier": 3.0,
               "grid_w": 1, "grid_h": 1, "cost": 50, "xp_required": 0 }]
            """;
        var rmJson = """
            [{ "id": "garage", "name": "Garaż", "grid_w": 6, "grid_h": 5,
               "cost": 0, "xp_required": 0 }]
            """;
        var eqPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "eq_reg.json");
        var rmPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rm_reg.json");
        System.IO.File.WriteAllText(eqPath, eqJson);
        System.IO.File.WriteAllText(rmPath, rmJson);
        return new EquipmentRegistry(eqPath, rmPath);
    }
}
