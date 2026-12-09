




using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;

public class NexaChaoSudesteEditor : EditorWindow
{
    Sprite chao;
    const string Visual = "Chao_Sudeste_Padronizado";
    [MenuItem("Nexa Spark Brasil/Sudeste/Corrigir somente chao")]
    static void Abrir() { GetWindow<NexaChaoSudesteEditor>("Chao Sudeste"); }
    void OnGUI()
    {
        chao = (Sprite)EditorGUILayout.ObjectField("Chao industrial", chao, typeof(Sprite), false);
        using (new EditorGUI.DisabledScope(!chao || EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Corrigir chao")) Aplicar();
    }
    void Aplicar()
    {
        var cena = SceneManager.GetActiveScene();
        if (!cena.isLoaded || !cena.name.Trim().Equals("Fase_Sudeste", System.StringComparison.OrdinalIgnoreCase))
        { Debug.LogError("Abra a cena Fase_Sudeste."); return; }
        var pisos = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true))
            .Where(r => r.gameObject.activeInHierarchy && r.sprite && r.name.StartsWith("Chao Sul ", System.StringComparison.OrdinalIgnoreCase) && (r.enabled || r.transform.Find(Visual) != null)).ToArray();
        if (pisos.Length == 0) { Debug.LogError("Nenhum Chao Sul encontrado."); return; }
        string path = AssetDatabase.GetAssetPath(chao);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                string nome = chao.name;
                importer.SaveAndReimport();
                chao = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == nome);
            }
        }
        if (!chao || chao.bounds.size.y <= 0) return;
        Undo.IncrementCurrentGroup();
        int grupo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Padronizar chao Sudeste");
        int total = 0;
        foreach (var r in pisos)
        {
            Bounds b = r.localBounds;
            float wx = r.transform.TransformVector(Vector3.right).magnitude;
            float wy = r.transform.TransformVector(Vector3.up).magnitude;
            if (wx <= 0 || wy <= 0 || b.size.x <= 0 || b.size.y <= 0) continue;
            float k = b.size.y * wy / chao.bounds.size.y;
            float sx = k / wx, sy = k / wy;
            var existente = r.transform.Find(Visual);
            if (existente) Undo.DestroyObjectImmediate(existente.gameObject);
            var go = new GameObject(Visual);
            Undo.RegisterCreatedObjectUndo(go, "Criar visual");
            Undo.SetTransformParent(go.transform, r.transform, "Vincular visual");
            go.layer = r.gameObject.layer;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sx, sy, 1);
            var novo = Undo.AddComponent<SpriteRenderer>(go);
            novo.sprite = chao;
            novo.sharedMaterial = r.sharedMaterial;
            novo.sortingLayerID = r.sortingLayerID;
            novo.sortingOrder = r.sortingOrder;
            novo.color = Color.white;
            novo.drawMode = SpriteDrawMode.Tiled;
            novo.tileMode = SpriteTileMode.Continuous;
            novo.size = new Vector2(b.size.x / sx, chao.bounds.size.y);
            Bounds n = novo.localBounds;
            go.transform.localPosition = new Vector3(b.center.x - n.center.x * sx, b.max.y - n.max.y * sy, b.center.z - n.center.z);
            Undo.RecordObject(r, "Ocultar visual antigo");
            r.enabled = false;
            total++;
        }
        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(cena);
        Debug.Log("Sudeste: " + total + " pisos padronizados. Confira e salve.");
    }
}




