#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class NexaGlitchImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("NexaSparkBrasil/Resources/GlitchAnim/")) return;
        TextureImporter imp=(TextureImporter)assetImporter;
        imp.textureType=TextureImporterType.Sprite;
        imp.spriteImportMode=SpriteImportMode.Single;
        imp.spritePixelsPerUnit=64;
        imp.filterMode=FilterMode.Point;
        imp.mipmapEnabled=false;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency=true;
    }
    [MenuItem("Nexa Spark Brasil/2 - ATIVAR NOVOS SPRITES DOS GLITCHES")]
    static void ImportSprites()
    {
        string path="Assets/NexaSparkBrasil/Resources/GlitchAnim/";
        foreach(string file in new[]{"Idle","Perseguir","Aviso","Atacar","Dano","Purificar"})
            AssetDatabase.ImportAsset(path+"Glitch_"+file+".png",ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Nexa Spark Brasil", "Sprites atualizados! Agora aperte PLAY na cena Fase_Norte_Automatica. Nao precisa reconstruir a fase.", "OK");
    }
}
#endif
