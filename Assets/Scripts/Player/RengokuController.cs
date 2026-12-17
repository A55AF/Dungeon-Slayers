using System;
using System.Collections;
using UnityEngine;
using DungeonSlayers.Combat;

namespace DungeonSlayers.Player
{
    /// <summary>
    /// Full real-time character controller for Rengoku in Dungeon Slayers:
    /// - Camera-relative movement & smooth facing
    /// - Basic 3-hit sword combo (0.5s cooldown, 1.5u reach)
    /// - Dodge / Roll with i-frames (0.5s duration, 1.5s cooldown)
    /// - 4 One-Use-Per-Room Skills (Power Strike, Second Wind, Shield Wall, Stun)
    /// - Consumables (Heal item, Strength boost) & Room Reset
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(KnightStats))]
    [RequireComponent(typeof(SkillSystem))]
    public class RengokuController : MonoBehaviour, IRoomResettable
    {
        [Header("References")]
        public Animator animator;
        public TrailRenderer swordTrail;
        public Transform cameraTransform;

        [Header("Movement")]
        public float moveSpeed = 6.5f;
        public float walkSpeed = 3.2f;
        public float rotationSpeed = 14f;
        public float gravity = -20f;

        [Header("Combat (Homeplay 3)")]
        public float attackCooldown = 0.5f;
        public float attackRange = 1.5f;        // Edge-to-edge melee reach (Homeplay 3: 1.5 units)
        public float comboResetTime = 1.4f;

        [Header("Dodge / Slide Attack (Homeplay 3)")]
        public float dodgeDuration = 0.5f;      // 0.5s invulnerable slide movement
        public float dodgeCooldown = 1.5f;      // 1.5s cooldown
        public float dodgeSpeed = 11.5f;
        public float slideAttackHitDelay = 0.16f;   // After the 0.5s slide ends (norm ~0.66 peak slash)
        public float slideAttackRecovery = 0.45f;   // Let the follow-up slash finish cleanly
        public float slideAttackDamageMultiplier = 1.0f;

        [Header("Keybindings")]
        public KeyCode attackKeyAlt = KeyCode.J;
        public KeyCode dodgeKey = KeyCode.Space;
        public KeyCode dodgeKeyAlt = KeyCode.LeftShift;
        public KeyCode powerStrikeKey = KeyCode.Alpha1;
        public KeyCode secondWindKey = KeyCode.Alpha2;
        public KeyCode shieldWallKey = KeyCode.Alpha3;
        public KeyCode stunKey = KeyCode.Alpha4;
        public KeyCode healItemKey = KeyCode.H;
        public KeyCode boostItemKey = KeyCode.B;
        public KeyCode resetRoomKey = KeyCode.T;
        public KeyCode testSelfDamageKey = KeyCode.K;

        public float AttackCooldownRemaining => Mathf.Max(0f, nextAttackTime - Time.time);
        public float DodgeCooldownRemaining => Mathf.Max(0f, nextDodgeTime - Time.time);
        public bool IsActionLocked => isDodging || Time.time < actionLockUntil;

        public event Action<string> OnCombatLog;

        private CharacterController controller;
        private KnightStats stats;
        private SkillSystem skillSystem;

        private float verticalVelocity;
        private float nextAttackTime;
        private float nextDodgeTime;
        private float actionLockUntil;
        private float lastAttackTime;
        private int comboIndex;

        private bool isDodging;
        private Vector3 dodgeDirection;
        private Coroutine trailRoutine;
        private float smoothedAnimSpeed;

        // Saved room-entry snapshot for IRoomResettable
        private bool hasSavedRoomState;
        private Vector3 savedRoomPos;
        private Quaternion savedRoomRot;
        private KnightStats.RoomSnapshot savedStatsSnapshot;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            stats = GetComponent<KnightStats>();
            skillSystem = GetComponent<SkillSystem>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (swordTrail == null)
                swordTrail = GetComponentInChildren<TrailRenderer>();

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            if (animator != null)
                animator.applyRootMotion = false;
        }

        private void OnEnable()
        {
            stats.OnDamaged += HandleDamaged;
            stats.OnDamageNegated += HandleFeedback;
            stats.OnDied += HandleDied;
            stats.OnRevived += HandleRevived;
            skillSystem.OnCombatFeedback += HandleFeedback;
        }

        private void OnDisable()
        {
            stats.OnDamaged -= HandleDamaged;
            stats.OnDamageNegated -= HandleFeedback;
            stats.OnDied -= HandleDied;
            stats.OnRevived -= HandleRevived;
            skillSystem.OnCombatFeedback -= HandleFeedback;
        }

        private void Update()
        {
            // Room reset works even when dead!
            if (Input.GetKeyDown(resetRoomKey))
            {
                RestartRoom();
                return;
            }

            if (stats.IsDead)
            {
                ApplyGravityOnly();
                return;
            }

            HandleCombatAndSkillInputs();
            HandleMovement();
        }

        private void HandleMovement()
        {
            if (isDodging)
            {
                Vector3 dodgeMove = dodgeDirection * dodgeSpeed;
                ApplyGravity(ref dodgeMove);
                controller.Move(dodgeMove * Time.deltaTime);
                UpdateAnimSpeed(1f);
                return;
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = new Vector3(h, 0f, v);
            bool hasInput = inputDir.sqrMagnitude > 0.01f;

            Vector3 moveDir = Vector3.zero;
            if (hasInput && !IsActionLocked)
            {
                inputDir.Normalize();
                if (cameraTransform != null)
                {
                    Vector3 camFwd = cameraTransform.forward;
                    camFwd.y = 0f;
                    camFwd.Normalize();
                    Vector3 camRight = cameraTransform.right;
                    camRight.y = 0f;
                    camRight.Normalize();
                    moveDir = (camFwd * inputDir.z + camRight * inputDir.x).normalized;
                }
                else
                {
                    moveDir = inputDir;
                }

                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            bool walkHeld = Input.GetKey(KeyCode.LeftControl);
            float speed = walkHeld ? walkSpeed : moveSpeed;
            Vector3 velocity = moveDir * speed;
            ApplyGravity(ref velocity);
            controller.Move(velocity * Time.deltaTime);

            float targetAnim = (!hasInput || IsActionLocked) ? 0f : (walkHeld ? 0.45f : 1f);
            UpdateAnimSpeed(targetAnim);
        }

        private void UpdateAnimSpeed(float target)
        {
            smoothedAnimSpeed = Mathf.Lerp(smoothedAnimSpeed, target, 12f * Time.deltaTime);
            if (animator != null)
                animator.SetFloat("Speed", smoothedAnimSpeed);
        }

        private void ApplyGravity(ref Vector3 velocity)
        {
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            else
                verticalVelocity += gravity * Time.deltaTime;

            velocity.y = verticalVelocity;
        }

        private void ApplyGravityOnly()
        {
            Vector3 v = Vector3.zero;
            ApplyGravity(ref v);
            controller.Move(v * Time.deltaTime);
            UpdateAnimSpeed(0f);
        }

        private void HandleCombatAndSkillInputs()
        {
            // Dodge can interrupt attacks for crisp action-RPG feel
            if ((Input.GetKeyDown(dodgeKey) || Input.GetKeyDown(dodgeKeyAlt)) && Time.time >= nextDodgeTime && !isDodging)
            {
                StartCoroutine(DodgeRoutine());
                return;
            }

            if (isDodging) return;

            // Basic Attack (Left Mouse Button or J)
            if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(attackKeyAlt)) && Time.time >= nextAttackTime)
            {
                PerformBasicAttack();
                return;
            }

            // 4 One-Use Skills
            if (Input.GetKeyDown(powerStrikeKey) || Input.GetKeyDown(KeyCode.Q))
            {
                FaceNearestEnemy(skillSystem.powerStrikeRange + 1.5f);
                if (skillSystem.TryUseSkill(SkillType.PowerStrike, FindNearestEnemy, TriggerAnim, EnableSwordTrailFor))
                    actionLockUntil = Time.time + 0.65f;
            }
            else if (Input.GetKeyDown(secondWindKey) || Input.GetKeyDown(KeyCode.E))
            {
                if (skillSystem.TryUseSkill(SkillType.SecondWind, FindNearestEnemy, TriggerAnim, EnableSwordTrailFor))
                    actionLockUntil = Time.time + 0.55f;
            }
            else if (Input.GetKeyDown(shieldWallKey) || Input.GetKeyDown(KeyCode.R))
            {
                if (skillSystem.TryUseSkill(SkillType.ShieldWall, FindNearestEnemy, TriggerAnim, EnableSwordTrailFor))
                    actionLockUntil = Time.time + 0.35f;
            }
            else if (Input.GetKeyDown(stunKey) || Input.GetKeyDown(KeyCode.F))
            {
                FaceNearestEnemy(skillSystem.stunRange + 1.5f);
                if (skillSystem.TryUseSkill(SkillType.Stun, FindNearestEnemy, TriggerAnim, EnableSwordTrailFor))
                    actionLockUntil = Time.time + 0.45f;
            }

            // Consumables (Homeplay 3)
            if (Input.GetKeyDown(healItemKey))
            {
                if (stats.UseHealingItem())
                    HandleFeedback("Used Healing Item! +25 HP");
                else
                    HandleFeedback("Cannot use Healing Item (none left or full HP)");
            }

            if (Input.GetKeyDown(boostItemKey))
            {
                if (stats.UseStrengthBoost())
                    HandleFeedback("Strength Boost ACTIVE! +25% Attack Power this room!");
                else
                    HandleFeedback("Cannot use Strength Boost (none left or already boosted)");
            }

            // Debug key to test incoming enemy damage, Shield Wall blocking, Dodge i-frames, and Death
            if (Input.GetKeyDown(testSelfDamageKey))
            {
                stats.TakeDamage(20f);
            }
        }

        private void PerformBasicAttack()
        {
            if (Time.time - lastAttackTime > comboResetTime)
                comboIndex = 0;

            int currentCombo = comboIndex;
            comboIndex = (comboIndex + 1) % 3;
            lastAttackTime = Time.time;

            // Exact per-clip durations and peak-blade hit timings (matching Animator speeds)
            float swingDuration = currentCombo == 2 ? 0.78f : 0.63f;
            float hitDelay = currentCombo == 0 ? 0.31f : (currentCombo == 1 ? 0.27f : 0.43f);

            // Wait for full animation completion before allowing next attack or running away
            nextAttackTime = Time.time + Mathf.Max(attackCooldown, swingDuration - 0.04f);
            actionLockUntil = Time.time + swingDuration - 0.05f;

            FaceNearestEnemy(attackRange + 1.5f);

            if (animator != null)
            {
                animator.SetInteger("AttackCombo", currentCombo);
                animator.SetTrigger("Attack");
            }

            EnableSwordTrailFor(swingDuration * 0.75f);
            StartCoroutine(DelayedBasicAttackHit(hitDelay));
        }

        private IEnumerator DelayedBasicAttackHit(float hitDelay)
        {
            yield return new WaitForSeconds(hitDelay);
            var target = FindNearestEnemy(attackRange);
            if (target != null && target.IsAlive)
            {
                float dmg = stats.RollDamage(1f, out bool isCrit);
                target.TakeDamage(dmg, isCrit);
                HandleFeedback(isCrit ? $"CRIT HIT! {dmg:0.#} dmg" : $"Slash! {dmg:0.#} dmg");
            }
        }

        private IEnumerator DodgeRoutine()
        {
            isDodging = true;
            stats.IsDodging = true;
            nextDodgeTime = Time.time + dodgeCooldown;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f)
            {
                Vector3 raw = new Vector3(h, 0f, v).normalized;
                if (cameraTransform != null)
                {
                    Vector3 f = cameraTransform.forward; f.y = 0f; f.Normalize();
                    Vector3 r = cameraTransform.right; r.y = 0f; r.Normalize();
                    dodgeDirection = (f * raw.z + r * raw.x).normalized;
                }
                else
                {
                    dodgeDirection = raw;
                }
                transform.rotation = Quaternion.LookRotation(dodgeDirection, Vector3.up);
            }
            else
            {
                dodgeDirection = transform.forward;
            }

            TriggerAnim("Dodge");
            HandleFeedback("Slide Dodge! (Invulnerable 0.5s -> Follow-up Slash!)");

            // Phase 1: 0.5s invulnerable forward slide
            yield return new WaitForSeconds(dodgeDuration);

            isDodging = false;
            stats.IsDodging = false;

            // Phase 2: Follow-up sword slash at the end of the slide animation!
            if (stats.IsDead) yield break;

            actionLockUntil = Time.time + slideAttackRecovery;
            nextAttackTime = Mathf.Max(nextAttackTime, Time.time + slideAttackRecovery);
            FaceNearestEnemy(attackRange + 1.8f);
            EnableSwordTrailFor(slideAttackRecovery);

            yield return new WaitForSeconds(slideAttackHitDelay);

            if (stats.IsDead) yield break;
            var target = FindNearestEnemy(attackRange + 0.4f);
            if (target != null && target.IsAlive)
            {
                float dmg = stats.RollDamage(slideAttackDamageMultiplier, out bool isCrit);
                target.TakeDamage(dmg, isCrit);
                HandleFeedback(isCrit ? $"SLIDE SLASH CRIT! {dmg:0.#} dmg!" : $"Slide Slash! {dmg:0.#} dmg");
            }
        }

        private void FaceNearestEnemy(float searchRange)
        {
            var target = FindNearestEnemy(searchRange);
            if (target == null) return;
            Vector3 toTarget = target.Transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        }

        /// <summary>
        /// Finds the nearest living IDamageable within edge-to-edge melee reach.
        /// </summary>
        public IDamageable FindNearestEnemy(float maxEdgeDistance)
        {
            float myRadius = controller != null ? controller.radius : 0.4f;
            float scanRadius = maxEdgeDistance + myRadius + 2.0f;
            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.9f, scanRadius);

            IDamageable best = null;
            float bestDist = float.MaxValue;

            foreach (var col in hits)
            {
                if (col.transform.IsChildOf(transform)) continue;
                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive) continue;

                Vector3 a = transform.position; a.y = 0f;
                Vector3 b = dmg.Transform.position; b.y = 0f;
                float edgeDist = Vector3.Distance(a, b) - myRadius - dmg.SurfaceRadius;
                if (edgeDist <= maxEdgeDistance && edgeDist < bestDist)
                {
                    bestDist = edgeDist;
                    best = dmg;
                }
            }
            return best;
        }

        public void RestartRoom()
        {
            if (DungeonManager.Instance != null && DungeonManager.Instance.CurrentRoom != null)
            {
                DungeonManager.Instance.KnightDied();
                return;
            }

            StopAllCoroutines();
            isDodging = false;
            actionLockUntil = 0f;
            if (swordTrail != null) swordTrail.emitting = false;

            stats.ResetForRoomStart();
            skillSystem.ResetRoomSkills();

            if (animator != null)
            {
                animator.SetBool("IsDead", false);
                animator.SetTrigger("Reset");
            }
        }

        // ---------- IRoomResettable (called by DungeonManager) ----------

        public void SaveState()
        {
            hasSavedRoomState = true;
            savedRoomPos = transform.position;
            savedRoomRot = transform.rotation;
            savedStatsSnapshot = stats.CaptureSnapshot();
        }

        public void RestoreState()
        {
            StopAllCoroutines();
            isDodging = false;
            actionLockUntil = 0f;
            if (swordTrail != null) swordTrail.emitting = false;

            if (hasSavedRoomState)
            {
                // Disable CharacterController around teleport so Unity does not ignore transform.position
                controller.enabled = false;
                transform.position = savedRoomPos;
                transform.rotation = savedRoomRot;
                controller.enabled = true;
                stats.RestoreSnapshot(savedStatsSnapshot);
            }
            else
            {
                stats.ResetForRoomStart();
            }

            if (animator != null)
            {
                animator.SetBool("IsDead", false);
                animator.SetTrigger("Reset");
            }
        }

        public void OnRoomStarted()
        {
            skillSystem.ResetRoomSkills();
        }

        private void TriggerAnim(string triggerName)
        {
            if (animator != null)
                animator.SetTrigger(triggerName);
        }

        private void EnableSwordTrailFor(float duration)
        {
            if (swordTrail == null) return;
            if (trailRoutine != null) StopCoroutine(trailRoutine);
            trailRoutine = StartCoroutine(SwordTrailRoutine(duration));
        }

        private IEnumerator SwordTrailRoutine(float duration)
        {
            swordTrail.emitting = true;
            yield return new WaitForSeconds(duration);
            swordTrail.emitting = false;
            trailRoutine = null;
        }

        private void HandleDamaged(float amount)
        {
            HandleFeedback($"Took {amount:0.#} damage!");
            if (!stats.IsDead)
                TriggerAnim("Hit");
        }

        private void HandleDied()
        {
            HandleFeedback("KNIGHT DEFEATED!");
            if (animator != null)
            {
                animator.SetBool("IsDead", true);
                animator.SetTrigger("Die");
            }

            if (DungeonManager.Instance != null && DungeonManager.Instance.CurrentRoom != null)
            {
                StartCoroutine(DelayedRoomRestartOnDeath());
            }
            else
            {
                HandleFeedback("Press [T] to Restart Room.");
            }
        }

        private IEnumerator DelayedRoomRestartOnDeath()
        {
            yield return new WaitForSeconds(1.5f);
            if (stats.IsDead && DungeonManager.Instance != null)
                DungeonManager.Instance.KnightDied();
        }

        private void HandleRevived()
        {
            if (animator != null)
            {
                animator.SetBool("IsDead", false);
                animator.SetTrigger("Reset");
            }
        }

        private void HandleFeedback(string msg)
        {
            Debug.Log("[DungeonSlayers] " + msg);
            OnCombatLog?.Invoke(msg);
        }
    }
}
