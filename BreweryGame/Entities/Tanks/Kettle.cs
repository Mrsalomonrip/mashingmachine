using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class Kettle : TankBase
{
    public Kettle(Vector2 position) : base(position) { }
    public override string Name => "Kocioł warzelny";
    public override TankType Type => TankType.Kettle;
    public override float CapacityLiters => 20f;

    // Kettle only: Empty → Preparing → Brewing → Ready → Cleaning (no Fermenting)
    public override void AdvanceState()
    {
        State = State switch
        {
            TankState.Empty => TankState.Preparing,
            TankState.Preparing => TankState.Brewing,
            TankState.Brewing => TankState.Ready,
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
        => base.LoadContent(content, "Sprites/Tanks/kettle");
}
