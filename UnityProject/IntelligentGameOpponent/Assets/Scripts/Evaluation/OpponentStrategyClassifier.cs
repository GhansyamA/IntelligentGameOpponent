using System;
using IntelligentGameOpponent.UI;
using UnityEngine;

namespace IntelligentGameOpponent.Evaluation
{
    public sealed class OpponentStrategyClassifier : MonoBehaviour
    {
        [Serializable] sealed class ForestData { public string[] classes; public TreeData[] trees; }
        [Serializable] sealed class TreeData { public NodeData[] nodes; }
        [Serializable] sealed class NodeData
        {
            public int feature;
            public float threshold;
            public int left;
            public int right;
            public int[] votes;
        }

        [SerializeField] TextAsset modelFile;
        [SerializeField] OpponentTelemetryRecorder telemetry;
        [SerializeField] ArenaHUD hud;
        [SerializeField, Min(3f)] float minimumSessionSeconds = 8f;
        ForestData forest;
        float nextPredictionTime;

        public string CurrentStrategy { get; private set; } = "Analyzing";

        void Start()
        {
            if (modelFile != null)
                forest = JsonUtility.FromJson<ForestData>(modelFile.text);
            if (forest == null || forest.classes == null || forest.trees == null)
                Debug.LogError("Opponent strategy model is missing or invalid.");
        }

        void Update()
        {
            if (forest == null || telemetry == null || telemetry.SessionDuration < minimumSessionSeconds || Time.time < nextPredictionTime)
                return;
            nextPredictionTime = Time.time + 1f;
            var features = telemetry.GetFeatureVector();
            var totals = new int[forest.classes.Length];
            foreach (var tree in forest.trees)
            {
                var index = 0;
                while (tree.nodes[index].feature >= 0)
                {
                    var node = tree.nodes[index];
                    index = features[node.feature] <= node.threshold ? node.left : node.right;
                }
                var votes = tree.nodes[index].votes;
                var winner = 0;
                for (var i = 1; i < votes.Length; i++)
                    if (votes[i] > votes[winner]) winner = i;
                totals[winner]++;
            }
            var best = 0;
            for (var i = 1; i < totals.Length; i++)
                if (totals[i] > totals[best]) best = i;
            CurrentStrategy = forest.classes[best];
            if (hud != null)
                hud.SetOpponentStyle(CurrentStrategy);
        }
    }
}
