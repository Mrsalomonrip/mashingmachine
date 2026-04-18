using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame.Entities.Tanks;

public abstract class TankBase : ITank
{
    private static readonly TankState[] Cycle =
    {
        TankState.Empty, TankState.Preparing, TankState.Brewing,
        TankState.Fermenting, TankState.Ready, TankState.Cleaning
    };

    protected Vector2 Position;
    protected Texture2D? Sprite;

    public abstract string Name { get; }
    public abstract float CapacityLiters { get; }

    public TankState State { get; private set; } = TankState.Empty;
    public string Contents { get; set; } = "";
    public float CurrentLiters { get; set; } = 0f;
    public bool AdditivesSkipped { get; set; } = false;

    protected TankBase(Vector2 position)
    {
        Position = position;
    }

    public void AdvanceState()
    {
        int idx = Array.IndexOf(Cycle, State);
        State = Cycle[(idx + 1) % Cycle.Length];
        if (State == TankState.Empty)
        {
            Contents = "";
            CurrentLiters = 0f;
            AdditivesSkipped = false;
        }
    }

    public void SetState(TankState newState)
    {
        State = newState;
        if (State == TankState.Empty)
        {
            Contents = "";
            CurrentLiters = 0f;
            AdditivesSkipped = false;
        }
    }

    public Rectangle GetBounds() => new Rectangle((int)Position.X, (int)Position.Y, 32, 32);

    public virtual void LoadContent(ContentManager content, string spritePath = "")
    {
        Sprite = content.Load<Texture2D>(spritePath);
    }

    public virtual void Draw(SpriteBatch spriteBatch)
    {
        if (Sprite == null) return;
        TankRenderer.Draw(spriteBatch, Sprite, GetBounds(), State);
    }
}
