using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class Fermentator : TankBase
{
    public Fermentator(Vector2 position) : base(position) { }
    public override string Name => "Fermentator";
    public override float CapacityLiters => 30f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/fermentator");
}
