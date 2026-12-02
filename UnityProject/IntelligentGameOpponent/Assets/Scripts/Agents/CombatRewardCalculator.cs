using UnityEngine;

namespace IntelligentGameOpponent.Agents
{
    public sealed class CombatRewardCalculator : MonoBehaviour
    {
        [SerializeField, Min(0f)] float victoryReward = 10f;
        [SerializeField, Min(0f)] float defeatPenalty = 10f;
        [SerializeField, Min(0f)] float damageScale = 0.05f;
        [SerializeField, Min(0f)] float damageReceivedScale = 0.05f;
        [SerializeField, Min(0f)] float successfulDodgeReward = 0.5f;
        [SerializeField, Min(0f)] float inactivityPenalty = 0.0005f;

        public float VictoryReward => victoryReward;
        public float DefeatPenalty => defeatPenalty;
        public float DamageReward(float dealt) => Mathf.Max(0f, dealt) * damageScale;
        public float DamageReceivedPenalty(float received) => -Mathf.Max(0f, received) * damageReceivedScale;
        public float DodgeReward(int successfulDodges) => Mathf.Max(0, successfulDodges) * successfulDodgeReward;
        public float InactivityReward(bool inactive) => inactive ? -inactivityPenalty : 0f;
    }
}
