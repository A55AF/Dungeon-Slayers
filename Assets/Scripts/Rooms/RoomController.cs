using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs one room: monster waves, then the boss (if the room has one), then the room is cleared.
///
/// The flow, step by step:
///   StartRoom()    knight walked in  -> close the entry gate, spawn wave 1
///   MonsterDied()  a monster died    -> when the wave is empty, spawn the next wave,
///                                       or the boss, or clear the room if it has no boss
///   BossDied()     the boss died     -> room cleared, open the exit gate, tell the DungeonManager
///   RestartRoom()  the knight died   -> remove all enemies, spawn wave 1 again
/// </summary>
public class RoomController : MonoBehaviour
{
    [Header("Room")]
    [Tooltip("1 for the first room, 2 for the second, ...")]
    public int roomNumber = 1;

    [Tooltip("Which dungeon this room is in: 1 for the first, 2 after the first final boss, ...")]
    public int dungeonLevel = 1;

    /// <summary>
    /// How hard this room's enemies are. Later rooms and later dungeons are harder:
    /// room 1 of dungeon 2 is as hard as room 2 of dungeon 1.
    /// </summary>
    public int Difficulty => roomNumber + dungeonLevel - 1;

    [Tooltip("How many monsters in each wave. {5} = all five at once, {1,1,1,1,1} = one at a time.")]
    public int[] waves = { 5 };

    [Tooltip("Does a boss appear after the last wave? If not, the room is cleared when the last monster dies.")]
    public bool hasBoss = true;

    [Header("Enemies")]
    public GameObject monsterPrefab;
    public GameObject monsterPrefab2;
    public GameObject bossPrefab;
    public Transform[] monsterSpawnPoints;
    public Transform bossSpawnPoint;

    [Header("Gates")]
    [Tooltip("The gate the knight comes in through. Closes when the fight starts.")]
    public Gate entryGate;
    [Tooltip("The gate to the next room. Opens when the boss dies. Leave empty in the last room.")]
    public Gate exitGate;

    public RoomState State { get; private set; } = RoomState.Locked;
    public int CurrentWave { get; private set; }
    public bool BossDefeated { get; private set; }

    /// <summary>Every monster or boss of this room that is still alive.</summary>
    public List<RoomEnemy> LiveEnemies { get; } = new List<RoomEnemy>();

    // ---------- Called by the DungeonManager ----------

    /// <summary>Back to the starting state: locked, gates closed, no enemies.</summary>
    public void Lock()
    {
        RemoveAllEnemies();
        State = RoomState.Locked;
        BossDefeated = false;
        CurrentWave = 0;
        if (entryGate != null) entryGate.Close();
        if (exitGate != null) exitGate.Close();
    }

    /// <summary>Open the entry gate so the knight can walk in.</summary>
    public void Unlock()
    {
        if (State != RoomState.Locked) return;
        State = RoomState.Unlocked;
        if (entryGate != null) entryGate.Open();
    }

    /// <summary>The knight died: remove all enemies and start the fight again from wave 1.</summary>
    public void RestartRoom()
    {
        if (State != RoomState.Active) return;
        RemoveAllEnemies();
        BossDefeated = false;
        SpawnWave(0);
    }

    // ---------- Called by RoomEntryTrigger ----------

    /// <summary>The knight walked in: lock them in and spawn the first wave.</summary>
    public void StartRoom()
    {
        if (State != RoomState.Unlocked) return;

        State = RoomState.Active;
        if (entryGate != null) entryGate.Close();

        // The DungeonManager saves the knight's state and recharges the skills.
        if (DungeonManager.Instance != null) DungeonManager.Instance.RoomStarted(this);

        SpawnWave(0);
    }

    // ---------- Called by RoomEnemy.Die() ----------

    public void MonsterDied(RoomEnemy monster)
    {
        // Ignore enemies that are not (or no longer) part of this fight.
        if (State != RoomState.Active || !LiveEnemies.Remove(monster)) return;

        if (LiveEnemies.Count == 0) SpawnWave(CurrentWave + 1);
    }

    public void BossDied(RoomEnemy boss)
    {
        if (State != RoomState.Active || !LiveEnemies.Remove(boss)) return;

        BossDefeated = true;
        ClearRoom();
    }

    /// <summary>The fight is won: open the way forward and tell the DungeonManager.</summary>
    void ClearRoom()
    {
        State = RoomState.Cleared;
        if (exitGate != null) exitGate.Open();

        if (DungeonManager.Instance != null) DungeonManager.Instance.RoomCleared(this);
    }

    // ---------- Spawning ----------

    void SpawnWave(int waveIndex)
    {
        CurrentWave = waveIndex;

        // No waves left: the boss appears, or the room is cleared if it has no boss.
        if (waveIndex >= waves.Length)
        {
            if (hasBoss) Spawn(bossPrefab, bossSpawnPoint, true);
            else ClearRoom();
            return;
        }

        // A wave of 0 monsters is skipped.
        if (waves[waveIndex] <= 0)
        {
            SpawnWave(waveIndex + 1);
            return;
        }

        for (int i = 0; i < waves[waveIndex]; i++)
        {
            // Go around the spawn points: 0, 1, 2, ... then back to 0.
            Transform point = monsterSpawnPoints[i % monsterSpawnPoints.Length];
            GameObject prefab = (monsterPrefab2 != null && Random.value < 0.5f) ? monsterPrefab2 : monsterPrefab;
            Spawn(prefab, point, false);
        }
    }

    void Spawn(GameObject prefab, Transform point, bool isBoss)
    {
        GameObject enemyObject = Instantiate(prefab, point.position, point.rotation, transform);

        RoomEnemy enemy = enemyObject.GetComponent<RoomEnemy>();
        if (enemy == null) enemy = enemyObject.AddComponent<RoomEnemy>();

        enemy.Setup(this, Difficulty, isBoss);
        LiveEnemies.Add(enemy);
    }

    void RemoveAllEnemies()
    {
        foreach (RoomEnemy enemy in LiveEnemies)
        {
            if (enemy == null) continue;
            if (Application.isPlaying) Destroy(enemy.gameObject);
            else DestroyImmediate(enemy.gameObject);
        }
        LiveEnemies.Clear();
    }
}
