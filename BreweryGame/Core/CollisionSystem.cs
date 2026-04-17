using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace BreweryGame.Core;

public class CollisionSystem
{
    private List<Rectangle> _walls = new();
    private Dictionary<string, Rectangle> _triggers = new();
    private Dictionary<string, bool> _triggerState = new();

    public event System.Action<string>? OnTriggerEnter;
    public event System.Action<string>? OnTriggerStay;
    public event System.Action<string>? OnTriggerExit;

    public void AddWall(Rectangle wall) => _walls.Add(wall);

    public void AddTrigger(string id, Rectangle trigger)
    {
        _triggers[id] = trigger;
        _triggerState[id] = false;
    }

    public bool CheckCollision(Rectangle playerBounds)
    {
        foreach (var wall in _walls)
            if (playerBounds.Intersects(wall))
                return true;

        return false;
    }

    public void UpdateTriggers(Rectangle playerBounds)
    {
        foreach (var (id, trigger) in _triggers)
        {
            bool isInside = playerBounds.Intersects(trigger);
            bool wasInside = _triggerState[id];

            if (isInside && !wasInside)
                OnTriggerEnter?.Invoke(id);
            else if (isInside && wasInside)
                OnTriggerStay?.Invoke(id);
            else if (!isInside && wasInside)
                OnTriggerExit?.Invoke(id);

            _triggerState[id] = isInside;
        }
    }

    public void Clear()
    {
        _walls.Clear();
        _triggers.Clear();
        _triggerState.Clear();
    }

    public int GetWallCount() => _walls.Count;

    public int GetTriggerCount() => _triggers.Count;
}
