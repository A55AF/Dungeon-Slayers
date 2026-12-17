using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Plays the real Dungeon scene: walks the knight through every door and room,
/// kills the enemies, and checks the doors open and close at the right moments.
/// Needs the scene from "Dungeon Slayers > Build Dungeon".
/// </summary>
public class DungeonWalkthroughTests
{
    const float GateTravelTime = 1.5f;

    [UnityTest]
    public IEnumerator Knight_WalksThroughAllThreeRooms()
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

            // Walk into the middle of the room.
            Vector3 target = room.transform.position + new Vector3(0f, 0f, 2f);
            yield return Walk(knight, target, room);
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
