using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Reflection;
using System.Collections.Generic;

public class NexaEfeitosGlobais : MonoBehaviour
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    MonoBehaviour jogo;
    Rigidbody2D corpo;
    AudioListener listener;
    float proximaBusca, proximoPasso, golpe, pulso, yAnterior;
    int energia, moedas;
    bool inicializado, noChao, quizAnterior;
    readonly HashSet<Button> botoes = new HashSet<Button>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Criar()
    {
        var obj = new GameObject("NexaEfeitosGlobais");
        DontDestroyOnLoad(obj);
        obj.AddComponent<NexaEfeitosGlobais>();
    }
    void OnEnable() { SceneManager.sceneLoaded += Mudou; }
    void OnDisable() { SceneManager.sceneLoaded -= Mudou; }
    void Mudou(Scene cena, LoadSceneMode modo)
    {
        jogo = null; corpo = null; inicializado = false;
        botoes.Clear(); proximaBusca = 0; proximoPasso = 0;
    }
    object Ler(string nome)
    {
        if (!jogo) return null;
        var tipo = jogo.GetType();
        var p = tipo.GetProperty(nome, Flags);
        if (p != null) return p.GetValue(jogo);
        var f = tipo.GetField(nome, Flags);
        return f != null ? f.GetValue(jogo) : null;
    }
    float Numero(string nome) { object v = Ler(nome); return v is float f ? f : v is int i ? i : 0f; }
    bool Estado(string nome) { return Ler(nome) is bool b && b; }
    static void Som(string nome) { NexaAudioManager.TocarEfeito("Nexa_" + nome); }
    static void Clique() { NexaAudioManager.TocarEfeito("Efeito_Selecao"); }
    void Buscar()
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            if (botoes.Add(b)) b.onClick.AddListener(Clique);
        botoes.RemoveWhere(b => !b);
        if (!jogo)
        {
            foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (m.GetType().GetProperty("PunchRemaining", Flags) == null && m.GetType().Name != "NexaSparkBaseMovimento") continue;
                jogo = m;
                corpo = Ler("player") as Rigidbody2D;
                if (!corpo) corpo = m.GetComponent<Rigidbody2D>();
                if (corpo) break;
                jogo = null;
            }
        }
        var ouvintes = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        bool outro = false;
        foreach (var a in ouvintes) if (a != listener && a.isActiveAndEnabled) outro = true;
        if (!outro && !listener) listener = gameObject.AddComponent<AudioListener>();
        if (listener) listener.enabled = !outro;
    }
    void LateUpdate()
    {
        if (Time.unscaledTime >= proximaBusca) { proximaBusca = Time.unscaledTime + .25f; Buscar(); }
        if (!jogo || !corpo) return;
        float g = Numero("PunchRemaining"), p = Numero("CastRemaining");
        int e = (int)Numero("energy"), m = (int)Numero("money");
        bool q = Estado("quiz");
        Vector2 v = corpo.linearVelocity;
        bool chao = Ler("Grounded") is bool b ? b : Ler("grounded") is bool c ? c : Mathf.Abs(v.y) < .08f;
        if (inicializado)
        {
            if (g > .01f && g > golpe + .015f) Som("Golpe");
            if (p > .01f && p > pulso + .015f) Som("Pulso");
            if (e < energia) Som(q || quizAnterior ? "Erro" : "Dano");
            if (e > energia && quizAnterior) Som("Acerto");
            if (m > moedas) Som("Moeda");
            if (!Estado("AnimationPaused") && Time.timeScale > 0f)
            {
                if (noChao && v.y > 1f) Som("Pulo");
                if (!noChao && chao && yAnterior < -1f) Som("Pouso");
                if (chao && Mathf.Abs(v.x) > .3f && Time.time >= proximoPasso)
                { Som("Passo"); proximoPasso = Time.time + .25f; }
            }
        }
        inicializado = true; golpe = g; pulso = p; energia = e; moedas = m;
        noChao = chao; yAnterior = v.y; quizAnterior = q;
    }
}
