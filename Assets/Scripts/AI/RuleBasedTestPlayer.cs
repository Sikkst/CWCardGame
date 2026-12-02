using System;
using System.Collections.Generic;
using System.Linq;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;

namespace CardGamePrototype.AI
{
    /// <summary>Deterministic greedy baseline, not an optimal player or a card power evaluator.</summary>
    public sealed class RuleBasedTestPlayer : ITestPlayerPolicy
    {
        public string Name => "RuleBasedTestPlayer v1";

        public BattleAction ChooseAction(BattleModel battle)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            if (!battle.IsPlayerTurn) throw new InvalidOperationException("Player policy requires an active player turn.");
            BattleAction best = BattleAction.EndTurn();
            double bestScore = 0;
            // Stable hand/board order resolves ties. No Random is consumed by this policy.
            for (int i = 0; i < battle.Hand.Count; i++)
            {
                CardDefinition card = battle.Hand[i];
                if (card.CostResource == CardCostResource.Health && card.Cost >= battle.PlayerHealth) continue;
                int enemyCount = card.RequiresEnemyTarget ? battle.Enemies.Count : 1;
                int allyCount = card.RequiresAllyTarget ? battle.Allies.Count : 1;
                for (int e = 0; e < enemyCount; e++)
                    for (int a = 0; a < allyCount; a++)
                    {
                        CreatureState enemy = card.RequiresEnemyTarget ? battle.Enemies[e] : null;
                        CreatureState ally = card.RequiresAllyTarget ? battle.Allies[a] : null;
                        double score = ScoreCard(battle, card, enemy, ally);
                        if (score <= bestScore || !battle.CanPlayCard(i, enemy?.Id, ally?.Id, out _)) continue;
                        bestScore = score;
                        best = BattleAction.PlayCard(i, enemy?.Id, ally?.Id);
                    }
            }
            foreach (CreatureState ally in battle.Allies)
            {
                if (!ally.CanAttack || ally.Attack == 0) continue;
                foreach (CreatureState enemy in battle.Enemies)
                {
                    double score = DamageValue(enemy, ally.Attack) - (enemy.Attack >= ally.Health + (long)ally.Block ? 5 : 0);
                    if (score <= bestScore || !battle.CanAttackWithCreature(ally.Id, enemy.Id, out _)) continue;
                    bestScore = score;
                    best = BattleAction.Attack(ally.Id, enemy.Id);
                }
            }
            return best;
        }

        private static double ScoreCard(BattleModel battle, CardDefinition card, CreatureState enemy, CreatureState ally)
        {
            double score = -(double)card.Cost * (card.CostResource == CardCostResource.Health ? 2 : 1);
            double threat = 0;
            foreach (CreatureState opponent in battle.Enemies) threat += opponent.Attack;
            foreach (CardEffectDefinition effect in card.Effects)
            {
                if (effect.Effect == CardEffect.Draw)
                { score += 5 * Math.Min((double)effect.Amount, (double)battle.DrawPileCount + battle.DiscardPileCount); continue; }
                if (effect.Effect == CardEffect.Summon)
                { score += effect.Amount * (3.0 * effect.Creature.Attack + effect.Creature.MaxHealth + 2 * effect.Creature.Abilities.Count); continue; }
                if (TargetsWitch(effect.Target))
                {
                    if (effect.Effect == CardEffect.Damage) score -= effect.Amount * 4.0;
                    if (effect.Effect == CardEffect.Block) score += Math.Min(effect.Amount, Math.Max(0, threat - battle.PlayerBlock)) * 2;
                    if (effect.Effect == CardEffect.Heal)
                        score += Math.Min(effect.Amount, battle.PlayerMaxHealth - battle.PlayerHealth) * (battle.PlayerHealth <= threat * 2 ? 4.0 : 2.0);
                }
                foreach (CreatureState target in Targets(battle, effect.Target, enemy, ally))
                {
                    bool friendly = battle.Allies.Contains(target);
                    switch (effect.Effect)
                    {
                        case CardEffect.Damage: score += DamageValue(target, effect.Amount) * (friendly ? -1 : 1); break;
                        case CardEffect.Heal: score += Math.Min(effect.Amount, target.MaxHealth - target.Health) * (friendly ? 2.0 : -2.0); break;
                        case CardEffect.Block: score += effect.Amount * (friendly ? 0.5 : -0.5); break;
                        case CardEffect.ModifyStats:
                            score += (effect.AttackChange * 4.0 + effect.HealthChange * 2.0) * (friendly ? 1 : -1); break;
                        case CardEffect.ApplyStatus:
                            score += (effect.Status.AttackChange * 3.0 + effect.Status.HealthChange * 2.0) * (friendly ? 1 : -1); break;
                    }
                }
            }
            return score;
        }

        private static double DamageValue(CreatureState target, int damage)
        {
            double dealt = Math.Min(target.Health, Math.Max(0L, (long)damage - target.Block));
            return dealt * 2 + (damage >= (long)target.Health + target.Block ? 8 + target.Attack * 2.0 + target.Definition.Abilities.Count * 2 : 0);
        }

        private static bool TargetsWitch(CardTarget target)
            => target == CardTarget.Witch || target == CardTarget.AllFriendly || target == CardTarget.AllCharacters;

        private static IEnumerable<CreatureState> Targets(BattleModel battle, CardTarget target, CreatureState enemy, CreatureState ally)
        {
            if (target == CardTarget.SelectedEnemy) { if (enemy != null) yield return enemy; yield break; }
            if (target == CardTarget.SelectedAlly) { if (ally != null) yield return ally; yield break; }
            if (target == CardTarget.AllAllies || target == CardTarget.AllFriendly || target == CardTarget.AllCreatures || target == CardTarget.AllCharacters)
                foreach (CreatureState creature in battle.Allies) yield return creature;
            if (target == CardTarget.AllEnemies || target == CardTarget.AllCreatures || target == CardTarget.AllCharacters)
                foreach (CreatureState creature in battle.Enemies) yield return creature;
        }
    }
}
