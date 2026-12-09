using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NexaEditorParkour
{
    [MenuItem("Nexa Spark Brasil/Variar parkour/Nordeste")]
    static void Nordeste() => Aplicar("Nordeste", new float[] {0f,.25f,.5f,.15f,0f,-.15f});
    [MenuItem("Nexa Spark Brasil/Variar parkour/Centro-Oeste")]
    static void CentroOeste() => Aplicar("Centro_Oeste", new float[] {0f,.35f,.1f,.4f,.15f,0f});
    [MenuItem("Nexa Spark Brasil/Variar parkour/Sul")]
    static void Sul() => Aplicar("Sul", new float[] {0f,-.2f,.15f,.45f,.2f,0f});
    [MenuItem("Nexa Spark Brasil/Variar parkour/Sudeste")]
    static void Sudeste() => Aplicar("Sudeste", new float[] {0f,.3f,.55f,.3f,-.1f,0f});

    static void Aplicar(string regiao, float[] padrao)
    {
        Scene cena = SceneManager.GetActiveScene();
        string nome = cena.name.Replace('-', '_');
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !(nome.Equals("Fase_" + regiao, StringComparison.OrdinalIgnoreCase) ||
              nome.Equals("Fase_" + regiao + "_Automatica", StringComparison.OrdinalIgnoreCase)))
        {
            EditorUtility.DisplayDialog("Nexa Parkour", "Abra a cena da regiao correta fora do Play Mode.", "OK");
            return;
        }
        var plataformas = cena.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(false))
            .Where(t => t.name.StartsWith("Plataforma elevada Aventura", StringComparison.OrdinalIgnoreCase)
                && t.GetComponent<BoxCollider2D>() != null && t.GetComponent<PlatformEffector2D>() != null)
            .OrderBy(t => t.position.x).ToArray();
        if (plataformas.Length == 0)
        {
            EditorUtility.DisplayDialog("Nexa Parkour", "Nenhuma plataforma compativel encontrada. Nenhuma alteracao feita.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Nexa Parkour", $"Ajustar a altura de {plataformas.Length} plataformas existentes? Execute apenas uma vez por cena. Teste os saltos antes de salvar.", "Aplicar", "Cancelar")) return;
        Undo.IncrementCurrentGroup();
        int grupo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Variar parkour " + regiao);
        Undo.RecordObjects(plataformas, "Variar parkour " + regiao);
        for (int i = 0; i < plataformas.Length; i++)
        {
            Vector3 p = plataformas[i].position;
            p.y += padrao[i % padrao.Length];
            plataformas[i].position = p;
            PrefabUtility.RecordPrefabInstancePropertyModifications(plataformas[i]);
        }
        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(cena);
        SceneView.RepaintAll();
        Debug.Log($"Nexa Parkour: {plataformas.Length} plataformas ajustadas em {cena.name}. Teste antes de salvar. Ctrl+Z desfaz o lote.");
    }
}
