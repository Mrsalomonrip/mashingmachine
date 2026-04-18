using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class BrightBeerTank : TankBase
{
    public BrightBeerTank(Vector2 position) : base(position) { }
    public override string Name => "Zbiornik jasnego piwa";
    public override TankType Type => TankType.BrightBeerTank;
    public override float CapacityLiters => 40f;

    // BBT only: Empty → Preparing → Fermenting → Ready → Cleaning (Fermenting = maturation)
    public override void AdvanceState()
    {
        State = State switch
        {
            TankState.Empty => TankState.Preparing,
            TankState.Preparing => TankState.Fermenting,
            TankState.Fermenting => TankState.Ready,
            TankState.Ready => TankState.Cleaning,
            TankState.Cleaning => TankState.Empty,
            _ => TankState.Empty,
        };
        
        if (State == TankState.Empty)
        {
            Contents = "";
            CurrentLiters = 0f;
            AdditivesSkipped = false;
            Product = ProductType.Empty;
        }
    }

    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/bright-beer-tank");
}
