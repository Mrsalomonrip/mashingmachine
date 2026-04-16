using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Xunit;

namespace BreweryGame.Tests.Core;

public class CollisionSystemTests
{
    [Fact]
    public void CheckCollision_PlayerInsideWall_ReturnsTrue()
    {
        var system = new CollisionSystem();
        var wall = new Rectangle(50, 50, 100, 100);
        system.AddWall(wall);

        var playerBounds = new Rectangle(75, 75, 16, 16); // Inside wall
        bool blocked = system.CheckCollision(playerBounds);

        Assert.True(blocked);
    }

    [Fact]
    public void CheckCollision_PlayerOutsideWall_ReturnsFalse()
    {
        var system = new CollisionSystem();
        var wall = new Rectangle(50, 50, 100, 100);
        system.AddWall(wall);

        var playerBounds = new Rectangle(200, 200, 16, 16); // Far from wall
        bool blocked = system.CheckCollision(playerBounds);

        Assert.False(blocked);
    }

    [Fact]
    public void CheckCollision_PlayerTouchingWallEdge_ReturnsTrue()
    {
        var system = new CollisionSystem();
        var wall = new Rectangle(100, 100, 50, 50);
        system.AddWall(wall);

        var playerBounds = new Rectangle(99, 100, 16, 16); // Touching left edge
        bool blocked = system.CheckCollision(playerBounds);

        Assert.True(blocked);
    }

    [Fact]
    public void UpdateTriggers_PlayerEntersTrigger_FiresOnTriggerEnter()
    {
        var system = new CollisionSystem();
        var trigger = new Rectangle(100, 100, 50, 50);
        system.AddTrigger("zone_a", trigger);

        string? firedEvent = null;
        system.OnTriggerEnter += (id) => firedEvent = id;

        var playerBounds = new Rectangle(110, 110, 16, 16);
        system.UpdateTriggers(playerBounds);

        Assert.Equal("zone_a", firedEvent);
    }

    [Fact]
    public void UpdateTriggers_PlayerStaysInTrigger_FiresOnTriggerStay()
    {
        var system = new CollisionSystem();
        var trigger = new Rectangle(100, 100, 50, 50);
        system.AddTrigger("zone_a", trigger);

        var playerBounds = new Rectangle(110, 110, 16, 16);
        system.UpdateTriggers(playerBounds); // Enter

        string? firedEvent = null;
        system.OnTriggerStay += (id) => firedEvent = id;
        system.UpdateTriggers(playerBounds); // Stay in same position

        Assert.Equal("zone_a", firedEvent);
    }

    [Fact]
    public void UpdateTriggers_PlayerExitsTrigger_FiresOnTriggerExit()
    {
        var system = new CollisionSystem();
        var trigger = new Rectangle(100, 100, 50, 50);
        system.AddTrigger("zone_a", trigger);

        var playerBounds = new Rectangle(110, 110, 16, 16);
        system.UpdateTriggers(playerBounds); // Enter

        string? firedEvent = null;
        system.OnTriggerExit += (id) => firedEvent = id;

        playerBounds = new Rectangle(200, 200, 16, 16); // Move far away
        system.UpdateTriggers(playerBounds); // Exit

        Assert.Equal("zone_a", firedEvent);
    }
}
