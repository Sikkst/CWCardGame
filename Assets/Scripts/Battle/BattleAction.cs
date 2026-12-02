using System;

namespace CardGamePrototype.Battle
{
    public enum BattleActionType { PlayCard, AttackWithCreature, EndTurn }

    /// <summary>An action selected by a policy; execution always goes through BattleModel commands.</summary>
    public sealed class BattleAction
    {
        public BattleActionType Type { get; }
        public int HandIndex { get; }
        public int AllyId { get; }
        public int? EnemyTargetId { get; }
        public int? AllyTargetId { get; }
        private BattleAction(BattleActionType type, int handIndex = -1, int allyId = -1, int? enemy = null, int? ally = null)
        { Type = type; HandIndex = handIndex; AllyId = allyId; EnemyTargetId = enemy; AllyTargetId = ally; }
        public static BattleAction PlayCard(int index, int? enemy = null, int? ally = null)
            => new BattleAction(BattleActionType.PlayCard, handIndex: index, enemy: enemy, ally: ally);
        public static BattleAction Attack(int allyId, int enemyId)
            => new BattleAction(BattleActionType.AttackWithCreature, allyId: allyId, enemy: enemyId);
        public static BattleAction EndTurn() => new BattleAction(BattleActionType.EndTurn);

        public BattleCommandResult Execute(BattleModel battle)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            switch (Type)
            {
                case BattleActionType.PlayCard: return battle.PlayCard(HandIndex, EnemyTargetId, AllyTargetId);
                case BattleActionType.AttackWithCreature: return battle.AttackWithCreature(AllyId, EnemyTargetId.Value);
                case BattleActionType.EndTurn: return battle.EndPlayerTurn();
                default: throw new InvalidOperationException("Unknown battle action.");
            }
        }
    }
}
