using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using UnityEngine;

namespace IntelligentGameOpponent.Agents
{
    public enum ScriptedStrategy
    {
        Balanced,
        Aggressive,
        Defensive,
        Evasive
    }

    public sealed class ScriptedOpponent : MonoBehaviour
    {
        [SerializeField] ArenaCombatant combatant;
        [SerializeField] ArenaCombatant target;
        [SerializeField] ArenaMatchManager match;
        [SerializeField, Min(0.1f)] float attackDecisionInterval = 0.8f;
        [SerializeField, Min(0.5f)] float preferredRange = 1.65f;
        [SerializeField] ScriptedStrategy strategy = ScriptedStrategy.Balanced;

        float nextAttackTime;
        float nextDodgeTime;

        public ScriptedStrategy Strategy => strategy;

        public void SetStrategy(ScriptedStrategy value)
        {
            strategy = value;
            nextAttackTime = 0f;
            nextDodgeTime = 0f;
        }

        void Update()
        {
            if (combatant == null || target == null || match == null || !match.IsRunning)
            {
                if (combatant != null)
                    combatant.SetMovement(Vector2.zero);
                return;
            }

            combatant.FaceTarget(Time.deltaTime);
            var delta = target.transform.position - transform.position;
            delta.y = 0f;
            var distance = delta.magnitude;
            var range = StrategyRange();
            combatant.SetDefending(strategy == ScriptedStrategy.Defensive &&
                                   (distance < range || target.AttackCooldownRemaining > 0f));
            if (distance > range + 0.2f)
                combatant.SetMovement(Vector2.up);
            else if (distance < range - 0.35f)
                combatant.SetMovement(Vector2.down * 0.5f);
            else
                combatant.SetMovement(Vector2.zero);

            if (distance <= combatant.AttackRange && Time.time >= nextAttackTime)
            {
                combatant.TryAttack();
                nextAttackTime = Time.time + StrategyAttackInterval();
            }

            if (ShouldDodge(distance) && Time.time >= nextDodgeTime)
            {
                combatant.TryDodge(Vector2.down);
                nextDodgeTime = Time.time + (strategy == ScriptedStrategy.Evasive ? 1.4f : 4f);
            }
        }

        float StrategyRange() => strategy switch
        {
            ScriptedStrategy.Aggressive => 1.35f,
            ScriptedStrategy.Defensive => 2.35f,
            ScriptedStrategy.Evasive => 2.55f,
            _ => preferredRange
        };

        float StrategyAttackInterval() => strategy switch
        {
            ScriptedStrategy.Aggressive => 0.45f,
            ScriptedStrategy.Defensive => 1.2f,
            ScriptedStrategy.Evasive => 1.0f,
            _ => attackDecisionInterval
        };

        bool ShouldDodge(float distance) => strategy switch
        {
            ScriptedStrategy.Aggressive => false,
            ScriptedStrategy.Defensive => distance < 1.15f,
            ScriptedStrategy.Evasive => distance < 2.5f,
            _ => distance < 1.35f
        };
    }
}
