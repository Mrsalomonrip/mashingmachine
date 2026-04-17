using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities.NPCs;

public abstract class NPC
{
    protected Vector2 Position;
    protected Texture2D? Sprite;

    public abstract string DialogId { get; }

    protected NPC(Vector2 position)
    {
        Position = position;
    }

    public virtual void LoadContent(ContentManager content, string spritePath)
    {
        Sprite = content.Load<Texture2D>(spritePath);
    }

    public virtual void Draw(SpriteBatch spriteBatch)
    {
        if (Sprite != null)
            spriteBatch.Draw(Sprite, Position, Color.White);
    }

    public Rectangle GetBounds() => new Rectangle((int)Position.X, (int)Position.Y, 16, 32);
}
