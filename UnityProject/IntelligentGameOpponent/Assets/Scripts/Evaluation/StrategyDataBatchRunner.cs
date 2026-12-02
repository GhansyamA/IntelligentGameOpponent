using IntelligentGameOpponent.Agents;
using IntelligentGameOpponent.Core;
using UnityEngine;

namespace IntelligentGameOpponent.Evaluation
{
    public sealed class StrategyDataBatchRunner : MonoBehaviour
    {
        [SerializeField, Min(1)] int matchesPerStyle = 20;
        static readonly ScriptedStrategy[] Styles =
        {
            ScriptedStrategy.Balanced,
            ScriptedStrategy.Aggressive,
            ScriptedStrategy.Defensive,
            ScriptedStrategy.Evasive
        };

        ArenaMatchManager match;
        ScriptedOpponent opponent;
        int completed;
        bool resetPending;

        void Start()
        {
            Application.runInBackground = true;
            Time.timeScale = 20f;
            match = FindFirstObjectByType<ArenaMatchManager>();
            opponent = match != null ? match.Opponent.GetComponent<ScriptedOpponent>() : null;
            if (match == null || opponent == null)
            {
                Fail("match or scripted opponent missing");
                return;
            }
            opponent.SetStrategy(Styles[0]);
            match.MatchFinished += OnMatchFinished;
        }

        void OnDestroy()
        {
            if (match != null)
                match.MatchFinished -= OnMatchFinished;
        }

        void Update()
        {
            if (!resetPending)
                return;
            resetPending = false;
            var styleIndex = completed / matchesPerStyle;
            if (styleIndex >= Styles.Length)
            {
                Debug.Log($"STRATEGY_DATA_DONE matches={completed} styles={Styles.Length}");
                match.MatchFinished -= OnMatchFinished;
                Application.Quit(0);
                return;
            }
            opponent.SetStrategy(Styles[styleIndex]);
            match.ResetMatch();
        }

        void OnMatchFinished(MatchOutcome outcome)
        {
            completed++;
            resetPending = true;
        }

        static void Fail(string reason)
        {
            Debug.LogError($"STRATEGY_DATA_FAILED {reason}");
            Application.Quit(1);
        }
    }
}
