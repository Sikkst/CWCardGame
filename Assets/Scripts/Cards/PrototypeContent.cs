using System;
using UnityEngine;
using CardGamePrototype.Decks;
using CardGamePrototype.Rewards;
using CardGamePrototype.Dungeon;
namespace CardGamePrototype.Cards
{
    /// <summary>Loads the starter definitions shared by the prototype scenes.</summary>
    public static class PrototypeContent
    {
        public static StartingDeckDefinition StartingDeck => Load<StartingDeckDefinition>("Configuration/StartingDeck");
        public static StartingDeckListDefinition StartingDecks => Load<StartingDeckListDefinition>("Configuration/StartingDecks");
        public static CardRewardPool RewardPool => Load<CardRewardPool>("Configuration/CardRewards");
        public static CardCatalog Catalog => Load<CardCatalog>("Configuration/CardCatalog");
        public static DungeonDefinition Dungeon => Load<DungeonDefinition>("Configuration/Dungeon");
        public static CardGamePrototype.AI.EnemyAIConfiguration EnemyAI => Load<CardGamePrototype.AI.EnemyAIConfiguration>("Configuration/EnemyAI");

        /// <summary>Default standalone Battle scene uses the first floor's first configured encounter.</summary>
        public static CreatureDefinition[] LoadEnemyFormation()
        {
            DungeonDefinition dungeon = Dungeon;
            dungeon.Validate();
            return dungeon.Floors[0].Encounters[0].CreateFormation();
        }

        private static T Load<T>(string assetName) where T : UnityEngine.Object
        {
            T asset = Resources.Load<T>("Prototype/" + assetName);
            if (asset == null)
                throw new InvalidOperationException("Missing prototype configuration asset: " + assetName);
            return asset;
        }
    }
}
