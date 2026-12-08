using UnityEditor;

/// <summary>
/// Import settings for the hand-built player models in Resources/Characters and the props in Resources/Props (exported
/// from Art/Characters/charkit.py and propkit.py): metres, axis conversion already baked in Blender, no rig, no animation.
/// AvatarView swaps the materials by name at runtime, so only their names matter here.
/// </summary>
public class CharacterModelImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.Contains("/Resources/Characters/") && !p.Contains("/Resources/Props/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.bakeAxisConversion = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importAnimation = false;
        mi.importBlendShapes = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.isReadable = p.EndsWith("/TeaGlass.fbx") || p.EndsWith("/Woman.fbx");    // TeaLiquid and Braids reshape their meshes
        mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.importNormals = ModelImporterNormals.Import;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }
}
