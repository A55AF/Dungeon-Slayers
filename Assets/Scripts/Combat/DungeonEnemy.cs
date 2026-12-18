using UnityEngine;
using DungeonSlayers.Combat;
using DungeonSlayers.Player;

[RequireComponent(typeof(RoomEnemy))]
public class DungeonEnemy : MonoBehaviour, IDamageable
{
    public string enemyName = "Skeleton";
    public float maxHp = 30f;
    public float damage = 5f;
    public float timeBetweenAttacks = 1.7f;
    public float attackHitDelay = 0.60f;
    public float attackDuration = 1.55f;
    public float moveSpeed = 2.5f;
    public float attackRange = 1.8f;
    public float surfaceRadius = 0.5f;
    public float deathDelay = 1.4f;

    public bool IsAlive => !dying && hp > 0f && (roomEnemy == null || !roomEnemy.IsDead);
    public Transform Transform => transform;
    public float SurfaceRadius => surfaceRadius;

    float hp, effectiveMaxHp, nextAttackTime, stunTimer, hitFlashTimer, deathTimer, attackTimer;
    bool dying, canAnimate, isAttacking, hitDone;
    RoomEnemy roomEnemy;
    Animator animator;
    KnightStats rengokuStats;
    PlaceholderKnight placeholderKnight;
    Renderer[] renderers;
    Color[] baseColors;
    GUIStyle hpStyle;

    void Start()
    {
        roomEnemy = GetComponent<RoomEnemy>();
        animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        canAnimate = animator != null && animator.runtimeAnimatorController != null && GetComponentInChildren<SkinnedMeshRenderer>() != null;

        rengokuStats = FindObjectOfType<KnightStats>();
        if (rengokuStats == null) placeholderKnight = FindObjectOfType<PlaceholderKnight>();

        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].material = new Material(renderers[i].sharedMaterial);
            baseColors[i] = renderers[i].material.color;
        }

        float scale = 1f + 0.5f * Mathf.Max(0, roomEnemy.Difficulty - 1);
        effectiveMaxHp = maxHp * scale;
        hp = effectiveMaxHp;
        damage *= scale;
    }

    void Update()
    {
        if (dying)
        {
            deathTimer -= Time.deltaTime;
            if (deathTimer <= 0f) roomEnemy.Die();
            return;
        }

        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f && stunTimer <= 0f) SetTint(Color.white, true);
        }

        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            SetTint(new Color(0.25f, 0.8f, 1f));
            if (canAnimate) animator.SetBool("IsMoving", false);
            if (stunTimer <= 0f) SetTint(Color.white, true);
            return;
        }

        Transform target = rengokuStats != null ? (rengokuStats.IsDead ? null : rengokuStats.transform)
                         : (placeholderKnight != null ? placeholderKnight.transform : null);
        if (target == null)
        {
            if (canAnimate) animator.SetBool("IsMoving", false);
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(toTarget);

        if (isAttacking)
        {
            if (canAnimate) animator.SetBool("IsMoving", false);
            attackTimer += Time.deltaTime;
            if (!hitDone && attackTimer >= attackHitDelay)
            {
                hitDone = true;
                if (toTarget.magnitude <= attackRange + 0.35f)
                {
                    if (rengokuStats != null) rengokuStats.TakeDamage(damage);
                    else if (placeholderKnight != null) placeholderKnight.TakeDamage(damage);
                }
            }
            if (attackTimer >= attackDuration) isAttacking = false;
            return;
        }

        if (toTarget.magnitude > attackRange)
        {
            transform.position += toTarget.normalized * moveSpeed * Time.deltaTime;
            if (canAnimate) animator.SetBool("IsMoving", true);
        }
        else
        {
            if (canAnimate) animator.SetBool("IsMoving", false);
            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + timeBetweenAttacks;
                isAttacking = true;
                hitDone = false;
                attackTimer = 0f;
                if (canAnimate) animator.SetTrigger("Attack");
            }
        }
    }

    public void TakeDamage(float amount, bool isCrit)
    {
        if (!IsAlive) return;
        hp -= amount;
        hitFlashTimer = 0.12f;
        SetTint(isCrit ? Color.yellow : Color.white);

        if (hp <= 0f)
        {
            hp = 0f;
            dying = true;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (canAnimate)
            {
                animator.SetBool("IsMoving", false);
                animator.SetTrigger("Dead");
                deathTimer = deathDelay;
            }
            else roomEnemy.Die();
        }
        else if (canAnimate && !isAttacking)
        {
            animator.SetTrigger("Hit");
        }
    }

    public void ApplyStun(float duration)
    {
        if (!IsAlive) return;
        isAttacking = false;
        stunTimer = Mathf.Max(stunTimer, duration);
        SetTint(new Color(0.25f, 0.8f, 1f));
    }

    void SetTint(Color c, bool useBase = false)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null && renderers[i].material != null)
                renderers[i].material.color = useBase ? baseColors[i] : c;
    }

    void OnGUI()
    {
        if (!IsAlive || Camera.main == null) return;
        Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * (surfaceRadius * 2f + 1.1f));
        if (sp.z <= 0f || sp.z > 28f) return;

        if (hpStyle == null)
        {
            hpStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
            hpStyle.normal.textColor = Color.white;
        }

        float w = (roomEnemy != null && roomEnemy.IsBoss) ? 120f : 84f;
        float h = 16f;
        float x = sp.x - w * 0.5f;
        float y = Screen.height - sp.y - h;
        float pct = effectiveMaxHp > 0f ? Mathf.Clamp01(hp / effectiveMaxHp) : 0f;

        GUI.color = new Color(0.18f, 0.18f, 0.2f);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(0.88f, 0.18f, 0.14f);
        GUI.DrawTexture(new Rect(x, y, w * pct, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, w, h), $"{Mathf.CeilToInt(hp)}", hpStyle);
    }
}
