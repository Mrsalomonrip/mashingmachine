using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace BreweryGame.Entities.NPCs;

public class Barman : NPC
{
    public Barman(Vector2 position) : base(position) { }

    public override string DialogId => "barman";

    public override void LoadContent(ContentManager content, string spritePath = "")
        => base.LoadContent(content, "Sprites/NPCs/barman");
}
