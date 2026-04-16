using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Core;

public class SceneManager
{
    private IScene? _activeScene;

    public void SetScene(IScene scene, ContentManager content)
    {
        _activeScene?.Unload();
        _activeScene = scene;
        _activeScene.LoadContent(content);
    }

    public void Update(GameTime gameTime) => _activeScene?.Update(gameTime);

    public void Draw(SpriteBatch spriteBatch) => _activeScene?.Draw(spriteBatch);
}
