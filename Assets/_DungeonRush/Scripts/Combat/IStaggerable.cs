namespace DungeonRush.Combat
{
    /// <summary>Enemies and bosses that can be knocked off balance (Spark Parry, heavy hits).</summary>
    public interface IStaggerable
    {
        void Stagger(float seconds);
    }
}
