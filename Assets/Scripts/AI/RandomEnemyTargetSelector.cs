using System;
using System.Collections.Generic;

namespace CardGamePrototype.AI
{
    /// <summary>Chooses uniformly among the witch and each living ally.</summary>
    public sealed class RandomEnemyTargetSelector : IEnemyTargetSelector
    {
        private readonly Random _random;

        /// <summary>Uses its own random stream so enemy decisions do not change deck shuffling.</summary>
        public RandomEnemyTargetSelector(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public int? SelectTarget(IReadOnlyList<int> livingAllyIds)
        {
            if (livingAllyIds == null)
                throw new ArgumentNullException(nameof(livingAllyIds));
            int index = _random.Next(livingAllyIds.Count + 1);
            return index == 0 ? (int?)null : livingAllyIds[index - 1];
        }
    }
}
