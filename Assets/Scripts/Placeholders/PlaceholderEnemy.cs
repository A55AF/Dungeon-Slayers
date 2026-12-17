using UnityEngine;

/// <summary>
/// TEMPORARY stand-in for monsters and the boss, only so the rooms can be tested.
/// Walks to the knight and hits it. When its HP reaches 0 it calls RoomEnemy.Die(),
/// which is the one call the real monster and boss scripts must also make.
/// </summary>
[RequireComponent(typeof(RoomEnemy))]
public class PlaceholderEnemy : MonoBehaviour
{
    [Tooltip("Testing shortcut: every hit kills, monsters and boss alike.")]
    public bool dieInOneHit = true;

    public float maxHp = 30f;
    public float damage = 5f;
    public float timeBetweenAttacks = 1.5f;
    public float moveSpeed = 2.5f;
    public float attackRange = 1.8f;

    float hp;
    float nextAttackTime;
    PlaceholderKnight knight;
    RoomEnemy roomEnemy;

    void Start()
    {
        roomEnemy = GetComponent<RoomEnemy>();
        knight = FindObjectOfType<PlaceholderKnight>();

        // Later rooms are harder: +50% HP and damage per room after the first.
        float scale = 1f + 0.5f * (roomEnemy.Difficulty - 1);
        hp = maxHp * scale;
        damage *= scale;
    }

    void Update()
    {
        if (knight == null) return;

        Vector3 toKnight = knight.transform.position - transform.position;
        toKnight.y = 0f;

        if (toKnight.magnitude > attackRange)
        {
            transform.position += toKnight.normalized * moveSpeed * Time.deltaTime;
            transform.rotation = Quaternion.LookRotation(toKnight);
        }
        else if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + timeBetweenAttacks;
            knight.TakeDamage(damage);
        }
    }

    public void TakeDamage(float amount)
    {
        // For testing the rooms quickly: any hit kills.
        if (dieInOneHit) hp = 0f;

        hp -= amount;
        if (hp <= 0f) roomEnemy.Die();
    }
}
