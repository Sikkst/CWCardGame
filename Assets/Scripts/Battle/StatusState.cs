using CardGamePrototype.Cards;

namespace CardGamePrototype.Battle
{
    /// <summary>One independent application; repeated statuses stack and expire separately.</summary>
    public sealed class StatusState
    {
        public StatusDefinition Definition { get; }
        public int RemainingTurns { get; private set; }
        internal StatusState(StatusDefinition definition)
        {
            definition.Validate();
            Definition = definition;
            RemainingTurns = definition.DurationTurns;
        }
        internal StatusState Copy() => new StatusState(Definition) { RemainingTurns = RemainingTurns };
        internal void Tick() => RemainingTurns--;
    }
}
