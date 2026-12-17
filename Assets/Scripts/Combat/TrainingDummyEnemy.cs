using System.Collections;
using UnityEngine;
using DungeonSlayers.Player;

namespace DungeonSlayers.Combat
{
    /// <summary>
    /// Interactive Demon/Boss training dummy for testing Basic Attack, Power Strike (3x),
    /// Crits, Stun (2.5s interrupt), Shield Wall block, and Dodge i-frames.
    /// </summary>
    public class TrainingDummyEnemy : MonoBehaviour, IDamageable
    {
        [Header("Stats")]
        public string enemyName = "Dungeon Demon (Test)";
        public float maxHP = 250f;
        public float currentHP = 250f;
        public float attackDamage = 15f;
        public float attackRange = 2.2f;
        public float warningDuration = 1.0f;
        public float attackInterval = 3.0f;
        public float surfaceRadius = 0.55f;

        public bool IsAlive => currentHP > 0f;
        public Transform Transform => transform;
        public float SurfaceRadius => surfaceRadius;
        public bool IsStunned => stunTimer > 0f;
        public bool IsWarning { get; private set; }
        public float StunRemaining => Mathf.Max(0f, stunTimer);

        private float stunTimer;
        private float nextAttackTime;
        private Renderer bodyRenderer;
        private Color baseColor = new Color(0.55f, 0.16f, 0.22f);
        private KnightStats playerStats;
        private string lastHitText = "";
        private float hitTextTimer;

        private void Start()
        {
            currentHP = maxHP;
            bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null)
            {
                bodyRenderer.material = new Material(Shader.Find("Standard"));
                bodyRenderer.material.color = baseColor;
            }
            playerStats = FindObjectOfType<KnightStats>();
            nextAttackTime = Time.time + 2.0f;
        }

        private void Update()
        {
            if (hitTextTimer > 0f) hitTextTimer -= Time.deltaTime;

            if (!IsAlive)
            {
                if (Input.GetKeyDown(KeyCode.T)) Respawn();
                return;
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                Respawn();
                return;
            }

            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                SetColor(new Color(0.25f, 0.78f, 1f));
                return;
            }

            if (!IsWarning)
                SetColor(baseColor);

            if (playerStats != null && !playerStats.IsDead && !IsWarning && Time.time >= nextAttackTime)
            {
                float dist = Vector3.Distance(transform.position, playerStats.transform.position);
                if (dist <= attackRange + 0.6f)
                {
                    StartCoroutine(TelegraphedAttackRoutine());
                }
            }
        }

        private IEnumerator TelegraphedAttackRoutine()
        {
            IsWarning = true;
            float elapsed = 0f;
            while (elapsed < warningDuration)
            {
                if (!IsAlive || stunTimer > 0f)
                {
                    IsWarning = false;
                    nextAttackTime = Time.time + attackInterval;
                    yield break; // Heavy attack interrupted by Stun!
                }
                elapsed += Time.deltaTime;
                float flash = Mathf.PingPong(Time.time * 10f, 1f);
                SetColor(Color.Lerp(new Color(1f, 0.1f, 0.05f), Color.yellow, flash));
                yield return null;
            }

            IsWarning = false;
            SetColor(baseColor);

            if (playerStats != null && !playerStats.IsDead)
            {
                float dist = Vector3.Distance(transform.position, playerStats.transform.position);
                if (dist <= attackRange + 0.8f)
                {
                    playerStats.TakeDamage(attackDamage);
                }
            }

            nextAttackTime = Time.time + attackInterval;
        }

        public void TakeDamage(float amount, bool isCrit)
        {
            if (!IsAlive) return;
            currentHP = Mathf.Max(0f, currentHP - amount);
            lastHitText = isCrit ? $"CRIT -{amount:0.#}!" : $"-{amount:0.#}";
            hitTextTimer = 1.2f;
            StartCoroutine(HitFlash());

            if (currentHP <= 0f)
            {
                SetColor(new Color(0.25f, 0.25f, 0.28f));
                transform.localScale = new Vector3(1f, 0.25f, 1f);
                lastHitText = "DEFEATED! (Press T to Respawn)";
                hitTextTimer = 4f;
            }
        }

        public void ApplyStun(float duration)
        {
            if (!IsAlive) return;
            bool interrupted = IsWarning;
            IsWarning = false;
            stunTimer = Mathf.Max(stunTimer, duration);
            lastHitText = interrupted ? $"INTERRUPTED & STUNNED ({duration:0.#}s)!" : $"STUNNED ({duration:0.#}s)!";
            hitTextTimer = duration;
        }

        public void Respawn()
        {
            StopAllCoroutines();
            currentHP = maxHP;
            stunTimer = 0f;
            IsWarning = false;
            transform.localScale = Vector3.one;
            SetColor(baseColor);
            nextAttackTime = Time.time + 1.5f;
        }

        private IEnumerator HitFlash()
        {
            SetColor(Color.white);
            yield return new WaitForSeconds(0.1f);
            if (IsAlive && stunTimer <= 0f && !IsWarning)
                SetColor(baseColor);
        }

        private void SetColor(Color c)
        {
            if (bodyRenderer != null && bodyRenderer.material != null)
                bodyRenderer.material.color = c;
        }

        private void OnGUI()
        {
            if (Camera.main == null) return;
            Vector3 worldPos = transform.position + Vector3.up * 2.25f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f) return;

            float x = screenPos.x - 95f;
            float y = Screen.height - screenPos.y - 35f;

            string status = !IsAlive ? "DEAD" : (IsStunned ? $"STUNNED ({stunTimer:0.0}s)" : (IsWarning ? "!! ATTACK WARNING !!" : $"{currentHP:0}/{maxHP:0} HP"));
            GUI.color = IsWarning ? Color.yellow : (IsStunned ? Color.cyan : Color.white);
            GUI.Box(new Rect(x, y, 190f, 42f), $"{enemyName}\n{status}");

            if (hitTextTimer > 0f && !string.IsNullOrEmpty(lastHitText))
            {
                GUI.color = new Color(1f, 0.85f, 0.25f);
                GUI.Label(new Rect(x, y - 22f, 220f, 22f), lastHitText);
            }
            GUI.color = Color.white;
        }
    }
}
