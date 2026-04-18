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
    public abstract TankType Type { get; }
    public abstract float CapacityLiters { get; }

    public TankState State { get; protected set; } = TankState.Empty;
    public ProductType Product { get; set; } = ProductType.Empty;
    public string Contents { get; set; } = "";
    public float CurrentLiters { get; set; } = 0f;
    public bool AdditivesSkipped { get; set; } = false;

    // Auto-advance timer
    private float _stateTimer = 0f;
    private const float BASE_STATE_DURATION = 5f;

    /// <summary>
    /// Multiplier from equipment tier. T1=3.0 (3x slower), T5=0.6 (40% faster).
    /// Effective duration = BASE_STATE_DURATION * BrewingTimeMultiplier.
    /// </summary>
    public float BrewingTimeMultiplier { get; set; } = 1.0f;
    private float StateDuration => BASE_STATE_DURATION * BrewingTimeMultiplier;

    private float? _capacityOverride;
    public float CapacityLitersOverride
    {
        set => _capacityOverride = value;
    }
    // Subclasses define abstract CapacityLiters; runtime override via equipment data wins
    public float EffectiveCapacityLiters => _capacityOverride ?? CapacityLiters;

    protected TankBase(Vector2 position)
    {
        Position = position;
    }

    public virtual void AdvanceState()
    {
        // Default implementation - can be overridden by subclasses
        int idx = Array.IndexOf(Cycle, State);
        State = Cycle[(idx + 1) % Cycle.Length];
        _stateTimer = 0f; // Reset timer
        if (State == TankState.Empty)
        {
            Contents = "";
            CurrentLiters = 0f;
            AdditivesSkipped = false;
            Product = ProductType.Empty;
        }
    }

    public void SetState(TankState newState)
    {
        State = newState;
        _stateTimer = 0f;
        if (State == TankState.Empty)
        {
            Contents = "";
            CurrentLiters = 0f;
            AdditivesSkipped = false;
            Product = ProductType.Empty;
        }
    }

    public void Update(GameTime gameTime)
    {
        // Only auto-advance if tank has content and is not in Empty or Cleaning state
        if (Product != ProductType.Empty && State != TankState.Empty && State != TankState.Cleaning)
        {
            _stateTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_stateTimer >= StateDuration)
            {
                AdvanceState();
            }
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
