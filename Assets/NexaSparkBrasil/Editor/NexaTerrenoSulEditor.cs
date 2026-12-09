







using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class NexaTerrenoSulEditor
{
    [MenuItem("Nexa Spark Brasil/Uniformizar terreno Sul")]
    static void Corrigir()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.name != "Fase_Sul") { Debug.LogError("Abra Fase_Sul fora do Play."); return; }
        var mapa = GameObject.Find("Norte - Aventura expandida");
        var solo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/NexaSparkBrasil/Art/Sul/Chao/Chao_Sul.png");
        var plat = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/NexaSparkBrasil/Art/Sul/Plataformas/Plataforma_Sul.png");
        if (!mapa || !solo || !plat) { Debug.LogError("Sul: mapa ou sprites ausentes."); return; }
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(solo)) as TextureImporter;
        if (importer != null)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                solo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/NexaSparkBrasil/Art/Sul/Chao/Chao_Sul.png");
            }
        }
        Physics2D.SyncTransforms();
        var pisos = mapa.GetComponentsInChildren<BoxCollider2D>().Where(c => c.name == "Chao Aventura" && !c.isTrigger).ToArray();
        var plataformas = mapa.GetComponentsInChildren<BoxCollider2D>().Where(c => c.name.StartsWith("Plataforma elevada") && c.enabled && !c.isTrigger).ToArray();
        if (pisos.Length == 0 || plataformas.Length == 0) { Debug.LogError("Sul: colisores originais ausentes."); return; }
        Undo.IncrementCurrentGroup(); int g = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Uniformizar terreno Sul");
        var antiga = mapa.transform.Find("Arte Sul - gerada"); if (antiga) Undo.DestroyObjectImmediate(antiga.gameObject);
        foreach (var c in plataformas) { var v = c.transform.Find("Visual Plataforma Sul"); if (v) Undo.DestroyObjectImmediate(v.gameObject); }
        var raiz = new GameObject("Arte Sul - gerada"); Undo.RegisterCreatedObjectUndo(raiz, "Arte Sul"); Undo.SetTransformParent(raiz.transform, mapa.transform, "Organizar");
        var modelo = pisos[0].GetComponent<SpriteRenderer>();
        // Mesmos limites e altura do piso continuo criado por NexaSulGame.Start.
        float[,] trechos = { { 0, 5 }, { 23, 50 }, { 68, 73 }, { 91, 116 }, { 134, 139 }, { 164, 189 }, { 207, 212 }, { 244, 306 } };
        for (int i = 0; i < trechos.GetLength(0); i++) Criar(raiz.transform, solo, modelo, trechos[i, 0], trechos[i, 1], -3.25f, 5.5f, .11f, "Chao Sul " + i, 10);
        foreach (var r in mapa.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.transform.IsChildOf(raiz.transform)) continue;
            if (r.name == "Chao Aventura" || r.name.StartsWith("Extensao visual de pedra ")) { Undo.RecordObject(r, "Ocultar antigo"); r.enabled = false; }
        }
        foreach (var c in plataformas)
        {
            var r = c.GetComponent<SpriteRenderer>(); var b = c.bounds;
            Criar(c.transform, plat, r, b.min.x, b.max.x, b.max.y, .65f, .08f, "Visual Plataforma Sul", 12);
            if (r) { Undo.RecordObject(r, "Ocultar antiga"); r.enabled = false; }
        }
        Undo.CollapseUndoOperations(g); EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Sul corrigido: 8 trechos alinhados ao piso de gameplay e " + plataformas.Length + " plataformas. Salve e teste.");
    }
    static void Criar(Transform pai, Sprite sprite, SpriteRenderer modelo, float a, float b, float topo, float altura, float margem, string nome, int ordem)
    {
        var o = new GameObject(nome); Undo.RegisterCreatedObjectUndo(o, "Visual Sul");
        var r = o.AddComponent<SpriteRenderer>(); r.sprite = sprite;
        if (modelo) { r.sharedMaterial = modelo.sharedMaterial; r.sortingLayerID = modelo.sortingLayerID; }
        r.sortingOrder = ordem; r.color = Color.white;
        var s = sprite.bounds; float sy = altura / s.size.y;
        bool piso = nome.StartsWith("Chao Sul");
        float sx = piso ? sy : (b - a) / s.size.x;
        if (piso) { r.drawMode = SpriteDrawMode.Tiled; r.tileMode = SpriteTileMode.Continuous; r.size = new Vector2((b - a) / sx, s.size.y); }
        o.transform.localScale = new Vector3(sx, sy, 1);
        o.transform.position = new Vector3((a + b) * .5f - (piso ? (0.5f - sprite.pivot.x / sprite.rect.width) * r.size.x : s.center.x) * sx, topo - (s.max.y - s.size.y * margem) * sy, pai.position.z);
        Undo.SetTransformParent(o.transform, pai, "Organizar visual");
    }
}




