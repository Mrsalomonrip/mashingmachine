using Microsoft.Xna.Framework;

namespace BreweryGame.Entities.NPCs;

public class DostawcaNPC : NPC
{
    public override string DialogId => "dostawca";

    public DostawcaNPC(Vector2 position) : base(position) { }
}
