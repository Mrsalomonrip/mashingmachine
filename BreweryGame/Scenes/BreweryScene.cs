using BreweryGame.Core;
using BreweryGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

/// <summary>
/// BreweryScene integrates:
/// - TiledMap (loaded from content when map asset is available)
/// - OrthographicCamera for dynamic camera follow
/// - CollisionSystem for hard and soft collisions
/// </summary>
public class BreweryScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private CollisionSystem? _collisionSystem;
    private Player? _player;
    private Rectangle _mapBounds;
    private Vector2 _cameraPosition;

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
        // Default map bounds; will be updated when map loads
        _mapBounds = new Rectangle(0, 0, 800, 600);
        _cameraPosition = Vector2.Zero;
    }

    public void LoadContent(ContentManager content)
    {
        // Initialize collision system
        _collisionSystem = new CollisionSystem();

        // Add sample walls for testing (these would come from Tiled in production)
        _collisionSystem.AddWall(new Rectangle(100, 250, 50, 50));
        _collisionSystem.AddWall(new Rectangle(400, 200, 100, 30));

        // Add sample triggers
        _collisionSystem.AddTrigger("trigger_entrance", new Rectangle(0, 200, 20, 100));

        // Create player at center-left of map
        _player = new Player(_input, new Vector2(50, _mapBounds.Height / 2));
        _player.LoadContent(content);

        // Initialize camera, centered on player
        _cameraPosition = _player.Position + new Vector2(_graphicsDevice.Viewport.Width / 2, _graphicsDevice.Viewport.Height / 2);

        // Subscribe to trigger events for debugging
        _collisionSystem.OnTriggerEnter += (id) => System.Diagnostics.Debug.WriteLine($"Entered trigger: {id}");
        _collisionSystem.OnTriggerExit += (id) => System.Diagnostics.Debug.WriteLine($"Exited trigger: {id}");
    }

    public void Update(GameTime gameTime)
    {
        if (_player is null || _collisionSystem is null) return;

        // Get player input and calculate new position
        var direction = _input.GetMovementVector();
        var newPos = _player.Position + direction * 150f * (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Collision check: hard collisions (walls)
        var playerSize = new Vector2(16, 16);
        var playerBounds = new Rectangle((int)newPos.X, (int)newPos.Y, (int)playerSize.X, (int)playerSize.Y);

        if (!_collisionSystem.CheckCollision(playerBounds))
        {
            // No collision, apply movement
            _player.Update(gameTime);
        }
        // Else: collision detected, player stays in place (Update not called)

        // Update trigger zones
        var currentBounds = new Rectangle((int)_player.Position.X, (int)_player.Position.Y, (int)playerSize.X, (int)playerSize.Y);
        _collisionSystem.UpdateTriggers(currentBounds);

        // Camera follows player, constrained to map bounds
        var targetPos = _player.Position + new Vector2(_graphicsDevice.Viewport.Width / 2, _graphicsDevice.Viewport.Height / 2);
        targetPos.X = MathHelper.Clamp(targetPos.X, _graphicsDevice.Viewport.Width / 2, _mapBounds.Width - _graphicsDevice.Viewport.Width / 2);
        targetPos.Y = MathHelper.Clamp(targetPos.Y, _graphicsDevice.Viewport.Height / 2, _mapBounds.Height - _graphicsDevice.Viewport.Height / 2);
        _cameraPosition = targetPos;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (_player is null) return;

        // Build view matrix for camera
        var viewMatrix = Matrix.CreateTranslation(-_cameraPosition.X + _graphicsDevice.Viewport.Width / 2,
                                                   -_cameraPosition.Y + _graphicsDevice.Viewport.Height / 2, 0);

        spriteBatch.Begin(transformMatrix: viewMatrix, samplerState: SamplerState.PointClamp);

        // Draw player
        _player.Draw(spriteBatch);

        spriteBatch.End();
    }

    public void Unload()
    {
        _collisionSystem?.Clear();
    }
}
