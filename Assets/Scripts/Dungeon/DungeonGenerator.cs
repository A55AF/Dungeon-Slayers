using System.Collections;
using UnityEngine;
using static DungeonShapes;

/// <summary>
/// Builds a dungeon from code with a random layout, and when the final boss dies,
/// builds the next, harder dungeon and teleports the knight into it.
///
/// A dungeon is: the starter room, then 3 to 6 fighting rooms joined by corridors.
/// The last room has only the boss; the others have monsters.
/// The way out of each room goes straight on, left or right, but never back south,
/// so the path winds around without ever running into itself.
///
/// Harder each time (level = 1 for the first dungeon, 2 for the next, ...):
///   - more monsters per room (split into two waves when there are many)
///   - stronger enemies (RoomController.dungeonLevel raises their difficulty)
///   - more rooms every second level
///
/// After the last dungeon (DungeonManager.dungeonsToWin, 3) the player has won and no new one is built.
///
/// The Build Dungeon menu uses Build() for the first dungeon; this script builds the rest.
/// </summary>
public class DungeonGenerator : MonoBehaviour
{
    public enum Side { North, East, South, West }

    [Tooltip("Enemies for the rooms.")]
    public GameObject monsterPrefab;
    public GameObject monsterPrefab2;
    public GameObject bossPrefab;

    [Tooltip("The dungeon that is in the scene now. It is deleted when the next one is built.")]
    public Transform currentDungeon;

    [Tooltip("Seconds between killing the final boss and going to the next dungeon.")]
    public float secondsBeforeNextDungeon = 4f;

    const float RoomSize = 24f;
    const float StarterRoomSize = 16f;
    const float WallHeight = 6f;
    const float WallThickness = 1f;
    const float DoorWidth = 6f;
    const float DoorHeight = 4f;
    const float CorridorLength = 10f;

    /// <summary>Where the knight appears in a new dungeon: in the starter room, behind the middle.</summary>
    public static readonly Vector3 KnightSpawn = new Vector3(0f, 0f, -2.5f);

    public class Result
    {
        public Transform root;
        public RoomController[] rooms;
    }

    bool goingToNextDungeon;
    float knightHeight; // how high the knight's pivot is above the floor
    float countdown;

    void Start()
    {
        DungeonManager manager = DungeonManager.Instance;
        if (manager != null && manager.knight != null) knightHeight = manager.knight.transform.position.y;
    }

    void Update()
    {
        // The final boss is dead: move on to the next dungeon (once), unless that was the last one.
        DungeonManager manager = DungeonManager.Instance;
        if (!goingToNextDungeon && manager != null && manager.Victory && !manager.GameWon)
            StartCoroutine(GoToNextDungeon(manager));
    }

    IEnumerator GoToNextDungeon(DungeonManager manager)
    {
        goingToNextDungeon = true;
        for (countdown = secondsBeforeNextDungeon; countdown > 0f; countdown -= Time.deltaTime)
            yield return null;

        // Remove the old dungeon and build a new, harder one in its place.
        int level = manager.Level + 1;
        if (currentDungeon != null) Destroy(currentDungeon.gameObject);
        DungeonMaterials.Prepare();
        Result next = Build(level, Random.Range(0, int.MaxValue), monsterPrefab, bossPrefab, monsterPrefab2);
        currentDungeon = next.root;

        Teleport(manager.knight, KnightSpawn + Vector3.up * knightHeight);
        manager.LoadDungeon(next.rooms, level);
        goingToNextDungeon = false;
    }

    static void Teleport(GameObject knight, Vector3 position)
    {
        if (knight == null) return;
        // A CharacterController must be off while we move it, or it puts itself back.
        CharacterController controller = knight.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        knight.transform.SetPositionAndRotation(position, Quaternion.identity);
        if (controller != null) controller.enabled = true;
    }

    void OnGUI()
    {
        DungeonManager manager = DungeonManager.Instance;
        string message = null;
        if (manager != null && manager.GameWon) message = "YOU WIN! All " + manager.dungeonsToWin + " dungeons cleared!";
        else if (goingToNextDungeon) message = "Dungeon cleared! Next dungeon in " + Mathf.CeilToInt(countdown) + "...";
        if (message == null) return;

        var style = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, 60f), message, style);
    }

    // ---------- Building ----------

    /// <summary>
    /// Builds a whole dungeon. The starter room is always at (0, 0, 0) and the path starts north.
    /// The same seed always gives the same layout. Call DungeonMaterials.Prepare() first.
    /// </summary>
    public static Result Build(int level, int seed, GameObject monsterPrefab, GameObject bossPrefab, GameObject monsterPrefab2 = null)
    {
        var random = new System.Random(seed);
        Transform root = new GameObject("Dungeon " + level).transform;

        int roomCount = Mathf.Min(3 + random.Next(0, 2) + (level - 1) / 2, 6);

        BuildStarterRoom(root);
        Vector3 heading = Vector3.forward;                        // the direction the path is going
        Vector3 doorway = heading * (StarterRoomSize / 2f);       // where the next corridor starts

        var rooms = new RoomController[roomCount];
        for (int i = 0; i < roomCount; i++)
        {
            BuildCorridor(root, "Corridor to Room " + (i + 1), doorway, heading);
            Vector3 center = doorway + heading * (CorridorLength + RoomSize / 2f);

            bool isLast = i == roomCount - 1;
            Side exit = isLast ? Side.South : PickExit(heading, random); // South = no exit
            rooms[i] = BuildRoom(root, i + 1, center, heading, exit, isLast, level, random, monsterPrefab, bossPrefab, monsterPrefab2);

            heading = Turn(heading, exit);
            doorway = center + heading * (RoomSize / 2f);
        }

        return new Result { root = root, rooms = rooms };
    }

    /// <summary>Straight on, left or right, picked at random, but never a way that goes back south.</summary>
    static Side PickExit(Vector3 heading, System.Random random)
    {
        var choices = new System.Collections.Generic.List<Side> { Side.North };
        if (Turn(heading, Side.East).z > -0.5f) choices.Add(Side.East);
        if (Turn(heading, Side.West).z > -0.5f) choices.Add(Side.West);
        return choices[random.Next(choices.Count)];
    }

    /// <summary>The new direction after leaving a room through this side (North = straight on).</summary>
    static Vector3 Turn(Vector3 heading, Side exit)
    {
        Vector3 turned = Quaternion.Euler(0f, 90f * (int)exit, 0f) * heading;
        return new Vector3(Mathf.Round(turned.x), 0f, Mathf.Round(turned.z));
    }

    static RoomController BuildRoom(Transform parent, int number, Vector3 center, Vector3 heading, Side exit,
                                    bool isLast, int level, System.Random random,
                                    GameObject monsterPrefab, GameObject bossPrefab, GameObject monsterPrefab2)
    {
        // The room is turned so the knight always comes in through its south side.
        Transform room = Empty(parent, "Room " + number, center);
        room.rotation = Quaternion.LookRotation(heading);

        if (isLast) BuildRoomShell(room, RoomSize, Side.South);
        else BuildRoomShell(room, RoomSize, Side.South, exit);

        Gate entryGate = MakeGate(room, "Entry Gate", Side.South);
        Gate exitGate = isLast ? null : MakeGate(room, "Exit Gate", exit);

        // Spawn points (room coordinates, away from the pillars and doorways).
        Transform spawns = Empty(room, "Spawn Points", Vector3.zero);
        Vector3[] monsterPositions =
        {
            new Vector3(-7f, 0f, 6f), new Vector3(7f, 0f, 6f), new Vector3(0f, 0f, 9f),
            new Vector3(-8f, 0f, -2f), new Vector3(8f, 0f, -2f), new Vector3(-4f, 0f, 3f),
            new Vector3(4f, 0f, 3f), new Vector3(0f, 0f, 5f)
        };
        var monsterPoints = new Transform[monsterPositions.Length];
        for (int i = 0; i < monsterPositions.Length; i++)
            monsterPoints[i] = Empty(spawns, "Monster Spawn " + (i + 1), monsterPositions[i]);
        Transform bossPoint = Empty(spawns, "Boss Spawn", new Vector3(0f, 0f, 6f));

        // Entry trigger: a box covering the room, starting 3 m past the doorway.
        Transform triggerObject = Empty(room, "Entry Trigger", new Vector3(0f, 2f, 1.5f));
        BoxCollider trigger = triggerObject.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(RoomSize - 2f, 4f, RoomSize - 3f);

        RoomController controller = room.gameObject.AddComponent<RoomController>();
        controller.roomNumber = number;
        controller.dungeonLevel = level;
        controller.waves = isLast ? new int[0] : MonsterWaves(level, random); // last room: only the boss
        controller.hasBoss = isLast;
        controller.monsterPrefab = monsterPrefab;
        controller.monsterPrefab2 = monsterPrefab2;
        controller.bossPrefab = bossPrefab;
        controller.monsterSpawnPoints = monsterPoints;
        controller.bossSpawnPoint = bossPoint;
        controller.entryGate = entryGate;
        controller.exitGate = exitGate;

        triggerObject.gameObject.AddComponent<RoomEntryTrigger>().room = controller;

        DungeonDecor.DecorateRoom(room, isLast, exit, random);
        return controller;
    }

    /// <summary>5 or 6 monsters in the first dungeon, one more each level (max 12). More than 6 come in two waves.</summary>
    static int[] MonsterWaves(int level, System.Random random)
    {
        int monsters = Mathf.Min(4 + level + random.Next(0, 2), 12);
        if (monsters <= 6) return new[] { monsters };
        return new[] { monsters - monsters / 2, monsters / 2 };
    }

    /// <summary>The safe room the knight starts in, at (0, 0, 0). Its only doorway is north.</summary>
    static void BuildStarterRoom(Transform parent)
    {
        Transform room = Empty(parent, "Starter Room", Vector3.zero);
        BuildRoomShell(room, StarterRoomSize, Side.North);
        DungeonDecor.DecorateStarterRoom(room, StarterRoomSize);
    }

    /// <summary>Floor, ceiling and four walls of a square room; the listed sides get a doorway.</summary>
    static void BuildRoomShell(Transform room, float size, params Side[] doorways)
    {
        FloorBox(room, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(size, 0.2f, size));
        CeilingBox(room, new Vector3(size + 2f * WallThickness, 0.5f, size + 2f * WallThickness));

        foreach (Side side in new[] { Side.North, Side.East, Side.South, Side.West })
        {
            // Each wall is built as if it were the north wall, inside an object turned to face its side.
            Transform wall = Facing(room, side);
            float z = size / 2f + WallThickness / 2f;
            float length = size + 2f * WallThickness;

            if (System.Array.IndexOf(doorways, side) >= 0) DoorwayWall(wall, z, length);
            else WallBox(wall, "Wall", new Vector3(0f, WallHeight / 2f, z), new Vector3(length, WallHeight, WallThickness));
        }
    }

    /// <summary>An empty object in the middle of the room, turned so its +Z points at that side.</summary>
    static Transform Facing(Transform room, Side side)
    {
        Transform t = Empty(room, side + " Side", Vector3.zero);
        t.localRotation = Quaternion.Euler(0f, 90f * (int)side, 0f);
        return t;
    }

    static void BuildCorridor(Transform parent, string name, Vector3 start, Vector3 heading)
    {
        Transform corridor = Empty(parent, name, start + heading * (CorridorLength / 2f));
        corridor.rotation = Quaternion.LookRotation(heading);

        FloorBox(corridor, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(DoorWidth, 0.2f, CorridorLength));
        CeilingBox(corridor, new Vector3(DoorWidth + 2f * WallThickness, 0.5f, CorridorLength));
        Vector3 wall = new Vector3(WallThickness, WallHeight, CorridorLength);
        WallBox(corridor, "Wall Right", new Vector3(DoorWidth / 2f + WallThickness / 2f, WallHeight / 2f, 0f), wall);
        WallBox(corridor, "Wall Left", new Vector3(-DoorWidth / 2f - WallThickness / 2f, WallHeight / 2f, 0f), wall);

        DungeonDecor.DecorateCorridor(corridor, DoorWidth);
    }

    /// <summary>A wall with a doorway in the middle: left part, right part, and a stone lintel above the door.</summary>
    static void DoorwayWall(Transform wall, float z, float length)
    {
        float sideWidth = (length - DoorWidth) / 2f;
        float x = DoorWidth / 2f + sideWidth / 2f;
        Vector3 sidePart = new Vector3(sideWidth, WallHeight, WallThickness);
        WallBox(wall, "Wall Left", new Vector3(-x, WallHeight / 2f, z), sidePart);
        WallBox(wall, "Wall Right", new Vector3(x, WallHeight / 2f, z), sidePart);

        float lintelHeight = WallHeight - DoorHeight;
        WallBox(wall, "Above Door", new Vector3(0f, DoorHeight + lintelHeight / 2f, z),
            new Vector3(DoorWidth, lintelHeight, WallThickness));
    }

    /// <summary>
    /// A portcullis in the doorway on that side: iron bars you can see through, with one
    /// invisible box collider so nothing can pass. It rises into the wall above to open.
    /// </summary>
    static Gate MakeGate(Transform room, string name, Side side)
    {
        Transform gate = Empty(Facing(room, side), name, new Vector3(0f, DoorHeight / 2f, RoomSize / 2f + WallThickness / 2f));
        BoxCollider blocker = gate.gameObject.AddComponent<BoxCollider>();
        blocker.size = new Vector3(DoorWidth, DoorHeight, 0.3f);

        // Vertical bars every 40 cm.
        for (float x = -DoorWidth / 2f + 0.2f; x <= DoorWidth / 2f - 0.2f + 0.01f; x += 0.4f)
        {
            Cylinder(gate, "Bar", DungeonMaterials.Iron, new Vector3(x, 0f, 0f), 0.09f, DoorHeight, false);
            // Pointed tip at the bottom of each bar.
            Box(gate, "Spike", DungeonMaterials.Iron, new Vector3(x, -DoorHeight / 2f + 0.05f, 0f), new Vector3(0.09f, 0.18f, 0.09f), false)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }

        // Three horizontal cross bars.
        foreach (float y in new[] { -1.3f, 0f, 1.3f })
            Box(gate, "Cross Bar", DungeonMaterials.Iron, new Vector3(0f, y, 0f), new Vector3(DoorWidth, 0.1f, 0.14f), false);

        Gate gateScript = gate.gameObject.AddComponent<Gate>();
        gateScript.openHeight = DoorHeight + 0.2f;
        return gateScript;
    }

    static void WallBox(Transform parent, string name, Vector3 position, Vector3 size)
    {
        Box(parent, name, DungeonMaterials.Wall(size), position, size);
    }

    static void FloorBox(Transform parent, string name, Vector3 position, Vector3 size)
    {
        Box(parent, name, DungeonMaterials.Floor(size), position, size);
    }

    static void CeilingBox(Transform parent, Vector3 size)
    {
        Box(parent, "Ceiling", DungeonMaterials.Ceiling(size), new Vector3(0f, WallHeight + size.y / 2f, 0f), size);
    }
}
