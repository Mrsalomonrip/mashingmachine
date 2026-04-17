using BreweryGame.Core;
using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private SceneManager _sceneManager = null!;
    private InputManager _inputManager = null!;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 800,
            PreferredBackBufferHeight = 600
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _inputManager = new InputManager();
        _sceneManager = new SceneManager();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        // Start at ExteriorScene to allow navigation to Brewery and Pub
        var scene = new ExteriorScene(GraphicsDevice, _inputManager);
        _sceneManager.SetScene(scene, Content);
    }

    protected override void Update(GameTime gameTime)
    {
        _inputManager.Update();
        _sceneManager.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(30, 30, 40));
        _sceneManager.Draw(_spriteBatch);
        base.Draw(gameTime);
    }
}
