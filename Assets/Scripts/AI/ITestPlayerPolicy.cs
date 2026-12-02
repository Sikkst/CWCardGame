using CardGamePrototype.Battle;

namespace CardGamePrototype.AI
{
    /// <summary>Selects a player command without mutating battle state or looking at future draw order.</summary>
    public interface ITestPlayerPolicy
    {
        string Name { get; }
        BattleAction ChooseAction(BattleModel battle);
    }
}
