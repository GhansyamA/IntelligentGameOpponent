using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace IntelligentGameOpponent.Agents
{
    [RequireComponent(typeof(CombatObservationCollector), typeof(CombatActionController), typeof(CombatRewardCalculator))]
    public sealed class CombatMlAgent : Agent
    {
        [SerializeField] ArenaCombatant combatant;
        [SerializeField] ArenaCombatant opponent;
        [SerializeField] ArenaMatchManager match;
        [SerializeField] bool resetOnEpisodeBegin = true;
        [SerializeField] bool endEpisodeOnMatchFinish = true;
        [SerializeField] bool agentOnPlayerSide = true;
        CombatObservationCollector observations;
        CombatActionController actions;
        CombatRewardCalculator rewards;
        float previousDamageDealt;
        float previousDamageReceived;
        int previousSuccessfulDodges;

        public override void Initialize()
        {
            observations = GetComponent<CombatObservationCollector>();
            actions = GetComponent<CombatActionController>();
            rewards = GetComponent<CombatRewardCalculator>();
            if (combatant == null)
                combatant = GetComponent<ArenaCombatant>();
            if (opponent == null && combatant != null && combatant.Target != null)
                opponent = combatant.Target.GetComponent<ArenaCombatant>();
            if (match != null)
                match.MatchFinished += OnMatchFinished;
        }

        void OnDisable()
        {
            if (match != null)
                match.MatchFinished -= OnMatchFinished;
        }

        public override void OnEpisodeBegin()
        {
            if (resetOnEpisodeBegin && (match == null || combatant == null || opponent == null))
                return;
            if (resetOnEpisodeBegin)
                match.ResetMatch();
            previousDamageDealt = 0f;
            previousDamageReceived = 0f;
            previousSuccessfulDodges = 0;
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            if (combatant != null && opponent != null && match != null)
                observations.Collect(sensor, combatant, opponent, match);
        }

        public override void OnActionReceived(ActionBuffers actionBuffers)
        {
            if (match == null || combatant == null || opponent == null)
                return;

            if (!match.IsRunning)
                return;

            var discrete = actionBuffers.DiscreteActions;
            var inactive = discrete[0] == 0 && discrete[1] == 0 && discrete[2] == 0 && discrete[3] == 0;
            actions.Apply(combatant, actionBuffers);

            AddReward(rewards.DodgeReward(combatant.SuccessfulDodges - previousSuccessfulDodges));
            AddReward(rewards.InactivityReward(inactive));
            AddReward(rewards.DamageReward(combatant.DamageDealt - previousDamageDealt));
            AddReward(rewards.DamageReceivedPenalty(combatant.DamageReceived - previousDamageReceived));
            previousDamageDealt = combatant.DamageDealt;
            previousDamageReceived = combatant.DamageReceived;
            previousSuccessfulDodges = combatant.SuccessfulDodges;

        }

        void OnMatchFinished(MatchOutcome outcome)
        {
            if (!endEpisodeOnMatchFinish)
                return;
            var agentWon = agentOnPlayerSide ? outcome == MatchOutcome.PlayerWin : outcome == MatchOutcome.PlayerLoss;
            var agentLost = agentOnPlayerSide ? outcome == MatchOutcome.PlayerLoss : outcome == MatchOutcome.PlayerWin;
            if (agentWon)
                AddReward(rewards.VictoryReward);
            else if (agentLost)
                AddReward(-rewards.DefeatPenalty);
            EndEpisode();
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var discrete = actionsOut.DiscreteActions;
            discrete[0] = Input.GetAxisRaw("Vertical") > 0 ? 1 : Input.GetAxisRaw("Vertical") < 0 ? 2 :
                Input.GetAxisRaw("Horizontal") < 0 ? 3 : Input.GetAxisRaw("Horizontal") > 0 ? 4 : 0;
            discrete[1] = Input.GetKey(KeyCode.Q) ? 1 : Input.GetKey(KeyCode.E) ? 2 : 0;
            discrete[2] = Input.GetKey(KeyCode.J) ? 1 : 0;
            discrete[3] = Input.GetKey(KeyCode.Space) ? 1 : Input.GetKey(KeyCode.LeftShift) ? 2 : 0;
        }
    }
}
