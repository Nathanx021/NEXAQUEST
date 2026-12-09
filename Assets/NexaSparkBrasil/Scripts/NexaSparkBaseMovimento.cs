
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class NexaSparkBaseMovimento : MonoBehaviour
{
    public float velocidade = 4.5f;
    public float limiteEsquerdo = -9.5f;
    public float limiteDireito = 9.5f;
    public float quadrosPorSegundo = 10f;
    private Rigidbody2D corpo;
    private SpriteRenderer visual;
    private Sprite[] repouso, corrida;
    private float direcao, tempo;
    private bool andandoAntes;
    private int quadro;

    void Awake()
    {
        corpo = GetComponent<Rigidbody2D>();
        visual = GetComponent<SpriteRenderer>();
        Sprite[] sprites = Resources.LoadAll<Sprite>("SparkAnim");
        repouso = Filtrar(sprites, "Spark_Idle");
        corrida = Filtrar(sprites, "Spark_Run");
    }

    Sprite[] Filtrar(Sprite[] sprites, string prefixo)
    {
        var lista = new System.Collections.Generic.List<Sprite>();
        foreach (Sprite s in sprites)
            if (s.name.StartsWith(prefixo, System.StringComparison.OrdinalIgnoreCase)) lista.Add(s);
        lista.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return lista.ToArray();
    }

    void Update()
    {
        bool esquerda = false, direita = false;
#if ENABLE_INPUT_SYSTEM
        var teclado = Keyboard.current;
        if (teclado != null)
        {
            esquerda = teclado.aKey.isPressed || teclado.leftArrowKey.isPressed;
            direita = teclado.dKey.isPressed || teclado.rightArrowKey.isPressed;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        esquerda = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        direita = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
#endif
        direcao = (direita ? 1f : 0f) - (esquerda ? 1f : 0f);
        bool andando = Mathf.Abs(direcao) > 0.01f;
        if (andando) visual.flipX = direcao < 0;
        if (andando != andandoAntes) { quadro = 0; tempo = 0; andandoAntes = andando; }
        Sprite[] frames = andando ? corrida : repouso;
        if (frames.Length == 0) return;
        tempo += Time.deltaTime;
        float intervalo = 1f / Mathf.Max(1f, quadrosPorSegundo);
        while (tempo >= intervalo) { tempo -= intervalo; quadro = (quadro + 1) % frames.Length; }
        visual.sprite = frames[quadro % frames.Length];
    }

    void FixedUpdate()
    {
        float x = corpo.position.x;
        float destino = Mathf.Clamp(x + direcao * velocidade * Time.fixedDeltaTime, limiteEsquerdo, limiteDireito);
        corpo.linearVelocity = new Vector2((destino - x) / Time.fixedDeltaTime, corpo.linearVelocity.y);
    }
}




