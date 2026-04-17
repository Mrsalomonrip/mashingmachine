using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Entities.Tanks;

namespace BreweryGame.Core;

public class TankManager
{
    private readonly List<(ITank Tank, string ZoneId)> _tanks = new();

    public void Add(ITank tank, string triggerZoneId)
        => _tanks.Add((tank, triggerZoneId));

    public ITank? GetByZone(string triggerZoneId)
        => _tanks.FirstOrDefault(t => t.ZoneId == triggerZoneId).Tank;

    public void LoadContent(ContentManager content)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.LoadContent(content);
    }

    public IEnumerable<ITank> GetAllTanks() => _tanks.Select(t => t.Tank);

    public void Draw(SpriteBatch spriteBatch)
    {
        foreach (var (tank, _) in _tanks)
            if (tank is TankBase tb) tb.Draw(spriteBatch);
    }
}
