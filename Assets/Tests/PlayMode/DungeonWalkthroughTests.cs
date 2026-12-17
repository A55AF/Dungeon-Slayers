using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Plays the real Dungeon scene: walks the knight through every door and room,
/// kills the enemies, and checks the doors open and close at the right moments.
/// Then checks that the next, harder dungeon is built and the knight is sent there.
/// Needs the scene from "Dungeon Slayers > Build Dungeon". The layout is random, so the
/// knight walks from doorway to doorway instead of in a straight line.
/// </summary>
public class DungeonWalkthroughTests
{
    const float GateTravelTime = 1.5f;

    [UnityTest]
    public IEnumerator Knight_WalksThroughAllRooms_ThenGoesToTheNextDungeon()
    {
        if (!Application.CanStreamedLevelBeLoaded("Dungeon"))
            Assert.Ignore("Run Dungeon Slayers > Build Dungeon first.");

        SceneManager.LoadScene("Dungeon");
        yield return null;
        yield return null;

        DungeonManager dungeon = DungeonManager.Instance;
        CharacterController knight = GameObject.FindWithTag("Player").GetComponent<CharacterController>();

        for (int i = 0; i < dungeon.rooms.Length; i++)
        {
            RoomController room = dungeon.rooms[i];
            Assert.AreEqual(RoomState.Unlocked, room.State, "room " + room.roomNumber + " should be unlocked");
            yield return new WaitForSeconds(GateTravelTime);

            // Walk out of the previous room through its exit, then in through this room's entry.
            if (i > 0)
            {
                RoomController previous = dungeon.rooms[i - 1];
                yield return Walk(knight, previous.transform.position, room);
                yield return Walk(knight, previous.exitGate.transform.position, room);
            }
            yield return Walk(knight, room.entryGate.transform.position, room);
            yield return Walk(knight, room.transform.position + room.transform.forward * 2f, room);
            Assert.AreEqual(RoomState.Active, room.State, "walking in should start room " + room.roomNumber);

            // The door closes behind the knight, and the previous room's door too.
            yield return new WaitForSeconds(GateTravelTime);
            Assert.IsFalse(room.entryGate.IsOpen);
            AssertGateBlocksDoorway(room.entryGate);
            if (i > 0) Assert.IsFalse(dungeon.rooms[i - 1].exitGate.IsOpen);

            // The way forward stays shut while enemies are alive.
            if (room.exitGate != null) Assert.IsFalse(room.exitGate.IsOpen);

            // Kill every wave and the boss.
            int safety = 0;
            while (room.State == RoomState.Active && safety++ < 50)
            {
                foreach (RoomEnemy enemy in room.LiveEnemies.ToArray()) enemy.Die();
                yield return null;
            }
            Assert.AreEqual(RoomState.Cleared, room.State);

            // The door forward opens.
            if (room.exitGate != null) Assert.IsTrue(room.exitGate.IsOpen);
        }

        Assert.IsTrue(dungeon.Victory);

        // A few seconds later: a new dungeon, level 2, with Room 1 open and the knight in its starter room.
        RoomController oldFirstRoom = dungeon.rooms[0];
        float wait = 10f;
        while (dungeon.Level < 2 && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }
        Assert.AreEqual(2, dungeon.Level, "the next dungeon should be built after the final boss");
        Assert.AreNotSame(oldFirstRoom, dungeon.rooms[0]);
        Assert.IsFalse(dungeon.Victory);
        Assert.AreEqual(RoomState.Unlocked, dungeon.rooms[0].State);
        Assert.AreEqual(2, dungeon.rooms[0].Difficulty, "room 1 of dungeon 2 should be harder than room 1 of dungeon 1");

        Vector3 knightOnFloor = knight.transform.position;
        knightOnFloor.y = 0f;
        Assert.Less(Vector3.Distance(knightOnFloor, Vector3.zero), 8f, "the knight should be in the new starter room");
    }

    /// <summary>Walk toward target until the room starts (enemies may block the rest of the way).</summary>
    static IEnumerator Walk(CharacterController knight, Vector3 target, RoomController room)
    {
        float timeLeft = 15f;
        while (timeLeft > 0f)
        {
            if (room.State == RoomState.Active) yield break;

            Vector3 toTarget = target - knight.transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.3f) yield break;

            knight.Move(Vector3.ClampMagnitude(toTarget, 8f * Time.deltaTime));
            timeLeft -= Time.deltaTime;
            yield return null;
        }
        Assert.Fail("Knight could not reach " + target + " (stuck at " + knight.transform.position + ")");
    }

    static void AssertGateBlocksDoorway(Gate gate)
    {
        // A closed gate stands on the floor (center at 2 m); an open one is up in the wall (6 m+).
        Assert.Less(gate.transform.position.y, 3f, gate.name + " should be down, blocking the doorway");
    }
}
