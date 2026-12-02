using System;
using UnityEngine;

namespace IntelligentGameOpponent.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatantHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)] float maxHealth = 100f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0f;

        public event Action<float, float> HealthChanged;
        public event Action Died;

        void Awake() => ResetHealth();

        public float ApplyDamage(float amount)
        {
            if (!IsAlive || amount <= 0f)
                return 0f;

            var applied = Mathf.Min(CurrentHealth, amount);
            CurrentHealth -= applied;
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (CurrentHealth <= 0f)
                Died?.Invoke();
            return applied;
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void SetMaxHealth(float value)
        {
            maxHealth = Mathf.Max(1f, value);
            ResetHealth();
        }
    }
}
