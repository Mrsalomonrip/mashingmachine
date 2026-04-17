using BreweryGame.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Core;

public class SceneManager
{
    private IScene? _activeScene;
    private ContentManager? _content;

    public void SetScene(IScene scene, ContentManager content, Vector2? spawnPoint = null)
    {
        if (_activeScene != null)
        {
            _activeScene.OnRequestSceneChange -= HandleSceneChange;
            _activeScene.Unload();
        }
        _content = content;
        _activeScene = scene;
        _activeScene.OnRequestSceneChange += HandleSceneChange;
        _activeScene.LoadContent(content, spawnPoint);
    }

    private void HandleSceneChange(IScene nextScene, Vector2? spawnPoint)
    {
        if (_content != null)
            SetScene(nextScene, _content, spawnPoint);
    }

    public void Update(GameTime gameTime) => _activeScene?.Update(gameTime);

    public void Draw(SpriteBatch spriteBatch) => _activeScene?.Draw(spriteBatch);
}
