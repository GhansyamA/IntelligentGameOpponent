using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using UnityEngine;
using UnityEngine.UI;

namespace IntelligentGameOpponent.UI
{
    public sealed class ArenaHUD : MonoBehaviour
    {
        public Image PlayerHealthFill;
        public Image OpponentHealthFill;
        public Text PlayerHealthText;
        public Text OpponentHealthText;
        public Text TimerText;
        public Text ResultText;
        public Text StatsText;
        public Text DifficultyText;
        public Text OpponentStyleText;
        public Text SessionStatsText;

        public void Refresh(ArenaMatchManager match)
        {
            SetHealth(PlayerHealthFill, PlayerHealthText, match.Player.Health);
            SetHealth(OpponentHealthFill, OpponentHealthText, match.Opponent.Health);
            var seconds = Mathf.CeilToInt(match.TimeRemaining);
            TimerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            StatsText.text = $"Damage dealt  {match.Player.DamageDealt:0}     Damage received  {match.Player.DamageReceived:0}";
            if (SessionStatsText != null)
                SessionStatsText.text = $"Session  W {match.PlayerWins}   L {match.PlayerLosses}   D {match.Draws}";
        }

        public void SetResult(string value)
        {
            ResultText.text = value;
            ResultText.enabled = !string.IsNullOrEmpty(value);
        }

        public void SetAIDifficulty(string value)
        {
            if (DifficultyText != null)
                DifficultyText.text = $"AI difficulty: {value.ToUpperInvariant()}  (1 / 2 / 3)";
        }

        public void SetOpponentStyle(string value)
        {
            if (OpponentStyleText != null)
                OpponentStyleText.text = $"Opponent style: {value.ToUpperInvariant()}";
        }

        static void SetHealth(Image fill, Text label, CombatantHealth health)
        {
            fill.fillAmount = health.MaxHealth <= 0f ? 0f : health.CurrentHealth / health.MaxHealth;
            label.text = $"{health.CurrentHealth:0} / {health.MaxHealth:0}";
        }
    }
}
