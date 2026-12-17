using System;
using UnityEngine;

namespace DungeonSlayers.Player
{
    public enum KnightState
    {
        Normal,
        Shielded,
        Boosted,
        Dead
    }

    /// <summary>
    /// Holds all Knight attributes, combat formulas, and status effects
    /// matching Dungeon Slayers Homeplay 3 specifications.
    /// </summary>
    public class KnightStats : MonoBehaviour
    {
        [Header("Base Attributes (Homeplay 3)")]
        public float baseMaxHP = 100f;
        public float baseAttackPower = 10f;
        [Range(0f, 100f)] public float baseCritRate = 5f;
        public float baseCritHitDamage = 50f;

        [Header("Equipped Gear Bonuses")]
        public float weaponBaseAttack = 8f;   // Nichirin Sword default (+0 Rare/Epic range: 5-10)
        public float gearBonusHP = 0f;
        public float gearBonusAttack = 0f;
        public float gearBonusCritRate = 0f;
        public float gearBonusCritDamage = 0f;

        [Header("Inventory (Homeplay 3)")]
        public int healingItems = 2;
        public int strengthBoosts = 1;
        public int gold = 0;

        [Header("Runtime Status (Read-Only)")]
        [SerializeField] private float currentHP;
        [SerializeField] private bool isDodging;
        [SerializeField] private bool isShielded;
        [SerializeField] private bool isBoosted;

        public float MaxHP => baseMaxHP + gearBonusHP;
        public float CurrentHP => currentHP;
        public bool IsDead => currentHP <= 0f;
        public bool IsDodging { get => isDodging; set => isDodging = value; }
        public bool IsShielded { get => isShielded; set => isShielded = value; }
        public bool IsBoosted => isBoosted;

        /// <summary>
        /// Attack Power = (10 + weapon base + gear attack) * (1.25 if Boosted)
        /// </summary>
        public float AttackPower
        {
            get
            {
                float raw = baseAttackPower + weaponBaseAttack + gearBonusAttack;
                return isBoosted ? raw * 1.25f : raw;
            }
        }

        /// <summary>
        /// Crit Rate = min(100%, 5% + gear crit rate)
        /// </summary>
        public float CritRate => Mathf.Min(100f, baseCritRate + gearBonusCritRate);

        /// <summary>
        /// Crit Hit Damage = 50% + gear crit hit damage
        /// </summary>
        public float CritHitDamage => baseCritHitDamage + gearBonusCritDamage;

        public KnightState CurrentState
        {
            get
            {
                if (IsDead) return KnightState.Dead;
                if (isShielded) return KnightState.Shielded;
                if (isBoosted) return KnightState.Boosted;
                return KnightState.Normal;
            }
        }

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnDamaged;
        public event Action<string> OnDamageNegated;
        public event Action<float> OnHealed;
        public event Action OnDied;
        public event Action OnRevived;

        private void Awake()
        {
            currentHP = MaxHP;
        }

        /// <summary>
        /// Homeplay 3 formula:
        /// Damage = AttackPower * (1 + CritDamage) * Random(0.8..1.2) * skillMultiplier
        /// </summary>
        public float RollDamage(float skillMultiplier, out bool isCrit)
        {
            isCrit = UnityEngine.Random.Range(0f, 100f) < CritRate;
            float critBonus = isCrit ? (CritHitDamage / 100f) : 0f;
            float randomFactor = UnityEngine.Random.Range(0.8f, 1.2f);
            return Mathf.Round(AttackPower * (1f + critBonus) * randomFactor * skillMultiplier * 10f) / 10f;
        }

        public bool TakeDamage(float amount)
        {
            if (IsDead) return false;

            if (isDodging)
            {
                OnDamageNegated?.Invoke("DODGED!");
                return false;
            }

            if (isShielded)
            {
                OnDamageNegated?.Invoke("BLOCKED (Shield Wall)!");
                return false;
            }

            currentHP = Mathf.Max(0f, currentHP - amount);
            OnDamaged?.Invoke(amount);
            OnHealthChanged?.Invoke(currentHP, MaxHP);

            if (currentHP <= 0f)
            {
                OnDied?.Invoke();
            }

            return true;
        }

        public float Heal(float amount)
        {
            if (IsDead) return 0f;
            float before = currentHP;
            currentHP = Mathf.Min(MaxHP, currentHP + amount);
            float actual = currentHP - before;
            if (actual > 0f)
            {
                OnHealed?.Invoke(actual);
                OnHealthChanged?.Invoke(currentHP, MaxHP);
            }
            return actual;
        }

        public bool UseHealingItem()
        {
            if (IsDead || healingItems <= 0 || currentHP >= MaxHP) return false;
            healingItems--;
            Heal(25f); // Homeplay 3: healing item restores 25 HP
            return true;
        }

        public bool UseStrengthBoost()
        {
            if (IsDead || strengthBoosts <= 0 || isBoosted) return false;
            strengthBoosts--;
            isBoosted = true;
            return true;
        }

        public void ResetForRoomStart()
        {
            bool wasDead = IsDead;
            isDodging = false;
            isShielded = false;
            isBoosted = false;
            currentHP = MaxHP;
            OnHealthChanged?.Invoke(currentHP, MaxHP);
            if (wasDead) OnRevived?.Invoke();
        }

        public struct RoomSnapshot
        {
            public float hp;
            public int healingItems;
            public int strengthBoosts;
            public int gold;
        }

        public RoomSnapshot CaptureSnapshot()
        {
            return new RoomSnapshot
            {
                hp = currentHP,
                healingItems = healingItems,
                strengthBoosts = strengthBoosts,
                gold = gold
            };
        }

        public void RestoreSnapshot(RoomSnapshot snap)
        {
            bool wasDead = IsDead;
            isDodging = false;
            isShielded = false;
            isBoosted = false;
            currentHP = Mathf.Clamp(snap.hp > 0f ? snap.hp : MaxHP, 1f, MaxHP);
            healingItems = snap.healingItems;
            strengthBoosts = snap.strengthBoosts;
            gold = snap.gold;
            OnHealthChanged?.Invoke(currentHP, MaxHP);
            if (wasDead) OnRevived?.Invoke();
        }
    }
}
