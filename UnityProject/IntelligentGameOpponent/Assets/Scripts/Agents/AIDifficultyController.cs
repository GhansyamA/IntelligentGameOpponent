using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.UI;
using Unity.InferenceEngine;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IntelligentGameOpponent.Agents
{
    public enum AIDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    public sealed class AIDifficultyController : MonoBehaviour
    {
        [SerializeField] ArenaCombatant opponent;
        [SerializeField] CombatMlAgent agent;
        [SerializeField] ScriptedOpponent scriptedOpponent;
        [SerializeField] DecisionRequester decisionRequester;
        [SerializeField] BehaviorParameters behavior;
        [SerializeField] ArenaHUD hud;
        [SerializeField] ModelAsset mediumModel;
        [SerializeField] ModelAsset hardModel;
        AIDifficulty currentDifficulty;

        public AIDifficulty CurrentDifficulty => currentDifficulty;

        void Start()
        {
            if (opponent == null)
                opponent = GetComponent<ArenaCombatant>();
            if (agent == null)
                agent = GetComponent<CombatMlAgent>();
            if (scriptedOpponent == null)
                scriptedOpponent = GetComponent<ScriptedOpponent>();
            if (decisionRequester == null)
                decisionRequester = GetComponent<DecisionRequester>();
            if (behavior == null)
                behavior = GetComponent<BehaviorParameters>();
            SetDifficulty(AIDifficulty.Hard);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.digit1Key.wasPressedThisFrame) SetDifficulty(AIDifficulty.Easy);
            else if (keyboard.digit2Key.wasPressedThisFrame) SetDifficulty(AIDifficulty.Medium);
            else if (keyboard.digit3Key.wasPressedThisFrame) SetDifficulty(AIDifficulty.Hard);
        }

        public void SetDifficulty(AIDifficulty difficulty)
        {
            currentDifficulty = difficulty;
            var useScript = difficulty == AIDifficulty.Easy;
            if (scriptedOpponent != null)
                scriptedOpponent.enabled = useScript;
            if (agent != null)
                agent.enabled = !useScript;
            if (decisionRequester != null)
                decisionRequester.enabled = !useScript;

            if (!useScript && behavior != null)
            {
                behavior.Model = difficulty == AIDifficulty.Medium ? mediumModel : hardModel;
                behavior.BehaviorType = BehaviorType.InferenceOnly;
                behavior.DeterministicInference = true;
                behavior.enabled = true;
            }
            if (hud != null)
                hud.SetAIDifficulty(difficulty.ToString());
        }
    }
}
