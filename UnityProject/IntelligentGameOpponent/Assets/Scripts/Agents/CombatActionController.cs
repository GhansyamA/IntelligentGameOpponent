using IntelligentGameOpponent.Combat;
using Unity.MLAgents.Actuators;
using UnityEngine;

namespace IntelligentGameOpponent.Agents
{
    public sealed class CombatActionController : MonoBehaviour
    {
        public const int MovementBranchSize = 5;
        public const int RotationBranchSize = 3;
        public const int AttackBranchSize = 2;
        public const int DefenceBranchSize = 3;

        public void Apply(ArenaCombatant combatant, ActionBuffers actions)
        {
            var discrete = actions.DiscreteActions;
            var move = discrete[0] switch
            {
                1 => Vector2.up,
                2 => Vector2.down,
                3 => Vector2.left,
                4 => Vector2.right,
                _ => Vector2.zero
            };
            combatant.SetMovement(move);
            combatant.SetTurn(discrete[1] == 1 ? -1f : discrete[1] == 2 ? 1f : 0f);
            if (discrete[2] == 1)
                combatant.TryAttack();
            combatant.SetDefending(discrete[3] == 2);
            if (discrete[3] == 1)
                combatant.TryDodge(move);
        }
    }
}
