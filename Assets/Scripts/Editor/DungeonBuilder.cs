using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static DungeonShapes;

/// <summary>
/// Menu: Dungeon Slayers > Build Dungeon
/// Builds Assets/Scenes/Dungeon.unity: a start corridor, 3 rooms joined by corridors,
/// barred gates, spawn points, entry triggers, the DungeonManager, placeholder
/// knight/enemies, and the dungeon decoration (see DungeonDecor).
/// Run it again any time to rebuild the scene from scratch.
///
/// Layout (top view, +Z goes up the page):
///   [Room 3]  boss only
///   corridor
///   [Room 2]  5 monsters
///   corridor
///   [Room 1]  5 monsters
///   start corridor
///   [Starter Room]  safe, no enemies; knight starts here (upgrades will go here later)
/// </summary>
public static class DungeonBuilder
{
    const float RoomSize = 24f;
    const float WallHeight = 6f;
    const float WallThickness = 1f;
    const float DoorWidth = 6f;
    const float DoorHeight = 4f;
    const float CorridorLength = 10f;
    const float StarterRoomSize = 16f;
    const int RoomCount = 3;

    const string ScenePath = "Assets/Scenes/Dungeon.unity";
    const string PrefabFolder = "Assets/Prefabs/Placeholders";

    [MenuItem("Dungeon Slayers/Build Dungeon")]
    public static void Build()
    {
        if (File.Exists(ScenePath) && !Application.isBatchMode &&
            !EditorUtility.DisplayDialog("Rebuild dungeon?", ScenePath + " already exists. Replace it?", "Replace", "Cancel"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        DungeonMaterials.Prepare();
        GameObject monsterPrefab = CreateEnemyPrefab("PlaceholderMonster", DungeonMaterials.Monster, 1f, 30f, 5f, 1.5f);
        GameObject bossPrefab = CreateEnemyPrefab("PlaceholderBoss", DungeonMaterials.Boss, 1.8f, 150f, 15f, 2f);

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        SetUpDarkAtmosphere();
        Transform dungeonRoot = new GameObject("Dungeon").transform;

        // Starter room (safe, no enemies) and the corridor from it to Room 1.
        float startCorridorStart = -RoomSize / 2f - CorridorLength;
        float starterCenterZ = startCorridorStart - StarterRoomSize / 2f;
        BuildStarterRoom(dungeonRoot, starterCenterZ);
        BuildCorridor(dungeonRoot, "Start Corridor", startCorridorStart);

        var rooms = new RoomController[RoomCount];
        for (int i = 0; i < RoomCount; i++)
        {
            float centerZ = i * (RoomSize + CorridorLength);
            bool isLast = i == RoomCount - 1;
            rooms[i] = BuildRoom(dungeonRoot, i + 1, centerZ, isLast, monsterPrefab, bossPrefab);

            if (!isLast) BuildCorridor(dungeonRoot, "Corridor " + (i + 1) + "-" + (i + 2), centerZ + RoomSize / 2f);
        }

        // Knight in the starter room, between the back wall and the middle.
        // Prefer our full RengokuPlayer prefab (sword, animations, 4 skills, dodge, stats);
        // fall back to PlaceholderKnight if the prefab is not present.
        GameObject rengokuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RengokuPlayer.prefab");
        GameObject knight;
        DungeonManager manager = new GameObject("DungeonManager").AddComponent<DungeonManager>();
        manager.rooms = rooms;

        Camera cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        if (rengokuPrefab != null)
        {
            knight = PrefabUtility.InstantiatePrefab(rengokuPrefab) as GameObject;
            knight.name = "RengokuPlayer";
            knight.tag = "Player";
            knight.transform.position = new Vector3(0f, 0.05f, starterCenterZ - 2.5f);
            knight.transform.rotation = Quaternion.identity;

            var rengokuCtrl = knight.GetComponent<DungeonSlayers.Player.RengokuController>();
            if (rengokuCtrl != null) rengokuCtrl.cameraTransform = cam.transform;

            manager.knight = knight;
            var hud = manager.gameObject.AddComponent<DungeonSlayers.UI.CombatHUD>();
            hud.player = rengokuCtrl;

            var tpCam = cam.gameObject.AddComponent<DungeonSlayers.CameraSystem.ThirdPersonCamera>();
            tpCam.target = knight.transform;
            tpCam.distance = 5.4f;
            tpCam.pitch = 20f;
            tpCam.yaw = 0f;
            cam.transform.position = knight.transform.position + new Vector3(0f, 3.2f, -5.0f);
            cam.transform.LookAt(knight.transform.position + Vector3.up * 1.35f);
        }
        else
        {
            knight = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            knight.name = "Knight (Placeholder)";
            knight.tag = "Player";
            knight.transform.position = new Vector3(0f, 1.1f, starterCenterZ - 2.5f);
            Object.DestroyImmediate(knight.GetComponent<CapsuleCollider>());
            knight.AddComponent<CharacterController>();
            PlaceholderKnight knightScript = knight.AddComponent<PlaceholderKnight>();
            knight.GetComponent<Renderer>().sharedMaterial = DungeonMaterials.Knight;
            KnightSetup.AddModel(knight);

            manager.knight = knight;
            manager.gameObject.AddComponent<DungeonDebugHUD>().knight = knightScript;
            cam.gameObject.AddComponent<PlaceholderThirdPersonCamera>().target = knight.transform;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AddSceneToBuildSettings(ScenePath);
        Debug.Log("Dungeon built and saved to " + ScenePath + ". Press Play to test.");
    }

    // ---------- Rooms and corridors ----------

    static RoomController BuildRoom(Transform parent, int number, float centerZ, bool isLast,
                                    GameObject monsterPrefab, GameObject bossPrefab)
    {
        Transform room = Empty(parent, "Room " + number, new Vector3(0f, 0f, centerZ));
        float half = RoomSize / 2f;

        // Every fighting room has a doorway in (south); all but the last have a doorway out (north).
        BuildRoomShell(room, RoomSize, true, !isLast);

        // Barred gates in the doorways.
        Gate entryGate = MakeGate(room, "Entry Gate", -half - WallThickness / 2f);
        Gate exitGate = isLast ? null : MakeGate(room, "Exit Gate", half + WallThickness / 2f);

        // Spawn points.
        Transform spawns = Empty(room, "Spawn Points", Vector3.zero);
        Vector3[] monsterPositions =
        {
            new Vector3(-7f, 1.1f, 6f), new Vector3(7f, 1.1f, 6f), new Vector3(0f, 1.1f, 9f),
            new Vector3(-8f, 1.1f, -2f), new Vector3(8f, 1.1f, -2f)
        };
        var monsterPoints = new Transform[monsterPositions.Length];
        for (int i = 0; i < monsterPositions.Length; i++)
            monsterPoints[i] = Empty(spawns, "Monster Spawn " + (i + 1), monsterPositions[i]);
        Transform bossPoint = Empty(spawns, "Boss Spawn", new Vector3(0f, 1.9f, 6f));

        // Entry trigger: a box covering the room, starting 3 m past the doorway.
        Transform triggerObject = Empty(room, "Entry Trigger", new Vector3(0f, 2f, 1.5f));
        BoxCollider trigger = triggerObject.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(RoomSize - 2f, 4f, RoomSize - 3f);

        RoomController controller = room.gameObject.AddComponent<RoomController>();
        controller.roomNumber = number;
        // Rooms 1 and 2: five monsters, no boss. Last room: only the boss.
        controller.waves = isLast ? new int[0] : new[] { 5 };
        controller.hasBoss = isLast;
        controller.monsterPrefab = monsterPrefab;
        controller.bossPrefab = bossPrefab;
        controller.monsterSpawnPoints = monsterPoints;
        controller.bossSpawnPoint = bossPoint;
        controller.entryGate = entryGate;
        controller.exitGate = exitGate;

        triggerObject.gameObject.AddComponent<RoomEntryTrigger>().room = controller;

        DungeonDecor.DecorateRoom(room, number, isLast);
        return controller;
    }

    /// <summary>The safe room the knight starts in. No enemies and no gate; upgrades will go here later.</summary>
    static void BuildStarterRoom(Transform parent, float centerZ)
    {
        Transform room = Empty(parent, "Starter Room", new Vector3(0f, 0f, centerZ));
        BuildRoomShell(room, StarterRoomSize, false, true);
        DungeonDecor.DecorateStarterRoom(room, StarterRoomSize);
    }

    /// <summary>Floor, ceiling and four walls of a square room, with optional doorways south and north.</summary>
    static void BuildRoomShell(Transform room, float size, bool southDoor, bool northDoor)
    {
        float half = size / 2f;
        FloorBox(room, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(size, 0.2f, size));
        CeilingBox(room, new Vector3(size + 2f * WallThickness, 0.5f, size + 2f * WallThickness));

        // East and west walls.
        Vector3 sideWall = new Vector3(WallThickness, WallHeight, size + 2f * WallThickness);
        WallBox(room, "Wall East", new Vector3(half + WallThickness / 2f, WallHeight / 2f, 0f), sideWall);
        WallBox(room, "Wall West", new Vector3(-half - WallThickness / 2f, WallHeight / 2f, 0f), sideWall);

        // South and north walls: with a doorway or solid.
        EndWall(room, "South", -half - WallThickness / 2f, size, southDoor);
        EndWall(room, "North", half + WallThickness / 2f, size, northDoor);
    }

    static void EndWall(Transform room, string side, float z, float size, bool hasDoor)
    {
        if (hasDoor) DoorwayWall(room, side, z, size);
        else WallBox(room, "Wall " + side, new Vector3(0f, WallHeight / 2f, z), new Vector3(size, WallHeight, WallThickness));
    }

    static void BuildCorridor(Transform parent, string name, float startZ)
    {
        Transform corridor = Empty(parent, name, new Vector3(0f, 0f, startZ + CorridorLength / 2f));

        FloorBox(corridor, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(DoorWidth, 0.2f, CorridorLength));
        CeilingBox(corridor, new Vector3(DoorWidth + 2f * WallThickness, 0.5f, CorridorLength));
        Vector3 wall = new Vector3(WallThickness, WallHeight, CorridorLength);
        WallBox(corridor, "Wall East", new Vector3(DoorWidth / 2f + WallThickness / 2f, WallHeight / 2f, 0f), wall);
        WallBox(corridor, "Wall West", new Vector3(-DoorWidth / 2f - WallThickness / 2f, WallHeight / 2f, 0f), wall);

        DungeonDecor.DecorateCorridor(corridor, DoorWidth);
    }

    /// <summary>A wall with a doorway in the middle: left part, right part, and a stone lintel above the door.</summary>
    static void DoorwayWall(Transform room, string side, float z, float roomSize)
    {
        float sideWidth = (roomSize - DoorWidth) / 2f;
        float x = DoorWidth / 2f + sideWidth / 2f;
        Vector3 sidePart = new Vector3(sideWidth, WallHeight, WallThickness);
        WallBox(room, "Wall " + side + " Left", new Vector3(-x, WallHeight / 2f, z), sidePart);
        WallBox(room, "Wall " + side + " Right", new Vector3(x, WallHeight / 2f, z), sidePart);

        float lintelHeight = WallHeight - DoorHeight;
        WallBox(room, "Wall " + side + " Above Door", new Vector3(0f, DoorHeight + lintelHeight / 2f, z),
            new Vector3(DoorWidth, lintelHeight, WallThickness));
    }

    /// <summary>
    /// A portcullis: iron bars you can see through, with one invisible box collider
    /// so nothing can pass. It rises into the wall above the doorway to open.
    /// </summary>
    static Gate MakeGate(Transform room, string name, float z)
    {
        Transform gate = Empty(room, name, new Vector3(0f, DoorHeight / 2f, z));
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

    // ---------- Lighting ----------

    /// <summary>Dark, foggy dungeon: almost no ambient light, so the torches do the lighting.</summary>
    static void SetUpDarkAtmosphere()
    {
        Light sun = Object.FindObjectOfType<Light>();
        if (sun != null) Object.DestroyImmediate(sun.gameObject);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.15f, 0.18f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.03f, 0.025f, 0.03f);
        RenderSettings.fogDensity = 0.035f;
    }

    // ---------- Placeholder enemies ----------

    static GameObject CreateEnemyPrefab(string name, Material mat, float scale, float hp, float damage, float attackInterval)
    {
        Directory.CreateDirectory(PrefabFolder);
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = name;
        enemy.transform.localScale = Vector3.one * scale;
        enemy.GetComponent<Renderer>().sharedMaterial = mat;
        enemy.AddComponent<RoomEnemy>();
        PlaceholderEnemy script = enemy.AddComponent<PlaceholderEnemy>();
        script.dieInOneHit = false;
        script.maxHp = hp;
        script.damage = damage;
        script.timeBetweenAttacks = attackInterval;
        script.attackRange = 1.2f + scale * 0.6f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, PrefabFolder + "/" + name + ".prefab");
        Object.DestroyImmediate(enemy);
        return prefab;
    }

    static void AddSceneToBuildSettings(string path)
    {
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.path == path) return;

        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
