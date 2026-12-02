using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IntelligentGameOpponent.Agents
{
    public sealed class PlayerCombatInput : MonoBehaviour
    {
        [SerializeField] ArenaCombatant combatant;
        [SerializeField] ArenaMatchManager match;

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || combatant == null || match == null || !match.IsRunning)
            {
                if (combatant != null)
                {
                    combatant.SetMovement(Vector2.zero);
                    combatant.SetTurn(0f);
                    combatant.SetDefending(false);
                }
                return;
            }

            var x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            var z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            combatant.SetMovement(new Vector2(x, z));
            var turn = (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
            combatant.SetTurn(turn);
            combatant.SetDefending(keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);

            if (keyboard.jKey.wasPressedThisFrame || (Mouse.current?.leftButton.wasPressedThisFrame ?? false))
                combatant.TryAttack();
            if (keyboard.spaceKey.wasPressedThisFrame)
                combatant.TryDodge(new Vector2(x, z));
        }
    }
}
