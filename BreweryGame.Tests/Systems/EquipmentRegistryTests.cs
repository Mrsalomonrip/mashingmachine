using System.IO;
using BreweryGame.Entities.Tanks;
using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class EquipmentRegistryTests
{
    private static string WriteTemp(string name, string json)
    {
        var path = Path.Combine(Path.GetTempPath(), name);
        File.WriteAllText(path, json);
        return path;
    }

    private static string MinimalEquipmentJson => """
        [
          { "id": "fermentator_t1", "type": "Fermentator", "tier": 1,
            "name": "Wiaderko", "capacity_liters": 25, "brewing_time_multiplier": 3.0,
            "grid_w": 1, "grid_h": 1, "cost": 50, "xp_required": 0 }
        ]
        """;

    private static string MinimalRoomsJson => """
        [
          { "id": "garage", "name": "Garaż", "grid_w": 6, "grid_h": 5,
            "cost": 0, "xp_required": 0 }
        ]
        """;

    [Fact]
    public void LoadsEquipment_FromJson()
    {
        var eq = WriteTemp("eq.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Single(reg.AllEquipment);
        Assert.Equal("fermentator_t1", reg.AllEquipment[0].Id);
    }

    [Fact]
    public void GetById_ReturnsCorrectEquipment()
    {
        var eq = WriteTemp("eq2.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm2.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        var item = reg.GetById("fermentator_t1");
        Assert.NotNull(item);
        Assert.Equal(25f, item!.CapacityLiters);
    }

    [Fact]
    public void GetById_ReturnsNullForUnknownId()
    {
        var eq = WriteTemp("eq3.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm3.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Null(reg.GetById("does_not_exist"));
    }

    [Fact]
    public void LoadsRooms_FromJson()
    {
        var eq = WriteTemp("eq4.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm4.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Single(reg.AllRooms);
        Assert.Equal("garage", reg.AllRooms[0].Id);
        Assert.Equal(6, reg.AllRooms[0].GridW);
    }

    [Fact]
    public void EquipmentType_ParsedCorrectly()
    {
        var eq = WriteTemp("eq5.json", MinimalEquipmentJson);
        var rm = WriteTemp("rm5.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        Assert.Equal(EquipmentType.Fermentator, reg.AllEquipment[0].AsEquipmentType());
    }

    [Fact]
    public void GetById_ReturnsTankTypeForFermentators()
    {
        var eq = WriteTemp("eq_tank.json", """
            [{ "id": "fermentator_t1", "type": "Fermentator", "tier": 1,
               "name": "Wiaderko", "capacity_liters": 25, "brewing_time_multiplier": 3.0,
               "grid_w": 1, "grid_h": 1, "cost": 50, "xp_required": 0,
               "tank_type": "Fermentator", "brew_equipment_type": null }]
            """);
        var rm = WriteTemp("rm_tank.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        var fermentator = reg.GetById("fermentator_t1");
        Assert.NotNull(fermentator);
        Assert.Equal(TankType.Fermentator, fermentator!.TankType);
        Assert.Null(fermentator.BrewEquipmentType);
    }

    [Fact]
    public void GetById_ReturnsBrewEquipmentTypeForMashTun()
    {
        var eq = WriteTemp("eq_brew.json", """
            [{ "id": "mashtun_t1", "type": "MashTun", "tier": 1,
               "name": "Garnek", "capacity_liters": 20, "brewing_time_multiplier": 3.0,
               "grid_w": 1, "grid_h": 1, "cost": 100, "xp_required": 0,
               "tank_type": null, "brew_equipment_type": "MashTun" }]
            """);
        var rm = WriteTemp("rm_brew.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        var mashtun = reg.GetById("mashtun_t1");
        Assert.NotNull(mashtun);
        Assert.Null(mashtun!.TankType);
        Assert.Equal(BrewEquipmentType.MashTun, mashtun.BrewEquipmentType);
    }

    [Fact]
    public void GetById_ReturnNullForModifierEquipment()
    {
        var eq = WriteTemp("eq_mod.json", """
            [{ "id": "filling_t1", "type": "FillingLine", "tier": 1,
               "name": "Rozlew", "capacity_liters": 0, "brewing_time_multiplier": 1.0,
               "grid_w": 1, "grid_h": 1, "cost": 80, "xp_required": 0,
               "tank_type": null, "brew_equipment_type": null }]
            """);
        var rm = WriteTemp("rm_mod.json", MinimalRoomsJson);
        var reg = new EquipmentRegistry(eq, rm);

        var filling = reg.GetById("filling_t1");
        Assert.NotNull(filling);
        Assert.Null(filling!.TankType);
        Assert.Null(filling.BrewEquipmentType);
    }
}
