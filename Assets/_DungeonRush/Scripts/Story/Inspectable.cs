using DungeonRush.Player;
using DungeonRush.World;

namespace DungeonRush.Story
{
    /// <summary>Frozen people you can inspect: the shard remembers one line about each of them.</summary>
    public class Inspectable : Interactable
    {
        public string frozenId = "cook";
        public Lore.Speaker speaker = Lore.Speaker.Memory;

        public override string Prompt => "Look closer";

        public override void Interact(PlayerController player)
        {
            DialogueBox.Say(speaker, Lore.FrozenLine(frozenId));
        }
    }
}
