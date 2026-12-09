#if UNITY_EDITOR
using UnityEditor;
public class SparkAnimImportFix : AssetPostprocessor {
 void OnPreprocessTexture() {
 if (!assetPath.StartsWith("Assets/NexaSparkBrasil/Resources/SparkAnim/Spark_") && assetPath != "Assets/NexaSparkBrasil/Resources/SparkAnim/Pulso.png" && !assetPath.StartsWith("Assets/NexaSparkBrasil/Resources/GlitchClasses/")) return;
 var t=(TextureImporter)assetImporter; t.textureType=TextureImporterType.Sprite; t.spriteImportMode=SpriteImportMode.Single; t.spritePixelsPerUnit=128;  t.filterMode=UnityEngine.FilterMode.Point; t.textureCompression=TextureImporterCompression.Uncompressed; t.mipmapEnabled=false; t.alphaIsTransparency=true;
 }
}
#endif
