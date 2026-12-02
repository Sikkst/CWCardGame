using System;
using UnityEngine;

namespace CardGamePrototype.AI
{
    public enum EnemyAIAlgorithm { Random, Mcts }

    /// <summary>Shared static opponent/search configuration for gameplay and isolated balance tests.</summary>
    [CreateAssetMenu(menuName = "Card Game/Enemy AI Configuration")]
    public sealed class EnemyAIConfiguration : ScriptableObject
    {
        [SerializeField] private EnemyAIAlgorithm _algorithm = EnemyAIAlgorithm.Mcts;
        [SerializeField, Range(8, 512)] private int _iterations = MctsEnemyTargetSelector.DefaultIterations;
        [SerializeField, Range(0.01f, 4f)] private float _exploration = 0.7f;
        public EnemyAIAlgorithm Algorithm => _algorithm;
        public int Iterations => _iterations;
        public float Exploration => _exploration;
        public void Validate()
        {
            if (!Enum.IsDefined(typeof(EnemyAIAlgorithm), _algorithm) || _iterations < 8 || _iterations > 512
                || float.IsNaN(_exploration) || float.IsInfinity(_exploration) || _exploration <= 0 || _exploration > 4)
                throw new InvalidOperationException("Invalid enemy AI algorithm or search budget.");
        }
        public IEnemyTargetSelector CreateSelector(int? seed = null)
        {
            Validate();
            return _algorithm == EnemyAIAlgorithm.Mcts
                ? (IEnemyTargetSelector)new MctsEnemyTargetSelector(seed, _iterations, _exploration)
                : new RandomEnemyTargetSelector(seed);
        }
        public override string ToString() => Algorithm + "; iterations=" + Iterations + "; UCT=" + Exploration;
    }
}
