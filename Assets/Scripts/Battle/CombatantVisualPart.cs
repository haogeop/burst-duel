using UnityEngine;

namespace BurstDuel.Battle
{
    /// <summary>
    /// Marks a visual child of a Combatant prefab so palette tinting no longer
    /// depends on GameObject names. Attach to the prefab; renaming the object
    /// in the Editor no longer breaks colour application.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatantVisualPart : MonoBehaviour
    {
        public CombatantPartKind Kind = CombatantPartKind.None;
    }

    public enum CombatantPartKind
    {
        None,
        Body,
        Head,
        Hat,
        Arm,
        Weapon,
    }
}
