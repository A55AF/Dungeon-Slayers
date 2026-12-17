using System;
using System.Collections;
using UnityEngine;
using DungeonSlayers.Combat;

namespace DungeonSlayers.Player
{
    public enum SkillType
    {
        PowerStrike,
        SecondWind,
        ShieldWall,
        Stun
    }

    public enum SkillState
    {
        Available,
        Used
    }

    [Serializable]
    public class SkillSlot
    {
        public SkillType type;
        public string displayName;
        public string description;
        public SkillState state = SkillState.Available;
        public bool unlocked = true;

        public bool CanUse => unlocked && state == SkillState.Available;
    }

    /// <summary>
    /// Implements Dungeon Slayers' core "Less Is More" mechanic:
    /// each of the 4 skills can only be used ONCE per dungeon room until room start/restart.
    /// </summary>
    [RequireComponent(typeof(KnightStats))]
    public class SkillSystem : MonoBehaviour
    {
        [Header("Homeplay 3 Skill Tuning")]
        public float powerStrikeMultiplier = 3f;
        public float powerStrikeRange = 2.2f;
        public float secondWindHealAmount = 40f;
        public float shieldWallDuration = 3f;
        public float stunDuration = 2.5f;
        public float stunRange = 2.5f;

        [Header("Skill Slots")]
        public SkillSlot[] skills = new SkillSlot[]
        {
            new SkillSlot { type = SkillType.PowerStrike, displayName = "Power Strike", description = "3x damage Flame Cleave", unlocked = true },
            new SkillSlot { type = SkillType.SecondWind,  displayName = "Second Wind",  description = "Restore 40 HP",          unlocked = true },
            new SkillSlot { type = SkillType.ShieldWall,  displayName = "Shield Wall",  description = "Immune to damage (3s)",  unlocked = true },
            new SkillSlot { type = SkillType.Stun,        displayName = "Stun",         description = "Freeze & interrupt (2.5s)", unlocked = true },
        };

        public float ShieldTimeRemaining { get; private set; }

        public event Action<SkillType> OnSkillActivated;
        public event Action<string> OnCombatFeedback;
        public event Action OnSkillsReset;

        private KnightStats stats;
        private GameObject shieldAuraVisual;
        private Coroutine shieldRoutine;

        private void Awake()
        {
            stats = GetComponent<KnightStats>();
            CreateShieldAuraVisual();
        }

        public SkillSlot GetSlot(SkillType type)
        {
            foreach (var s in skills)
                if (s.type == type) return s;
            return null;
        }

        public bool CanUseSkill(SkillType type)
        {
            if (stats.IsDead) return false;
            var slot = GetSlot(type);
            return slot != null && slot.CanUse;
        }

        public bool TryUseSkill(SkillType type, Func<float, IDamageable> findTarget, Action<string> playAnimTrigger, Action<float> enableSwordTrail)
        {
            var slot = GetSlot(type);
            if (stats.IsDead || slot == null || !slot.CanUse)
            {
                if (slot != null && slot.state == SkillState.Used)
                    OnCombatFeedback?.Invoke(slot.displayName + " already used this room!");
                return false;
            }

            // Spend the single per-room charge
            slot.state = SkillState.Used;
            OnSkillActivated?.Invoke(type);

            switch (type)
            {
                case SkillType.PowerStrike:
                    playAnimTrigger?.Invoke("PowerStrike");
                    enableSwordTrail?.Invoke(0.9f);
                    StartCoroutine(DelayedPowerStrikeHit(findTarget));
                    break;

                case SkillType.SecondWind:
                    playAnimTrigger?.Invoke("SecondWind");
                    float healed = stats.Heal(secondWindHealAmount);
                    SpawnBurstRing(transform.position + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.25f, 0.7f), 1.8f, 0.55f);
                    OnCombatFeedback?.Invoke(healed > 0f ? $"Second Wind! +{healed:0} HP" : "Second Wind! (Already Full HP)");
                    break;

                case SkillType.ShieldWall:
                    playAnimTrigger?.Invoke("ShieldWall");
                    if (shieldRoutine != null) StopCoroutine(shieldRoutine);
                    shieldRoutine = StartCoroutine(ShieldWallProcess());
                    break;

                case SkillType.Stun:
                    playAnimTrigger?.Invoke("Stun");
                    StartCoroutine(DelayedStunHit(findTarget));
                    break;
            }

            return true;
        }

        private IEnumerator DelayedPowerStrikeHit(Func<float, IDamageable> findTarget)
        {
            // Sync impact with peak of Great Sword High Spin Attack
            yield return new WaitForSeconds(0.32f);
            SpawnBurstRing(transform.position + Vector3.up * 1.0f, new Color(1f, 0.35f, 0.05f, 0.85f), powerStrikeRange * 1.15f, 0.38f);

            var target = findTarget?.Invoke(powerStrikeRange);
            if (target != null && target.IsAlive)
            {
                float dmg = stats.RollDamage(powerStrikeMultiplier, out bool isCrit);
                target.TakeDamage(dmg, isCrit);
                OnCombatFeedback?.Invoke(isCrit
                    ? $"POWER STRIKE CRIT! {dmg:0.#} dmg!"
                    : $"POWER STRIKE! {dmg:0.#} dmg!");
            }
            else
            {
                OnCombatFeedback?.Invoke("Power Strike! (No enemy in range)");
            }
        }

        private IEnumerator ShieldWallProcess()
        {
            stats.IsShielded = true;
            ShieldTimeRemaining = shieldWallDuration;
            if (shieldAuraVisual != null) shieldAuraVisual.SetActive(true);
            OnCombatFeedback?.Invoke($"Shield Wall ACTIVE ({shieldWallDuration:0.#}s)!");

            while (ShieldTimeRemaining > 0f && !stats.IsDead)
            {
                ShieldTimeRemaining -= Time.deltaTime;
                if (shieldAuraVisual != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.04f;
                    shieldAuraVisual.transform.localScale = Vector3.one * (2.15f * pulse);
                }
                yield return null;
            }

            ShieldTimeRemaining = 0f;
            stats.IsShielded = false;
            if (shieldAuraVisual != null) shieldAuraVisual.SetActive(false);
            shieldRoutine = null;
        }

        private IEnumerator DelayedStunHit(Func<float, IDamageable> findTarget)
        {
            yield return new WaitForSeconds(0.22f);
            SpawnBurstRing(transform.position + Vector3.up * 0.6f, new Color(0.35f, 0.85f, 1f, 0.8f), stunRange, 0.35f);

            var target = findTarget?.Invoke(stunRange);
            if (target != null && target.IsAlive)
            {
                target.ApplyStun(stunDuration);
                OnCombatFeedback?.Invoke($"STUNNED enemy for {stunDuration:0.#}s!");
            }
            else
            {
                OnCombatFeedback?.Invoke("Stun! (No enemy in range)");
            }
        }

        /// <summary>
        /// Resets all skills back to Available (called on entering or restarting a dungeon room).
        /// </summary>
        public void ResetRoomSkills()
        {
            if (shieldRoutine != null)
            {
                StopCoroutine(shieldRoutine);
                shieldRoutine = null;
            }
            ShieldTimeRemaining = 0f;
            stats.IsShielded = false;
            if (shieldAuraVisual != null) shieldAuraVisual.SetActive(false);

            foreach (var s in skills)
                s.state = SkillState.Available;

            OnSkillsReset?.Invoke();
            OnCombatFeedback?.Invoke("Room reset: All skills recharged!");
        }

        private void CreateShieldAuraVisual()
        {
            shieldAuraVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shieldAuraVisual.name = "ShieldWallAura";
            Destroy(shieldAuraVisual.GetComponent<Collider>());
            shieldAuraVisual.transform.SetParent(transform, false);
            shieldAuraVisual.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            shieldAuraVisual.transform.localScale = Vector3.one * 2.15f;

            var rend = shieldAuraVisual.GetComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Mode", 3); // Transparent
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mat.color = new Color(1f, 0.62f, 0.12f, 0.28f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.05f) * 1.4f);
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            shieldAuraVisual.SetActive(false);
        }

        private void SpawnBurstRing(Vector3 worldPos, Color color, float maxScale, float duration)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SkillBurstVFX";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = worldPos;
            ring.transform.localScale = new Vector3(0.4f, 0.04f, 0.4f);

            var rend = ring.GetComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            StartCoroutine(AnimateBurst(ring, mat, maxScale, duration));
        }

        private IEnumerator AnimateBurst(GameObject ring, Material mat, float maxScale, float duration)
        {
            float t = 0f;
            Color startColor = mat.color;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = 1f - (1f - u) * (1f - u);
                float s = Mathf.Lerp(0.4f, maxScale * 2f, eased);
                ring.transform.localScale = new Vector3(s, 0.03f, s);
                mat.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - u));
                yield return null;
            }
            Destroy(ring);
            Destroy(mat);
        }
    }
}
