using UnityEditor;

/// <summary>
/// Import settings for everything in Assets/Characters, applied automatically by Unity:
///  - models and animations use the Humanoid rig, so the Mixamo great-sword animations
///    can play on any humanoid character (here: Rengoku)
///  - idle / walk / run loop; the attack plays once
///  - animations stay in place: the knight script moves the character, not the animation.
///    The forward movement inside the clips becomes "root motion", which the Animator ignores
///    (applyRootMotion = false). Baking it into the pose instead made the body walk ahead
///    and snap back every loop.
/// </summary>
public class CharacterImport : AssetPostprocessor
{
    const string Folder = "Assets/Characters/";

    // Raise this number whenever the settings below change, so Unity re-imports the files.
    public override uint GetVersion() { return 2; }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Folder)) return;

        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

        bool isAnimation = assetPath.Contains("/Animations/");
        importer.importAnimation = isAnimation;
        if (isAnimation) importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Folder + "Animations/")) return;

        var importer = (ModelImporter)assetImporter;
        bool loops = !assetPath.Contains("Attack");

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.loopTime = loops;
            // Turning and height are baked into the pose; forward movement is not (see above).
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = false; // forward movement stays as root motion (ignored)
        }
        importer.clipAnimations = clips;
    }
}
