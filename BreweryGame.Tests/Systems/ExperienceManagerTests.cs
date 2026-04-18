using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class ExperienceManagerTests
{
    [Fact]
    public void NewManager_StartsAtZeroXpLevelOne()
    {
        var xp = new ExperienceManager();
        Assert.Equal(0, xp.TotalXp);
        Assert.Equal(1, xp.Level);
    }

    [Fact]
    public void AddXp_AccumulatesCorrectly()
    {
        var xp = new ExperienceManager();
        xp.AddXp(30);
        xp.AddXp(25);
        Assert.Equal(55, xp.TotalXp);
    }

    [Fact]
    public void Level_AdvancesAt50Xp()
    {
        var xp = new ExperienceManager();
        xp.AddXp(50);
        Assert.Equal(2, xp.Level);
    }

    [Fact]
    public void Level_ReachesMaxAt2500Xp()
    {
        var xp = new ExperienceManager();
        xp.AddXp(2500);
        Assert.Equal(6, xp.Level);
    }

    [Fact]
    public void Level_DoesNotExceedSix()
    {
        var xp = new ExperienceManager();
        xp.AddXp(99999);
        Assert.Equal(6, xp.Level);
    }

    [Fact]
    public void IsEquipmentUnlocked_TrueWhenXpSufficient()
    {
        var xp = new ExperienceManager();
        xp.AddXp(100);
        Assert.True(xp.IsEquipmentUnlocked(100));
    }

    [Fact]
    public void IsEquipmentUnlocked_FalseWhenXpInsufficient()
    {
        var xp = new ExperienceManager();
        xp.AddXp(50);
        Assert.False(xp.IsEquipmentUnlocked(100));
    }

    [Fact]
    public void IsEquipmentUnlocked_TrueForZeroRequirement()
    {
        var xp = new ExperienceManager();
        Assert.True(xp.IsEquipmentUnlocked(0));
    }

    [Fact]
    public void Level_StaysAtOneBeforeThreshold()
    {
        var xp = new ExperienceManager();
        xp.AddXp(49);
        Assert.Equal(1, xp.Level);
    }

    [Fact]
    public void AddXp_IgnoresZero()
    {
        var xp = new ExperienceManager();
        xp.AddXp(0);
        Assert.Equal(0, xp.TotalXp);
    }

    [Fact]
    public void AddXp_IgnoresNegative()
    {
        var xp = new ExperienceManager();
        xp.AddXp(-10);
        Assert.Equal(0, xp.TotalXp);
    }

    [Fact]
    public void LevelLabel_ReturnsCorrectPolishName()
    {
        var xp = new ExperienceManager();
        Assert.Equal("Hobbysta", xp.LevelLabel);
        xp.AddXp(2500);
        Assert.Equal("Mistrz Piwowarstwa", xp.LevelLabel);
    }
}
