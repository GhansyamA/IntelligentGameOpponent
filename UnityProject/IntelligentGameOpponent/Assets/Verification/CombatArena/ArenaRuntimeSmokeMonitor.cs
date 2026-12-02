using System.Collections;
using IntelligentGameOpponent.Core;
using UnityEngine;

public sealed class ArenaRuntimeSmokeMonitor : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return null;
        var match = FindFirstObjectByType<ArenaMatchManager>();
        if (match == null || match.Player == null || match.Opponent == null)
        {
            Fail("match references missing");
            yield break;
        }

        var player = match.Player;
        var playerInput = player.GetComponent<IntelligentGameOpponent.Agents.PlayerCombatInput>();
        if (playerInput != null)
            playerInput.enabled = false;
        var startPosition = player.transform.position;
        var startRotation = player.transform.rotation;
        player.SetMovement(Vector2.up);
        player.SetTurn(1f);
        yield return new WaitForSeconds(0.55f);
        var moved = Vector3.Distance(player.transform.position, startPosition) > 0.1f;
        var turned = Quaternion.Angle(player.transform.rotation, startRotation) > 5f;
        player.SetMovement(Vector2.zero);
        player.SetTurn(0f);
        if (!moved || !turned)
        {
            Fail($"movement={moved} rotation={turned}");
            yield break;
        }

        var damageDeadline = Time.time + 8f;
        while (match.IsRunning && player.DamageReceived <= 0f && Time.time < damageDeadline)
            yield return null;
        if (player.DamageReceived <= 0f)
        {
            Fail("scripted opponent did not deal damage");
            yield break;
        }

        match.Opponent.Health.ApplyDamage(match.Opponent.Health.CurrentHealth);
        if (match.Outcome != MatchOutcome.PlayerWin)
        {
            Fail($"unexpected outcome after knockout: {match.Outcome}");
            yield break;
        }
        var scriptedDamage = player.DamageReceived;
        match.ResetMatch();
        if (!match.IsRunning || player.Health.CurrentHealth != player.Health.MaxHealth)
        {
            Fail("match reset did not restore the player");
            yield break;
        }

        Debug.Log($"ARENA_SMOKE_PASSED movement=true rotation=true scripted_damage={scriptedDamage:0} knockout=true reset=true");
        Application.Quit(0);
    }

    static void Fail(string reason)
    {
        Debug.LogError($"ARENA_SMOKE_FAILED {reason}");
        Application.Quit(1);
    }
}
