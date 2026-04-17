using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class BrightBeerTank : TankBase
{
    public BrightBeerTank(Vector2 position) : base(position) { }
    public override string Name => "Tank jasnego piwa";
    public override float CapacityLiters => 40f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/bright-beer-tank");
}
