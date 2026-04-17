using System;
using System.Collections.Generic;

namespace BreweryGame.Core;

public class InteractionManager
{
    private readonly Dictionary<string, Action> _enterHandlers = new();
    private readonly Dictionary<string, Action> _exitHandlers = new();

    public void RegisterTrigger(string zoneId, Action onEnter, Action? onExit = null)
    {
        _enterHandlers[zoneId] = onEnter;
        if (onExit != null) _exitHandlers[zoneId] = onExit;
    }

    public void HandleTriggerEnter(string zoneId)
    {
        if (_enterHandlers.TryGetValue(zoneId, out var handler))
            handler();
    }

    public void HandleTriggerExit(string zoneId)
    {
        if (_exitHandlers.TryGetValue(zoneId, out var handler))
            handler();
    }
}
