using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Scenes;

public interface IScene
{
    event Action<IScene, Vector2?>? OnRequestSceneChange;
    void LoadContent(ContentManager content, Vector2? spawnPoint = null);
    void Update(GameTime gameTime);
    void Draw(SpriteBatch spriteBatch);
    void Unload();
}
