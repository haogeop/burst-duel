using UnityEngine;

namespace BurstDuel.Battle
{
    /// <summary>
    /// Marks a visual child of the Environment prefab so terrain theme tinting
    /// no longer depends on GameObject names.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TerrainVisualPart : MonoBehaviour
    {
        public TerrainPartKind Kind = TerrainPartKind.None;
    }

    public enum TerrainPartKind
    {
        None,
        Sky,
        MountainFar,
        MountainNear,
        Mist,
        Platform,
        Ground,
        Accent,
    }
}
