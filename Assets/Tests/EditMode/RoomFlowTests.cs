using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>A stand-in knight that only counts how often the room called it.</summary>
public class FakeKnight : MonoBehaviour, IRoomResettable
{
    public int saves, restores, roomStarts;
    public void SaveState() { saves++; }
    public void RestoreState() { restores++; }
    public void OnRoomStarted() { roomStarts++; }
}

public class RoomFlowTests
{
    GameObject root;
    GameObject enemyTemplate;
    FakeKnight knight;
    DungeonManager dungeon;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("TestRoot");
        enemyTemplate = new GameObject("EnemyTemplate");
        enemyTemplate.transform.SetParent(root.transform);
        knight = new GameObject("Knight").AddComponent<FakeKnight>();
        knight.transform.SetParent(root.transform);
    }

    [TearDown]
    public void TearDown()
    {
        // Rooms spawn enemies as their own children, so this removes everything.
        Object.DestroyImmediate(root);
    }

    RoomController MakeRoom(int number, params int[] waves)
    {
        var go = new GameObject("Room " + number);
        go.transform.SetParent(root.transform);
        var room = go.AddComponent<RoomController>();
        room.roomNumber = number;
        room.waves = waves;
        room.monsterPrefab = enemyTemplate;
        room.bossPrefab = enemyTemplate;
        room.monsterSpawnPoints = new[] { go.transform };
        room.bossSpawnPoint = go.transform;
        room.entryGate = new GameObject("Entry").AddComponent<Gate>();
        room.exitGate = new GameObject("Exit").AddComponent<Gate>();
        room.entryGate.transform.SetParent(go.transform);
        room.exitGate.transform.SetParent(go.transform);
        return room;
    }

    void MakeDungeon(params RoomController[] rooms)
    {
        dungeon = new GameObject("Dungeon").AddComponent<DungeonManager>();
        dungeon.transform.SetParent(root.transform);
        dungeon.rooms = rooms;
        dungeon.knight = knight.gameObject;
        dungeon.BeginDungeon();
    }

    static RoomEnemy[] Alive(RoomController room) => room.LiveEnemies.ToArray();

    static void KillAll(RoomController room)
    {
        foreach (var enemy in Alive(room)) enemy.Die();
    }

    // ---------- RoomController ----------

    [Test]
    public void StartRoom_SpawnsFirstWave_AndClosesEntryGate()
    {
        var room = MakeRoom(1, 2, 3);
        MakeDungeon(room);

        room.StartRoom();

        Assert.AreEqual(RoomState.Active, room.State);
        Assert.AreEqual(2, room.LiveEnemies.Count);
        Assert.IsFalse(room.entryGate.IsOpen);
    }

    [Test]
    public void StartRoom_WhenLocked_DoesNothing()
    {
        var room1 = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        MakeDungeon(room1, room2);

        room2.StartRoom();

        Assert.AreEqual(RoomState.Locked, room2.State);
        Assert.AreEqual(0, room2.LiveEnemies.Count);
    }

    [Test]
    public void StartRoom_Twice_DoesNotRestart()
    {
        var room = MakeRoom(1, 2);
        MakeDungeon(room);
        room.StartRoom();
        Alive(room)[0].Die();

        room.StartRoom();

        Assert.AreEqual(1, room.LiveEnemies.Count);
        Assert.AreEqual(1, knight.saves);
    }

    [Test]
    public void KillingWave_SpawnsNextWave()
    {
        var room = MakeRoom(1, 2, 3);
        MakeDungeon(room);
        room.StartRoom();

        KillAll(room);

        Assert.AreEqual(1, room.CurrentWave);
        Assert.AreEqual(3, room.LiveEnemies.Count);
    }

    [Test]
    public void KillingLastWave_SpawnsBoss()
    {
        var room = MakeRoom(1, 2);
        MakeDungeon(room);
        room.StartRoom();

        KillAll(room);

        Assert.AreEqual(1, room.LiveEnemies.Count);
        Assert.IsTrue(room.LiveEnemies[0].IsBoss);
    }

    [Test]
    public void EmptyWaves_SpawnsBossImmediately()
    {
        var room = MakeRoom(1);
        MakeDungeon(room);

        room.StartRoom();

        Assert.AreEqual(1, room.LiveEnemies.Count);
        Assert.IsTrue(room.LiveEnemies[0].IsBoss);
    }

    [Test]
    public void RoomWithoutBoss_ClearsWhenLastWaveDies()
    {
        var room1 = MakeRoom(1, 5);
        var room2 = MakeRoom(2);
        room1.hasBoss = false;
        MakeDungeon(room1, room2);
        room1.StartRoom();

        KillAll(room1);

        Assert.AreEqual(RoomState.Cleared, room1.State);
        Assert.AreEqual(0, room1.LiveEnemies.Count);
        Assert.IsTrue(room1.exitGate.IsOpen);
        Assert.AreEqual(RoomState.Unlocked, room2.State);
    }

    [Test]
    public void BossOnlyRoom_SpawnsOnlyTheBoss()
    {
        var room = MakeRoom(3);
        MakeDungeon(room);

        room.StartRoom();

        Assert.AreEqual(1, room.LiveEnemies.Count);
        Assert.IsTrue(room.LiveEnemies[0].IsBoss);
    }

    [Test]
    public void SpawnedEnemies_KnowTheirRoomAndDifficulty()
    {
        var room = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        var room3 = MakeRoom(3, 1);
        MakeDungeon(room, room2, room3);
        room.StartRoom();

        var enemy = room.LiveEnemies[0];

        Assert.AreSame(room, enemy.Room);
        Assert.AreEqual(1, enemy.Difficulty);
    }

    [Test]
    public void BossDied_ClearsRoom_AndOpensExitGate()
    {
        var room = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        MakeDungeon(room, room2);
        room.StartRoom();
        KillAll(room);

        KillAll(room); // the boss

        Assert.AreEqual(RoomState.Cleared, room.State);
        Assert.IsTrue(room.BossDefeated);
        Assert.IsTrue(room.exitGate.IsOpen);
    }

    [Test]
    public void DoubleDie_CountsOnce()
    {
        var room = MakeRoom(1, 2, 2);
        MakeDungeon(room);
        room.StartRoom();
        var first = Alive(room)[0];

        first.Die();
        first.Die();

        Assert.AreEqual(0, room.CurrentWave);
        Assert.AreEqual(1, room.LiveEnemies.Count);
    }

    [Test]
    public void RestartRoom_RespawnsFirstWave()
    {
        var room = MakeRoom(1, 2, 3);
        MakeDungeon(room);
        room.StartRoom();
        KillAll(room);

        room.RestartRoom();

        Assert.AreEqual(0, room.CurrentWave);
        Assert.AreEqual(2, room.LiveEnemies.Count);
        Assert.AreEqual(RoomState.Active, room.State);
    }

    [Test]
    public void StaleEnemyAfterRestart_IsIgnored()
    {
        var room = MakeRoom(1, 2, 3);
        MakeDungeon(room);
        room.StartRoom();
        var stale = Alive(room)[0];
        room.RestartRoom();

        stale.Die();

        Assert.AreEqual(2, room.LiveEnemies.Count);
    }

    // ---------- DungeonManager ----------

    [Test]
    public void BeginDungeon_UnlocksFirstRoomOnly()
    {
        var room1 = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        MakeDungeon(room1, room2);

        Assert.AreEqual(RoomState.Unlocked, room1.State);
        Assert.IsTrue(room1.entryGate.IsOpen);
        Assert.AreEqual(RoomState.Locked, room2.State);
        Assert.IsFalse(room2.entryGate.IsOpen);
    }

    [Test]
    public void StartingRoom_SavesKnight_AndRechargesSkills()
    {
        var room = MakeRoom(1, 1);
        MakeDungeon(room);

        room.StartRoom();

        Assert.AreEqual(1, knight.saves);
        Assert.AreEqual(1, knight.roomStarts);
        Assert.AreSame(room, dungeon.CurrentRoom);
    }

    [Test]
    public void ClearingRoom1_UnlocksRoom2()
    {
        var room1 = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        MakeDungeon(room1, room2);
        room1.StartRoom();
        KillAll(room1);
        KillAll(room1);

        Assert.AreEqual(RoomState.Unlocked, room2.State);
        Assert.IsNull(dungeon.CurrentRoom);
        Assert.IsFalse(dungeon.Victory);
    }

    [Test]
    public void ClearingRoom1_OpensDoorToRoom2()
    {
        var room1 = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        MakeDungeon(room1, room2);
        room1.StartRoom();
        KillAll(room1);
        KillAll(room1);

        Assert.IsTrue(room1.exitGate.IsOpen);
        Assert.IsTrue(room2.entryGate.IsOpen);
    }

    [Test]
    public void EnteringRoom2_ClosesBothDoorsBehindKnight()
    {
        var room1 = MakeRoom(1, 1);
        var room2 = MakeRoom(2, 1);
        MakeDungeon(room1, room2);
        room1.StartRoom();
        KillAll(room1);
        KillAll(room1);

        room2.StartRoom();

        Assert.IsFalse(room2.entryGate.IsOpen);
        Assert.IsFalse(room1.exitGate.IsOpen);
    }

    [Test]
    public void ClearingLastRoom_IsVictory()
    {
        var room1 = MakeRoom(1, 1);
        MakeDungeon(room1);
        room1.StartRoom();
        KillAll(room1);
        KillAll(room1);

        Assert.IsTrue(dungeon.Victory);
    }

    [Test]
    public void KnightDied_InActiveRoom_RestoresKnightAndRestartsRoom()
    {
        var room = MakeRoom(1, 2, 3);
        MakeDungeon(room);
        room.StartRoom();
        KillAll(room);

        dungeon.KnightDied();

        Assert.AreEqual(1, knight.restores);
        Assert.AreEqual(2, knight.roomStarts);
        Assert.AreEqual(0, room.CurrentWave);
        Assert.AreEqual(2, room.LiveEnemies.Count);
    }

    [Test]
    public void KnightDied_OutsideARoom_DoesNothing()
    {
        var room = MakeRoom(1, 1);
        MakeDungeon(room);

        dungeon.KnightDied();

        Assert.AreEqual(0, knight.restores);
        Assert.AreEqual(RoomState.Unlocked, room.State);
    }
}
