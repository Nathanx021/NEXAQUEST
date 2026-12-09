#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public static class SparkImportador
{
    [MenuItem("Nexa Spark Brasil/4 - CONFIGURAR SPRITES DO SPARK")]
    public static void Configurar()
    {
        string folder = "Assets/NexaSparkBrasil/Resources/SparkAnim";
        foreach (string file in Directory.GetFiles(folder, "*.png"))
        {
            var importer = AssetImporter.GetAtPath(file.Replace('\\','/')) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 128;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        var game = Object.FindFirstObjectByType<NexaNorteGame>();
        if (game != null && game.player != null)
        {
            var sr = game.player.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Undo.RecordObject(sr, "Aplicar visual Spark");
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/Spark_Idle_00.png");
                EditorUtility.SetDirty(sr);
            }
            if (game.player.GetComponent<SparkAnimadorVisual>() == null)
                Undo.AddComponent<SparkAnimadorVisual>(game.player.gameObject);
            EditorUtility.DisplayDialog("Spark configurado", "Sprites importados e animador aplicado ao Spark da cena. Salve a cena com Ctrl+S e teste no Play.", "OK");
        }
        else EditorUtility.DisplayDialog("Sprites importados", "Os sprites foram importados. Abra a cena Fase_Norte_Automatica e execute o menu novamente para ligar o Spark.", "OK");
        AssetDatabase.SaveAssets();
    }
}
#endif
