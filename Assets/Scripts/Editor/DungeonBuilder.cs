using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: Dungeon Slayers > Build Dungeon
/// Builds Assets/Scenes/Dungeon.unity: the first dungeon (random layout, see DungeonGenerator),
/// the DungeonManager, the knight, the camera, the dark lighting and the placeholder enemies.
/// Run it again any time to rebuild the scene with a new random layout.
///
/// While playing, the DungeonGenerator builds a new, harder dungeon each time the final boss dies.
/// </summary>
public static class DungeonBuilder
{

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
        GameObject monsterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Dungeon1_SkeletonGuardian.prefab");
        if (monsterPrefab == null) monsterPrefab = CreateEnemyPrefab("PlaceholderMonster", DungeonMaterials.Monster, 1f, 30f, 5f, 1.5f);
        GameObject monsterPrefab2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Dungeon2_SkeletonRaider.prefab");
        GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Boss.prefab");
        if (bossPrefab == null) bossPrefab = CreateEnemyPrefab("PlaceholderBoss", DungeonMaterials.Boss, 1.8f, 150f, 15f, 2f);

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        SetUpDarkAtmosphere();

        // The first dungeon. A new random layout every time the menu is used.
        DungeonGenerator.Result dungeon = DungeonGenerator.Build(1, System.Environment.TickCount, monsterPrefab, bossPrefab, monsterPrefab2);
        Vector3 spawn = DungeonGenerator.KnightSpawn;

        // Knight in the starter room, between the back wall and the middle.
        // Prefer our full RengokuPlayer prefab (sword, animations, 4 skills, dodge, stats);
        // fall back to PlaceholderKnight if the prefab is not present.
        GameObject rengokuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/RengokuPlayer.prefab");
        GameObject knight;
        DungeonManager manager = new GameObject("DungeonManager").AddComponent<DungeonManager>();
        manager.rooms = dungeon.rooms;

        // Builds the next dungeon when the final boss dies.
        DungeonGenerator generator = manager.gameObject.AddComponent<DungeonGenerator>();
        generator.monsterPrefab = monsterPrefab;
        generator.monsterPrefab2 = monsterPrefab2;
        generator.bossPrefab = bossPrefab;
        generator.currentDungeon = dungeon.root;

        Camera cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        if (rengokuPrefab != null)
        {
            knight = PrefabUtility.InstantiatePrefab(rengokuPrefab) as GameObject;
            knight.name = "RengokuPlayer";
            knight.tag = "Player";
            knight.transform.position = spawn + new Vector3(0f, 0.05f, 0f);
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
            knight.transform.position = spawn + new Vector3(0f, 1.1f, 0f);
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
