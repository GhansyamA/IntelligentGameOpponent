using System.Reflection;
using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using IntelligentGameOpponent.Agents;
using NUnit.Framework;
using UnityEngine;

namespace IntelligentGameOpponent.Tests
{
    public sealed class CombatAndMatchTests
    {
        GameObject playerObject;
        GameObject opponentObject;

        [TearDown]
        public void TearDown()
        {
            if (playerObject != null)
                Object.DestroyImmediate(playerObject);
            if (opponentObject != null)
                Object.DestroyImmediate(opponentObject);
        }

        [Test]
        public void HealthDamageClampsAtZeroAndEmitsDeathOnce()
        {
            var healthObject = new GameObject("Health Test");
            var health = healthObject.AddComponent<CombatantHealth>();
            health.SetMaxHealth(50f);
            var deaths = 0;
            health.Died += () => deaths++;

            Assert.That(health.ApplyDamage(20f), Is.EqualTo(20f).Within(0.001f));
            Assert.That(health.CurrentHealth, Is.EqualTo(30f).Within(0.001f));
            Assert.That(health.ApplyDamage(60f), Is.EqualTo(30f).Within(0.001f));
            Assert.That(health.CurrentHealth, Is.Zero);
            Assert.That(health.ApplyDamage(5f), Is.Zero);
            Assert.That(deaths, Is.EqualTo(1));
            Object.DestroyImmediate(healthObject);
        }

        [Test]
        public void AttackDealsDamageOnlyOncePerCooldown()
        {
            CreateCombatants(1.5f);
            playerObject.transform.rotation = Quaternion.identity;
            var attacker = playerObject.GetComponent<ArenaCombatant>();
            var defender = opponentObject.GetComponent<ArenaCombatant>();
            attacker.SetTarget(opponentObject.transform);

            Assert.That(attacker.TryAttack(), Is.True);
            Assert.That(defender.Health.CurrentHealth, Is.LessThan(100f));
            var healthAfterFirstHit = defender.Health.CurrentHealth;
            Assert.That(attacker.TryAttack(), Is.False);
            Assert.That(defender.Health.CurrentHealth, Is.EqualTo(healthAfterFirstHit));
        }

        [Test]
        public void DodgeAvoidsDamageAndRespectsCooldown()
        {
            CreateCombatants(1.5f);
            var defender = opponentObject.GetComponent<ArenaCombatant>();

            Assert.That(defender.TryDodge(Vector2.left), Is.True);
            Assert.That(defender.IsDodging, Is.True);
            Assert.That(defender.TryDodge(Vector2.right), Is.False);
            Assert.That(defender.ReceiveAttack(20f), Is.Zero);
            Assert.That(defender.Health.CurrentHealth, Is.EqualTo(100f));
            Assert.That(defender.SuccessfulDodges, Is.EqualTo(1));
        }

        [Test]
        public void DefenceReducesIncomingDamage()
        {
            CreateCombatants(1.5f);
            var defender = opponentObject.GetComponent<ArenaCombatant>();
            defender.SetDefending(true);

            Assert.That(defender.ReceiveAttack(20f), Is.EqualTo(7f).Within(0.001f));
            Assert.That(defender.Health.CurrentHealth, Is.EqualTo(93f).Within(0.001f));
        }

        [Test]
        public void MovementAndTurnInputsMoveAndRotateCombatant()
        {
            CreateCombatants(3f);
            var combatant = playerObject.GetComponent<ArenaCombatant>();
            combatant.SetMovement(Vector2.up);
            Assert.That(combatant.DesiredMoveDirection.z, Is.GreaterThan(0f));

            var initialRotation = combatant.transform.rotation;
            combatant.SetTurn(1f);
            Assert.That(Quaternion.Angle(combatant.GetDesiredRotation(Time.fixedDeltaTime), initialRotation), Is.GreaterThan(0f));
        }

        [Test]
        public void MatchEndsOnKnockoutAndResetRestoresCombatants()
        {
            CreateCombatants(3f);
            var player = playerObject.GetComponent<ArenaCombatant>();
            var opponent = opponentObject.GetComponent<ArenaCombatant>();
            var managerObject = new GameObject("Match Manager Test");
            var manager = managerObject.AddComponent<ArenaMatchManager>();
            SetPrivateField(manager, "player", player);
            SetPrivateField(manager, "opponent", opponent);
            InvokePrivateMethod(manager, "Start");

            opponent.Health.ApplyDamage(100f);
            Assert.That(manager.Outcome, Is.EqualTo(MatchOutcome.PlayerWin));
            Assert.That(manager.IsRunning, Is.False);

            manager.ResetMatch();
            Assert.That(manager.Outcome, Is.EqualTo(MatchOutcome.InProgress));
            Assert.That(manager.IsRunning, Is.True);
            Assert.That(opponent.Health.CurrentHealth, Is.EqualTo(opponent.Health.MaxHealth));
            Assert.That(opponent.transform.position, Is.EqualTo(new Vector3(0f, 1f, 3f)));
            Object.DestroyImmediate(managerObject);
        }

        [Test]
        public void CombatAgentSpacesAndRewardSignalsHaveExpectedShape()
        {
            var rewardObject = new GameObject("Reward Test");
            var calculator = rewardObject.AddComponent<CombatRewardCalculator>();

            Assert.That(CombatObservationCollector.ObservationCount, Is.EqualTo(20));
            Assert.That(new[]
            {
                CombatActionController.MovementBranchSize,
                CombatActionController.RotationBranchSize,
                CombatActionController.AttackBranchSize,
                CombatActionController.DefenceBranchSize
            }, Is.EqualTo(new[] { 5, 3, 2, 3 }));
            Assert.That(calculator.DamageReward(14f), Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(calculator.DamageReceivedPenalty(10f), Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(calculator.DodgeReward(1), Is.EqualTo(0.5f));
            Assert.That(calculator.DodgeReward(0), Is.Zero);
            Assert.That(calculator.InactivityReward(true), Is.LessThan(0f));
            Assert.That(calculator.VictoryReward, Is.EqualTo(10f));
            Assert.That(calculator.DefeatPenalty, Is.EqualTo(10f));
            Object.DestroyImmediate(rewardObject);
        }

        void CreateCombatants(float separation)
        {
            playerObject = new GameObject("Player");
            opponentObject = new GameObject("Opponent");
            playerObject.transform.position = new Vector3(0f, 1f, 0f);
            opponentObject.transform.position = new Vector3(0f, 1f, separation);
            InitializeCombatant(playerObject);
            InitializeCombatant(opponentObject);
        }

        static void InitializeCombatant(GameObject gameObject)
        {
            var combatant = gameObject.AddComponent<ArenaCombatant>();
            var health = gameObject.GetComponent<CombatantHealth>();
            InvokePrivateMethod(health, "Awake");
            InvokePrivateMethod(combatant, "Awake");
        }

        static void SetPrivateField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find {name}");
            field.SetValue(target, value);
        }

        static void InvokePrivateMethod(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Could not find {name}");
            method.Invoke(target, null);
        }
    }
}
