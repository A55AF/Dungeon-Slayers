using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Dungeon Slayers > Build Greybox Dungeon
/// Builds Assets/Scenes/Dungeon.unity: a start corridor, 3 rooms joined by corridors,
/// gates, spawn points, entry triggers, the DungeonManager and placeholder knight/enemies.
/// Run it again any time to rebuild the scene from scratch.
///
/// Layout (top view, +Z goes up the page):
///   [Room 3]
///   corridor
///   [Room 2]
///   corridor
///   [Room 1]
///   start corridor (knight starts here)
/// </summary>
public static class DungeonGreyboxBuilder
{
    const float RoomSize = 24f;
    const float WallHeight = 6f;
    const float WallThickness = 1f;
    const float DoorWidth = 6f;
    const float CorridorLength = 10f;
    const int RoomCount = 3;

    const string ScenePath = "Assets/Scenes/Dungeon.unity";
    const string PrefabFolder = "Assets/Prefabs/Placeholders";
    const string MaterialFolder = "Assets/Materials/Greybox";

    static Material floorMat, wallMat, gateMat, knightMat, monsterMat, bossMat;

    [MenuItem("Dungeon Slayers/Build Greybox Dungeon")]
    public static void Build()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Rebuild dungeon?", ScenePath + " already exists. Replace it?", "Replace", "Cancel"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CreateMaterials();
        GameObject monsterPrefab = CreateEnemyPrefab("PlaceholderMonster", monsterMat, 1f, 30f, 5f, 1.5f);
        GameObject bossPrefab = CreateEnemyPrefab("PlaceholderBoss", bossMat, 1.8f, 150f, 15f, 2f);

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject dungeonRoot = new GameObject("Dungeon");

        // Start corridor, south of Room 1, closed at the far end.
        float firstRoomCenterZ = 0f;
        float startCorridorStart = firstRoomCenterZ - RoomSize / 2f - CorridorLength;
        BuildCorridor(dungeonRoot.transform, "Start Corridor", startCorridorStart);
        Box(dungeonRoot.transform, "Start Corridor End Wall", wallMat,
            new Vector3(0f, WallHeight / 2f, startCorridorStart - WallThickness / 2f),
            new Vector3(DoorWidth + 2f * WallThickness, WallHeight, WallThickness));

        var rooms = new RoomController[RoomCount];
        for (int i = 0; i < RoomCount; i++)
        {
            float centerZ = i * (RoomSize + CorridorLength);
            bool isLast = i == RoomCount - 1;
            rooms[i] = BuildRoom(dungeonRoot.transform, i + 1, centerZ, isLast, monsterPrefab, bossPrefab);

            if (!isLast) BuildCorridor(dungeonRoot.transform, "Corridor " + (i + 1) + "-" + (i + 2), centerZ + RoomSize / 2f);
        }

        // Knight in the start corridor.
        GameObject knight = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        knight.name = "Knight (Placeholder)";
        knight.tag = "Player";
        knight.transform.position = new Vector3(0f, 1.1f, startCorridorStart + 3f);
        Object.DestroyImmediate(knight.GetComponent<CapsuleCollider>());
        knight.AddComponent<CharacterController>();
        PlaceholderKnight knightScript = knight.AddComponent<PlaceholderKnight>();
        knight.GetComponent<Renderer>().sharedMaterial = knightMat;

        // Dungeon manager.
        DungeonManager manager = new GameObject("DungeonManager").AddComponent<DungeonManager>();
        manager.rooms = rooms;
        manager.knight = knight;
        manager.gameObject.AddComponent<DungeonDebugHUD>().knight = knightScript;

        // Third-person camera.
        Camera cam = Camera.main;
        cam.gameObject.AddComponent<PlaceholderThirdPersonCamera>().target = knight.transform;

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AddSceneToBuildSettings(ScenePath);
        Debug.Log("Greybox dungeon built and saved to " + ScenePath + ". Press Play to test.");
    }

    static RoomController BuildRoom(Transform parent, int number, float centerZ, bool isLast,
                                    GameObject monsterPrefab, GameObject bossPrefab)
    {
        GameObject roomObject = new GameObject("Room " + number);
        roomObject.transform.SetParent(parent);
        roomObject.transform.position = new Vector3(0f, 0f, centerZ);
        Transform room = roomObject.transform;

        float half = RoomSize / 2f;
        float sideWidth = (RoomSize - DoorWidth) / 2f;

        // Floor.
        Box(room, "Floor", floorMat, new Vector3(0f, -0.1f, 0f), new Vector3(RoomSize, 0.2f, RoomSize));

        // East and west walls.
        Box(room, "Wall East", wallMat, new Vector3(half + WallThickness / 2f, WallHeight / 2f, 0f),
            new Vector3(WallThickness, WallHeight, RoomSize + 2f * WallThickness));
        Box(room, "Wall West", wallMat, new Vector3(-half - WallThickness / 2f, WallHeight / 2f, 0f),
            new Vector3(WallThickness, WallHeight, RoomSize + 2f * WallThickness));

        // South wall always has a doorway (the way in).
        DoorwayWall(room, "South", -half - WallThickness / 2f, sideWidth);
        // North wall has a doorway except in the last room.
        if (isLast)
            Box(room, "Wall North", wallMat, new Vector3(0f, WallHeight / 2f, half + WallThickness / 2f),
                new Vector3(RoomSize, WallHeight, WallThickness));
        else
            DoorwayWall(room, "North", half + WallThickness / 2f, sideWidth);

        // Gates sit in the doorways.
        Gate entryGate = MakeGate(room, "Entry Gate", -half - WallThickness / 2f);
        Gate exitGate = isLast ? null : MakeGate(room, "Exit Gate", half + WallThickness / 2f);

        // Spawn points.
        Transform spawns = new GameObject("Spawn Points").transform;
        spawns.SetParent(room, false);
        Vector3[] monsterPositions =
        {
            new Vector3(-7f, 1.1f, 6f), new Vector3(7f, 1.1f, 6f), new Vector3(0f, 1.1f, 9f),
            new Vector3(-8f, 1.1f, -2f), new Vector3(8f, 1.1f, -2f)
        };
        var monsterPoints = new Transform[monsterPositions.Length];
        for (int i = 0; i < monsterPositions.Length; i++)
            monsterPoints[i] = Point(spawns, "Monster Spawn " + (i + 1), monsterPositions[i]);
        Transform bossPoint = Point(spawns, "Boss Spawn", new Vector3(0f, 1.9f, 6f));

        // Entry trigger: a box covering the room, starting 3 m past the doorway.
        GameObject triggerObject = new GameObject("Entry Trigger");
        triggerObject.transform.SetParent(room, false);
        triggerObject.transform.localPosition = new Vector3(0f, 2f, 1.5f);
        BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(RoomSize - 2f, 4f, RoomSize - 3f);

        RoomController controller = roomObject.AddComponent<RoomController>();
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

        triggerObject.AddComponent<RoomEntryTrigger>().room = controller;

        // Light so each room is readable.
        Light light = new GameObject("Room Light").AddComponent<Light>();
        light.transform.SetParent(room, false);
        light.transform.localPosition = new Vector3(0f, WallHeight - 0.5f, 0f);
        light.type = LightType.Point;
        light.range = RoomSize;
        light.intensity = 1.2f;

        return controller;
    }

    static void BuildCorridor(Transform parent, string name, float startZ)
    {
        Transform corridor = new GameObject(name).transform;
        corridor.SetParent(parent);
        corridor.position = new Vector3(0f, 0f, startZ + CorridorLength / 2f);

        Box(corridor, "Floor", floorMat, new Vector3(0f, -0.1f, 0f), new Vector3(DoorWidth, 0.2f, CorridorLength));
        Box(corridor, "Wall East", wallMat, new Vector3(DoorWidth / 2f + WallThickness / 2f, WallHeight / 2f, 0f),
            new Vector3(WallThickness, WallHeight, CorridorLength));
        Box(corridor, "Wall West", wallMat, new Vector3(-DoorWidth / 2f - WallThickness / 2f, WallHeight / 2f, 0f),
            new Vector3(WallThickness, WallHeight, CorridorLength));
    }

    static void DoorwayWall(Transform room, string side, float z, float sideWidth)
    {
        float x = DoorWidth / 2f + sideWidth / 2f;
        Box(room, "Wall " + side + " Left", wallMat, new Vector3(-x, WallHeight / 2f, z), new Vector3(sideWidth, WallHeight, WallThickness));
        Box(room, "Wall " + side + " Right", wallMat, new Vector3(x, WallHeight / 2f, z), new Vector3(sideWidth, WallHeight, WallThickness));
    }

    static Gate MakeGate(Transform room, string name, float z)
    {
        GameObject gate = Box(room, name, gateMat, new Vector3(0f, WallHeight / 2f, z), new Vector3(DoorWidth, WallHeight, WallThickness * 0.5f));
        Gate gateScript = gate.AddComponent<Gate>();
        gateScript.openDepth = WallHeight + 0.5f;
        return gateScript;
    }

    static GameObject Box(Transform parent, string name, Material mat, Vector3 localPosition, Vector3 size)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPosition;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = mat;
        return box;
    }

    static Transform Point(Transform parent, string name, Vector3 localPosition)
    {
        Transform point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.localPosition = localPosition;
        return point;
    }

    static GameObject CreateEnemyPrefab(string name, Material mat, float scale, float hp, float damage, float attackInterval)
    {
        Directory.CreateDirectory(PrefabFolder);
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = name;
        enemy.transform.localScale = Vector3.one * scale;
        enemy.GetComponent<Renderer>().sharedMaterial = mat;
        enemy.AddComponent<RoomEnemy>();
        PlaceholderEnemy script = enemy.AddComponent<PlaceholderEnemy>();
        script.maxHp = hp;
        script.damage = damage;
        script.timeBetweenAttacks = attackInterval;
        script.attackRange = 1.2f + scale * 0.6f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, PrefabFolder + "/" + name + ".prefab");
        Object.DestroyImmediate(enemy);
        return prefab;
    }

    static void CreateMaterials()
    {
        Directory.CreateDirectory(MaterialFolder);
        floorMat = MakeMaterial("Floor", new Color(0.35f, 0.33f, 0.3f));
        wallMat = MakeMaterial("Wall", new Color(0.55f, 0.52f, 0.48f));
        gateMat = MakeMaterial("Gate", new Color(0.45f, 0.25f, 0.1f));
        knightMat = MakeMaterial("Knight", new Color(0.2f, 0.45f, 0.9f));
        monsterMat = MakeMaterial("Monster", new Color(0.85f, 0.2f, 0.2f));
        bossMat = MakeMaterial("Boss", new Color(0.55f, 0.15f, 0.75f));
    }

    static Material MakeMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void AddSceneToBuildSettings(string path)
    {
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.path == path) return;

        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
