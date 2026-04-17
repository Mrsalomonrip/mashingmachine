using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class MashTun : TankBase
{
    public MashTun(Vector2 position) : base(position) { }
    public override string Name => "Kadź zacierna";
    public override float CapacityLiters => 25f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/mash-tun");
}
