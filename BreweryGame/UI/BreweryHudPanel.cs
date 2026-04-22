using System;
using BreweryGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BreweryGame.UI;

/// <summary>
/// Left-side panel in BreweryScene showing stub buttons for future features.
/// NOT a traditional IPanel — drawn independently, always on screen.
/// Features F1, F2, F3 key bindings for future functionality.
/// </summary>
public class BreweryHudPanel
{
    public Action? OnBuildRequested;

    private readonly InputManager _input;
    private readonly SpriteFont? _font;
    private Texture2D? _pixel;
    private string? _stubMessage;
    private float _stubTimer;

    private static readonly Color BackgroundColor = new Color(20, 15, 10, 200);
    private static readonly Color BorderColor = new Color(139, 105, 20);
    private static readonly Color TextColor = new Color(220, 200, 140);
    private static readonly Color MessageColor = new Color(255, 200, 100);

    private const int PanelWidth = 100;
    private const int PanelHeight = 80;
    private const int BorderThickness = 2;
    private const float StubMessageDuration = 2.0f;

    private readonly UIButton[] _buttons;

    public BreweryHudPanel(InputManager input, SpriteFont? font)
    {
        _input = input;
        _font = font;

        // Define button bounds (screen-space, top-left anchored)
        _buttons = new[]
        {
            new UIButton(new Rectangle(5, 5, PanelWidth - 10, 20), "[F1] Buduj"),
            new UIButton(new Rectangle(5, 28, PanelWidth - 10, 20), "[F2] Magazyn"),
            new UIButton(new Rectangle(5, 51, PanelWidth - 10, 20), "[F3] Statyst")
        };
    }

    public void Update(GameTime gameTime)
    {
        // Decrement stub message timer
        if (_stubTimer > 0)
        {
            _stubTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_stubTimer <= 0)
                _stubMessage = null;
        }

        // Check F1, F2, F3 keys (only if input is not blocked)
        if (!_input.IsBlocked)
        {
            if (_input.IsPressed(Keys.F1))
                OnBuildRequested?.Invoke();
            else if (_input.IsPressed(Keys.F2))
                ShowStubMessage();
            else if (_input.IsPressed(Keys.F3))
                ShowStubMessage();
        }

        // Check mouse clicks on buttons
        var mousePos = _input.MousePosition;
        if (_buttons[0].IsClicked(mousePos, _input))
            OnBuildRequested?.Invoke();
        for (int i = 1; i < _buttons.Length; i++)
        {
            if (_buttons[i].IsClicked(mousePos, _input))
                ShowStubMessage();
        }
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        if (_font == null)
            return;

        _pixel ??= CreatePixel(graphicsDevice);

        // Start a new spriteBatch pass for screen-space drawing
        spriteBatch.Begin();

        // Draw panel background
        var panelBounds = new Rectangle(0, 0, PanelWidth, PanelHeight);
        spriteBatch.Draw(_pixel, panelBounds, BackgroundColor);

        // Draw right border
        var rightBorder = new Rectangle(PanelWidth - BorderThickness, 0, BorderThickness, PanelHeight);
        spriteBatch.Draw(_pixel, rightBorder, BorderColor);

        // Draw button labels
        if (_font != null)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                var button = _buttons[i];
                var textPos = new Vector2(button.Bounds.X + 2, button.Bounds.Y + 3);
                spriteBatch.DrawString(_font, button.Label, textPos, TextColor);
            }
        }

        // Draw stub message if active
        if (!string.IsNullOrEmpty(_stubMessage) && _font != null)
        {
            var messagePos = new Vector2(PanelWidth + 10, 10);
            spriteBatch.DrawString(_font, _stubMessage, messagePos, MessageColor);
        }

        spriteBatch.End();
    }

    private void ShowStubMessage()
    {
        _stubMessage = "Dostepne wkrotce";
        _stubTimer = StubMessageDuration;
    }

    private Texture2D CreatePixel(GraphicsDevice graphicsDevice)
    {
        var pixel = new Texture2D(graphicsDevice, 1, 1);
        pixel.SetData(new[] { Color.White });
        return pixel;
    }
}
