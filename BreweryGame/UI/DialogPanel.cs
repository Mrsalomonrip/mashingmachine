using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;

namespace BreweryGame.UI;

public class DialogPanel : IPanel
{
    private readonly DialogManager _dialogManager;
    private readonly InputManager _input;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;

    public DialogPanel(DialogManager dialogManager, InputManager input)
    {
        _dialogManager = dialogManager;
        _input = input;
    }

    public void Update(GameTime gameTime)
    {
        if (!_dialogManager.IsActive)
            Close();

        // Response selection: 1-3 keys for responses
        for (int i = 0; i < 3; i++)
        {
            if (_input.IsPressed(Keys.D1 + i))
                _dialogManager.SelectResponse(i);
        }

        if (_input.IsPressed(Keys.E))
            Close();
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        if (!_dialogManager.IsActive) return;
        
        _pixel ??= CreatePixel(graphicsDevice);

        var currentNode = _dialogManager.CurrentNode;
        if (currentNode == null) return;

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 140;
        int panelY = h - panelH;
        int padding = 12;

        // Background
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(30, 20, 10, 230));
        // Top border
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(139, 105, 20));

        // Text and response hints (simple colored rectangles as placeholders)
        int responseY = panelY + 80;
        for (int i = 0; i < currentNode.Responses.Count; i++)
        {
            spriteBatch.Draw(_pixel, new Rectangle(padding + i * 60, responseY, 50, 16), new Color(50, 50, 50));
        }

        // Close hint
        spriteBatch.Draw(_pixel, new Rectangle(padding, panelY + panelH - 20, 40, 16), new Color(50, 50, 50));
    }

    public void Close() => IsOpen = false;

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
