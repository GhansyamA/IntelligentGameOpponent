using IntelligentGameOpponent.Combat;
using IntelligentGameOpponent.Core;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace IntelligentGameOpponent.Agents
{
    public sealed class CombatObservationCollector : MonoBehaviour
    {
        const float ArenaHalfExtent = 8f;

        public const int ObservationCount = 20;

        public void Collect(VectorSensor sensor, ArenaCombatant self, ArenaCombatant opponent, ArenaMatchManager match)
        {
            var offset = opponent.transform.position - self.transform.position;
            var planarOffset = new Vector3(offset.x, 0f, offset.z);
            var distance = planarOffset.magnitude;
            var direction = distance > 0.001f ? planarOffset / distance : Vector3.zero;
            var localOffset = self.transform.InverseTransformDirection(planarOffset);
            var localSelfVelocity = self.transform.InverseTransformDirection(self.CurrentVelocity);
            var localOpponentVelocity = self.transform.InverseTransformDirection(opponent.CurrentVelocity);
            var relativeFacing = Vector3.Dot(self.transform.forward, direction);
            var opponentFacing = Vector3.Dot(opponent.transform.forward, -direction);

            sensor.AddObservation(self.Health.CurrentHealth / self.Health.MaxHealth);
            sensor.AddObservation(opponent.Health.CurrentHealth / opponent.Health.MaxHealth);
            sensor.AddObservation(Mathf.Clamp(localOffset.x / (ArenaHalfExtent * 2f), -1f, 1f));
            sensor.AddObservation(Mathf.Clamp(localOffset.z / (ArenaHalfExtent * 2f), -1f, 1f));
            sensor.AddObservation(Mathf.Clamp01(distance / (ArenaHalfExtent * 2f)));
            sensor.AddObservation(relativeFacing);
            sensor.AddObservation(opponentFacing);
            sensor.AddObservation(Mathf.Clamp(localSelfVelocity.x / 6f, -1f, 1f));
            sensor.AddObservation(Mathf.Clamp(localSelfVelocity.z / 6f, -1f, 1f));
            sensor.AddObservation(Mathf.Clamp(localOpponentVelocity.x / 6f, -1f, 1f));
            sensor.AddObservation(Mathf.Clamp(localOpponentVelocity.z / 6f, -1f, 1f));
            sensor.AddObservation(self.AttackCooldownRemaining);
            sensor.AddObservation(opponent.AttackCooldownRemaining);
            sensor.AddObservation(self.DodgeCooldownRemaining / 2f);
            sensor.AddObservation(opponent.DodgeCooldownRemaining / 2f);
            sensor.AddObservation(Mathf.Clamp01((ArenaHalfExtent - Mathf.Abs(self.transform.position.x)) / ArenaHalfExtent));
            sensor.AddObservation(Mathf.Clamp01((ArenaHalfExtent - Mathf.Abs(self.transform.position.z)) / ArenaHalfExtent));
            sensor.AddObservation(Mathf.Clamp01((ArenaHalfExtent - Mathf.Abs(opponent.transform.position.x)) / ArenaHalfExtent));
            sensor.AddObservation(Mathf.Clamp01((ArenaHalfExtent - Mathf.Abs(opponent.transform.position.z)) / ArenaHalfExtent));
            sensor.AddObservation(Mathf.Clamp01(match.TimeRemaining / 120f));
        }
    }
}
