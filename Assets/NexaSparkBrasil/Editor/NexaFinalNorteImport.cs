using UnityEditor;
using UnityEngine;
public class NexaFinalNorteImport : AssetPostprocessor {
    void OnPreprocessTexture() {
        if (!assetPath.StartsWith("Assets/NexaSparkBrasil/Resources/FinalNorte/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 128;
        t.filterMode = FilterMode.Point;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.alphaIsTransparency = true;
        t.mipmapEnabled = false;
    }
}