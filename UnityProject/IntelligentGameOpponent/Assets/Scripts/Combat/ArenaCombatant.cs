using System;
using UnityEngine;

namespace IntelligentGameOpponent.Combat
{
    [RequireComponent(typeof(Rigidbody), typeof(CombatantHealth))]
    public sealed class ArenaCombatant : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float moveSpeed = 4.5f;
        [SerializeField, Min(1f)] float turnSpeed = 540f;
        [SerializeField, Min(0.1f)] float attackRange = 2.1f;
        [SerializeField, Min(0.1f)] float attackDamage = 14f;
        [SerializeField, Min(0.1f)] float attackCooldown = 0.9f;
        [SerializeField, Min(0.1f)] float dodgeCooldown = 2f;
        [SerializeField, Min(0.05f)] float dodgeDuration = 0.3f;
        [SerializeField, Range(0f, 1f)] float defendedDamageMultiplier = 0.35f;
        [SerializeField] Transform target;

        Rigidbody body;
        CombatantHealth health;
        Vector2 moveInput;
        float turnInput;
        float attackTimer;
        float dodgeCooldownTimer;
        float dodgeTimer;
        Vector3 dodgeDirection;
        Vector3 currentVelocity;

        public string DisplayName { get; set; }
        public CombatantHealth Health => health;
        public Transform Target => target;
        public float AttackRange => attackRange;
        public float DamageDealt { get; private set; }
        public float DamageReceived { get; private set; }
        public int SuccessfulDodges { get; private set; }
        public bool IsDodging => dodgeTimer > 0f;
        public bool IsDefending { get; private set; }
        public Vector3 CurrentVelocity => currentVelocity;
        public float AttackCooldownRemaining => attackTimer;
        public float DodgeCooldownRemaining => dodgeCooldownTimer;
        public Vector3 DesiredMoveDirection
        {
            get
            {
                var local = new Vector3(moveInput.x, 0f, moveInput.y);
                var world = transform.TransformDirection(local).normalized;
                if (IsDodging)
                    world += dodgeDirection * 1.8f;
                return world.sqrMagnitude > 1f ? world.normalized : world;
            }
        }

        public event Action<float> DamageDealtEvent;
        public event Action<float> DamageReceivedEvent;
        public event Action AttackStarted;
        public event Action DodgeStarted;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            health = GetComponent<CombatantHealth>();
            body.useGravity = false;
            body.isKinematic = true;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void Update()
        {
            attackTimer = Mathf.Max(0f, attackTimer - Time.deltaTime);
            dodgeCooldownTimer = Mathf.Max(0f, dodgeCooldownTimer - Time.deltaTime);
            dodgeTimer = Mathf.Max(0f, dodgeTimer - Time.deltaTime);
            if (dodgeTimer <= 0f)
                dodgeDirection = Vector3.zero;
        }

        void FixedUpdate()
        {
            if (!health.IsAlive)
                return;

            if (Mathf.Abs(turnInput) > 0.001f)
                body.MoveRotation(GetDesiredRotation(Time.fixedDeltaTime));

            var world = DesiredMoveDirection;
            currentVelocity = world * moveSpeed;
            body.MovePosition(body.position + world * moveSpeed * Time.fixedDeltaTime);
        }

        public Quaternion GetDesiredRotation(float deltaTime) =>
            body.rotation * Quaternion.Euler(0f, turnInput * turnSpeed * deltaTime, 0f);

        public void SetTarget(Transform newTarget) => target = newTarget;

        public void SetMovement(Vector2 input) => moveInput = Vector2.ClampMagnitude(input, 1f);

        public void SetTurn(float input) => turnInput = Mathf.Clamp(input, -1f, 1f);

        public void SetDefending(bool defending) => IsDefending = defending;

        public void FaceTarget(float deltaTime)
        {
            if (target == null)
                return;
            var direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return;
            var desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, desired, turnSpeed * deltaTime));
        }

        public bool TryAttack()
        {
            if (attackTimer > 0f || !health.IsAlive || target == null)
                return false;

            attackTimer = attackCooldown;
            AttackStarted?.Invoke();
            var targetCombatant = target.GetComponentInParent<ArenaCombatant>();
            if (targetCombatant == null || !targetCombatant.Health.IsAlive)
                return true;

            var offset = targetCombatant.transform.position - transform.position;
            offset.y = 0f;
            var inRange = offset.magnitude <= attackRange;
            var inFront = offset.sqrMagnitude > 0.001f && Vector3.Dot(transform.forward, offset.normalized) >= 0.35f;
            if (inRange && inFront)
            {
                var applied = targetCombatant.ReceiveAttack(attackDamage);
                if (applied > 0f)
                {
                    DamageDealt += applied;
                    DamageDealtEvent?.Invoke(applied);
                }
            }
            return true;
        }

        public bool TryDodge(Vector2 input)
        {
            if (dodgeCooldownTimer > 0f || !health.IsAlive)
                return false;

            var local = new Vector3(input.x, 0f, input.y);
            var direction = local.sqrMagnitude > 0.001f ? transform.TransformDirection(local).normalized : -transform.forward;
            direction.y = 0f;
            dodgeDirection = direction.normalized;
            dodgeTimer = dodgeDuration;
            dodgeCooldownTimer = dodgeCooldown;
            DodgeStarted?.Invoke();
            IsDefending = false;
            return true;
        }

        public float ReceiveAttack(float damage)
        {
            if (IsDodging)
            {
                SuccessfulDodges++;
                return 0f;
            }
            if (!health.IsAlive)
                return 0f;
            var adjusted = IsDefending ? damage * defendedDamageMultiplier : damage;
            var applied = health.ApplyDamage(adjusted);
            if (applied > 0f)
            {
                DamageReceived += applied;
                DamageReceivedEvent?.Invoke(applied);
            }
            return applied;
        }

        public void ResetCombatant(Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            moveInput = Vector2.zero;
            turnInput = 0f;
            currentVelocity = Vector3.zero;
            attackTimer = 0f;
            dodgeCooldownTimer = 0f;
            dodgeTimer = 0f;
            dodgeDirection = Vector3.zero;
            IsDefending = false;
            DamageDealt = 0f;
            DamageReceived = 0f;
            SuccessfulDodges = 0;
            health.ResetHealth();
        }
    }
}
