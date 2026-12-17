using UnityEditor;

/// <summary>
/// Import settings for everything in Assets/Characters, applied automatically by Unity:
///  - models and animations use the Humanoid rig, so the Mixamo great-sword animations
///    can play on any humanoid character (here: Rengoku)
///  - idle / walk / run loop; the attack plays once
///  - animations stay in place (the knight script moves the character, not the animation)
/// </summary>
public class CharacterImport : AssetPostprocessor
{
    const string Folder = "Assets/Characters/";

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
            // "Bake into pose": the body animates but the character does not drift or turn.
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalPositionXZ = true;
        }
        importer.clipAnimations = clips;
    }
}
