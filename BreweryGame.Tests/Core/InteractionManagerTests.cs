using Xunit;
using BreweryGame.Core;

namespace BreweryGame.Tests.Core;

public class InteractionManagerTests
{
    [Fact]
    public void HandleTriggerEnter_KnownZone_InvokesHandler()
    {
        var manager = new InteractionManager();
        bool called = false;
        manager.RegisterTrigger("zone_a", () => called = true);

        manager.HandleTriggerEnter("zone_a");

        Assert.True(called);
    }

    [Fact]
    public void HandleTriggerEnter_UnknownZone_DoesNotThrow()
    {
        var manager = new InteractionManager();
        // Should silently ignore unknown zones
        var exception = Record.Exception(() => manager.HandleTriggerEnter("unknown_zone"));
        Assert.Null(exception);
    }

    [Fact]
    public void HandleTriggerExit_KnownZone_InvokesExitHandler()
    {
        var manager = new InteractionManager();
        bool exitCalled = false;
        manager.RegisterTrigger("zone_a", () => { }, () => exitCalled = true);

        manager.HandleTriggerExit("zone_a");

        Assert.True(exitCalled);
    }
}
