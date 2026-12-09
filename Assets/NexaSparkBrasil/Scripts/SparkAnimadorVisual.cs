using UnityEngine;
using System.Reflection;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
public class SparkAnimadorVisual : MonoBehaviour
{
    private SpriteRenderer original, visual;
    private Rigidbody2D corpo;
    private Collider2D col;

    private Sprite[] idle, run, jump, fall, attack, hurt, die;

    private MonoBehaviour game;
    private FieldInfo energyField;
    private PropertyInfo punchRemaining, punchSequence;
    private PropertyInfo castRemaining, animationPaused;
    private PropertyInfo groundedProperty;

    private int lastEnergy = 100;
    private float hurtAte, relogio, proximaBusca;
    private string estado = "";

    private void VincularControlador()
    {
        game = null;

        const BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic;

        foreach (var candidato in FindObjectsByType<MonoBehaviour>(
            FindObjectsSortMode.None))
        {
            if (!candidato.isActiveAndEnabled)
                continue;

            var tipo = candidato.GetType();

            var jogador = tipo.GetField("player", flags)
                ?? tipo.GetField("spark", flags);

            if (jogador == null)
                continue;

            if ((jogador.GetValue(candidato) as Rigidbody2D) != corpo)
                continue;

            var energia = tipo.GetField("energy", flags)
                ?? tipo.GetField("energia", flags);

            if (energia == null || energia.FieldType != typeof(int))
                continue;

            game = candidato;
            energyField = energia;

            punchRemaining = tipo.GetProperty("PunchRemaining", flags);
            punchSequence = tipo.GetProperty("PunchSequence", flags);
            castRemaining = tipo.GetProperty("CastRemaining", flags);
            animationPaused = tipo.GetProperty("AnimationPaused", flags);
            groundedProperty = tipo.GetProperty("Grounded", flags);

            lastEnergy = (int)energia.GetValue(game);

            return;
        }
    }

    private T Ler<T>(PropertyInfo propriedade, T padrao)
    {
        if (game == null || propriedade == null)
            return padrao;

        object valor = propriedade.GetValue(game);

        return valor is T resultado ? resultado : padrao;
    }

    private Sprite[] Carregar(string nome, int total)
    {
        Sprite[] sprites = new Sprite[total];

        for (int i = 0; i < total; i++)
        {
            sprites[i] = Resources.Load<Sprite>(
                "SparkAnim/Spark_" + nome + "_" + i.ToString("00"));
        }

        return sprites;
    }

    private void Awake()
    {
        original = GetComponent<SpriteRenderer>();
        corpo = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        idle = Carregar("Idle", 3);
        run = Carregar("Run", 5);
        jump = Carregar("Jump", 4);
        fall = Carregar("Fall", 2);
        attack = Carregar("Attack", 4);
        hurt = Carregar("Hurt", 3);
        die = Carregar("Die", 5);

        if (!idle[0])
        {
            enabled = false;
            return;
        }

        Transform existente = transform.Find("Spark - Visual Animado");

        GameObject go = existente
            ? existente.gameObject
            : new GameObject("Spark - Visual Animado");

        go.transform.SetParent(transform, false);

        visual = go.GetComponent<SpriteRenderer>();

        if (!visual)
            visual = go.AddComponent<SpriteRenderer>();

        visual.sortingLayerID = original.sortingLayerID;
        visual.sortingOrder = original.sortingOrder + 1;
        visual.sharedMaterial = original.sharedMaterial;
        visual.sprite = idle[0];

        original.enabled = false;
    }

    private void Start()
    {
        VincularControlador();
    }

    private bool Segurando(KeyCode tecla)
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(tecla);
#elif ENABLE_INPUT_SYSTEM
        var t = UnityEngine.InputSystem.Keyboard.current;

        if (t == null) return false;

        switch (tecla)
        {
            case KeyCode.A: return t.aKey.isPressed;
            case KeyCode.D: return t.dKey.isPressed;
            case KeyCode.LeftArrow: return t.leftArrowKey.isPressed;
            case KeyCode.RightArrow: return t.rightArrowKey.isPressed;
        }

        return false;
#else
        return false;
#endif
    }

    private void LateUpdate()
    {
        if (!visual || !corpo)
            return;

        if ((game == null || !game.isActiveAndEnabled)
            && Time.time >= proximaBusca)
        {
            proximaBusca = Time.time + .5f;
            VincularControlador();
        }

        bool esquerda = Segurando(KeyCode.A)
            || Segurando(KeyCode.LeftArrow);

        bool direita = Segurando(KeyCode.D)
            || Segurando(KeyCode.RightArrow);

        bool andando = esquerda != direita
            && Mathf.Abs(corpo.linearVelocity.x) > .15f;

        float vy = corpo.linearVelocity.y;

        bool noChao = Physics2D.OverlapBox(
            (Vector2)transform.position + new Vector2(0, -.57f),
            new Vector2(.5f, .18f), 0, 1 << 8) != null;

        noChao = Ler(groundedProperty, noChao);

        bool noAr = vy > .8f || !noChao;

        int energia = game != null && energyField != null
            ? (int)energyField.GetValue(game)
            : 100;

        if (energia < lastEnergy)
            hurtAte = Time.time + .3f;

        lastEnergy = energia;

        float tempoGolpe = Ler(punchRemaining, 0f);
        int sequencia = Ler(punchSequence, 0);

        bool golpe = tempoGolpe > 0f;
        bool pulso = Ler(castRemaining, 0f) > 0f;
        bool pausa = Ler(animationPaused, false);

        if (pausa)
        {
            andando = false;
            noAr = false;
            golpe = false;
            pulso = false;
        }

        string novo =
            energia <= 0 ? "Die" :
            Time.time < hurtAte ? "Hurt" :
            pulso ? "Cast" :
            golpe ? "Attack" :
            noAr ? (vy > 0 ? "Jump" : "Fall") :
            andando ? "Run" : "Idle";

        if (novo != estado)
        {
            estado = novo;
            relogio = 0f;
        }
        else
        {
            relogio += Time.deltaTime;
        }

        Sprite[] quadros =
            estado == "Run" ? run :
            estado == "Jump" ? jump :
            estado == "Fall" ? fall :
            estado == "Attack" || estado == "Cast" ? attack :
            estado == "Hurt" ? hurt :
            estado == "Die" ? die : idle;

        float fps = estado == "Run" ? 11f :
            estado == "Idle" ? 5f : 10f;

        int passo = Mathf.FloorToInt(relogio * fps);

        int indice = estado == "Idle"
            ? (passo % 4 == 3 ? 1 : passo % 4)
            : estado == "Run"
                ? passo % quadros.Length
                : Mathf.Min(passo, quadros.Length - 1);

        if (estado == "Cast")
            indice = 1;

        if (estado == "Attack")
        {
            float duracao = sequencia == 3 ? .42f : .28f;

            float progresso = 1f -
                Mathf.Clamp01(tempoGolpe / duracao);

            int pose = sequencia == 3 ? 2 : 1;

            indice = progresso < .15f ? 0 :
                progresso < .85f ? pose : 3;
        }

        indice = Mathf.Clamp(indice, 0, quadros.Length - 1);

        Sprite quadro = quadros[indice]
            ? quadros[indice] : idle[0];

        if (!quadro)
            return;

        original.enabled = false;
        visual.enabled = true;
        visual.sprite = quadro;
        visual.flipX = original.flipX;
        visual.color = original.color;

        if (Time.time < hurtAte)
        {
            visual.color = Color.Lerp(
                Color.white, Color.red,
                Mathf.PingPong(Time.time * 15f, 1f));
        }

        float ppu = quadro.pixelsPerUnit;
        float escala = 1.25f / (196f / ppu);

        float sx = Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x));
        float sy = Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y));

        visual.transform.localScale =
            new Vector3(escala / sx, escala / sy, 1f);

        float pe = (quadro.pivot.y - 30f) / ppu * escala;

        float basePe = col
            ? col.bounds.min.y - transform.position.y
            : -.51f;

        Vector3 pos = transform.position +
            Vector3.up * (pe + basePe);

        visual.transform.localPosition =
            transform.InverseTransformPoint(pos);
    }

    private void OnDisable()
    {
        if (original) original.enabled = true;
        if (visual) visual.enabled = false;
    }

    private void OnDestroy()
    {
        if (original) original.enabled = true;
    }
}