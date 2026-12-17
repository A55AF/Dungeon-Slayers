using UnityEngine;

/// <summary>
/// TEMPORARY stand-in for the real knight, only so the rooms can be tested.
/// Replace it with the teammate's knight. The real knight needs the same three things:
///   1. tag "Player"
///   2. implement IRoomResettable (SaveState / RestoreState / OnRoomStarted)
///   3. call DungeonManager.Instance.KnightDied() when HP reaches 0
///
/// Controls: WASD move, Space attack, K kill yourself (to test restarting).
///
/// Attacking: the knight turns to the closest enemy, swings, and the enemies in front of him
/// take damage at the moment the blade passes (not when the key is pressed).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlaceholderKnight : MonoBehaviour, IRoomResettable
{
    public float moveSpeed = 6f;
    public float maxHp = 100f;
    public float attackRange = 3f;
    public float attackDamage = 10f;
    public float attackSpeed = 1.8f;  // how fast the slash plays; 1 = the animation's normal speed
    public float attackAngle = 75f;   // enemies up to this many degrees left/right of the knight get hit

    // Timings of the great-sword slash animation at normal speed (measured in the animation).
    const float SwingLength = 1.25f;  // the whole slash
    const float HitTime = 0.6f;       // when the blade passes in front of the knight

    public float Hp { get; private set; }

    CharacterController controller;
    Animator animator; // on the character model, if there is one
    float verticalSpeed;
    float nextAttackTime;
    bool hitPending;      // a swing has started and its hit has not landed yet
    float hitAt;          // when that hit lands

    // What SaveState() remembered when the knight entered the room.
    Vector3 savedPosition;
    Quaternion savedRotation;
    float savedHp;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        Hp = maxHp;
    }

    void Update()
    {
        Move();
        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= nextAttackTime) Attack();
        if (hitPending && Time.time >= hitAt)
        {
            hitPending = false;
            HitEnemiesInFront();
        }
        if (Input.GetKeyDown(KeyCode.K)) TakeDamage(Hp);
    }

    void Move()
    {
        // Move relative to where the camera looks, like most third-person games.
        Transform cam = Camera.main.transform;
        Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        Vector3 direction = forward * Input.GetAxisRaw("Vertical") + right * Input.GetAxisRaw("Horizontal");
        if (direction.sqrMagnitude > 1f) direction.Normalize();

        if (direction.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(direction);
        if (animator != null) animator.SetFloat("Speed", direction.magnitude); // idle or run

        verticalSpeed = controller.isGrounded ? -1f : verticalSpeed - 20f * Time.deltaTime;
        controller.Move((direction * moveSpeed + Vector3.up * verticalSpeed) * Time.deltaTime);
    }

    /// <summary>Starts a swing. The damage comes later, in HitEnemiesInFront().</summary>
    void Attack()
    {
        // A faster attackSpeed makes the whole swing shorter.
        nextAttackTime = Time.time + SwingLength * 0.85f / attackSpeed;
        hitAt = Time.time + HitTime / attackSpeed;
        hitPending = true;

        // Turn to the closest enemy in reach so the swing does not miss.
        PlaceholderEnemy nearest = null;
        float nearestDistance = attackRange;
        foreach (PlaceholderEnemy enemy in FindObjectsOfType<PlaceholderEnemy>())
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance <= nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance;
            }
        }
        if (nearest != null)
        {
            Vector3 toEnemy = Vector3.ProjectOnPlane(nearest.transform.position - transform.position, Vector3.up);
            if (toEnemy.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toEnemy);
        }

        if (animator != null)
        {
            animator.SetFloat("AttackSpeed", attackSpeed);
            animator.SetTrigger("Attack");
        }
    }

    /// <summary>The blade is passing now: every enemy in reach and in front gets hit.</summary>
    void HitEnemiesInFront()
    {
        foreach (PlaceholderEnemy enemy in FindObjectsOfType<PlaceholderEnemy>())
        {
            Vector3 toEnemy = Vector3.ProjectOnPlane(enemy.transform.position - transform.position, Vector3.up);
            bool inReach = toEnemy.magnitude <= attackRange;
            bool inFront = Vector3.Angle(transform.forward, toEnemy) <= attackAngle;
            if (inReach && inFront) enemy.TakeDamage(attackDamage);
        }
    }

    public void TakeDamage(float amount)
    {
        if (Hp <= 0f) return;
        Hp -= amount;
        if (Hp <= 0f)
        {
            Hp = 0f;
            DungeonManager.Instance.KnightDied();

            // Dying outside a room restores nothing, so just refill HP.
            if (Hp <= 0f) Hp = maxHp;
        }
    }

    // ---------- IRoomResettable ----------

    public void SaveState()
    {
        savedPosition = transform.position;
        savedRotation = transform.rotation;
        savedHp = Hp;
    }

    public void RestoreState()
    {
        // A CharacterController must be off while we teleport it.
        controller.enabled = false;
        transform.SetPositionAndRotation(savedPosition, savedRotation);
        controller.enabled = true;
        Hp = savedHp;
    }

    public void OnRoomStarted()
    {
        Debug.Log("Skills recharged (placeholder knight has no skills).");
    }
}
