using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.Tanks;

public class Kettle : TankBase
{
    public Kettle(Vector2 position) : base(position) { }
    public override string Name => "Kocioł";
    public override float CapacityLiters => 20f;
    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/Tanks/kettle");
}
