using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.UI;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IntelligentGameOpponent.Core
{
    public enum MatchOutcome
    {
        InProgress,
        PlayerWin,
        PlayerLoss,
        Draw,
        TimeExpired
    }

    public sealed class ArenaMatchManager : MonoBehaviour
    {
        [SerializeField] ArenaCombatant player;
        [SerializeField] ArenaCombatant opponent;
        [SerializeField] ArenaHUD hud;
        [SerializeField, Min(10f)] float matchDuration = 120f;
        [SerializeField] Vector3 playerSpawn = new Vector3(0f, 1f, -3f);
        [SerializeField] Vector3 opponentSpawn = new Vector3(0f, 1f, 3f);

        float timeRemaining;
        bool finishNotificationPending;
        MatchOutcome pendingOutcome;
        public MatchOutcome Outcome { get; private set; }
        public bool IsRunning => Outcome == MatchOutcome.InProgress;
        public float TimeRemaining => timeRemaining;
        public ArenaCombatant Player => player;
        public ArenaCombatant Opponent => opponent;
        public int PlayerWins { get; private set; }
        public int PlayerLosses { get; private set; }
        public int Draws { get; private set; }
        public event Action<MatchOutcome> MatchFinished;

        void Start()
        {
            player.Health.Died += OnPlayerDied;
            opponent.Health.Died += OnOpponentDied;
            player.SetTarget(opponent.transform);
            opponent.SetTarget(player.transform);
            ResetMatch();
        }

        void Update()
        {
            if (finishNotificationPending)
            {
                finishNotificationPending = false;
                MatchFinished?.Invoke(pendingOutcome);
            }
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                ResetMatch();

            if (IsRunning)
            {
                timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
                if (timeRemaining <= 0f)
                    FinishOnTime();
            }
            if (hud != null)
                hud.Refresh(this);
        }

        public void ResetMatch()
        {
            player.ResetCombatant(playerSpawn, Quaternion.Euler(0f, 0f, 0f));
            opponent.ResetCombatant(opponentSpawn, Quaternion.Euler(0f, 180f, 0f));
            timeRemaining = matchDuration;
            Outcome = MatchOutcome.InProgress;
            finishNotificationPending = false;
            if (hud != null)
                hud.SetResult(string.Empty);
        }

        void OnPlayerDied() => Finish(MatchOutcome.PlayerLoss, "Defeat");
        void OnOpponentDied() => Finish(MatchOutcome.PlayerWin, "Victory");

        void FinishOnTime()
        {
            if (Mathf.Approximately(player.Health.CurrentHealth, opponent.Health.CurrentHealth))
                Finish(MatchOutcome.Draw, "Draw");
            else if (player.Health.CurrentHealth > opponent.Health.CurrentHealth)
                Finish(MatchOutcome.PlayerWin, "Victory — time expired");
            else
                Finish(MatchOutcome.PlayerLoss, "Defeat — time expired");
        }

        void Finish(MatchOutcome outcome, string message)
        {
            if (!IsRunning)
                return;
            Outcome = outcome;
            if (outcome == MatchOutcome.PlayerWin) PlayerWins++;
            else if (outcome == MatchOutcome.PlayerLoss) PlayerLosses++;
            else Draws++;
            pendingOutcome = outcome;
            finishNotificationPending = true;
            player.SetMovement(Vector2.zero);
            opponent.SetMovement(Vector2.zero);
            player.SetDefending(false);
            opponent.SetDefending(false);
            if (hud != null)
                hud.SetResult(message);
        }
    }
}
