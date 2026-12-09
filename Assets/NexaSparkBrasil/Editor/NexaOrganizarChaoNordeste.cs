

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Ferramenta temporaria: altera somente a cena no Editor.
public static class NexaOrganizarChaoNordeste
{
    [MenuItem("Nexa Spark Brasil/Organizar chao Nordeste")]
    static void Organizar()
    {
        var cena = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || cena.name != "Fase_Nordeste")
        { EditorUtility.DisplayDialog("Nexa", "Abra Fase_Nordeste fora do Play Mode.", "OK"); return; }
        var modelo = Selection.activeGameObject;
        var visual = modelo ? modelo.GetComponent<SpriteRenderer>() : null;
        if (!visual || !visual.sprite || modelo.scene != cena || modelo.GetComponentInChildren<Collider2D>(true))
        { EditorUtility.DisplayDialog("Nexa", "Selecione na Hierarchy o novo bloco visual de terra, sem Collider2D.", "OK"); return; }
        if (GameObject.Find("Chao Visual Definitivo"))
        { EditorUtility.DisplayDialog("Nexa", "O grupo definitivo ja existe. Desfaca ou remova o grupo antes de repetir.", "OK"); return; }
        if (!EditorUtility.DisplayDialog("Nexa", "Criar oito blocos visuais com topo Y = -3.25 e fundo Y = -13? Nenhuma colisao sera alterada. Confira os limites depois.", "Organizar", "Cancelar")) return;
        float[,] trechos = { { 0, 5 }, { 23, 50 }, { 68, 73 }, { 91, 116 }, { 134, 139 }, { 164, 189 }, { 207, 212 }, { 244, 306 } };
        Undo.IncrementCurrentGroup();
        int grupo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Organizar chao Nordeste");
        var raiz = new GameObject("Chao Visual Definitivo");
        Undo.RegisterCreatedObjectUndo(raiz, "Criar grupo");
        var bounds = visual.sprite.bounds;
        for (int i = 0; i < trechos.GetLength(0); i++)
        {
            float largura = trechos[i, 1] - trechos[i, 0];
            var obj = new GameObject("Chao_" + (i + 1).ToString("00"));
            Undo.RegisterCreatedObjectUndo(obj, "Criar bloco");
            Undo.SetTransformParent(obj.transform, raiz.transform, "Agrupar bloco");
            var r = Undo.AddComponent<SpriteRenderer>(obj);
            r.sprite = visual.sprite;
            r.sharedMaterial = visual.sharedMaterial;
            r.sortingLayerID = visual.sortingLayerID;
            r.sortingOrder = 11;
            r.color = Color.white;
            r.drawMode = SpriteDrawMode.Simple;
            obj.transform.localScale = new Vector3(largura / bounds.size.x, 9.75f / bounds.size.y, 1);
            obj.transform.position = new Vector3((trechos[i, 0] + trechos[i, 1]) * .5f - bounds.center.x * obj.transform.localScale.x, -3.25f - bounds.max.y * obj.transform.localScale.y, 0);
        }
        // Oculta apenas os renderizadores antigos identificados; conserva objetos e fisica.
        foreach (var root in cena.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string n = r.gameObject.name;
                if (r.transform.IsChildOf(raiz.transform)) continue;
                if (r == visual || n == "Chao Aventura" || n.StartsWith("Chao_Integrado_") || n.StartsWith("Terra_Profunda_") || n.StartsWith("Bloco de Terreno Rochoso em Pixel Art") || n.StartsWith("Textura de Solo Rochoso"))
                { Undo.RecordObject(r, "Ocultar visual antigo"); r.enabled = false; EditorUtility.SetDirty(r); }
            }
        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(cena);
        Selection.activeGameObject = raiz;
        EditorUtility.DisplayDialog("Nexa", "Oito blocos criados. Confira o visual e as colisoes. Ctrl+Z desfaz; Ctrl+S salva.", "OK");
    }
}




