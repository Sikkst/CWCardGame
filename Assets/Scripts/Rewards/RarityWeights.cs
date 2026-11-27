using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using UnityEngine;

namespace CardGamePrototype.Rewards
{
    /// <summary>Weights belong to rarity buckets, not individual assets. Empty buckets are omitted.</summary>
    [Serializable]
    public sealed class RarityWeights
    {
        [SerializeField, Min(0)] private int _common = 70;
        [SerializeField, Min(0)] private int _rare = 22;
        [SerializeField, Min(0)] private int _epic = 7;
        [SerializeField, Min(0)] private int _legendary = 1;

        public int GetWeight(ContentRarity rarity)
        {
            switch (rarity)
            {
                case ContentRarity.Common: return _common;
                case ContentRarity.Rare: return _rare;
                case ContentRarity.Epic: return _epic;
                case ContentRarity.Legendary: return _legendary;
                default: throw new ArgumentOutOfRangeException(nameof(rarity));
            }
        }

        public void Validate()
        {
            if (_common < 0 || _rare < 0 || _epic < 0 || _legendary < 0
                || (long)_common + _rare + _epic + _legendary == 0)
                throw new InvalidOperationException("Rarity weights must be nonnegative with at least one positive weight.");
        }

        internal int PickIndex<T>(List<T> candidates, Func<T, ContentRarity> getRarity, System.Random random)
        {
            var counts = new int[4];
            foreach (T candidate in candidates) counts[(int)getRarity(candidate)]++;
            long total = 0;
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] > 0) total += GetWeight((ContentRarity)i);
            if (total == 0) return -1;
            double roll = random.NextDouble() * total;
            int chosen = -1;
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] == 0 || GetWeight((ContentRarity)i) == 0) continue;
                chosen = i;
                roll -= GetWeight((ContentRarity)i);
                if (roll < 0) break;
            }
            int position = random.Next(counts[chosen]);
            for (int i = 0; i < candidates.Count; i++)
                if ((int)getRarity(candidates[i]) == chosen && position-- == 0) return i;
            throw new InvalidOperationException("Rarity selection failed.");
        }
    }
}
