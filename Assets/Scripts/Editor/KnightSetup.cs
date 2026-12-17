using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Turns the knight from a capsule into the Rengoku model with the great-sword animations:
///  1. puts the model inside the knight object (the capsule's collider stays)
///  2. builds an Animator Controller with three states: Idle, Run, Attack
///  3. puts a sword in the model's right hand
/// If the model file is missing, the knight stays a capsule.
/// </summary>
public static class KnightSetup
{
    const string ModelPath = "Assets/Characters/Rengoku/Rengoku.fbx";
    const string AnimationFolder = "Assets/Characters/Animations/";
    const string ControllerPath = AnimationFolder + "Knight.controller";
    const string TextureFolder = "Assets/Characters/Rengoku/Textures/";
    const string MaterialFolder = "Assets/Characters/Rengoku/Materials/";
    const string RightHandBone = "R_Hand_1";

    /// <returns>true if the model was added.</returns>
    public static bool AddModel(GameObject knight)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.Log("No knight model at " + ModelPath + "; keeping the capsule.");
            return false;
        }

        // Hide the capsule shape (keep its CharacterController).
        Object.DestroyImmediate(knight.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(knight.GetComponent<MeshFilter>());

        // The knight's pivot is the middle of its 2 m CharacterController, so the feet are 1 m below.
        GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(model, knight.transform);
        body.name = "Model";
        body.transform.localPosition = new Vector3(0f, -1.08f, 0f);
        body.transform.localRotation = Quaternion.identity;

        ApplyTextures(body);

        Animator animator = body.GetComponent<Animator>();
        animator.runtimeAnimatorController = BuildController();
        animator.applyRootMotion = false;

        Transform hand = FindChild(body.transform, RightHandBone);
        if (hand != null) AddSword(hand, body.transform);
        else Debug.LogWarning("Right hand bone " + RightHandBone + " not found; no sword added.");
        return true;
    }

    /// <summary>
    /// Idle  --(Speed &gt; 0.1)--&gt; Run  --(Speed &lt; 0.1)--&gt; Idle
    /// Any state --(Attack trigger)--&gt; Attack --(when finished)--&gt; Idle
    /// The Attack state plays at the speed in the "AttackSpeed" parameter.
    /// </summary>
    static AnimatorController BuildController()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });

        AnimatorStateMachine states = controller.layers[0].stateMachine;
        AnimatorState idle = states.AddState("Idle");
        idle.motion = LoadClip("GreatSword_Idle");
        AnimatorState run = states.AddState("Run");
        run.motion = LoadClip("GreatSword_Run");
        AnimatorState attack = states.AddState("Attack");
        attack.motion = LoadClip("GreatSword_Attack");
        // The knight script sets how fast the slash plays (its attackSpeed).
        attack.speedParameter = "AttackSpeed";
        attack.speedParameterActive = true;
        states.defaultState = idle;

        AnimatorStateTransition toRun = idle.AddTransition(run);
        toRun.hasExitTime = false;
        toRun.duration = 0.15f;
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition toIdle = run.AddTransition(idle);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        AnimatorStateTransition toAttack = states.AddAnyStateTransition(attack);
        toAttack.hasExitTime = false;
        toAttack.duration = 0.1f;
        toAttack.canTransitionToSelf = false;
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition attackDone = attack.AddTransition(idle);
        attackDone.hasExitTime = true;
        attackDone.exitTime = 0.85f;
        attackDone.duration = 0.15f;

        return controller;
    }

    /// <summary>
    /// The model's original materials used the game's own toon shader, which Unity does not have,
    /// so each body part gets a plain material with its texture from the Textures folder.
    /// </summary>
    static void ApplyTextures(GameObject body)
    {
        Directory.CreateDirectory(MaterialFolder);
        foreach (SkinnedMeshRenderer part in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            string original = part.sharedMaterial.name;

            // These two meshes only add toon shading in the original game; without that shader they look wrong.
            if (original.StartsWith("APK_ToneControl"))
            {
                part.gameObject.SetActive(false);
                continue;
            }
            part.sharedMaterial = PartMaterial(original);
        }
    }

    /// <summary>"MI_P0012_V00_C00_0_HairA" becomes Materials/HairA.mat using the texture "..._HairA_..png".</summary>
    static Material PartMaterial(string originalName)
    {
        string part = originalName.Substring(originalName.LastIndexOf('_') + 1);
        string textureKey = part.StartsWith("Eye") ? "Eye" : part; // both eyes share one texture

        string path = MaterialFolder + part + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }

        string texturePath = Directory.GetFiles(TextureFolder, "*_" + textureKey + "_*.png").FirstOrDefault();
        mat.mainTexture = texturePath == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath.Replace('\\', '/'));
        mat.color = Color.white;
        mat.SetFloat("_Glossiness", 0.1f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static AnimationClip LoadClip(string fileName)
    {
        return AssetDatabase.LoadAllAssetsAtPath(AnimationFolder + fileName + ".fbx")
            .OfType<AnimationClip>()
            .First(clip => !clip.name.StartsWith("__preview__"));
    }

    /// <summary>
    /// A simple katana built from boxes and a cylinder, made in the model's T-pose and then
    /// attached to the hand so it follows every animation. In the T-pose the arm points to the
    /// side and the palm faces down, so a gripped sword points forward (+Z).
    /// </summary>
    static void AddSword(Transform hand, Transform body)
    {
        Transform sword = new GameObject("Sword").transform;
        sword.SetParent(body, false);
        // The grip is a little past the wrist, inside the closed fist.
        Vector3 wrist = body.InverseTransformPoint(hand.position);
        Vector3 grip = wrist + new Vector3(Mathf.Sign(wrist.x) * 0.08f, -0.03f, 0f); // further out along the arm
        sword.localPosition = grip;
        sword.localRotation = Quaternion.identity;

        DungeonShapes.Box(sword, "Handle", DungeonMaterials.RedCloth, new Vector3(0f, 0f, -0.02f), new Vector3(0.035f, 0.035f, 0.26f), false);
        DungeonShapes.Cylinder(sword, "Guard", DungeonMaterials.Gold, new Vector3(0f, 0f, 0.12f), 0.11f, 0.015f, false)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        DungeonShapes.Box(sword, "Blade", DungeonMaterials.Steel, new Vector3(0f, 0f, 0.62f), new Vector3(0.012f, 0.035f, 0.98f), false);

        // Keep the sword where it is, but make it a child of the hand from now on.
        sword.SetParent(hand, true);
    }

    static Transform FindChild(Transform parent, string name)
    {
        return parent.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == name);
    }
}
