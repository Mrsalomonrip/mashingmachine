using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class MashTun : TankBase
{
    public MashTun(Vector2 position) : base(position) { }
    public override string Name => "Kadź zacierna";
    public override TankType Type => TankType.MashTun;
    public override float CapacityLiters => 25f;

    // MashTun only: Empty → Preparing → Brewing → Ready → Cleaning (no Fermenting)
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
        => base.LoadContent(content, "Sprites/Tanks/mash-tun");
}
