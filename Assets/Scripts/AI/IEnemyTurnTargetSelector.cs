using CardGamePrototype.Battle;

namespace CardGamePrototype.AI
{
    /// <summary>Context-aware target selection. The supplied position is isolated from the live battle.</summary>
    public interface IEnemyTurnTargetSelector : IEnemyTargetSelector
    {
        int? SelectTarget(EnemyTurnSimulation position);
    }
}
