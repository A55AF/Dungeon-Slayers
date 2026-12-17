using UnityEngine;
using DungeonSlayers.Combat;
using DungeonSlayers.Player;

/// <summary>
/// TEMPORARY stand-in for monsters and the boss, integrated with both
/// Rengoku (KnightStats + IDamageable + Stun) and PlaceholderKnight (for room tests).
/// When HP reaches 0 it calls RoomEnemy.Die().
/// </summary>
[RequireComponent(typeof(RoomEnemy))]
public class PlaceholderEnemy : MonoBehaviour, IDamageable
{
    [Tooltip("Testing shortcut: every hit kills, monsters and boss alike.")]
    public bool dieInOneHit = false;

    public float maxHp = 30f;
    public float damage = 5f;
    public float timeBetweenAttacks = 1.5f;
    public float moveSpeed = 2.5f;
    public float attackRange = 1.8f;

    public bool IsAlive => hp > 0f && (roomEnemy == null || !roomEnemy.IsDead);
    public Transform Transform => transform;
    public float SurfaceRadius => 0.5f * transform.localScale.x;
    public bool IsStunned => stunTimer > 0f;

    float hp;
    float effectiveMaxHp;
    float nextAttackTime;
    float stunTimer;
    float hitFlashTimer;

    PlaceholderKnight placeholderKnight;
    KnightStats rengokuStats;
    RoomEnemy roomEnemy;
    Renderer bodyRenderer;
    Color baseColor = Color.red;

    void Awake()
    {
        effectiveMaxHp = maxHp;
        hp = maxHp;
    }

    void Start()
    {
        roomEnemy = GetComponent<RoomEnemy>();
        rengokuStats = FindObjectOfType<KnightStats>();
        if (rengokuStats == null)
            placeholderKnight = FindObjectOfType<PlaceholderKnight>();

        bodyRenderer = GetComponentInChildren<Renderer>();
        if (bodyRenderer != null)
        {
            bodyRenderer.material = new Material(bodyRenderer.sharedMaterial);
            baseColor = bodyRenderer.material.color;
        }

        // Later rooms are harder: +50% HP and damage per room after the first.
        float scale = 1f + 0.5f * (roomEnemy.Difficulty - 1);
        effectiveMaxHp = maxHp * scale;
        hp = effectiveMaxHp;
        damage *= scale;
    }

    void Update()
    {
        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f && stunTimer <= 0f) SetColor(baseColor);
        }

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            SetColor(new Color(0.25f, 0.8f, 1f));
            if (stunTimer <= 0f) SetColor(baseColor);
            return;
        }

        Transform targetTransform = GetTargetTransform();
        if (targetTransform == null) return;

        Vector3 toKnight = targetTransform.position - transform.position;
        toKnight.y = 0f;

        if (toKnight.magnitude > attackRange)
        {
            transform.position += toKnight.normalized * moveSpeed * Time.deltaTime;
            if (toKnight.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(toKnight);
        }
        else if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + timeBetweenAttacks;
            if (rengokuStats != null)
                rengokuStats.TakeDamage(damage);
            else if (placeholderKnight != null)
                placeholderKnight.TakeDamage(damage);
        }
    }

    Transform GetTargetTransform()
    {
        if (rengokuStats != null) return rengokuStats.IsDead ? null : rengokuStats.transform;
        if (placeholderKnight != null) return placeholderKnight.transform;
        return null;
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, false);
    }

    public void TakeDamage(float amount, bool isCrit)
    {
        if (!IsAlive) return;

        if (dieInOneHit) hp = 0f;
        hp -= amount;

        hitFlashTimer = 0.12f;
        SetColor(isCrit ? Color.yellow : Color.white);

        if (hp <= 0f) roomEnemy.Die();
    }

    public void ApplyStun(float duration)
    {
        if (!IsAlive) return;
        stunTimer = Mathf.Max(stunTimer, duration);
        SetColor(new Color(0.25f, 0.8f, 1f));
    }

    void SetColor(Color c)
    {
        if (bodyRenderer != null && bodyRenderer.material != null)
            bodyRenderer.material.color = c;
    }

    void OnGUI()
    {
        if (!IsAlive || Camera.main == null) return;
        Vector3 worldPos = transform.position + Vector3.up * (transform.localScale.y * 1.4f + 0.5f);
        Vector3 sp = Camera.main.WorldToScreenPoint(worldPos);
        if (sp.z <= 0f || sp.z > 28f) return;

        float x = sp.x - 65f;
        float y = Screen.height - sp.y - 24f;
        string label = roomEnemy != null && roomEnemy.IsBoss ? "BOSS" : "Demon";
        string status = IsStunned ? $"STUNNED ({stunTimer:0.0}s)" : $"{Mathf.CeilToInt(hp)}/{Mathf.CeilToInt(effectiveMaxHp)} HP";
        GUI.color = IsStunned ? Color.cyan : Color.white;
        GUI.Box(new Rect(x, y, 130f, 36f), $"{label}\n{status}");
        GUI.color = Color.white;
    }
}
