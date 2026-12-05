using CardGamePrototype.Cards;

namespace CardGamePrototype.Battle
{
    public enum BattleFeedbackKind { CardPlayed, Attack, Damage, Heal, Block, Stats, Summon, Death, Draw, Discard }

    /// <summary>An observation of an already resolved action. Target 0 denotes the witch; creature IDs remain stable.</summary>
    public sealed class BattleFeedbackEvent
    {
        public BattleFeedbackKind Kind { get; }
        public int SourceId { get; }
        public int TargetId { get; }
        public bool IsAlly { get; }
        public int HealthChange { get; }
        public int BlockChange { get; }
        public int Amount { get; }
        public CardDefinition Card { get; }
        /// <summary>Detached creature state at this point in resolution, never the mutable battle object.</summary>
        public CreatureState Creature { get; }

        internal BattleFeedbackEvent(BattleFeedbackKind kind, int sourceId = 0, int targetId = 0,
            CreatureState creature = null, bool isAlly = false, int healthChange = 0, int blockChange = 0,
            int amount = 0, CardDefinition card = null)
        {
            Kind = kind; SourceId = sourceId; TargetId = targetId; IsAlly = isAlly;
            HealthChange = healthChange; BlockChange = blockChange; Amount = amount; Card = card;
            Creature = creature?.Copy();
        }
    }
}
