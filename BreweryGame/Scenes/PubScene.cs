using System;
using System.IO;
using BreweryGame.Core;
using BreweryGame.Entities.NPCs;
using BreweryGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

public class PubScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private Texture2D? _tileset;
    private Texture2D? _player;
    private SpriteFont? _font;
    private Vector2 _playerPos = new(200, 100);
    private const float PlayerSpeed = 100f;
    private const int TileSize = 16;
    private const int MapWidth = 25;
    private const int MapHeight = 18;
    private Texture2D? _pixel;
    private static readonly Rectangle ExitZone = new Rectangle(100, 250, 200, 38);
    private PanelManager? _panelManager;
    private DialogManager? _dialogManager;
    private NPC? _barman;
    private bool _dialogJustClosed = false;

    public event Action<IScene, Vector2?>? OnRequestSceneChange;

    public PubScene(GraphicsDevice graphicsDevice, InputManager input, ContentManager? contentManager = null)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
    }

    public void LoadContent(ContentManager content, Vector2? spawnPoint = null)
    {
        if (spawnPoint.HasValue)
            _playerPos = spawnPoint.Value;

        _tileset = content.Load<Texture2D>("Sprites/tileset-16x16");
        _player = content.Load<Texture2D>("Sprites/player");
        _font = content.Load<SpriteFont>("Fonts/default");
        _panelManager = new PanelManager(_input);
        _dialogManager = new DialogManager();
        _barman = new Barman(new Vector2(160, 120));
        _barman.LoadContent(content, "Sprites/NPCs/barman");

        string barmanJson = File.ReadAllText("Content/Data/barman.json");
        _dialogManager.LoadFromJson(barmanJson);

        _dialogManager.OnDialogEnded += (ending) =>
        {
            _panelManager.CloseAll();
            _dialogJustClosed = true;
        };
    }

    public void Update(GameTime gameTime)
    {
        bool panelWasOpen = _panelManager?.HasOpenPanel ?? false;
        _panelManager?.Update(gameTime);

        if (_dialogJustClosed)
        {
            _dialogJustClosed = false;
            return;
        }

        if (!panelWasOpen && !(_panelManager?.HasOpenPanel ?? false))
        {
            var movement = _input.GetMovementVector();

            if (movement != Vector2.Zero)
            {
                float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
                var barmanBounds = _barman?.GetBounds() ?? Rectangle.Empty;

                // X movement with barman collision
                float newX = MathHelper.Clamp(
                    _playerPos.X + movement.X * PlayerSpeed * dt,
                    0, MapWidth * TileSize - 16);
                var boundsX = new Rectangle((int)newX, (int)_playerPos.Y, 16, 16);
                if (!boundsX.Intersects(barmanBounds))
                    _playerPos.X = newX;

                // Y movement with barman collision
                float newY = MathHelper.Clamp(
                    _playerPos.Y + movement.Y * PlayerSpeed * dt,
                    0, MapHeight * TileSize - 16);
                var boundsY = new Rectangle((int)_playerPos.X, (int)newY, 16, 16);
                if (!boundsY.Intersects(barmanBounds))
                    _playerPos.Y = newY;
            }

            // Interaction with barman
            var playerBounds = new Rectangle((int)_playerPos.X, (int)_playerPos.Y, 16, 16);
            var barmanZone = new Rectangle(
                (_barman?.GetBounds().X ?? 160) - 24,
                (_barman?.GetBounds().Y ?? 120) - 24,
                (_barman?.GetBounds().Width ?? 16) + 48,
                (_barman?.GetBounds().Height ?? 32) + 48);

            if (playerBounds.Intersects(barmanZone))
            {
                if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.E) && _font != null)
                {
                    _dialogManager!.StartDialog("barman");
                    _panelManager!.Open(new DialogPanel(_dialogManager, _input, _font));
                    _dialogJustClosed = false;
                }
            }

            // Exit
            if (_playerPos.X > 100 && _playerPos.X < 300 && _playerPos.Y > 250)
                OnRequestSceneChange?.Invoke(new ExteriorScene(_graphicsDevice, _input), null);
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin();

        _pixel ??= CreatePixel();

        for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
                spriteBatch.Draw(_tileset!,
                    new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize),
                    new Rectangle(0, 0, TileSize, TileSize), Color.White);

        // Blue exit zone overlay
        spriteBatch.Draw(_pixel, ExitZone, new Color(30, 80, 220, 130));

        _barman?.Draw(spriteBatch);
        spriteBatch.Draw(_player!, _playerPos, null, Color.White);

        // Hint when near barman
        if (_font != null && !(_panelManager?.HasOpenPanel ?? false))
        {
            var playerBounds = new Rectangle((int)_playerPos.X, (int)_playerPos.Y, 16, 16);
            var barmanZone = new Rectangle(
                (_barman?.GetBounds().X ?? 160) - 24,
                (_barman?.GetBounds().Y ?? 120) - 24,
                (_barman?.GetBounds().Width ?? 16) + 48,
                (_barman?.GetBounds().Height ?? 32) + 48);
            if (playerBounds.Intersects(barmanZone))
                spriteBatch.DrawString(_font, "[E] Rozmawiaj", new Vector2(_playerPos.X - 20, _playerPos.Y - 16), Color.Yellow);
        }

        spriteBatch.End();

        _panelManager?.Draw(spriteBatch, _graphicsDevice);
    }

    public void Unload() { }

    private Texture2D CreatePixel()
    {
        var t = new Texture2D(_graphicsDevice, 1, 1);
        t.SetData(new[] { Color.White });
        return t;
    }
}
