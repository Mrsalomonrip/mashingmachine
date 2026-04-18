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
        if (_content == null)
            return;

        // null signals "go back" — currently unused because callers supply
        // a return-scene factory, but kept as a safety net. Without a factory
        // there is no way to reconstruct the previous scene, so we simply
        // ignore the request rather than crash.
        if (nextScene == null)
            return;

        SetScene(nextScene, _content, spawnPoint);
    }

    public void Update(GameTime gameTime) => _activeScene?.Update(gameTime);

    public void Draw(SpriteBatch spriteBatch) => _activeScene?.Draw(spriteBatch);
}
