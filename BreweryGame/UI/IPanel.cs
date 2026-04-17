using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.UI;

public interface IPanel
{
    bool IsOpen { get; }
    void Update(GameTime gameTime);
    void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice);
    void Close();
}
