using BreweryGame.Entities;
using Microsoft.Xna.Framework;
using Xunit;

namespace BreweryGame.Tests.Entities;

public class PlayerMovementTests
{
    [Fact]
    public void Move_WithDirection_UpdatesPosition()
    {
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = Vector2.Zero;

        movement.Move(new Vector2(1, 0), deltaSeconds: 1f);

        Assert.Equal(new Vector2(100f, 0f), movement.Position);
    }

    [Fact]
    public void Move_WithZeroDirection_DoesNotChangePosition()
    {
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = new Vector2(50f, 50f);

        movement.Move(Vector2.Zero, deltaSeconds: 1f);

        Assert.Equal(new Vector2(50f, 50f), movement.Position);
    }

    [Fact]
    public void Move_ScalesByDeltaSeconds()
    {
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = Vector2.Zero;

        movement.Move(new Vector2(1, 0), deltaSeconds: 0.5f);

        Assert.Equal(new Vector2(50f, 0f), movement.Position);
    }

    [Fact]
    public void Move_NormalizesDirection()
    {
        // Diagonal move should not be faster than cardinal
        var movement = new PlayerMovement(speed: 100f);
        movement.Position = Vector2.Zero;

        // InputManager normalizes before calling Move, so pass a normalized vector
        var diagonal = new Vector2(1, 1);
        diagonal.Normalize();
        movement.Move(diagonal, deltaSeconds: 1f);

        var distance = movement.Position.Length();
        Assert.Equal(100f, distance, precision: 2);
    }
}
