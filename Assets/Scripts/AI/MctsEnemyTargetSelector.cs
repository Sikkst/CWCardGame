using System;
using System.Collections.Generic;
using System.Diagnostics;
using CardGamePrototype.Battle;

namespace CardGamePrototype.AI
{
    /// <summary>UCT search over the remaining enemy attack sequence, with bounded random rollouts.</summary>
    public sealed class MctsEnemyTargetSelector : IEnemyTurnTargetSelector
    {
        public const int DefaultIterations = 96;
        private readonly Random _random;
        private readonly int _iterations;
        private readonly double _exploration;
        public int LastIterations { get; private set; }
        public int LastNodeCount { get; private set; }
        public double LastSearchMilliseconds { get; private set; }

        public MctsEnemyTargetSelector(int? seed = null, int iterations = DefaultIterations, double exploration = 0.7)
        {
            if (iterations < 8 || iterations > 512) throw new ArgumentOutOfRangeException(nameof(iterations));
            if (double.IsNaN(exploration) || double.IsInfinity(exploration) || exploration <= 0 || exploration > 4)
                throw new ArgumentOutOfRangeException(nameof(exploration));
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
            _iterations = iterations; _exploration = exploration;
        }

        public int? SelectTarget(IReadOnlyList<int> livingAllyIds)
            => throw new InvalidOperationException("MCTS requires an isolated EnemyTurnSimulation, not only target Ids.");

        public int? SelectTarget(EnemyTurnSimulation position)
        {
            if (position == null) throw new ArgumentNullException(nameof(position));
            if (position.IsComplete) throw new ArgumentException("No enemy action is available.", nameof(position));
            var timer = Stopwatch.StartNew();
            LastIterations = 0; LastNodeCount = 1;
            var root = new Node(position.Copy(), null, null);
            if (root.Untried.Count == 1)
            { LastSearchMilliseconds = timer.Elapsed.TotalMilliseconds; return root.Untried[0]; }
            double initialAllies = BoardValue(position.Allies);
            double initialEnemies = BoardValue(position.Enemies);
            for (int iteration = 0; iteration < _iterations; iteration++)
            {
                Node node = root;
                // Selection: every node belongs to the enemy side during this tactical horizon.
                while (!node.Position.IsComplete && node.Untried.Count == 0)
                    node = SelectChild(node);
                // Expansion: one unvisited legal action per iteration.
                if (!node.Position.IsComplete && node.Untried.Count > 0)
                {
                    int index = _random.Next(node.Untried.Count);
                    int? action = node.Untried[index]; node.Untried.RemoveAt(index);
                    var childPosition = node.Position.Copy(); childPosition.ApplyTarget(action);
                    var child = new Node(childPosition, node, action);
                    node.Children.Add(child); node = child; LastNodeCount++;
                }
                // Simulation: remaining original attackers only; newly summoned enemies wait until next turn.
                var rollout = node.Position.Copy();
                while (!rollout.IsComplete)
                {
                    var actions = rollout.GetLegalTargets();
                    rollout.ApplyTarget(actions[_random.Next(actions.Count)]);
                }
                double reward = Evaluate(position, rollout, initialAllies, initialEnemies);
                // Backpropagation: reward is always from the enemies' perspective.
                for (Node ancestor = node; ancestor != null; ancestor = ancestor.Parent)
                { ancestor.Visits++; ancestor.TotalReward += reward; }
                LastIterations++;
            }
            // Robust child: most visits, then mean value, then stable target order (witch first).
            Node best = null;
            foreach (Node child in root.Children)
                if (best == null || child.Visits > best.Visits
                    || (child.Visits == best.Visits && child.Mean > best.Mean)
                    || (child.Visits == best.Visits && child.Mean == best.Mean && TargetOrder(child.Action) < TargetOrder(best.Action)))
                    best = child;
            LastSearchMilliseconds = timer.Elapsed.TotalMilliseconds;
            return best.Action;
        }

        private Node SelectChild(Node parent)
        {
            Node best = null; double bestScore = double.NegativeInfinity;
            foreach (Node child in parent.Children)
            {
                double score = child.Mean + _exploration * Math.Sqrt(Math.Log(parent.Visits) / child.Visits);
                if (score > bestScore) { best = child; bestScore = score; }
            }
            return best;
        }

        private static int TargetOrder(int? target) => target ?? -1;

        private static double Evaluate(EnemyTurnSimulation root, EnemyTurnSimulation result, double allies, double enemies)
        {
            // Terminal results outrank every heuristic, including simultaneous witch/enemy death (player loss).
            if (result.Outcome == BattleOutcome.PlayerLost) return 1;
            if (result.Outcome == BattleOutcome.PlayerWon) return -1;
            double health = (double)(root.PlayerHealth - result.PlayerHealth) / root.PlayerMaxHealth;
            double block = (double)(root.PlayerBlock - result.PlayerBlock) / root.PlayerMaxHealth;
            double board = (allies - BoardValue(result.Allies)) / (allies + 10)
                + (BoardValue(result.Enemies) - enemies) / (enemies + 10);
            return 0.9 * Math.Tanh(2 * health + 0.3 * block + board);
        }

        private static double BoardValue(IReadOnlyList<CreatureState> creatures)
        {
            double value = 0;
            foreach (var creature in creatures)
                value += 3.0 * creature.Attack + 0.4 * creature.Health + 0.1 * creature.Block + creature.Definition.Abilities.Count;
            return value;
        }

        private sealed class Node
        {
            public readonly EnemyTurnSimulation Position;
            public readonly Node Parent;
            public readonly int? Action;
            public readonly List<int?> Untried;
            public readonly List<Node> Children = new List<Node>();
            public int Visits;
            public double TotalReward;
            public double Mean => TotalReward / Visits;
            public Node(EnemyTurnSimulation position, Node parent, int? action)
            { Position = position; Parent = parent; Action = action; Untried = new List<int?>(position.GetLegalTargets()); }
        }
    }
}
