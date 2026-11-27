using System.Collections.Generic;

namespace CardGamePrototype.AI
{
    /// <summary>Selects a target without changing battle state.</summary>
    public interface IEnemyTargetSelector
    {
        /// <summary>Returns a living allied creature Id, or null to attack the witch.</summary>
        int? SelectTarget(IReadOnlyList<int> livingAllyIds);
    }
}
