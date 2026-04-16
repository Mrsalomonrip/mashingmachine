using BreweryGame.Core;
using BreweryGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

public class BreweryScene : IScene
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly InputManager _input;
    private Player? _player;

    public BreweryScene(GraphicsDevice graphicsDevice, InputManager input)
    {
        _graphicsDevice = graphicsDevice;
        _input = input;
    }

    public void LoadContent(ContentManager content)
    {
        _player = new Player(_graphicsDevice, _input, startPosition: new Vector2(392, 292));
        _player.LoadContent(content);
    }

    public void Update(GameTime gameTime)
    {
        _player!.Update(gameTime);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _player!.Draw(spriteBatch);
        spriteBatch.End();
    }

    public void Unload() { }
}
