using IntelligentGameOpponent.Agents;
using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using IntelligentGameOpponent.Evaluation;
using IntelligentGameOpponent.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace IntelligentGameOpponent.Editor
{
    public static class ArenaSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/CombatArena.unity";
        const string SmokeScenePath = "Assets/Verification/CombatArena/CombatArenaSmoke.unity";
        const string TrainingScenePath = "Assets/Scenes/CombatTrainingArena.unity";
        const string EvaluationScenePath = "Assets/Verification/CombatArena/CombatEvaluation.unity";
        const string AiPlayableScenePath = "Assets/Scenes/CombatArenaAI.unity";
        const string OpponentEvaluationScenePath = "Assets/Verification/CombatArena/CombatOpponentSideEvaluation.unity";
        const string SelfPlayEvaluationScenePath = "Assets/Verification/CombatArena/CombatSelfPlayEvaluation.unity";
        const string SelfPlayScenePath = "Assets/Scenes/CombatSelfPlayArena.unity";
        const string StrategyDataScenePath = "Assets/Verification/CombatArena/CombatStrategyData.unity";

        public static void BuildFromCommandLine() => Build();

        public static void BuildPlayableMac()
        {
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatArena.app");
            BuildPlayer(new[] { ScenePath }, output, "Combat arena player");
        }

        public static void BuildSmokeMac()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            new GameObject("Arena Runtime Smoke Monitor").AddComponent<ArenaRuntimeSmokeMonitor>();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SmokeScenePath))
                throw new System.InvalidOperationException("Could not save the arena smoke scene.");
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatArenaSmoke.app");
            BuildPlayer(new[] { SmokeScenePath }, output, "Combat arena verification player");
        }

        public static void BuildTrainingMac()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<ArenaMatchManager>();
            var player = manager.Player;
            var opponent = manager.Opponent;
            var playerInput = player.GetComponent<PlayerCombatInput>();
            if (playerInput != null)
                Object.DestroyImmediate(playerInput);
            var agent = player.gameObject.AddComponent<CombatMlAgent>();
            SetReference(agent, "combatant", player);
            SetReference(agent, "opponent", opponent);
            SetReference(agent, "match", manager);

            var behavior = player.gameObject.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = "CombatOpponent";
            behavior.BehaviorType = BehaviorType.Default;
            behavior.BrainParameters.VectorObservationSize = CombatObservationCollector.ObservationCount;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(
                CombatActionController.MovementBranchSize,
                CombatActionController.RotationBranchSize,
                CombatActionController.AttackBranchSize,
                CombatActionController.DefenceBranchSize);
            var requester = player.gameObject.AddComponent<DecisionRequester>();
            requester.DecisionPeriod = 5;
            requester.TakeActionsBetweenDecisions = true;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, TrainingScenePath))
                throw new System.InvalidOperationException("Could not save the combat training scene.");
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatTrainingArena.app");
            BuildPlayer(new[] { TrainingScenePath }, output, "Combat training player");
        }

        public static void BuildEvaluationMac()
        {
            var model = ImportTrainedModel("Training/logs/combat-ppo-canonical-seed42/CombatOpponent.onnx");

            var scene = EditorSceneManager.OpenScene(TrainingScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<ArenaMatchManager>();
            var behavior = manager.Player.GetComponent<BehaviorParameters>();
            behavior.Model = model;
            behavior.BehaviorType = BehaviorType.InferenceOnly;
            behavior.DeterministicInference = true;
            SetBoolean(manager.Player.GetComponent<CombatMlAgent>(), "resetOnEpisodeBegin", false);
            SetBoolean(manager.Player.GetComponent<CombatMlAgent>(), "endEpisodeOnMatchFinish", false);
            new GameObject("Combat Evaluation Runner").AddComponent<CombatEvaluationRunner>();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, EvaluationScenePath))
                throw new System.InvalidOperationException("Could not save the combat evaluation scene.");
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatEvaluation.app");
            BuildPlayer(new[] { EvaluationScenePath }, output, "Combat evaluation player");
        }

        [MenuItem("Intelligent Game Opponent/Build Human vs Trained AI (macOS)")]
        public static void BuildAiPlayableMac()
        {
            var model = ImportTrainedModel("Training/logs/combat-ppo-canonical-seed42/CombatOpponent.onnx");
            var mediumModel = ImportTrainedModel("Training/logs/combat-self-play-from-ppo-seed42/CombatOpponent.onnx", "Assets/Models/SelfPlayOpponent.onnx");
            var strategyModel = ImportStrategyModel("Training/models/opponent-strategy-forest.json");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<ArenaMatchManager>();
            var player = manager.Player;
            var opponent = manager.Opponent;
            var hud = Object.FindFirstObjectByType<ArenaHUD>();
            EnsureRuntimeHudFields(hud);
            var scripted = opponent.GetComponent<ScriptedOpponent>();

            var agent = opponent.gameObject.AddComponent<CombatMlAgent>();
            SetReference(agent, "combatant", opponent);
            SetReference(agent, "opponent", player);
            SetReference(agent, "match", manager);
            SetBoolean(agent, "resetOnEpisodeBegin", false);
            SetBoolean(agent, "endEpisodeOnMatchFinish", false);
            var behavior = opponent.gameObject.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = "CombatOpponent";
            behavior.BrainParameters.VectorObservationSize = CombatObservationCollector.ObservationCount;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(
                CombatActionController.MovementBranchSize,
                CombatActionController.RotationBranchSize,
                CombatActionController.AttackBranchSize,
                CombatActionController.DefenceBranchSize);
            behavior.Model = model;
            behavior.BehaviorType = BehaviorType.InferenceOnly;
            behavior.DeterministicInference = true;
            var requester = opponent.GetComponent<DecisionRequester>();
            if (requester == null)
                requester = opponent.gameObject.AddComponent<DecisionRequester>();
            requester.DecisionPeriod = 5;
            requester.TakeActionsBetweenDecisions = true;
            var difficulty = opponent.gameObject.AddComponent<AIDifficultyController>();
            SetReference(difficulty, "opponent", opponent);
            SetReference(difficulty, "agent", agent);
            SetReference(difficulty, "scriptedOpponent", scripted);
            SetReference(difficulty, "decisionRequester", requester);
            SetReference(difficulty, "behavior", behavior);
            SetReference(difficulty, "hud", hud);
            SetReference(difficulty, "mediumModel", mediumModel);
            SetReference(difficulty, "hardModel", model);
            var telemetry = player.GetComponent<OpponentTelemetryRecorder>();
            if (telemetry == null)
                telemetry = player.gameObject.AddComponent<OpponentTelemetryRecorder>();
            var classifier = opponent.gameObject.AddComponent<OpponentStrategyClassifier>();
            SetReference(classifier, "modelFile", strategyModel);
            SetReference(classifier, "telemetry", telemetry);
            SetReference(classifier, "hud", hud);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, AiPlayableScenePath))
                throw new System.InvalidOperationException("Could not save the AI playable scene.");
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatArenaAI.app");
            BuildPlayer(new[] { AiPlayableScenePath }, output, "Combat arena versus trained AI");
        }

        public static void BuildOpponentEvaluationMac()
        {
            BuildOpponentEvaluation("Training/logs/combat-ppo-canonical-seed42/CombatOpponent.onnx",
                OpponentEvaluationScenePath, "Training/builds/CombatOpponentSideEvaluation.app", "Combat opponent-side evaluation player");
        }

        public static void BuildSelfPlayEvaluationMac()
        {
            BuildOpponentEvaluation("Training/logs/combat-self-play-from-ppo-seed42/CombatOpponent.onnx",
                SelfPlayEvaluationScenePath, "Training/builds/CombatSelfPlayEvaluation.app", "Combat self-play evaluation player");
        }

        static void BuildOpponentEvaluation(string modelSource, string evaluationScene, string buildOutput, string buildLabel)
        {
            var model = ImportTrainedModel(modelSource);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<ArenaMatchManager>();
            var player = manager.Player;
            var opponent = manager.Opponent;
            var playerInput = player.GetComponent<PlayerCombatInput>();
            if (playerInput != null)
                Object.DestroyImmediate(playerInput);
            var oldScript = opponent.GetComponent<ScriptedOpponent>();
            if (oldScript != null)
                Object.DestroyImmediate(oldScript);

            var baseline = player.gameObject.AddComponent<ScriptedOpponent>();
            SetReference(baseline, "combatant", player);
            SetReference(baseline, "target", opponent);
            SetReference(baseline, "match", manager);
            var agent = opponent.gameObject.AddComponent<CombatMlAgent>();
            SetReference(agent, "combatant", opponent);
            SetReference(agent, "opponent", player);
            SetReference(agent, "match", manager);
            SetBoolean(agent, "resetOnEpisodeBegin", false);
            SetBoolean(agent, "endEpisodeOnMatchFinish", false);
            SetBoolean(agent, "agentOnPlayerSide", false);
            var behavior = opponent.gameObject.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = "CombatOpponent";
            behavior.BrainParameters.VectorObservationSize = CombatObservationCollector.ObservationCount;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(
                CombatActionController.MovementBranchSize,
                CombatActionController.RotationBranchSize,
                CombatActionController.AttackBranchSize,
                CombatActionController.DefenceBranchSize);
            behavior.Model = model;
            behavior.BehaviorType = BehaviorType.InferenceOnly;
            behavior.DeterministicInference = true;
            opponent.gameObject.AddComponent<DecisionRequester>().DecisionPeriod = 5;

            var evaluation = new GameObject("Combat Evaluation Runner").AddComponent<CombatEvaluationRunner>();
            SetReference(evaluation, "evaluatedCombatant", opponent);
            SetBoolean(evaluation, "agentOnOpponent", true);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, evaluationScene))
                throw new System.InvalidOperationException("Could not save the opponent-side evaluation scene.");
            var output = System.IO.Path.GetFullPath("../../" + buildOutput);
            BuildPlayer(new[] { evaluationScene }, output, buildLabel);
        }

        public static void BuildSelfPlayMac()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<ArenaMatchManager>();
            var player = manager.Player;
            var opponent = manager.Opponent;
            var playerInput = player.GetComponent<PlayerCombatInput>();
            if (playerInput != null)
                Object.DestroyImmediate(playerInput);
            var scripted = opponent.GetComponent<ScriptedOpponent>();
            if (scripted != null)
                Object.DestroyImmediate(scripted);

            ConfigureSelfPlayAgent(player, opponent, manager, 0, true);
            ConfigureSelfPlayAgent(opponent, player, manager, 1, false);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SelfPlayScenePath))
                throw new System.InvalidOperationException("Could not save the self-play arena.");
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatSelfPlayArena.app");
            BuildPlayer(new[] { SelfPlayScenePath }, output, "Combat self-play player");
        }

        public static void BuildStrategyDataMac()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var manager = Object.FindFirstObjectByType<ArenaMatchManager>();
            var player = manager.Player;
            var opponent = manager.Opponent;
            var playerInput = player.GetComponent<PlayerCombatInput>();
            if (playerInput != null)
                Object.DestroyImmediate(playerInput);
            var baseline = player.gameObject.AddComponent<ScriptedOpponent>();
            SetReference(baseline, "combatant", player);
            SetReference(baseline, "target", opponent);
            SetReference(baseline, "match", manager);
            if (opponent.GetComponent<OpponentTelemetryRecorder>() == null)
                opponent.gameObject.AddComponent<OpponentTelemetryRecorder>();
            new GameObject("Strategy Dataset Batch Runner").AddComponent<StrategyDataBatchRunner>();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, StrategyDataScenePath))
                throw new System.InvalidOperationException("Could not save the strategy-data scene.");
            var output = System.IO.Path.GetFullPath("../../Training/builds/CombatStrategyData.app");
            BuildPlayer(new[] { StrategyDataScenePath }, output, "Combat strategy data player");
        }

        static void ConfigureSelfPlayAgent(ArenaCombatant combatant, ArenaCombatant opponent, ArenaMatchManager manager, int teamId, bool resetMatch)
        {
            var agent = combatant.gameObject.AddComponent<CombatMlAgent>();
            SetReference(agent, "combatant", combatant);
            SetReference(agent, "opponent", opponent);
            SetReference(agent, "match", manager);
            SetBoolean(agent, "resetOnEpisodeBegin", resetMatch);
            SetBoolean(agent, "agentOnPlayerSide", teamId == 0);

            var behavior = combatant.gameObject.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = "CombatOpponent";
            behavior.TeamId = teamId;
            behavior.BehaviorType = BehaviorType.Default;
            behavior.BrainParameters.VectorObservationSize = CombatObservationCollector.ObservationCount;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(
                CombatActionController.MovementBranchSize,
                CombatActionController.RotationBranchSize,
                CombatActionController.AttackBranchSize,
                CombatActionController.DefenceBranchSize);
            var requester = combatant.gameObject.AddComponent<DecisionRequester>();
            requester.DecisionPeriod = 5;
            requester.TakeActionsBetweenDecisions = true;
        }

        static ModelAsset ImportTrainedModel(string source) => ImportTrainedModel(source, "Assets/Models/CombatOpponent.onnx");

        static ModelAsset ImportTrainedModel(string source, string modelAssetPath)
        {
            System.IO.Directory.CreateDirectory("Assets/Models");
            System.IO.File.Copy(System.IO.Path.GetFullPath("../../" + source), modelAssetPath, true);
            AssetDatabase.Refresh();
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(modelAssetPath);
            if (model == null)
                throw new System.InvalidOperationException($"Could not import the trained model at {modelAssetPath}.");
            return model;
        }

        static TextAsset ImportStrategyModel(string source)
        {
            const string assetPath = "Assets/Models/OpponentStrategyForest.json";
            System.IO.Directory.CreateDirectory("Assets/Models");
            System.IO.File.Copy(System.IO.Path.GetFullPath("../../" + source), assetPath, true);
            AssetDatabase.Refresh();
            var model = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
            if (model == null)
                throw new System.InvalidOperationException($"Could not import the strategy model at {assetPath}.");
            return model;
        }

        static void EnsureRuntimeHudFields(ArenaHUD hud)
        {
            if (hud == null)
                throw new System.InvalidOperationException("The combat arena HUD is missing.");
            var parent = hud.transform;
            if (hud.DifficultyText == null)
                hud.DifficultyText = CreateText(parent, "AI Difficulty", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(420f, 30f), 18, TextAnchor.MiddleCenter, "AI difficulty: HARD (1 / 2 / 3)");
            if (hud.OpponentStyleText == null)
                hud.OpponentStyleText = CreateText(parent, "Opponent Style", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(420f, 26f), 15, TextAnchor.MiddleCenter, "Opponent style: ANALYZING");
            if (hud.SessionStatsText == null)
                hud.SessionStatsText = CreateText(parent, "Session Stats", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(400f, 26f), 15, TextAnchor.MiddleCenter, "Session  W 0   L 0   D 0");
        }

        [MenuItem("Intelligent Game Opponent/Build Combat Arena Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorMaterial = CreateMaterial("ArenaFloor", new Color(0.12f, 0.17f, 0.21f));
            var trimMaterial = CreateMaterial("ArenaTrim", new Color(0.32f, 0.43f, 0.49f));
            var playerMaterial = CreateMaterial("PlayerTeal", new Color(0.05f, 0.68f, 0.73f));
            var opponentMaterial = CreateMaterial("OpponentCoral", new Color(0.94f, 0.27f, 0.22f));
            var accentMaterial = CreateMaterial("ArenaAccent", new Color(0.96f, 0.73f, 0.22f));

            CreateArenaGeometry(floorMaterial, trimMaterial, accentMaterial);
            CreateLighting();
            var camera = CreateCamera();
            var player = CreateFighter("Player", new Vector3(0f, 1f, -3f), 0f, playerMaterial);
            var opponent = CreateFighter("Scripted Opponent", new Vector3(0f, 1f, 3f), 180f, opponentMaterial);
            var hud = CreateHud();

            var matchObject = new GameObject("Match Manager");
            var match = matchObject.AddComponent<ArenaMatchManager>();
            SetReference(match, "player", player);
            SetReference(match, "opponent", opponent);
            SetReference(match, "hud", hud);

            var playerInput = player.gameObject.AddComponent<PlayerCombatInput>();
            SetReference(playerInput, "combatant", player);
            SetReference(playerInput, "match", match);

            var scripted = opponent.gameObject.AddComponent<ScriptedOpponent>();
            SetReference(scripted, "combatant", opponent);
            SetReference(scripted, "target", player);
            SetReference(scripted, "match", match);
            opponent.gameObject.AddComponent<OpponentTelemetryRecorder>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Combat arena scene created at {ScenePath} ({camera.name}).");
        }

        static void CreateArenaGeometry(Material floor, Material trim, Material accent)
        {
            CreateCube("Arena Floor", new Vector3(0f, -0.25f, 0f), new Vector3(16f, 0.5f, 16f), floor);
            CreateCube("North Wall", new Vector3(0f, 0.75f, 8f), new Vector3(16f, 1.5f, 0.35f), trim);
            CreateCube("South Wall", new Vector3(0f, 0.75f, -8f), new Vector3(16f, 1.5f, 0.35f), trim);
            CreateCube("East Wall", new Vector3(8f, 0.75f, 0f), new Vector3(0.35f, 1.5f, 16f), trim);
            CreateCube("West Wall", new Vector3(-8f, 0.75f, 0f), new Vector3(0.35f, 1.5f, 16f), trim);

            var center = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            center.name = "Arena Center Marker";
            center.transform.position = new Vector3(0f, 0.015f, 0f);
            center.transform.localScale = new Vector3(5.5f, 0.02f, 5.5f);
            center.GetComponent<Renderer>().sharedMaterial = accent;
            Object.DestroyImmediate(center.GetComponent<Collider>());

            for (var x = -1; x <= 1; x += 2)
            for (var z = -1; z <= 1; z += 2)
                CreateCube("Corner Pillar", new Vector3(x * 6.9f, 1f, z * 6.9f), new Vector3(0.6f, 2f, 0.6f), trim);
        }

        static void CreateLighting()
        {
            var lightObject = new GameObject("Arena Key Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(0.88f, 0.93f, 1f);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.33f, 0.38f);
        }

        static Camera CreateCamera()
        {
            var cameraObject = new GameObject("Arena Camera");
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 10f, -12f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.2f, 0f));
            camera.fieldOfView = 52f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.075f, 0.09f);
            return camera;
        }

        static ArenaCombatant CreateFighter(string name, Vector3 position, float yaw, Material material)
        {
            var fighter = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fighter.name = name;
            fighter.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            fighter.GetComponent<Renderer>().sharedMaterial = material;
            fighter.GetComponent<CapsuleCollider>().radius = 0.48f;
            fighter.GetComponent<CapsuleCollider>().height = 2f;
            fighter.AddComponent<Rigidbody>();
            var combatant = fighter.AddComponent<ArenaCombatant>();
            combatant.DisplayName = name;
            fighter.AddComponent<CombatantHealth>();
            return combatant;
        }

        static ArenaHUD CreateHud()
        {
            var canvasObject = new GameObject("Combat HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            var hud = canvasObject.AddComponent<ArenaHUD>();
            hud.PlayerHealthFill = CreateHealthBar(canvasObject.transform, "Player Health", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -78f), new Vector2(470f, 30f), new Color(0.05f, 0.72f, 0.72f));
            hud.OpponentHealthFill = CreateHealthBar(canvasObject.transform, "Opponent Health", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-500f, -78f), new Vector2(470f, 30f), new Color(0.94f, 0.29f, 0.22f));
            hud.PlayerHealthText = CreateText(canvasObject.transform, "Player Health Text", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -48f), new Vector2(460f, 30f), 22, TextAnchor.MiddleLeft, "PLAYER  100 / 100");
            hud.OpponentHealthText = CreateText(canvasObject.transform, "Opponent Health Text", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -48f), new Vector2(460f, 30f), 22, TextAnchor.MiddleRight, "OPPONENT  100 / 100");
            hud.TimerText = CreateText(canvasObject.transform, "Match Timer", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(180f, 70f), 38, TextAnchor.MiddleCenter, "02:00");
            hud.DifficultyText = CreateText(canvasObject.transform, "AI Difficulty", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(420f, 30f), 18, TextAnchor.MiddleCenter, "AI difficulty: HARD (1 / 2 / 3)");
            hud.OpponentStyleText = CreateText(canvasObject.transform, "Opponent Style", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(420f, 26f), 15, TextAnchor.MiddleCenter, "Opponent style: ANALYZING");
            hud.ResultText = CreateText(canvasObject.transform, "Match Result", new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(700f, 100f), 54, TextAnchor.MiddleCenter, string.Empty);
            hud.StatsText = CreateText(canvasObject.transform, "Match Stats", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 38f), 18, TextAnchor.MiddleCenter, "Damage dealt  0     Damage received  0");
            hud.SessionStatsText = CreateText(canvasObject.transform, "Session Stats", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(400f, 26f), 15, TextAnchor.MiddleCenter, "Session  W 0   L 0   D 0");
            CreateText(canvasObject.transform, "Controls", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1250f, 30f), 14, TextAnchor.MiddleCenter, "WASD move · Q/E turn · J or click attack · Space dodge · Shift defend · R reset · 1/2/3 AI difficulty");
            return hud;
        }

        static Image CreateHealthBar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            var background = new GameObject(name + " Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(parent, false);
            var bgRect = (RectTransform)background.transform;
            bgRect.anchorMin = anchor;
            bgRect.anchorMax = anchor;
            bgRect.pivot = pivot;
            bgRect.anchoredPosition = position;
            bgRect.sizeDelta = size;
            background.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.11f, 0.95f);

            var fillObject = new GameObject(name + " Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(background.transform, false);
            var fillRect = (RectTransform)fillObject.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);
            var fill = fillObject.GetComponent<Image>();
            fill.color = color;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            return fill;
        }

        static Text CreateText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, string content)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var rect = (RectTransform)textObject.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetPositionAndRotation(position, Quaternion.identity);
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        static Material CreateMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            return material;
        }

        static void BuildPlayer(string[] scenes, string output, string label)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException($"{label} build failed: {report.summary.result}");
            Debug.Log($"{label} built at {output}.");
        }

        static void SetReference(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBoolean(Object target, string property, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
