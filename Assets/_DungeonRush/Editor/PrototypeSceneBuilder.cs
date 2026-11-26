using UnityEditor;

namespace DungeonRush.EditorTools
{
    /// <summary>
    /// Kept for the old menu path. The Milestone-1 prototype builder was replaced by GameBuilder,
    /// which generates every scene (the old Prototype_Crownhall scene is no longer in the build).
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        [MenuItem("Dungeon Rush/Build Prototype Scene (now: Build All)", priority = 100)]
        public static void Build() => GameBuilder.BuildAllMenu();
    }
}
