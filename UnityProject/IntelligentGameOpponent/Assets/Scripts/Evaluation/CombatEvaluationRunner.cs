using IntelligentGameOpponent.Core;
using IntelligentGameOpponent.Combat;
using UnityEngine;

namespace IntelligentGameOpponent.Evaluation
{
    public sealed class CombatEvaluationRunner : MonoBehaviour
    {
        [SerializeField, Min(1)] int matchesToRun = 20;
        [SerializeField] ArenaCombatant evaluatedCombatant;
        [SerializeField] bool agentOnOpponent;
        ArenaMatchManager match;
        int wins;
        int losses;
        int draws;
        int completed;

        void Start()
        {
            Application.runInBackground = true;
            Time.timeScale = 20f;
            match = FindFirstObjectByType<ArenaMatchManager>();
            if (match == null)
            {
                Fail("match manager missing");
                return;
            }
            match.MatchFinished += RecordMatch;
        }

        void OnDestroy()
        {
            if (match != null)
                match.MatchFinished -= RecordMatch;
        }

        void RecordMatch(MatchOutcome outcome)
        {
            completed++;
            var agentWon = agentOnOpponent ? outcome == MatchOutcome.PlayerLoss : outcome == MatchOutcome.PlayerWin;
            var agentLost = agentOnOpponent ? outcome == MatchOutcome.PlayerWin : outcome == MatchOutcome.PlayerLoss;
            if (agentWon) wins++;
            else if (agentLost) losses++;
            else draws++;

            var fighter = evaluatedCombatant != null ? evaluatedCombatant : match.Player;
            Debug.Log($"COMBAT_EVAL_MATCH index={completed} outcome={outcome} agent_damage={fighter.DamageDealt:0} received={fighter.DamageReceived:0}");
            if (completed < matchesToRun)
            {
                match.ResetMatch();
                return;
            }

            var winRate = wins / (float)completed;
            Debug.Log($"COMBAT_EVAL_DONE matches={completed} wins={wins} losses={losses} draws={draws} win_rate={winRate:0.000}");
            match.MatchFinished -= RecordMatch;
            Application.Quit(0);
        }

        static void Fail(string reason)
        {
            Debug.LogError($"COMBAT_EVAL_FAILED {reason}");
            Application.Quit(1);
        }
    }
}
