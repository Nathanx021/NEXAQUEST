
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class NexaArenaBugXEditor
{
    [MenuItem("Nexa/Montar Arena Final BugX")]
    public static void Montar()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name.ToLowerInvariant() != "fase_bugx") { Debug.LogError("Abra fase_bugX fora do Play."); return; }
        var jogo = Object.FindFirstObjectByType<NexaBugXGame>();
        var piso = GameObject.Find("Chao_BugX");
        if (!jogo || !piso || !jogo.spark || !jogo.bugX) { Debug.LogError("Referencias da arena ausentes."); return; }
        var col = piso.GetComponentInChildren<BoxCollider2D>();
        var arte = piso.GetComponentInChildren<SpriteRenderer>();
        if (!col || !arte || !arte.sprite) { Debug.LogError("Chao_BugX precisa de sprite e collider."); return; }
        Undo.IncrementCurrentGroup(); int grupo = Undo.GetCurrentGroup();
        Undo.RecordObject(jogo, "Ajustar arena");
        jogo.velocidade = 7; jogo.pulo = 14; jogo.alturaSpark = 2.2f; jogo.alturaRelativa = 1.5f; jogo.chaoBugX = col;
        var antigo = GameObject.Find("Plataformas_Arena_BugX");
        if (antigo) Undo.DestroyObjectImmediate(antigo);
        var raiz = new GameObject("Plataformas_Arena_BugX"); Undo.RegisterCreatedObjectUndo(raiz, "Criar plataformas");
        float centro = col.bounds.center.x, topo = col.bounds.max.y;
        float passo = Mathf.Min(4.6f, col.bounds.size.x * .25f);
        for (int i = 0; i < 3; i++)
        {
            var obj = new GameObject("Plataforma_0" + (i + 1)); Undo.RegisterCreatedObjectUndo(obj, "Criar plataforma");
            obj.transform.SetParent(raiz.transform);
            float altura = i == 1 ? 4.3f : 2.15f;
            obj.transform.position = new Vector3(centro + (i - 1) * passo, topo + altura - .23f, arte.transform.position.z);
            var sr = obj.AddComponent<SpriteRenderer>(); sr.sprite = arte.sprite; sr.sortingLayerID = arte.sortingLayerID; sr.sortingOrder = arte.sortingOrder + 1;
            var b = sr.sprite.bounds; obj.transform.localScale = new Vector3(3.6f / b.size.x, .46f / b.size.y, 1);
            var caixa = obj.AddComponent<BoxCollider2D>(); caixa.size = new Vector2(b.size.x, b.size.y); caixa.offset = b.center;
            var efetor = obj.AddComponent<PlatformEffector2D>(); efetor.useOneWay = true; caixa.usedByEffector = true;
        }
        EditorUtility.SetDirty(jogo); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); Undo.CollapseUndoOperations(grupo);
        Debug.Log("Arena BugX montada. Salve a cena e teste.");
    }
}
#endif




