using System;
using UnityEngine;

/// <summary>
/// Knows the order of the rooms and handles everything between them:
/// which room is unlocked next, what happens when the knight dies, and victory.
/// After a victory the DungeonGenerator builds the next dungeon and calls LoadDungeon().
///
/// For the knight script: when HP reaches 0, call DungeonManager.Instance.KnightDied().
/// </summary>
public class DungeonManager : MonoBehaviour
{
    public static DungeonManager Instance { get; private set; }

    [Tooltip("The rooms in order: Room 1, Room 2, Room 3.")]
    public RoomController[] rooms;

    [Tooltip("The knight. One of its scripts must implement IRoomResettable.")]
    public GameObject knight;

    /// <summary>The room the knight is fighting in, or null when between rooms.</summary>
    public RoomController CurrentRoom { get; private set; }
    public bool Victory { get; private set; }

    /// <summary>1 for the first dungeon, 2 for the next one, and so on.</summary>
    public int Level { get; private set; } = 1;

    [Tooltip("Beat the final boss of this many dungeons to win the game.")]
    public int dungeonsToWin = 3;

    /// <summary>The final boss of the last dungeon is dead: the player has won the game.</summary>
    public bool GameWon => Victory && Level >= dungeonsToWin;

    [Tooltip("Testing shortcut: press / to kill every enemy in the room you are fighting in.")]
    public bool allowKillAllKey = true;

    IRoomResettable Knight => knight != null ? knight.GetComponent<IRoomResettable>() : null;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        BeginDungeon();
    }

    void Update()
    {
        bool slash = Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.KeypadDivide);
        if (allowKillAllKey && slash) KillAllEnemies();
    }

    /// <summary>
    /// Testing shortcut: kills all the waves and the boss of the current room, so the room is cleared.
    /// </summary>
    public void KillAllEnemies()
    {
        if (CurrentRoom == null) return;

        // Killing a wave spawns the next one, so keep going until the room is cleared.
        int safety = 0;
        while (CurrentRoom != null && CurrentRoom.State == RoomState.Active && safety++ < 50)
        {
            foreach (RoomEnemy enemy in CurrentRoom.LiveEnemies.ToArray()) enemy.Die();
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Lock every room, then open Room 1.</summary>
    public void BeginDungeon()
    {
        Instance = this;
        Victory = false;
        CurrentRoom = null;

        foreach (RoomController room in rooms) room.Lock();
        if (rooms.Length > 0) rooms[0].Unlock();
    }

    /// <summary>A new dungeon was built: use its rooms and start it from Room 1.</summary>
    public void LoadDungeon(RoomController[] newRooms, int level)
    {
        rooms = newRooms;
        Level = level;
        BeginDungeon();
    }

    // ---------- Called by RoomController ----------

    /// <summary>The knight entered a room: remember their state and recharge skills.</summary>
    public void RoomStarted(RoomController room)
    {
        CurrentRoom = room;

        // Close the door of the room we came from, so the way back is shut too.
        int index = Array.IndexOf(rooms, room);
        if (index > 0 && rooms[index - 1].exitGate != null) rooms[index - 1].exitGate.Close();

        if (Knight != null)
        {
            Knight.SaveState();
            Knight.OnRoomStarted();
        }
    }

    /// <summary>A boss died: unlock the next room, or win if it was the last one.</summary>
    public void RoomCleared(RoomController room)
    {
        CurrentRoom = null;

        int index = Array.IndexOf(rooms, room);
        if (index == rooms.Length - 1)
        {
            Victory = true;
            Debug.Log("Victory! The final boss of dungeon " + Level + " is defeated.");
            if (GameWon) Debug.Log("All " + dungeonsToWin + " dungeons cleared. The player wins!");
        }
        else
        {
            rooms[index + 1].Unlock();
        }
    }

    // ---------- Called by the knight ----------

    /// <summary>Game over for this room: put the knight back and restart the room.</summary>
    public void KnightDied()
    {
        // Dying outside a fight (for example in a corridor) restarts nothing.
        if (CurrentRoom == null || CurrentRoom.State != RoomState.Active) return;

        Debug.Log("Game over - restarting room " + CurrentRoom.roomNumber);
        if (Knight != null)
        {
            Knight.RestoreState();
            Knight.OnRoomStarted();
        }
        CurrentRoom.RestartRoom();
    }
}
