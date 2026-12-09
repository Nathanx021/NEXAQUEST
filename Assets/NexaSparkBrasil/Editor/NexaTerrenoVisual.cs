#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

public static class NexaTerrenoVisual
{
    const string Pasta = "TerrenoNorte/";
    const string Grupo = "Terreno Norte - Arte Nova";
    static Sprite S(string nome) => Resources.Load<Sprite>(Pasta + nome);

    [MenuItem("Nexa Spark Brasil/Aplicar novo terreno")]
    static void Aplicar()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Pare o Play primeiro."); return; }
        var chao = new[] { S("Chao_Centro"), S("Chao_Raizes"), S("Chao_Variacao") };
        var plataformas = new[] { S("Plataforma_Pequena"), S("Plataforma_Media"), S("Plataforma_Grande") };
        var esquerda = S("Abismo_Esquerda"); var direita = S("Abismo_Direita"); var fundo = S("Abismo_Terra");
        if (chao.Concat(plataformas).Concat(new[] { esquerda, direita, fundo }).Any(s => s == null))
        { Debug.LogError("Sprites do TerrenoNorte ausentes. Confira Resources e Sprite Mode Single."); return; }
        Physics2D.SyncTransforms();
        var solos = Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None)
            .Where(c => c.gameObject.layer == 8 && (c.name.StartsWith("Chao ") || c.name.StartsWith("Plataforma elevada")))
            .OrderBy(c => c.bounds.min.x).ToArray();
        if (solos.Length == 0) { Debug.LogError("Nenhum terreno original encontrado."); return; }
        Undo.IncrementCurrentGroup(); int grupoUndo = Undo.GetCurrentGroup();
        var antigo = GameObject.Find(Grupo); if (antigo != null) Undo.DestroyObjectImmediate(antigo);
        var raiz = new GameObject(Grupo); Undo.RegisterCreatedObjectUndo(raiz, "Novo terreno");
        var terrenos = solos.Where(c => c.name.StartsWith("Chao ")).ToArray();
        foreach (var c in solos)
        {
            var b = c.bounds; var original = c.GetComponent<SpriteRenderer>();
            int ordem = original != null ? original.sortingOrder : 10;
            int camada = original != null ? original.sortingLayerID : 0;
            bool elevado = c.name.StartsWith("Plataforma elevada");
            if (elevado)
            {
                var s = b.size.x < 2 ? plataformas[0] : b.size.x < 3 ? plataformas[1] : plataformas[2];
                Peça(raiz.transform, s, b.center.x, b.max.y, b.size.x, ordem, camada);
            }
            else
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(b.size.x / 2.4f)); float largura = b.size.x / n;
                for (int i = 0; i < n; i++)
                {
                    Sprite s = chao[0];


                    Peça(raiz.transform, s, b.min.x + (i + .5f) * largura, b.max.y, largura, ordem, camada);
                }
            }
            if (original != null) { Undo.RecordObject(original, "Ocultar arte antiga"); original.enabled = false; }
        }
        for (int i = 0; i < terrenos.Length - 1; i++)
        {
            var a = terrenos[i].bounds; var b = terrenos[i + 1].bounds; float vao = b.min.x - a.max.x;
            if (vao > .1f)
            {
                var original = terrenos[i].GetComponent<SpriteRenderer>();
                int ordem = original != null ? original.sortingOrder : 10;
                int camada = original != null ? original.sortingLayerID : 0;
                // Terra sem grama: recorte da textura original, sem colisor.
                float topo = Mathf.Min(a.max.y, b.max.y);
                var terra = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/NexaSparkBrasil/Resources/TerrenoNorte/Abismo_Terra.png");
                if (terra != null)
                {
                    var r = Peça(raiz.transform, terra, (a.max.x + b.min.x) * .5f, topo - .18f, vao, ordem - 1, camada);
                    r.color = new Color(.48f, .37f, .30f, 1f);
                    float sy = 7f / terra.bounds.size.y;
                    r.transform.localScale = new Vector3(r.transform.localScale.x, sy, 1);
                    r.transform.position = new Vector3(r.transform.position.x, topo - .18f - terra.bounds.max.y * sy, 0);
                }

            }
        }
        Undo.CollapseUndoOperations(grupoUndo);
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = raiz;
        Debug.Log("Terreno visual aplicado. Colisores preservados: " + solos.Length);
    }
    static SpriteRenderer Peça(Transform pai, Sprite sprite, float x, float topo, float largura, int ordem, int camada)
    {
        var o = new GameObject(sprite.name); o.transform.SetParent(pai, false);
        var r = o.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingLayerID = camada; r.sortingOrder = ordem;
        float escala = largura / sprite.bounds.size.x;
        o.transform.localScale = new Vector3(escala, escala, 1);
        // Linha continua de grama medida nos PNGs, nao a margem transparente.
        float linha = sprite.name == "Chao_Centro" ? 11f : sprite.name == "Plataforma_Media" ? 10f : sprite.name == "Plataforma_Pequena" ? 7f : sprite.name == "Plataforma_Grande" ? 13f : 0f;
        float superficie = (sprite.rect.height - sprite.pivot.y - linha) / sprite.pixelsPerUnit;
        o.transform.position = new Vector3(x - sprite.bounds.center.x * escala, topo - superficie * escala, 0);
        return r;
    }
}
#endif