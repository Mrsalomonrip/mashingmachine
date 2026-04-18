using Xunit;
using Microsoft.Xna.Framework;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.Tests.Entities.Tanks;

// Concrete subclass for testing — no graphics needed
class TestTank : TankBase
{
    public TestTank() : base(Vector2.Zero) { }
    public override string Name => "TestTank";
    public override TankType Type => TankType.Other;
    public override float CapacityLiters => 10f;
}

public class TankBaseTests
{
    [Fact]
    public void Tank_NewInstance_HasEmptyState()
    {
        var tank = new TestTank();
        Assert.Equal(TankState.Empty, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_MovesFromEmptyToPreparing()
    {
        var tank = new TestTank();
        tank.AdvanceState();
        Assert.Equal(TankState.Preparing, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_CompletesFullCycle()
    {
        var tank = new TestTank();
        // 6 advances should return to Empty
        for (int i = 0; i < 6; i++) tank.AdvanceState();
        Assert.Equal(TankState.Empty, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_FromReady_GoesToCleaning()
    {
        var tank = new TestTank();
        for (int i = 0; i < 4; i++) tank.AdvanceState(); // Empty→Preparing→Brewing→Fermenting→Ready
        Assert.Equal(TankState.Ready, tank.State);
        tank.AdvanceState();
        Assert.Equal(TankState.Cleaning, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_FromCleaning_GoesToEmpty()
    {
        var tank = new TestTank();
        for (int i = 0; i < 5; i++) tank.AdvanceState(); // advance to Cleaning
        Assert.Equal(TankState.Cleaning, tank.State);
        tank.AdvanceState();
        Assert.Equal(TankState.Empty, tank.State);
    }

    [Fact]
    public void Tank_AdvanceState_SetsContentsEmptyAfterCleaning()
    {
        var tank = new TestTank();
        tank.Contents = "Porter Ale";
        tank.CurrentLiters = 25f;
        for (int i = 0; i < 6; i++) tank.AdvanceState(); // full cycle back to Empty
        Assert.Equal("", tank.Contents);
        Assert.Equal(0f, tank.CurrentLiters);
    }
}
