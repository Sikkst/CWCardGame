namespace CardGamePrototype.Cards
{
    public enum CardCategory { PhysicalAction, Spell, Summon }
    public enum CardCostResource { Mana, Health }
    public enum CardEffect { Damage = 0, Block = 1, Summon = 2, Heal = 3, Draw = 4, ModifyStats = 5, ApplyStatus = 6 }
    public enum CardTarget
    {
        Witch, SelectedAlly, SelectedEnemy, AllAllies, AllEnemies,
        AllCreatures, AllCharacters, AllFriendly, AlliedBoard,
        Source, AttackTarget, FriendlyCreatures, OpposingCreatures,
        FriendlyCharacters, OpposingCharacters, FriendlyBoard, OpposingBoard
    }
    public enum CreatureTrigger { OnSummon, OnAttack, OnDeath }
    public enum ContentRarity { Common, Rare, Epic, Legendary }
}
