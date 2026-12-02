using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using Unity.InferenceEngine;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace IntelligentGameOpponent.Verification
{
    public static class VerificationBuild
    {
        public static void Build3DBall()
        {
            const string scene = "Assets/Verification/3DBall/Scenes/3DBall.unity";
            if (!File.Exists(scene))
                throw new FileNotFoundException("ML-Agents smoke scene was not found.", scene);

            var output = Path.GetFullPath("../../Training/builds/3DBallSmoke.app");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException(
                    $"Smoke environment build failed: {report.summary.result}");
            UnityEngine.Debug.Log($"Built ML-Agents smoke environment: {output}");
        }

        public static void Build3DBallInference()
        {
            const string trainingScene = "Assets/Verification/3DBall/Scenes/3DBall.unity";
            const string inferenceScene = "Assets/Verification/3DBall/Scenes/3DBallInference.unity";
            const string modelPath = "Assets/Verification/3DBall/Models/3DBall.onnx";
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(modelPath);
            if (model == null)
                throw new FileNotFoundException("Trainer-exported ONNX model did not import.", modelPath);

            const string prefabPath = "Assets/Verification/3DBall/Prefabs/3DBall.prefab";
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(model, out var modelGuid, out long modelFileId))
                throw new System.InvalidOperationException("Unity could not resolve the imported ONNX asset identifier.");
            var prefabText = File.ReadAllText(prefabPath);
            var modelField = Regex.Match(prefabText, @"(?m)^  m_Model: \{[^}]+\}$");
            var behaviorField = Regex.Match(prefabText, @"(?m)^  m_BehaviorType: \d+$");
            if (!modelField.Success || !behaviorField.Success)
                throw new System.InvalidOperationException("3DBall prefab is missing serialized behavior fields.");
            prefabText = prefabText.Replace(
                modelField.Value,
                $"  m_Model: {{fileID: {modelFileId}, guid: {modelGuid}, type: 3}}");
            prefabText = prefabText.Replace(behaviorField.Value, "  m_BehaviorType: 2");
            File.WriteAllText(prefabPath, prefabText);
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.OpenScene(trainingScene, OpenSceneMode.Single);
            foreach (var eventSystem in Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
                eventSystem.gameObject.SetActive(false);
            new GameObject("InferenceSmokeQuit").AddComponent<InferenceSmokeQuit>();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, inferenceScene))
                throw new System.InvalidOperationException("Could not save inference smoke scene.");

            var output = Path.GetFullPath("../../Training/builds/3DBallInference.app");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { inferenceScene },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException(
                    $"Inference smoke build failed: {report.summary.result}");
            Debug.Log($"Built ONNX inference smoke environment: {output}");
        }
    }
}
