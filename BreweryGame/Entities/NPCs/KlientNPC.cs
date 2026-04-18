using Microsoft.Xna.Framework;

namespace BreweryGame.Entities.NPCs;

public class KlientNPC : NPC
{
    public override string DialogId => "klient";

    public KlientNPC(Vector2 position) : base(position) { }
}
