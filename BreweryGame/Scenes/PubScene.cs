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
    private Vector2 _playerPos = new(200, 100);
    private const float PlayerSpeed = 100f;
    private const int TileSize = 16;
    private const int MapWidth = 25;
    private const int MapHeight = 18;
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
        _panelManager = new PanelManager(_input);
        _dialogManager = new DialogManager();
        _barman = new Barman(new Vector2(160, 120));
        _barman.LoadContent(content, "Sprites/NPCs/barman");

        // Load dialogue
        string barmanJson = File.ReadAllText("Content/Data/barman.json");
        _dialogManager.LoadFromJson(barmanJson);

        // Subscribe to dialog ending
        _dialogManager.OnDialogEnded += (ending) =>
        {
            _panelManager.CloseAll();
            _dialogJustClosed = true;
        };
    }

    public void Update(GameTime gameTime)
    {
        _input.Update();
        _panelManager?.Update(gameTime);

        // If dialog just closed, skip input processing for one frame to prevent re-triggering
        if (_dialogJustClosed)
        {
            _dialogJustClosed = false;
            return;
        }

        var movement = _input.GetMovementVector();

        if (movement != Vector2.Zero)
        {
            _playerPos += movement * PlayerSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Clamp to map bounds
            _playerPos.X = MathHelper.Clamp(_playerPos.X, 0, MapWidth * TileSize - 16);
            _playerPos.Y = MathHelper.Clamp(_playerPos.Y, 0, MapHeight * TileSize - 16);
        }

        // Check collision with barman NPC
        var playerBounds = new Rectangle((int)_playerPos.X, (int)_playerPos.Y, 16, 16);
        var barmanBounds = _barman?.GetBounds() ?? Rectangle.Empty;
        bool collidesWithBarman = playerBounds.Intersects(barmanBounds);

        // Check if at barman zone and can interact
        if (collidesWithBarman || (Math.Abs(_playerPos.X - 160) < 80 && Math.Abs(_playerPos.Y - 120) < 80))
        {
            if (_input.IsPressed(Microsoft.Xna.Framework.Input.Keys.E))
            {
                if (_dialogManager != null && _panelManager != null)
                {
                    _dialogManager.StartDialog("barman");
                    var dialogPanel = new DialogPanel(_dialogManager, _input);
                    _panelManager.Open(dialogPanel);
                    _dialogJustClosed = false;
                }
            }
        }

        // Subscribe to dialog ending if not already subscribed
        if (_dialogManager != null && _panelManager != null)
        {
            // Already subscribed in LoadContent, no need to resubscribe
        }

        // Check if at exit
        if (_playerPos.X > 100 && _playerPos.X < 300 && _playerPos.Y > 250)
            OnRequestSceneChange?.Invoke(new ExteriorScene(_graphicsDevice, _input), null);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin();

        // Draw tiles
        for (int y = 0; y < MapHeight; y++)
        {
            for (int x = 0; x < MapWidth; x++)
            {
                var sourceRect = new Rectangle(0, 0, TileSize, TileSize);
                var destRect = new Rectangle(x * TileSize, y * TileSize, TileSize, TileSize);
                spriteBatch.Draw(_tileset!, destRect, sourceRect, Color.White);
            }
        }

        // Draw NPC
        _barman?.Draw(spriteBatch);

        // Draw player
        spriteBatch.Draw(_player!, _playerPos, null, Color.White);

        spriteBatch.End();

        // Draw UI panels (screen space)
        _panelManager?.Draw(spriteBatch, _graphicsDevice);
    }

    public void Unload() { }
}
