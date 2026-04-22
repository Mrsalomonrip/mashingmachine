using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using BreweryGame.Core;

namespace BreweryGame.UI;

public class DialogPanel : IPanel
{
    private readonly DialogManager _dialogManager;
    private readonly InputManager _input;
    private readonly SpriteFont _font;
    private Texture2D? _pixel;

    public bool IsOpen { get; private set; } = true;
    public bool HandledClick { get; private set; }

    public DialogPanel(DialogManager dialogManager, InputManager input, SpriteFont font)
    {
        _dialogManager = dialogManager;
        _input = input;
        _font = font;
    }

    public void Update(GameTime gameTime)
    {
        if (!_dialogManager.IsActive)
        {
            Close();
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            if (_input.IsPressed(Keys.D1 + i))
                _dialogManager.SelectResponse(i);
        }

        if (_input.IsPressed(Keys.E))
        {
            var currentNode = _dialogManager.CurrentNode;
            if (currentNode?.Ending != null)
                _dialogManager.AcknowledgeEnding();
            Close();
        }
    }

    public void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        if (!_dialogManager.IsActive) return;

        var currentNode = _dialogManager.CurrentNode;
        if (currentNode == null) return;

        _pixel ??= CreatePixel(graphicsDevice);

        int w = graphicsDevice.Viewport.Width;
        int h = graphicsDevice.Viewport.Height;
        int panelH = 150;
        int panelY = h - panelH;
        int padding = 14;

        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, panelH), new Color(20, 12, 5, 240));
        spriteBatch.Draw(_pixel, new Rectangle(0, panelY, w, 2), new Color(180, 130, 30));

        spriteBatch.DrawString(_font, "Barman", new Vector2(padding, panelY + 8), new Color(220, 180, 60));

        string wrapped = WrapText(_font, currentNode.Text, w - padding * 2);
        spriteBatch.DrawString(_font, wrapped, new Vector2(padding, panelY + 28), Color.White);

        int responseY = panelY + panelH - 50;
        for (int i = 0; i < currentNode.Responses.Count; i++)
        {
            string label = $"[{i + 1}] {currentNode.Responses[i].Text}";
            spriteBatch.DrawString(_font, label, new Vector2(padding + i * 250, responseY), new Color(160, 220, 160));
        }

        string closeHint = currentNode.Ending != null ? "[E] Zamknij" : "[E] Zamknij";
        spriteBatch.DrawString(_font, closeHint, new Vector2(padding, panelY + panelH - 20), new Color(140, 140, 140));
    }

    public void Close() => IsOpen = false;

    private static string WrapText(SpriteFont font, string text, float maxWidth)
    {
        var words = text.Split(' ');
        var result = new System.Text.StringBuilder();
        float lineWidth = 0;
        float spaceWidth = 4;
        try { spaceWidth = font.MeasureString(" ").X; } catch { }

        foreach (var word in words)
        {
            float wordWidth = 0;
            try { wordWidth = font.MeasureString(word).X; } catch { wordWidth = word.Length * 8; }

            if (lineWidth + wordWidth > maxWidth && lineWidth > 0)
            {
                result.AppendLine();
                lineWidth = 0;
            }
            if (lineWidth > 0)
            {
                result.Append(' ');
                lineWidth += spaceWidth;
            }
            result.Append(word);
            lineWidth += wordWidth;
        }
        return result.ToString();
    }

    private static Texture2D CreatePixel(GraphicsDevice gd)
    {
        var t = new Texture2D(gd, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
