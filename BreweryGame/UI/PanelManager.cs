using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BreweryGame.Core;

namespace BreweryGame.UI;

public class PanelManager
{
    private readonly InputManager _input;
    private IPanel? _activePanel;

    public bool HasOpenPanel => _activePanel?.IsOpen ?? false;
    public IPanel? ActivePanel => (_activePanel?.IsOpen ?? false) ? _activePanel : null;

    public PanelManager(InputManager input)
    {
        _input = input;
    }

    public void Open(IPanel panel)
    {
        _activePanel = panel;
        _input.IsBlocked = true;
    }

    public void CloseAll()
    {
        _activePanel?.Close();
        _activePanel = null;
        _input.IsBlocked = false;
    }

    public void Update(GameTime gameTime)
    {
        if (_activePanel == null) return;
        if (!_activePanel.IsOpen)
        {
            CloseAll();
            return;
        }
        _activePanel.Update(gameTime);
        // Panel may have closed during its own Update (e.g. E key or dialog ended)
        if (_activePanel != null && !_activePanel.IsOpen)
            CloseAll();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        if (_activePanel == null || !_activePanel.IsOpen) return;

        // Second spriteBatch pass — no camera matrix, always screen-space
        spriteBatch.Begin();
        _activePanel.Draw(spriteBatch, graphicsDevice);
        spriteBatch.End();
    }
}
