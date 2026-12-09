#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public class NexaUnificadoImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.Contains("NexaSparkBrasil/Resources/GlitchClasses/") &&
           !assetPath.Contains("NexaSparkBrasil/Resources/GuardiaoForms/"))return;
        TextureImporter i=(TextureImporter)assetImporter;
        i.textureType=TextureImporterType.Sprite;
        i.spriteImportMode=SpriteImportMode.Single;
        i.spritePixelsPerUnit=64;
        i.filterMode=FilterMode.Point;
        i.mipmapEnabled=false;
        i.textureCompression=TextureImporterCompression.Uncompressed;
        i.alphaIsTransparency=true;
    }
    [MenuItem("Nexa Spark Brasil/3 - REIMPORTAR SPRITES UNIFICADOS")]
    static void Reimport()
    {
        string[] guids=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/NexaSparkBrasil/Resources/GlitchClasses","Assets/NexaSparkBrasil/Resources/GuardiaoForms"});
        foreach(string guid in guids)AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Nexa Spark Brasil","Sprites reimportados. Abra a fase e aperte Play.","OK");
    }
}
#endif
