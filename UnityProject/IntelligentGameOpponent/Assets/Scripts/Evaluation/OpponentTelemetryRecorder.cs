using System;
using System.IO;
using IntelligentGameOpponent.Agents;
using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using UnityEngine;

namespace IntelligentGameOpponent.Evaluation
{
    [DefaultExecutionOrder(-100)]
    public sealed class OpponentTelemetryRecorder : MonoBehaviour
    {
        [Serializable]
        sealed class SessionRecord
        {
            public string timestamp_utc;
            public string strategy;
            public string outcome;
            public float attack_frequency_per_minute;
            public float dodge_frequency_per_minute;
            public float movement_ratio;
            public float average_combat_distance;
            public float defence_ratio;
        }

        ArenaCombatant combatant;
        ArenaCombatant target;
        ArenaMatchManager match;
        float elapsed;
        float movingTime;
        float defendingTime;
        float distanceTotal;
        int distanceSamples;
        int attacks;
        int dodges;
        bool subscribed;

        public static string OutputPath
        {
            get
            {
                var configured = Environment.GetEnvironmentVariable("IG_OPPONENT_TELEMETRY_PATH");
                return string.IsNullOrWhiteSpace(configured)
                    ? Path.Combine(Application.persistentDataPath, "telemetry", "opponent-sessions.jsonl")
                    : configured;
            }
        }

        public float SessionDuration => elapsed;

        public float[] GetFeatureVector()
        {
            var duration = Mathf.Max(elapsed, 0.001f);
            return new[]
            {
                attacks / duration * 60f,
                dodges / duration * 60f,
                Mathf.Clamp01(movingTime / duration),
                distanceSamples == 0 ? 0f : distanceTotal / distanceSamples,
                Mathf.Clamp01(defendingTime / duration)
            };
        }

        void Awake()
        {
            combatant = GetComponent<ArenaCombatant>();
            match = FindFirstObjectByType<ArenaMatchManager>();
        }

        void Start()
        {
            if (match == null || combatant == null)
                return;
            match.MatchFinished += RecordSession;
            combatant.AttackStarted += RecordAttack;
            combatant.DodgeStarted += RecordDodge;
            subscribed = true;
        }

        void OnDestroy()
        {
            if (!subscribed)
                return;
            match.MatchFinished -= RecordSession;
            combatant.AttackStarted -= RecordAttack;
            combatant.DodgeStarted -= RecordDodge;
        }

        void Update()
        {
            if (match == null || !match.IsRunning)
                return;
            if (target == null)
                target = match.Player == combatant ? match.Opponent : match.Player;
            elapsed += Time.deltaTime;
            if (combatant.CurrentVelocity.sqrMagnitude > 0.04f)
                movingTime += Time.deltaTime;
            if (combatant.IsDefending)
                defendingTime += Time.deltaTime;
            if (target != null)
            {
                var delta = target.transform.position - transform.position;
                delta.y = 0f;
                distanceTotal += delta.magnitude;
                distanceSamples++;
            }
        }

        void RecordAttack() => attacks++;
        void RecordDodge() => dodges++;

        void RecordSession(MatchOutcome outcome)
        {
            var scripted = GetComponent<ScriptedOpponent>();
            var strategy = scripted != null ? scripted.Strategy.ToString() : "unknown";
            var duration = Mathf.Max(elapsed, 0.001f);
            var record = new SessionRecord
            {
                timestamp_utc = DateTime.UtcNow.ToString("O"),
                strategy = strategy,
                outcome = outcome.ToString(),
                attack_frequency_per_minute = attacks / duration * 60f,
                dodge_frequency_per_minute = dodges / duration * 60f,
                movement_ratio = Mathf.Clamp01(movingTime / duration),
                average_combat_distance = distanceSamples == 0 ? 0f : distanceTotal / distanceSamples,
                defence_ratio = Mathf.Clamp01(defendingTime / duration)
            };
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
                File.AppendAllText(OutputPath, JsonUtility.ToJson(record) + Environment.NewLine);
                Debug.Log($"OPPONENT_TELEMETRY path={OutputPath} strategy={strategy} outcome={outcome}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not save opponent telemetry: {exception.Message}");
            }
            elapsed = movingTime = defendingTime = distanceTotal = 0f;
            distanceSamples = attacks = dodges = 0;
        }
    }
}
