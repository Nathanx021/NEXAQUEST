




using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class NexaSudesteGame : MonoBehaviour
{
    [Header("MODOS DE TESTE - somente no Editor")]
    public bool testarGuardiao;
    public bool testarPortal;
    bool modoTesteAtivo;
    public Rigidbody2D player;
    public Transform cameraTarget;
    public Sprite glitchSprite, bossSprite, coinSprite, crystalSprite, portalSprite;
    public Transform enemiesRoot, collectiblesRoot;
    public float endX = 287f;
    public Sprite guardiaoRestauradoSprite;
    readonly List<GameObject> enemies = new List<GameObject>();
    readonly List<GameObject> coins = new List<GameObject>();
    readonly List<float> enemyX = new List<float> { 33, 36, 39, 42, 45, 100, 103, 106, 109, 112, 173, 176, 179, 182, 185 };

    // GUARDIAO: 4 exaustoes + 3 perguntas finais (2 acertos para purificar).
    int bossStage = 0, bossStrikeCount = 0, bossFinalAsked = 0, bossFinalCorrect = 0;
    int bossFinalRound = 0, bossQuestionCursor = 0;
    bool bossExhausted = false, bossFinalQuiz = false, bossFinalRitual = false, bossPurified = false;
    float bossExhaustTimer = 0f, bossAttackCooldown = 0f, bossWarningTimer = 0f;
    float bossOriginalY = -2.03f;
    float bossNextExhaustAt = 0f;
    int bossAttackCount = 0;
    Vector3 bossOriginalScale;
    int energy = 100, money, defeated, questionIndex, bossHits;
    bool quiz, bossFight, gameOver, finished, started, grounded, crystalTaken;
    float elapsed, immunity, horizontal, lastSafeX = 2f;
    float originalGravity;
    PhysicsMaterial2D materialSparkSemAtrito;
    string ultimaMensagemVisual;
    float inicioMensagemVisual;
    GUIStyle avisoCompacto;
    void OnDestroy()
    {
        if (materialSparkSemAtrito != null) Destroy(materialSparkSemAtrito);
    }
    void ConfigurarAtritoSpark()
    {
        materialSparkSemAtrito = new PhysicsMaterial2D("Spark - sem atrito") { friction = 0f, bounciness = 0f };
        player.sharedMaterial = materialSparkSemAtrito;
        foreach (var col in player.GetComponentsInChildren<Collider2D>())
            if (!col.isTrigger && col.attachedRigidbody == player) col.sharedMaterial = materialSparkSemAtrito;
    }
    void DesenharAvisoCompacto()
    {
        if (ultimaMensagemVisual != message)
        {
            ultimaMensagemVisual = message;
            inicioMensagemVisual = Time.unscaledTime;
        }
        if (quiz || HistoriaAtiva || cenaHorda >= 0f || entradaBoss > 0f || finalNorteTempo >= 0f || finished || gameOver) return;
        if (string.IsNullOrEmpty(message) || message == enunciadoQuiz || message.StartsWith("Golpe no Glitch") || message.StartsWith("Guardiao: ") || message.StartsWith("Glitch resistente") || message.StartsWith("GUARDIAO EXAUSTO") || message.StartsWith("IMPACTO!") || message.StartsWith("GOLPE CORPORAL!") || message.StartsWith("INVESTIDA!")) return;
        float idade = Time.unscaledTime - inicioMensagemVisual;
        float duracao = message.StartsWith("SUDESTE DIGITAL") ? 5f : 2.6f;
        float alpha = Mathf.Clamp01((duracao - idade) / .35f);
        if (alpha <= 0f) return;
        GUI.color = new Color(.025f, .075f, .12f, .86f * alpha);
        GUI.DrawTexture(new Rect(260, 650, 760, 54), Texture2D.whiteTexture);
        GUI.color = new Color(.2f, .8f, .95f, alpha);
        GUI.DrawTexture(new Rect(260, 650, 3, 54), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(new Rect(272, 652, 736, 50), message, avisoCompacto);
        GUI.color = Color.white;
    }
    Vector2 checkpointPosition;
    Vector2 ultimaPosicaoSegura;
    readonly List<GameObject> postos = new List<GameObject>();
    [SerializeField] GameObject checkpointPrefab;
    Sprite checkpointAtivoSprite, checkpointInativoSprite;
    int postoAtivo = -1;
    int postoProximo = -1;
    float avisoCheckpoint;

    void AlinharCheckpoint(SpriteRenderer r, float x)
    {
        if (r == null || r.sprite == null) return;
        var solo = Physics2D.Raycast(new Vector2(x, -2.25f), Vector2.down, 8f, 1 << 8);
        float topo = solo.collider != null ? solo.point.y : -3.25f;
        // Usa o contorno do sprite para compensar margens transparentes.
        float baseVisual = r.bounds.min.y;
        var pontos = new List<Vector2>();
        float menor = float.PositiveInfinity;
        for (int i = 0; i < r.sprite.GetPhysicsShapeCount(); i++)
        {
            pontos.Clear();
            r.sprite.GetPhysicsShape(i, pontos);
            foreach (var ponto in pontos)
                menor = Mathf.Min(menor, r.transform.TransformPoint(ponto).y);
        }
        if (!float.IsInfinity(menor)) baseVisual = menor;
        r.transform.position += Vector3.up * (topo - baseVisual);
    }
    void CriarCheckpoints()
    {
        checkpointAtivoSprite = Resources.Load<Sprite>("Checkpoints/Checkpoint_Ativo");
        checkpointInativoSprite = Resources.Load<Sprite>("Checkpoints/Checkpoint_Inativo");
        foreach (float x in new float[] { 25f, 93f, 166f, 246f })
        {
            Vector2 pos = SafeLanding(x);
            // A raiz conserva a posicao de retorno do jogador.
            GameObject posto = new GameObject("Checkpoint " + (postos.Count + 1));
            posto.transform.position = pos;
            GameObject visual = checkpointPrefab != null ? Instantiate(checkpointPrefab, posto.transform) : new GameObject("Visual");
            visual.transform.SetParent(posto.transform, false);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = new Vector3(.3f, .3f, 1f);
            visual.transform.position = new Vector3(pos.x, -3.25f, 0f);
            var r = visual.GetComponent<SpriteRenderer>();
            if (r == null) r = visual.AddComponent<SpriteRenderer>();
            if (checkpointInativoSprite != null) r.sprite = checkpointInativoSprite;
            r.sortingOrder = 13;
            AlinharCheckpoint(r, pos.x);
            postos.Add(posto);
        }
    }
    void AtualizarCheckpoints()
    {
        avisoCheckpoint = Mathf.Max(0f, avisoCheckpoint - Time.deltaTime);
        postoProximo = -1;
        for (int i = 0; i < postos.Count; i++)
            if (i > postoAtivo && (hordaAtual < 0 || defeated >= (hordaAtual + 1) * 5 || postos[i].transform.position.x <= gatilhoHorda[hordaAtual]) && Mathf.Abs(player.position.x - postos[i].transform.position.x) < 1.5f && Mathf.Abs(player.position.y - postos[i].transform.position.y) < 2.5f)
                postoProximo = i;
        if (postoProximo >= 0) AtivarCheckpoint();
    }
    void AtivarCheckpoint()
    {
        if (postoProximo < 0 || quiz || gameOver || finished) return;
        postoAtivo = postoProximo;
        for (int i = 0; i < postos.Count; i++)
        {
            var r = postos[i].GetComponentInChildren<SpriteRenderer>();
            if (r != null && i == postoAtivo && checkpointAtivoSprite != null)
            {
                r.sprite = checkpointAtivoSprite;
                AlinharCheckpoint(r, postos[i].transform.position.x);
            }
        }
        checkpointPosition = postos[postoAtivo].transform.position;
        postoProximo = -1;
        avisoCheckpoint = 2.5f;
        message = "CHECKPOINT ATIVADO!";
    }
    void DesenharCheckpoints()
    {
        if (quiz || gameOver || finished) return;
        if (avisoCheckpoint > 0f) GUI.Label(new Rect(290, 115, 700, 60), "CHECKPOINT ATIVADO!", bigStyle);
    }
    readonly Dictionary<GameObject, float> enemyFeet = new Dictionary<GameObject, float>();
    readonly Dictionary<GameObject, float> enemyVertical = new Dictionary<GameObject, float>();
    Vector2 quizSafePosition;
    float jumpBuffer;
    float recoveryTimer;
    float previousPlayerX;
    readonly Dictionary<GameObject, int> glitchHP = new Dictionary<GameObject, int>();
    readonly Dictionary<GameObject, float> glitchAttackTime = new Dictionary<GameObject, float>();
    float sparkAttackCooldown, sparkAttackVisual, electricEffectTimer;
    // Alcances em unidades do mundo, ajustaveis no Inspector.
    [SerializeField] float alcanceSoco = .35f;
    [SerializeField] float alcanceChute = .48f;
    float golpePendente = -1f, direcaoGolpe;
    bool golpeAereo;
    public bool AtaqueAereo => golpeAereo && sparkAttackVisual > 0f;
    int pulseCharges = 3, combo = 0;
    float lastPunch = -10f;
    GameObject pulse;
    readonly Queue<GameObject> alvosPulso = new Queue<GameObject>();
    bool perguntaPulso;
    float pulseDirection, pulseLife;
    public int PunchSequence { get { return combo; } }
    public float PunchRemaining { get { return sparkAttackVisual; } }
    public float CastRemaining { get; private set; }
    public bool AnimationPaused { get { return HistoriaAtiva || cenaHorda >= 0f || quiz || gameOver || finished || recoveryTimer > 0f; } }

    readonly Dictionary<GameObject, float> poseUntil = new Dictionary<GameObject, float>();
    float enemyAttackRange = 1.0f;
    Sprite[] glitchFrames;
    readonly Dictionary<GameObject, Sprite[][]> animacoesGlitch = new Dictionary<GameObject, Sprite[][]>();
    readonly Dictionary<GameObject, int> estadoGlitch = new Dictionary<GameObject, int>();
    readonly Dictionary<GameObject, float> inicioGlitch = new Dictionary<GameObject, float>();
    readonly Dictionary<GameObject, Sprite[]> classFrames = new Dictionary<GameObject, Sprite[]>();
    readonly Dictionary<GameObject, int> maxHP = new Dictionary<GameObject, int>();
    readonly Dictionary<GameObject, float> speedFactor = new Dictionary<GameObject, float>();
    readonly Dictionary<GameObject, float> warningTime = new Dictionary<GameObject, float>();
    readonly Dictionary<GameObject, int> damageValue = new Dictionary<GameObject, int>();
    Sprite guardianCorrupted, guardianRestored, guardianExhausted;
    [SerializeField, Range(1.5f, 3f)] float alturaGuardiaoPadraoNordeste = 2.1f;
    [SerializeField] float margemPeGuardiao = 8f;
    SpriteRenderer guardiaoVisual;
    Sprite[][] quadrosGuardiao;
    float relogioVisualGuardiao;
    float ultimoMovimentoVisualGuardiao = -100f;
    static readonly float[] fpsGuardiao = { 7f, 9f, 7f / .95f, 6f, 7f, 9f, 12f };
    static readonly string[] estadosVisuaisGuardiao = { "Idle", "Andar", "Atacar", "Exausto", "RestauradoIdle", "RestauradoAndar", "Dano" };
    static readonly int[] cicloAndarGuardiao = { 0, 1, 2, 3, 4, 5, 4, 3, 2, 1 };
    int estadoGuardiao = -1;
    float ultimoXGuardiao;
    bool avisoGuardiaoAnterior;
    float danoGuardiaoAte;
    float ataqueGuardiaoVisual;

    enum EstadoBoss { Perseguir, Avisar, Atacar, Recuperar, Exausto }
    EstadoBoss estadoBoss;
    float tempoBoss, ladoBoss = 1f, entradaBoss, soloBoss = -3.25f;
    int tipoAtaqueBoss, ataquesCiclo;
    bool entradaFeita, impactoBoss;
    const float ArenaInicio = 249f, ArenaFim = 282f;
    int vidaBoss = 60;
    float tempoQuiz, limiteQuiz;
    int nivelQuiz;
    void PrepararVisualGuardiao()
    {
        quadrosGuardiao = new Sprite[estadosVisuaisGuardiao.Length][];
        for (int i = 0; i < quadrosGuardiao.Length; i++)
        {
            var lista = new List<Sprite>();
            for (int j = 0; j < 32; j++)
            {
                string caminho = "GuardiaoSudeste/Guardiao_" + estadosVisuaisGuardiao[i] + "_" + j.ToString("00");
                var quadro = Resources.Load<Sprite>(caminho);
                if (quadro == null)
                {
                    var sub = Resources.LoadAll<Sprite>(caminho);
                    if (sub.Length > 0) quadro = sub[0];
                }
                if (quadro != null) lista.Add(quadro);
            }
            quadrosGuardiao[i] = lista.ToArray();
            if (lista.Count == 0) Debug.LogWarning("Guardiao Sudeste: sem quadros para " + estadosVisuaisGuardiao[i]);
        }
        if (quadrosGuardiao[0].Length == 0) return;
        var original = boss.GetComponent<SpriteRenderer>();
        var objeto = new GameObject("Guardiao - Visual Animado");
        objeto.transform.SetParent(boss.transform, false);
        guardiaoVisual = objeto.AddComponent<SpriteRenderer>();
        guardiaoVisual.sortingLayerID = original.sortingLayerID;
        guardiaoVisual.sortingOrder = original.sortingOrder;
        guardiaoVisual.sprite = guardianCorrupted != null ? guardianCorrupted : bossSprite;
        guardiaoVisual.sharedMaterial = original.sharedMaterial;
        guardiaoVisual.sprite = quadrosGuardiao[0][0];
        estadoGuardiao = -1;
        original.enabled = false;
        ultimoXGuardiao = boss.transform.position.x;
        AnimarGuardiao();
    }

    void AnimarGuardiao()
    {
        if (boss == null || guardiaoVisual == null || player == null) return;
        float x = boss.transform.position.x;
        float deslocamento = x - ultimoXGuardiao;
        ultimoXGuardiao = x;
        bool moveu = Mathf.Abs(deslocamento) > .0001f;
        if (moveu) ultimoMovimentoVisualGuardiao = Time.time;
        bool andando = Time.time - ultimoMovimentoVisualGuardiao < .10f;
        if (!bossPurified && estadoBoss != EstadoBoss.Perseguir) andando = false;
        bool pausa = AnimationPaused || pausaImpacto > 0f;
        int estado = bossPurified ? (andando && !HistoriaAtiva ? 5 : 4) :
            (bossExhausted || bossFinalRitual || bossFinalQuiz || estadoBoss == EstadoBoss.Exausto) ? 3 :
            estadoBoss == EstadoBoss.Atacar && entradaFeita ? 2 :
            Time.time < danoGuardiaoAte ? 6 :
            andando && entradaFeita ? 1 : 0;
        if (estado != estadoGuardiao)
        {
            estadoGuardiao = estado;
            relogioVisualGuardiao = 0f;
        }
        else if (!pausa) relogioVisualGuardiao += Time.deltaTime;
        Sprite[] frames = quadrosGuardiao[estado];
        if (frames.Length == 0) frames = quadrosGuardiao[bossPurified ? 4 : 0];
        if (frames.Length > 0)
        {
            int indice = Mathf.FloorToInt(relogioVisualGuardiao * fpsGuardiao[estado]);
            indice = (estado == 2 || estado == 6) ? Mathf.Min(indice, frames.Length - 1) : indice % frames.Length;
            if (estado == 1 && frames.Length == 6)
                indice = cicloAndarGuardiao[Mathf.FloorToInt(relogioVisualGuardiao * fpsGuardiao[estado]) % cicloAndarGuardiao.Length];
            guardiaoVisual.sprite = frames[indice];
        }
        Sprite quadro = guardiaoVisual.sprite;
        if (quadro == null) return;
        // Altura visivel de referencia: 190 pixels corrompido, 234 restaurado.
        // Mantem escala constante entre quadros de cada forma.
        float alturaReal = Mathf.Clamp(alturaGuardiaoPadraoNordeste, 1.5f, 3f);
        float escala = alturaReal * quadro.pixelsPerUnit / 120f;
        Vector3 pai = boss.transform.lossyScale;
        guardiaoVisual.transform.localScale = new Vector3(escala / Mathf.Max(.001f, Mathf.Abs(pai.x)), escala / Mathf.Max(.001f, Mathf.Abs(pai.y)), 1f);
        guardiaoVisual.transform.position = new Vector3(x,
            soloBoss + (quadro.pivot.y - margemPeGuardiao) / quadro.pixelsPerUnit * escala, boss.transform.position.z);
        if (!bossPurified) guardiaoVisual.flipX = ladoBoss < 0f;
        else if (moveu) guardiaoVisual.flipX = deslocamento < 0f;
        guardiaoVisual.color = Color.white;

    }

    readonly List<GameObject> barriers = new List<GameObject>();
    readonly Dictionary<GameObject, float> windup = new Dictionary<GameObject, float>();
    readonly List<EnergyShot> shots = new List<EnergyShot>();
    class EnergyShot { public GameObject visual; public GameObject source; public Vector2 velocity; public float lifetime; }
    float coyoteTimer, facing = 1f, jumpHeldTime;
    float currentMoveSpeed;
    [SerializeField] float velocidadeSpark = 4.5f;
    const float Acceleration = 48f, Deceleration = 65f;
    float bufferAtaque, pausaImpacto, recuoSpark, tempoRecuo;
    float impactoVisualBossAte, tremorBossAte;
    float tremorBossForca;
    bool CombateBossAtivo => entradaFeita && entradaBoss <= 0f && boss != null && !bossPurified && !bossFinalRitual && !gameOver && !finished;
    bool CombateGlitchAtivo => hordaAtual >= 0 && hordaAtual < 3 && cenaHorda < 0f && defeated / 5 == hordaAtual && !quiz && !gameOver && !finished && player != null && player.position.x >= entradaArena[hordaAtual];
    bool CombateArcadeAtivo => CombateBossAtivo || CombateGlitchAtivo;
    void FeedbackGlitch(GameObject e, Color cor, bool forte, bool purificar = false)
    {
        var sr = e.GetComponent<SpriteRenderer>();
        float altura = maxHP[e] == 8 ? 1.85f : maxHP[e] == 4 ? 1.30f : 1.55f;
        Vector3 centro = new Vector3(e.transform.position.x, enemyFeet[e] + altura * .55f, 0f);
        tremorBossAte = Time.time + .16f;
        tremorBossForca = forte ? .075f : .035f;
        StartCoroutine(FaiscasGlitch(centro, sr, cor, forte, purificar));
    }
    System.Collections.IEnumerator FaiscasGlitch(Vector3 centro, SpriteRenderer sr, Color cor, bool forte, bool purificar)
    {
        var raiz = new GameObject("Glitch - impacto arcade");
        raiz.transform.SetParent(transform, false);
        var mat = new Material(Shader.Find("Sprites/Default"));
        var linhas = new LineRenderer[purificar ? 14 : forte ? 10 : 7];
        for (int i = 0; i < linhas.Length; i++)
        {
            var o = new GameObject("Faisca"); o.transform.SetParent(raiz.transform);
            var l = o.AddComponent<LineRenderer>(); linhas[i] = l;
            l.sharedMaterial = mat; l.useWorldSpace = true; l.positionCount = 2;
            l.sortingOrder = sr != null ? sr.sortingOrder + 6 : 50;
            if (sr != null) l.sortingLayerID = sr.sortingLayerID;
        }
        float duracao = purificar ? .38f : .22f;
        float t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duracao), r = 1f - (1f - k) * (1f - k);
            for (int i = 0; i < linhas.Length; i++)
            {
                float a = i * Mathf.PI * 2f / linhas.Length;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                float escala = purificar ? 1.4f : forte ? 1f : .7f;
                var l = linhas[i];
                l.SetPosition(0, centro + d * (.08f + r * .65f) * escala);
                l.SetPosition(1, centro + d * (.28f + r * .95f) * escala);
                l.startWidth = .09f * (1f - k); l.endWidth = .02f * (1f - k);
                l.startColor = new Color(1f, 1f, 1f, 1f - k); l.endColor = new Color(cor.r, cor.g, cor.b, 1f - k);
            }
            yield return null;
        }
        Destroy(raiz); Destroy(mat);
    }
    void FeedbackBoss(float intensidade, Color cor)
    {
        impactoVisualBossAte = Time.time + .12f;
        danoGuardiaoAte = Time.time + .50f;
        tremorBossAte = Time.time + .16f;
        tremorBossForca = intensidade;
        StartCoroutine(FaiscasBoss(cor));
    }
    System.Collections.IEnumerator FaiscasBoss(Color cor)
    {
        var raiz = new GameObject("Guardiao - impacto arcade");
        raiz.transform.SetParent(transform, false);
        var mat = new Material(Shader.Find("Sprites/Default"));
        var linhas = new LineRenderer[10];
        Vector3 centro = new Vector3(boss.transform.position.x - direcaoGolpe * .65f, soloBoss + 1.15f, 0f);
        for (int i = 0; i < linhas.Length; i++)
        {
            var o = new GameObject("Impacto"); o.transform.SetParent(raiz.transform);
            var l = o.AddComponent<LineRenderer>(); linhas[i] = l;
            l.sharedMaterial = mat; l.useWorldSpace = true; l.positionCount = 2;
            l.sortingOrder = guardiaoVisual != null ? guardiaoVisual.sortingOrder + 6 : 50;
            if (guardiaoVisual != null) l.sortingLayerID = guardiaoVisual.sortingLayerID;
            l.startColor = Color.white; l.endColor = cor;
        }
        float t = 0f;
        while (t < .22f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / .22f);
            for (int i = 0; i < linhas.Length; i++)
            {
                float a = i * Mathf.PI * 2f / linhas.Length;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                linhas[i].SetPosition(0, centro + d * (.12f + k * .85f));
                linhas[i].SetPosition(1, centro + d * (.35f + k * 1.15f));
                linhas[i].startWidth = .10f * (1f - k); linhas[i].endWidth = .025f * (1f - k);
            }
            yield return null;
        }
        Destroy(raiz); Destroy(mat);
    }
    readonly Dictionary<GameObject, float> recuosGlitch = new Dictionary<GameObject, float>();
    const float JumpSpeed = 14.6f, CoyoteTime = .16f;
    float sparkBob;
    SpriteRenderer sparkRenderer;

    GameObject activeEnemy, boss, crystal, portal;
    string message = "SUDESTE DIGITAL - A/D mover, ESPACO pular, J atacar, K pulso. Purifique os Glitches!";
    string[] buttons;
    string enunciadoQuiz;
    int rightAnswer;
    Camera mainCam;
    GUIStyle titleStyle, labelStyle, buttonStyle, bigStyle;

    float finalNorteTempo = -1f;
    Vector3 cristalBase;
    Color portalInativo = new Color(.35f, .45f, .45f, 1f);

    void AjustarArteFinal(GameObject obj, float altura, float solo)
    {
        var r = obj.GetComponent<SpriteRenderer>();
        if (r.sprite == null) return;
        obj.transform.localScale = Vector3.one * (altura / Mathf.Max(.01f, r.sprite.bounds.size.y));
        obj.transform.position += Vector3.up * (solo - r.bounds.min.y);
    }
    void IniciarFinalNorte()
    {
        LimparOndasPesado();
        finalNorteTempo = 0f; recoveryTimer = 0f;
        horizontal = currentMoveSpeed = 0f;
        player.linearVelocity = Vector2.zero;
        player.gravityScale = 0f;
        crystal.SetActive(true);
        portal.SetActive(true);
        message = "Guardiao: O Cristal do Conhecimento voltou a brilhar!";
        AbrirHistoria(new[] { "Guardião", "GuardiaoSudeste/Guardiao_RestauradoIdle_00", "Finalmente estou livre do controle de Bug-X. Obrigado, Spark! Venha comigo." }, new[] { "Spark", "SparkAnim/Spark_Idle_00", "Vamos recuperar o cristal!" });
    }
    void AtualizarFinalNorte()
    {
        float antes = finalNorteTempo;
        finalNorteTempo += Time.deltaTime;
        if (antes < 7f && finalNorteTempo >= 7f)
            AbrirHistoria(new[] { "Guardião", "GuardiaoSudeste/Guardiao_RestauradoIdle_00", "O conhecimento é nossa maior força. O Brasil ainda tem esperança! Leve o cristal e encontre os outros Guardiões." }, new[] { "Spark", "SparkAnim/Spark_Idle_00", "Obrigado! Minha missão está apenas começando." });
        player.linearVelocity = Vector2.zero;
        float dt = Time.deltaTime;
        if (finalNorteTempo < 3f) message = "Guardiao: Finalmente estou livre de Bug-X. Obrigado, Spark!";
        else if (finalNorteTempo < 4f || Mathf.Abs(player.position.x - 284f) > .05f || Mathf.Abs(boss.transform.position.x - 282f) > .05f)
        {
            message = "Guardiao: Venha comigo. O cristal nos mostrara o caminho.";
            float px = Mathf.MoveTowards(player.position.x, 284f, 4f * dt);
            player.position = SafeLanding(px);
            float bx = Mathf.MoveTowards(boss.transform.position.x, 282f, 2.4f * dt);
            boss.transform.position = new Vector3(bx, bossOriginalY, 0f);
            if (Mathf.Abs(px - 284f) > .05f || Mathf.Abs(bx - 282f) > .05f) finalNorteTempo = 3.5f; else finalNorteTempo = 4f;
        }
        else if (finalNorteTempo < 7f)
        {
            portal.SetActive(true);
            portal.GetComponent<SpriteRenderer>().color = Color.Lerp(portalInativo, Color.white, Mathf.Clamp01((finalNorteTempo - 4f) / 2f));
            message = "Guardiao: O conhecimento e nossa maior forca. O Brasil ainda tem esperanca!";
        }
        else if (finalNorteTempo < 10f)
        {
            crystal.transform.position = Vector3.MoveTowards(crystal.transform.position, (Vector3)player.position + Vector3.up * .4f, 5f * dt);
            message = "Guardiao: Leve o cristal, Spark. Encontre os outros Guardioes!";
        }
        else
        {
            crystal.SetActive(false); crystalTaken = true; finalNorteTempo = -1f;
            player.gravityScale = originalGravity; message = "Cristal recuperado! Atravesse o portal.";
        }
        AtualizarCameraNorte(false);
    }

    // Parkour: reutiliza a arte das plataformas existentes e mantem as arenas livres.


    // Modo historia: falas independentes do cronometro da fase.
    public Font fontePixel;
    float inicioFala;
    GUIStyle falaPixel, nomePixel, dicaPixel, narradorPixel;
    string[][] falasHistoria;
    int falaHistoria;
    bool HistoriaAtiva => falasHistoria != null;
    void AbrirHistoria(params string[][] falas)
    {
        falasHistoria = falas; falaHistoria = 0; inicioFala = Time.unscaledTime;
        horizontal = currentMoveSpeed = 0f;
        player.linearVelocity = Vector2.zero;
        player.gravityScale = 0f;
    }
    void AvancarHistoria()
    {
        if (Time.unscaledTime - inicioFala < falasHistoria[falaHistoria][2].Length / 55f) { inicioFala = Time.unscaledTime - 100f; return; }
        inicioFala = Time.unscaledTime;
        if (++falaHistoria < falasHistoria.Length) return;
        falasHistoria = null;
        if (cenaHorda < 0f && entradaBoss <= 0f && finalNorteTempo < 0f)
            player.gravityScale = originalGravity;
    }
    void ApresentarHorda()
    {
        if (hordaAtual == 0) AbrirHistoria(
            new[] { "Narrador", "GlitchClasses/Padrao_Idle", "Glitch Padrão: observe o aviso e desvie antes do ataque." },
            new[] { "Narrador", "GlitchClasses/Padrao_Idle", "J: socos e chutes. K: pulso de purificação (3 por fase)." },
            new[] { "Spark", "SparkAnim/Spark_Idle_00", "Vou purificar os cinco e continuar minha missão!" });
        else if (hordaAtual == 1) AbrirHistoria(new[] { "Narrador", "GlitchClasses/Agil_Idle", "Glitch Ágil: desvie da investida e ataque durante a recuperação." });
        else AbrirHistoria(new[] { "Narrador", "GlitchClasses/Pesado_Idle", "Glitch Pesado: pule sobre as ondas de energia e ataque nas brechas." });
    }
    void BlocoPixel(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    void MolduraPixel(Rect r, Color borda, Color fundo)
    {
        BlocoPixel(new Rect(r.x + 8, r.y, r.width - 16, r.height), borda);
        BlocoPixel(new Rect(r.x, r.y + 8, r.width, r.height - 16), borda);
        BlocoPixel(new Rect(r.x + 5, r.y + 9, r.width - 10, r.height - 18), fundo);
        BlocoPixel(new Rect(r.x + 10, r.y + 5, r.width - 20, r.height - 10), fundo);
    }
    void BalaoPersonagem(string nome, string texto, bool continuar)
    {
        Transform alvo = nome == "Spark" || boss == null ? player.transform : boss.transform;
        var sr = alvo.GetComponentInChildren<SpriteRenderer>();
        Vector3 topo = alvo.position + Vector3.up * 1.2f;
        if (sr != null) topo.y = sr.bounds.max.y;
        Vector3 v = mainCam != null ? mainCam.WorldToViewportPoint(topo) : new Vector3(.5f, .4f, 1);
        float px = Mathf.Clamp(v.x * 1280f, 25f, 1255f);
        float py = (1f - v.y) * 720f;
        float w = 440f;
        float h = Mathf.Max(92f, falaPixel.CalcHeight(new GUIContent(texto), w - 32f) + 52f);
        float x = Mathf.Clamp(px - w * .5f, 12f, 1268f - w);
        float y = Mathf.Clamp(py - h - 22f, 115f, 710f - h);
        Color escuro = new Color(.08f, .12f, .15f), claro = new Color(1f, .97f, .86f);
        MolduraPixel(new Rect(x, y, w, h), escuro, claro);
        float ponta = Mathf.Clamp(px, x + 20, x + w - 20);
        if (py >= y + h)
        {
            BlocoPixel(new Rect(ponta - 12, y + h - 5, 24, 10), escuro);
            BlocoPixel(new Rect(ponta - 7, y + h + 5, 14, 7), escuro);
            BlocoPixel(new Rect(ponta - 2, y + h + 12, 4, 5), escuro);
            BlocoPixel(new Rect(ponta - 7, y + h - 6, 14, 9), claro);
        }
        GUI.Label(new Rect(x + 16, y + 9, w - 32, 24), nome.ToUpperInvariant(), nomePixel);
        GUI.Label(new Rect(x + 16, y + 34, w - 32, h - 39), texto, falaPixel);
        if (continuar) GUI.Label(new Rect(x + w - 110, y + h - 24, 95, 20), "ENTER >", dicaPixel);
    }
    void DesenharHistoria()
    {
        var fala = falasHistoria[falaHistoria];
        string texto = fala[2].Substring(0, Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - inicioFala) * 55f), 0, fala[2].Length));
        if (fala[0] != "Narrador") { BalaoPersonagem(fala[0], texto, true); return; }
        Color ciano = new Color(.25f, .9f, 1f), fundo = new Color(.035f, .09f, .15f);
        MolduraPixel(new Rect(220, 530, 840, 172), ciano, fundo);
        MolduraPixel(new Rect(237, 548, 130, 130), new Color(.18f, .42f, .55f), new Color(.02f, .05f, .09f));
        Sprite retrato = string.IsNullOrEmpty(fala[1]) ? null : Resources.Load<Sprite>(fala[1]);
        if (retrato != null)
        {
            Rect r = retrato.textureRect; Texture2D tex = retrato.texture;
            float escala = Mathf.Min(110f / r.width, 110f / r.height);
            GUI.DrawTextureWithTexCoords(new Rect(247 + (110 - r.width * escala) * .5f, 558 + (110 - r.height * escala) * .5f, r.width * escala, r.height * escala), tex, new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height));
        }
        GUI.color = ciano; GUI.Label(new Rect(385, 544, 650, 26), "GUIA DE MISSÃO", narradorPixel);
        GUI.color = Color.white;
        GUI.Label(new Rect(385, 576, 650, 83), texto, narradorPixel);
        GUI.Label(new Rect(385, 665, 650, 25), "ENTER >   " + (falaHistoria + 1) + "/" + falasHistoria.Length, narradorPixel);
    }
    void Awake()
    {
        if (!enabled) return;
        // Este componente deve ficar ativo somente na cena do Sudeste.
        // Nao depender da grafia do nome da cena para iniciar.
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (c != null && c != this && (c.GetType().Name == "NexaSulGame" || c.GetType().Name == "NexaNorteGame"))
                    c.enabled = false;
        if (glitchSprite == null) glitchSprite = Resources.Load<Sprite>("GlitchAnim/Glitch_Idle");
    }
    void Start()
    {
        if (player == null || cameraTarget == null || enemiesRoot == null || collectiblesRoot == null) { Debug.LogError("Sudeste: preencha as referencias do Inspector."); enabled = false; return; }
        if (fontePixel == null) fontePixel = Resources.Load<Font>("Fonts/PixelOperator-Bold");
        mainCam = Camera.main;
        var mapaSalvo = GameObject.Find("Norte - Aventura expandida");
        if (mapaSalvo == null) { Debug.LogError("Sudeste: objeto Norte - Aventura expandida ausente ou inativo. Ative o mapa existente na Hierarchy."); enabled = false; return; }
        for (int i = 0; i < vaosNorte.GetLength(0); i++)
        {
            float a = vaosNorte[i, 0], b = vaosNorte[i, 1];
            int saltos = Mathf.CeilToInt((b - a) / 3.6f) - 1;
            for (int j = 1; j <= saltos; j++)
            {
                float x = Mathf.Lerp(a, b, (float)j / (saltos + 1));
                float y = -2.35f + (i == 0 ? .28f * (j % 2) : .75f * Mathf.Sin(j * 1.5f));
                if (coinSprite != null) coins.Add(SpawnSprite("Moeda parkour", coinSprite, new Vector3(x, y + .85f, 0), .55f, 15, collectiblesRoot));
            }
        }
        UnificarColisoesPiso(mapaSalvo);
        Physics2D.SyncTransforms();
        if (!enabled) return;
        AtualizarCameraNorte(true);
        ConfigurarAtritoSpark();
        originalGravity = 3.5f;
        player.gravityScale = originalGravity;
        sparkRenderer = player.GetComponent<SpriteRenderer>();
        // Liga as animacoes do Spark sem modificar o Rigidbody ou os controles.
        if (sparkRenderer != null && Resources.Load<Sprite>("SparkAnim/Spark_Idle_00") != null &&
            player.GetComponent<SparkAnimadorVisual>() == null)
            player.gameObject.AddComponent<SparkAnimadorVisual>();
        glitchFrames = new Sprite[] {
            Resources.Load<Sprite>("GlitchAnim/Glitch_Idle"),
            Resources.Load<Sprite>("GlitchAnim/Glitch_Perseguir"),
            Resources.Load<Sprite>("GlitchAnim/Glitch_Aviso"),
            Resources.Load<Sprite>("GlitchAnim/Glitch_Atacar"),
            Resources.Load<Sprite>("GlitchAnim/Glitch_Dano"),
            Resources.Load<Sprite>("GlitchAnim/Glitch_Purificar")
        };
        guardianCorrupted = Resources.Load<Sprite>("GuardiaoSudeste/Guardiao_Idle_00");
        guardianRestored = Resources.Load<Sprite>("GuardiaoSudeste/Guardiao_RestauradoIdle_00");
        if (guardianRestored == null) guardianRestored = guardiaoRestauradoSprite;
        guardianExhausted = Resources.Load<Sprite>("GuardiaoSudeste/Guardiao_Exausto_00");
        // Os 15 inimigos existem desde o inicio, mas aguardam a entrada na arena.
        for (int i = 0; i < enemyX.Count; i++) SpawnEnemy(enemyX[i], i);
        for (int i = 0; i < 168; i++)
        {
            float x = 3f + i * 1.72f;
            if (IsGap(x) || x > 282f) continue;
            GameObject c = SpawnSprite("Moeda", coinSprite, new Vector3(x, -2.72f, 0), 0.55f, 15, collectiblesRoot);
            coins.Add(c);
        }
        if (guardianCorrupted != null) bossSprite = guardianCorrupted;
        boss = SpawnSprite("Guardiao do Sudeste", bossSprite, new Vector3(276f, -2.03f, 0), 1.8f, 21, enemiesRoot);
        Sprite novoCristal = Resources.Load<Sprite>("FinalSudeste/Cristal_Sudeste");
        Sprite novoPortal = Resources.Load<Sprite>("FinalSudeste/Portal_Sudeste");
        if (novoCristal != null) crystalSprite = novoCristal;
        if (novoPortal != null) portalSprite = novoPortal;
        crystal = SpawnSprite("Cristal Sudeste", crystalSprite, new Vector3(283f, -2.12f, 0), 1.25f, 22, collectiblesRoot);
        portal = SpawnSprite("Portal de saida", portalSprite, new Vector3(287f, -2.2f, 0), 1.3f, 19, collectiblesRoot);
        AjustarArteFinal(crystal, 1.45f, -2.65f);
        AjustarArteFinal(portal, 3.2f, -3.25f);
        cristalBase = crystal.transform.position;
        crystal.SetActive(false);
        portal.SetActive(false);
        portal.GetComponent<SpriteRenderer>().color = portalInativo;
        if (guardianCorrupted != null) boss.GetComponent<SpriteRenderer>().sprite = guardianCorrupted;
        CreateBarriers();
        bossOriginalScale = boss.transform.localScale; bossOriginalY = boss.transform.position.y;
        PrepararVisualGuardiao();
        foreach (var col in FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
        {
            if (col.gameObject.layer != 8 || !col.gameObject.name.StartsWith("Plataforma elevada")) continue;
            var eff = col.GetComponent<PlatformEffector2D>();
            if (eff == null) eff = col.gameObject.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true; eff.surfaceArc = 160f; col.usedByEffector = true;
        }
        // Preserva as plataformas originais visiveis; evita clones com colisores desalinhados.
        Physics2D.SyncTransforms();
        checkpointPosition = SafeLanding(player.position.x);
        ultimaPosicaoSegura = checkpointPosition;
        CriarCheckpoints();

        ConectarHUD();
        AtualizarHUDNovo();
        started = true;
        AplicarModoTeste();
        previousPlayerX = player.position.x;


    }
    void AplicarModoTeste()
    {
#if UNITY_EDITOR
        if (!testarGuardiao && !testarPortal) return;
        modoTesteAtivo = true;
        defeated = 15;
        foreach (var e in enemies) if (e != null) e.SetActive(false);
        foreach (var b in barriers) if (b != null) b.SetActive(false);
        float x = testarPortal ? 284f : 270f;
        player.position = SafeLanding(x);
        player.linearVelocity = Vector2.zero;
        checkpointPosition = ultimaPosicaoSegura = player.position;
        lastSafeX = x;
        if (testarPortal)
        {
            bossPurified = true;
            entradaFeita = true;
            crystalTaken = true;
            crystal.SetActive(false);
            portal.SetActive(true);
            portal.GetComponent<SpriteRenderer>().color = Color.white;
            boss.transform.position = new Vector3(282f, bossOriginalY, 0f);
            message = "TESTE: portal liberado. Caminhe para a direita.";
        }
        else message = "TESTE: arena do Guardiao.";
        Physics2D.SyncTransforms();
        AtualizarCameraNorte(true);
        AtualizarHUDNovo();
#endif
    }

    readonly float[,] vaosNorte = { { 5, 23 }, { 50, 68 }, { 73, 91 }, { 116, 134 }, { 139, 164 }, { 189, 207 }, { 212, 244 } };
    bool IsGap(float x) { for (int i = 0; i < vaosNorte.GetLength(0); i++) if (x > vaosNorte[i, 0] && x < vaosNorte[i, 1]) return true; return false; }
    void UnificarColisoesPiso(GameObject mapa)
    {
        var blocos = new List<BoxCollider2D>();
        foreach (var c in mapa.GetComponentsInChildren<BoxCollider2D>(false))
            if (c.enabled && !c.isTrigger && c.gameObject.name == "Chao Aventura") blocos.Add(c);
        if (blocos.Count == 0) return;
        var raiz = new GameObject("Colisao continua do piso");
        raiz.transform.SetParent(mapa.transform, true);
        raiz.layer = 8;
        float inicio = 0f;
        for (int i = 0; i <= vaosNorte.GetLength(0); i++)
        {
            float fim = i == vaosNorte.GetLength(0) ? 306f : vaosNorte[i, 0];
            var trecho = new GameObject("Piso continuo " + i);
            trecho.layer = 8;
            trecho.transform.SetParent(raiz.transform, true);
            trecho.transform.position = new Vector3((inicio + fim) * .5f, -4.15f, 0f);
            var c = trecho.AddComponent<BoxCollider2D>();
            c.size = new Vector2((fim - inicio) / Mathf.Abs(trecho.transform.lossyScale.x), 1.8f / Mathf.Abs(trecho.transform.lossyScale.y));
            c.sharedMaterial = blocos[0].sharedMaterial;
            if (i < vaosNorte.GetLength(0)) inicio = vaosNorte[i, 1];
        }
        foreach (var c in blocos) c.enabled = false;
        Physics2D.SyncTransforms();
    }
    void CompletarTerraVisual(GameObject mapa)
    {
        var pedra = Resources.Load<Sprite>("TerrenoSul/Terra_Profunda_SemGrama");
        if (pedra == null) { Debug.LogWarning("NEXA: importe Terra_Profunda_SemGrama como Sprite Single."); return; }
        int total = 0;
        foreach (var r in mapa.GetComponentsInChildren<SpriteRenderer>(false))
        {
            if (r.gameObject.name != "Chao Aventura" || r.GetComponent<BoxCollider2D>() == null || r.sprite == null || !r.enabled) continue;
            // Reaproveita a superficie existente; nao altera a fisica.
            var limites = r.bounds;
            float esquerda = limites.min.x, direita = limites.max.x;
            float topo = limites.min.y + .16f;
            float fundo = -13f;
            if (topo <= fundo) continue;
            var antigos = new List<GameObject>();
            foreach (Transform filho in r.transform)
                if (filho.name.StartsWith("Extensao visual de pedra ")) antigos.Add(filho.gameObject);
            foreach (var antigo in antigos)
            {
                antigo.SetActive(false);
                Destroy(antigo);
            }
            float escala = (direita - esquerda + .012f) / pedra.bounds.size.x;
            float altura = pedra.bounds.size.y * escala;
            if (altura <= .03f) continue;
            float passo = altura - .025f;
            int quantidade = Mathf.Max(1, Mathf.CeilToInt((topo - fundo - altura) / passo) + 1);
            for (int i = 0; i < quantidade; i++)
            {
                var o = new GameObject("Extensao visual de pedra " + i);
                var visual = o.AddComponent<SpriteRenderer>();
                visual.sprite = pedra;
                visual.sharedMaterial = r.sharedMaterial;
                visual.sortingLayerID = r.sortingLayerID;
                visual.sortingOrder = r.sortingOrder - 1;
                o.transform.localScale = new Vector3(escala, escala, 1f);
                o.transform.position = new Vector3(limites.center.x - pedra.bounds.center.x * escala,
                    topo - i * passo - pedra.bounds.max.y * escala, r.transform.position.z);
                o.transform.SetParent(r.transform, true);
            }
            total++;
        }
        Debug.Log("NEXA: acabamento visual aplicado em " + total + " pisos.");
    }
#if UNITY_EDITOR
    [ContextMenu("Restaurar mapa original editavel")]
    void RestaurarMapaOriginal()
    {
        if (Application.isPlaying) return;
        if (GameObject.Find("Norte - Aventura expandida") != null) { Debug.LogWarning("Mapa original ja existe."); return; }
        var manual = GameObject.Find("Cenario_Norte");
        var fundo = GameObject.Find("Amazonia Futurista 1");
        if (fundo == null || (manual != null && fundo.transform.IsChildOf(manual.transform))) { Debug.LogError("NEXA: fundo original precisa estar ativo fora de Cenario_Norte."); return; }
        if (Resources.Load<Sprite>("TerrenoNorte/Chao_Centro") == null || Resources.Load<Sprite>("TerrenoNorte/Plataforma_Media") == null) { Debug.LogError("NEXA: sprites originais ausentes."); return; }
        UnityEditor.Undo.RecordObject(this, "Restaurar mapa Norte");
        ConstruirAventuraNorte();
        var mapa = GameObject.Find("Norte - Aventura expandida");
        if (mapa == null) return;
        UnityEditor.Undo.RegisterCreatedObjectUndo(mapa, "Restaurar mapa Norte");
        if (manual != null) { UnityEditor.Undo.RecordObject(manual, "Desativar mapa anterior"); manual.SetActive(false); }
        endX = 287f;
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif
    void ConstruirAventuraNorte()
    {
        var solo = Resources.Load<Sprite>("TerrenoNorte/Chao_Centro");
        var plat = Resources.Load<Sprite>("TerrenoNorte/Plataforma_Media");
        var terra = Resources.Load<Sprite>("TerrenoNorte/Abismo_Terra");
        var fundo = GameObject.Find("Amazonia Futurista 1");
        if (solo == null || plat == null || fundo == null) { Debug.LogError("Aventura: faltam sprites ou fundo original."); enabled = false; return; }
        var raiz = new GameObject("Norte - Aventura expandida").transform;
        var antigo = GameObject.Find("Terreno Norte - Arte Nova"); if (antigo != null) antigo.SetActive(false);
        var colisoes = GameObject.Find("02 - Chao e plataformas (colisao)"); if (colisoes != null) colisoes.SetActive(false);
        var srFundo = fundo.GetComponent<SpriteRenderer>();
        for (int i = 4; i < 9; i++) { var o = new GameObject("Amazonia expansao " + i); o.transform.SetParent(raiz); o.transform.position = new Vector3(17 + 34 * i, 0, 0); o.transform.localScale = fundo.transform.lossyScale; var r = o.AddComponent<SpriteRenderer>(); r.sprite = srFundo.sprite; r.sortingOrder = srFundo.sortingOrder; r.sortingLayerID = srFundo.sortingLayerID; }
        float inicio = 0;
        for (int i = 0; i <= vaosNorte.GetLength(0); i++)
        {
            float fim = i == vaosNorte.GetLength(0) ? 306 : vaosNorte[i, 0];
            int n = Mathf.CeilToInt((fim - inicio) / 2.4f); float w = (fim - inicio) / n;
            for (int j = 0; j < n; j++) PecaAventura(raiz, solo, inicio + (j + .5f) * w, -3.25f, w, 11, false, true);
            if (i == vaosNorte.GetLength(0)) break;
            float a = vaosNorte[i, 0], b = vaosNorte[i, 1];
            int saltos = Mathf.CeilToInt((b - a) / 3.6f) - 1;
            for (int j = 1; j <= saltos; j++)
            {
                float x = Mathf.Lerp(a, b, (float)j / (saltos + 1)); float y = -2.35f + (i == 0 ? .28f * (j % 2) : .75f * Mathf.Sin(j * 1.5f));
                PecaAventura(raiz, plat, x, y, i == 0 ? 1.65f : 1.4f, 10, true, true);

            }
            if (terra != null)
            {
                int blocos = Mathf.CeilToInt((b - a) / 3f); float largura = (b - a) / blocos;
                for (int k = 0; k < blocos; k++) PecaAventura(raiz, terra, a + (k + .5f) * largura, -3.43f, largura, 0, false, false);
            }
            inicio = b;
        }
        // Plataformas de combate: passagem livre por baixo, saltos e combos por cima.
        foreach (float x in new float[] { 33, 39, 45, 100, 106, 112, 173, 179, 185 })
            PecaAventura(raiz, plat, x, -1.95f, 2.6f, 10, true, true);
        foreach (float x in new float[] { 257, 266, 275 }) PecaAventura(raiz, plat, x, -1.65f, 3f, 10, true, true);
        Physics2D.SyncTransforms();
    }
    void PecaAventura(Transform raiz, Sprite sprite, float x, float topo, float largura, float linha, bool plataforma, bool colisao)
    {
        var o = new GameObject(plataforma ? "Plataforma elevada Aventura" : "Chao Aventura"); o.transform.SetParent(raiz); o.layer = 8;
        var r = o.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingOrder = plataforma ? 12 : colisao ? 10 : 9;
        if (!colisao) r.color = new Color(.48f, .37f, .30f, 1f);
        float escala = largura / sprite.bounds.size.x; float sy = colisao ? escala : 7f / sprite.bounds.size.y;
        o.transform.localScale = new Vector3(escala, sy, 1);
        float superficie = (sprite.rect.height - sprite.pivot.y - linha) / sprite.pixelsPerUnit;
        o.transform.position = new Vector3(x - sprite.bounds.center.x * escala, topo - superficie * sy, 0);
        if (!colisao) return;
        float h = plataforma ? .32f : 1.8f;
        var c = o.AddComponent<BoxCollider2D>(); c.size = new Vector2(largura / escala, h / sy); c.offset = new Vector2(sprite.bounds.center.x, superficie - h / (2 * sy));
        if (plataforma) { var e = o.AddComponent<PlatformEffector2D>(); e.useOneWay = true; e.surfaceArc = 160; c.usedByEffector = true; }
    }
    GameObject SpawnSprite(string name, Sprite sprite, Vector3 pos, float scale, int order, Transform parent)
    {
        GameObject obj = new GameObject(name); obj.transform.SetParent(parent); obj.transform.position = pos; obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingOrder = order; return obj;
    }
    void SpawnEnemy(float x, int index)
    {
        // Horda 1: 5 padrao. Horda 2: 2 padrao + 3 ageis.
        // Horda 3: 1 padrao + 2 ageis + 2 pesados.
        string kind = index < 5 ? "Padrao" : index < 10 ? (index >= 7 ? "Agil" : "Padrao") :
            (index >= 13 ? "Pesado" : index == 11 || index == 12 ? "Agil" : "Padrao");
        // Escala real de jogo de plataforma: altura aproximada de 1,3 a 1,8 unidades.
        // Todos ficam com os pes alinhados ao chao, independentemente da imagem PNG.
        Sprite idleSprite = Resources.Load<Sprite>("GlitchClasses/" + kind + "_Idle");
        float height = kind == "Pesado" ? 1.85f : kind == "Agil" ? 1.30f : 1.55f;
        Sprite visualSprite = idleSprite != null ? idleSprite : glitchSprite;
        float scale = visualSprite != null ? height / (210f / visualSprite.pixelsPerUnit) : .55f;
        float groundY = -3.25f;
        GameObject e = SpawnSprite("Glitch " + kind, visualSprite, new Vector3(x, groundY + height * .57f, 0), scale, 20, enemiesRoot);
        enemyFeet[e] = groundY;
        enemyVertical[e] = 0f;
        AlignEnemy(e);
        enemies.Add(e);
        int hp = kind == "Pesado" ? 8 : kind == "Agil" ? 4 : 5;
        glitchHP[e] = hp; maxHP[e] = hp;
        speedFactor[e] = kind == "Pesado" ? .65f : kind == "Agil" ? 1.7f : 1f;
        warningTime[e] = kind == "Pesado" ? 1.2f : kind == "Agil" ? .48f : .75f;
        damageValue[e] = kind == "Pesado" ? 20 : kind == "Agil" ? 8 : 10;
        glitchAttackTime[e] = Time.time + 2.2f;
        string[] poses = { "Idle", "Correr", "Aviso", "Atacar", "Dano" };
        Sprite[] frames = new Sprite[5];
        for (int i = 0; i < poses.Length; i++) frames[i] = Resources.Load<Sprite>("GlitchClasses/" + kind + "_" + poses[i]);
        classFrames[e] = frames;
        {
            Sprite[][] anim = new Sprite[5][];
            for (int j = 0; j < poses.Length; j++)
            {
                var lista = new List<Sprite>();
                for (int k = 0; k < 20; k++)
                {
                    Sprite quadro = Resources.Load<Sprite>("GlitchClasses/" + kind + "_" + poses[j] + "_" + k.ToString("00"));
                    if (quadro == null) break;
                    lista.Add(quadro);
                }
                anim[j] = lista.ToArray();
            }
            animacoesGlitch[e] = anim;
        }
        if (frames[0] != null) e.GetComponent<SpriteRenderer>().sprite = frames[0];
        AlignEnemy(e);
    }
    Sprite Frame(GameObject e, int idx)
    {
        Sprite[] arr; return classFrames.TryGetValue(e, out arr) && idx < arr.Length && arr[idx] != null ? arr[idx] : glitchFrames[Mathf.Min(idx, glitchFrames.Length - 1)];
    }
    // Reproduz quadros conforme o estado real do inimigo.
    void AnimarGlitch(GameObject e, int estado)
    {
        if (!estadoGlitch.TryGetValue(e, out int anterior) || anterior != estado)
        {
            estadoGlitch[e] = estado;
            inicioGlitch[e] = Time.time;
        }
        Sprite quadro = Frame(e, estado);
        if (animacoesGlitch.TryGetValue(e, out Sprite[][] anim) && anim[estado].Length > 0)
        {
            Sprite[] seq = anim[estado];
            float tempo = Time.time - inicioGlitch[e];
            float fps = maxHP[e] == 8 && estado == 1 ? 7f : maxHP[e] == 8 && estado == 3 ? 8f : estado == 0 ? 5f : estado == 1 ? 12f : estado == 2 ? 4f : estado == 3 ? 16f : 14f;
            int i = Mathf.FloorToInt(tempo * fps);
            quadro = seq[estado < 2 ? i % seq.Length : Mathf.Min(i, seq.Length - 1)];
        }
        if (quadro != null) e.GetComponent<SpriteRenderer>().sprite = quadro;
    }
    readonly float[] entradaArena = { 28f, 96f, 169f };
    readonly float[] saidaArena = { 48f, 114f, 187f };
    int hordaAtual = -1;
    float cenaHorda = -1f;
    Vector3 cameraAntesHorda;
    float zoomAntesHorda;
    readonly float[] gatilhoHorda = { 25f, 93f, 166f };
    bool GlitchLiberado(GameObject e)
    {
        int i = enemies.IndexOf(e);
        return i >= 0 && i / 5 == hordaAtual && cenaHorda < 0f &&
            hordaAtual >= 0 && defeated / 5 == hordaAtual && player.position.x >= entradaArena[hordaAtual];
    }
    void AtualizarHordas()
    {
        int etapa = defeated / 5;
        if (etapa >= 3) { foreach (var b in barriers) b.SetActive(false); return; }
        if (hordaAtual != etapa && player.position.x >= gatilhoHorda[etapa] && grounded)
        {
            hordaAtual = etapa;
            // Somente um checkpoint realmente ativado altera o retorno.

            cenaHorda = 0f;
            if (mainCam != null) { cameraAntesHorda = mainCam.transform.position; zoomAntesHorda = mainCam.orthographicSize; }
            horizontal = currentMoveSpeed = 0f;
            golpePendente = -1f; bufferAtaque = 0f; jumpBuffer = 0f; tempoRecuo = 0f;
            ClearPulse();
            player.linearVelocity = Vector2.zero; player.gravityScale = 0f;
            message = etapa == 0 ? "Cuidado! Glitches Padrao: desvie dos golpes e purifique os cinco!" :
                etapa == 1 ? "Cuidado! Glitches Ageis: eles se aproximam rapidamente!" :
                "Cuidado! Glitches Pesados: pule sobre as ondas de choque!";
        }
        bool ativa = hordaAtual == etapa;
        for (int i = 0; i < barriers.Count; i++) barriers[i].SetActive(i == etapa && ativa);
        if (!ativa) return;
        // Permite refazer o percurso caso o retorno seja anterior a arena.
        // A entrada permanece livre, inclusive depois de retornar ao checkpoint.
        float x = Mathf.Min(player.position.x, saidaArena[etapa] - 1.15f);
        if (x != player.position.x)
        {
            player.position = new Vector2(x, player.position.y);
            player.linearVelocity = new Vector2(0f, player.linearVelocity.y);
            currentMoveSpeed = horizontal = 0f;
        }
    }
    void AtualizarCenaHorda()
    {
        float antes = cenaHorda;
        cenaHorda += Time.deltaTime;
        // Sem tutorial repetido nas hordas da região Sul.
        player.linearVelocity = Vector2.zero;
        if (mainCam != null)
        {
            float centro = (enemyX[hordaAtual * 5] + enemyX[hordaAtual * 5 + 4]) * .5f;
            float t = cenaHorda < 1f ? Mathf.SmoothStep(0f, 1f, cenaHorda) :
                cenaHorda < 3.5f ? 1f : Mathf.SmoothStep(1f, 0f, (cenaHorda - 3.5f) / 1f);
            float zoom = Mathf.Max(zoomAntesHorda, 8f / Mathf.Max(.1f, mainCam.aspect));
            mainCam.orthographicSize = Mathf.Lerp(zoomAntesHorda, zoom, t);
            mainCam.transform.position = Vector3.Lerp(cameraAntesHorda, new Vector3(centro, 0f, -10f), t);
        }
        if (cenaHorda >= 4.5f)
        {
            cenaHorda = -1f; player.gravityScale = originalGravity;
            if (mainCam != null) { mainCam.orthographicSize = zoomAntesHorda; mainCam.transform.position = cameraAntesHorda; }
            for (int i = hordaAtual * 5; i < hordaAtual * 5 + 5; i++) glitchAttackTime[enemies[i]] = Time.time + .6f + (i % 5) * .45f;
            message = "HORDA " + (hordaAtual + 1) + "! Purifique os cinco Glitches!";
        }
    }
    void CreateBarriers()
    {
        foreach (float x in new float[] { 48f, 114f, 187f })
        {
            GameObject o = new GameObject("Barreira da horda");
            o.transform.SetParent(enemiesRoot); o.transform.position = new Vector3(x, -1.5f, 0f);
            barriers.Add(o);
        }
    }
    void Update()
    {
        if (!started) return;
        if (HistoriaAtiva)
        {
            player.linearVelocity = Vector2.zero;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) AvancarHistoria();
            return;
        }
        if (immunity > 0f) immunity -= Time.deltaTime;
        if (sparkRenderer != null) sparkRenderer.color = electricEffectTimer > 0f ?
            (Mathf.FloorToInt(Time.time * 16f) % 2 == 0 ? new Color(1f, .35f, .25f) : Color.white) : Color.white;
        if (sparkAttackCooldown > 0f) sparkAttackCooldown -= Time.deltaTime;
        CastRemaining = Mathf.Max(0f, CastRemaining - Time.deltaTime);
        if (sparkAttackVisual > 0f) sparkAttackVisual -= Time.deltaTime;
        if (electricEffectTimer > 0f) electricEffectTimer -= Time.deltaTime;
        // Recuperacao apos erro: recuo fisico antes de retomar controle.
        if (recoveryTimer > 0f)
        {
            recoveryTimer -= Time.deltaTime;
            horizontal = 0f;
            if (tempoRecuo <= 0f) player.linearVelocity = Vector2.zero;
            if (recoveryTimer <= 0f)
            {
                player.gravityScale = originalGravity;
                immunity = 0f; // O mesmo Glitch deve ser enfrentado novamente.
                if (!quiz) message = bossFight ? "Continue enfrentando o Guardiao!" : "Tente novamente! O Glitch continua bloqueando o caminho.";
            }
            return;
        }
        if (gameOver || finished)
        {
            if (Input.GetKeyDown(KeyCode.R)) UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            return;
        }
        if (quiz)
        {
            tempoQuiz -= Time.unscaledDeltaTime;
            elapsed += Time.deltaTime;
            if (tempoQuiz <= 0f) { Answer(-1); return; }
            for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { Answer(i); break; }
            return;
        }
        if (alvosPulso.Count > 0 && pulse == null && AbrirProximaPerguntaPulso()) return;
        if (pausaImpacto > 0f)
        {
            pausaImpacto -= Time.deltaTime;
            return;
        }
        if (cenaHorda >= 0f) { AtualizarCenaHorda(); return; }
        if (finalNorteTempo >= 0f) { AtualizarFinalNorte(); return; }
        if (entradaBoss > 0f)
        {
            float antes = entradaBoss;
            entradaBoss -= Time.deltaTime;
            if (antes > 1.5f && entradaBoss <= 1.5f)
                AbrirHistoria(new[] { "Narrador", "GuardiaoSudeste/Guardiao_Idle_00", "O Guardião do Sudeste está sob o controle de Bug-X. Enfrente-o e use o conhecimento para libertá-lo!" }, new[] { "Spark", "SparkAnim/Spark_Idle_00", "Não vou desistir de você, Guardião!" });
            player.linearVelocity = Vector2.zero;
            if (mainCam != null) mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, new Vector3(272f, 0f, -10f), Time.deltaTime * 4f);
            if (entradaBoss <= 0f) { player.gravityScale = originalGravity; message = "Desvie dos ataques do Guardiao!"; }
            return;
        }
        elapsed += Time.deltaTime;
        UpdateShots();
        AtualizarOndasPesado();
        if (gameOver) return;
        if (quiz) return;
        horizontal = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        Collider2D body = player.GetComponent<Collider2D>();
        float foot = body != null ? body.bounds.min.y : player.position.y - .51f;
        RaycastHit2D support = Physics2D.Raycast(new Vector2(player.position.x, foot + .08f), Vector2.down, .22f, 1 << 8);
        grounded = support.collider != null && support.normal.y > .65f && player.linearVelocity.y <= .1f;
        if (grounded)
        {
            coyoteTimer = CoyoteTime;
            if (player.position.x > support.collider.bounds.min.x + .35f && player.position.x < support.collider.bounds.max.x - .35f)
                ultimaPosicaoSegura = player.position + Vector2.up * .05f;
        }
        else coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);
        AtualizarCheckpoints();
        AtualizarHordas();
        if (cenaHorda >= 0f) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) jumpBuffer = 0.18f;
        if (jumpBuffer > 0f) jumpBuffer -= Time.deltaTime;
        if (jumpBuffer > 0f && coyoteTimer > 0f)
        {
            player.linearVelocity = new Vector2(player.linearVelocity.x, JumpSpeed);
            jumpBuffer = 0f;
            grounded = false; coyoteTimer = 0f;
        }
        if (horizontal != 0f && sparkAttackVisual <= 0f) facing = Mathf.Sign(horizontal);
        if (sparkRenderer != null) sparkRenderer.flipX = facing < 0f;
        // Pulo variavel: soltar Espaco cedo reduz a altura, segurar aumenta.
        bool holdingJump = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        if (!holdingJump && player.linearVelocity.y > 3f)
            player.linearVelocity = new Vector2(player.linearVelocity.x, Mathf.Lerp(player.linearVelocity.y, 3f, Time.deltaTime * 13f));
        player.gravityScale = player.linearVelocity.y < -.5f ? originalGravity * 1.42f : originalGravity;
        if (player.position.y < -8f)
        {
            golpePendente = -1f;
            energy = Mathf.Max(0, energy - 10); player.position = checkpointPosition; ultimaPosicaoSegura = checkpointPosition; previousPlayerX = player.position.x; player.linearVelocity = Vector2.zero;
            currentMoveSpeed = 0f; horizontal = 0f; jumpBuffer = 0f; coyoteTimer = 0f; immunity = 1f;
            tempoRecuo = 0f; bufferAtaque = 0f; sparkAttackVisual = 0f;
            ClearPulse();
            // Reorganiza os sobreviventes nos pontos originais, sem restaurar HP
            // nem ressuscitar inimigos ja purificados.
            glitchesAlertados.Clear();
            for (int i = 0; i < enemies.Count; i++)
            {
                GameObject e = enemies[i];
                if (e == null || !e.activeSelf) continue;
                windup.Remove(e); impactosPesado.Remove(e); recuosGlitch.Remove(e); poseUntil.Remove(e);
                enemyFeet[e] = -3.25f; enemyVertical[e] = 0f;
                e.transform.position = new Vector3(enemyX[i], e.transform.position.y, e.transform.position.z);
                glitchAttackTime[e] = Time.time + 1f + (i % 5) * .35f;
                AlignEnemy(e);
            }
            Physics2D.SyncTransforms();
            message = "Cuidado com os buracos! -10 de energia."; if (energy == 0) Lose();
            return;
        }
        foreach (GameObject c in coins)
            if (c != null && c.activeSelf && Vector2.Distance(player.position, c.transform.position) < 0.95f) { c.SetActive(false); money++; }
        if (gameOver) return;
        UpdatePurificationPulse();
        if (quiz || pulse != null || alvosPulso.Count > 0) return;
        if (Input.GetKeyDown(KeyCode.K) && pulseCharges > 0 && pulse == null && defeated < 15)
        {
            LaunchPurificationPulse();
            if (pulse != null) return;
        }
        // J inicia um golpe. O dano acontece apenas no instante de contato.
        if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0) || (CombateArcadeAtivo && Input.GetKey(KeyCode.J))) bufferAtaque = .20f;
        else bufferAtaque = Mathf.Max(0f, bufferAtaque - Time.deltaTime);
        if (bufferAtaque > 0f && sparkAttackCooldown <= 0f && tempoRecuo <= 0f && CastRemaining <= 0f)
        {
            bufferAtaque = 0f;
            golpeAereo = !grounded;
            combo = golpeAereo ? 3 : (Time.time - lastPunch < .85f ? combo % 3 + 1 : 1);
            lastPunch = Time.time;
            direcaoGolpe = facing;
            sparkAttackCooldown = CombateArcadeAtivo ? (combo == 3 ? .34f : .24f) : (combo == 3 ? .44f : .30f);
            sparkAttackVisual = sparkAttackCooldown;
            golpePendente = CombateArcadeAtivo ? (combo == 3 ? .11f : .075f) : (combo == 3 ? .15f : .10f);
        }
        if (golpePendente >= 0f)
        {
            golpePendente -= Time.deltaTime;
            if (golpePendente <= 0f)
            {
                golpePendente = -1f;
                ResolverGolpeSpark();
            }
        }
        if (quiz) return;
        for (int i = 0; i < enemies.Count && !quiz; i++)
        {
            GameObject e = enemies[i]; if (e == null || !e.activeSelf) continue;
            if (!GlitchLiberado(e)) { AnimarGlitch(e, 0); continue; }
            float xAntes = e.transform.position.x;
            MoveEnemyPlatform(e);
            bool correu = Mathf.Abs(e.transform.position.x - xAntes) > .00001f;
            float dx = player.position.x - e.transform.position.x;
            float dy = Mathf.Abs(player.position.y - e.transform.position.y);
            SpriteRenderer er = e.GetComponent<SpriteRenderer>();
            if (!PodePerseguirGlitch(e))
            {
                windup.Remove(e); impactosPesado.Remove(e);
                if (er != null) er.color = Color.white;
                AnimarGlitch(e, 0);
                continue;
            }
            // Os inimigos olham para o Spark, como em jogos de plataforma.
            if (er != null && Mathf.Abs(dx) > .12f) er.flipX = dx < 0f;
            if (poseUntil.TryGetValue(e, out float until) && Time.time < until)
            {
                if (estadoGlitch.TryGetValue(e, out int pose)) AnimarGlitch(e, pose);
                continue;
            }
            // 0.7s de aviso amarelo/roxo ANTES do golpe.
            if (windup.ContainsKey(e))
            {
                float remain = windup[e] - Time.time;
                AnimarGlitch(e, 2);
                if (er != null) er.color = Mathf.FloorToInt(Time.time * 12f) % 2 == 0 ? new Color(1f, .6f, .45f) : Color.white;
                if (remain <= 0f)
                {
                    windup.Remove(e);
                    // Golpe corpo a corpo: sem projetil e sem pergunta ao receber dano.
                    float hitRange = maxHP[e] == 8 ? 2.1f : (maxHP[e] == 4 ? 1.45f : 1.15f);
                    if (maxHP[e] == 8)
                    {
                        impactosPesado[e] = Time.time + .25f;
                    }
                    else if (Mathf.Abs(player.position.x - e.transform.position.x) < hitRange &&
                        EnemyVerticalContact(e) && ClearBetween(e) && immunity <= 0f)
                    {
                        energy = Mathf.Max(0, energy - damageValue[e]);
                        ReagirAoDano(e.transform.position.x);
                        immunity = 0.8f;
                        electricEffectTimer = 0.3f;
                        message = "Golpe do Glitch! -" + damageValue[e] + " energia. Desvie do aviso!";
                        if (energy <= 0) Lose();
                    }
                    if (er != null) er.color = Color.white;
                    AnimarGlitch(e, 3);
                    if (maxHP[e] != 8) FeedbackGlitch(e, new Color(1f, .45f, .2f), false);
                    poseUntil[e] = Time.time + (maxHP[e] == 8 ? .85f : .32f);
                    glitchAttackTime[e] = Time.time + 2.35f;
                }
                continue;
            }
            if (er != null) er.color = Color.white;
            AnimarGlitch(e, correu ? 1 : 0);
            if (Mathf.Abs(dx) < (maxHP[e] == 8 ? 2.1f : maxHP[e] == 4 ? 1.45f : enemyAttackRange) && EnemyVerticalContact(e) && ClearBetween(e) && Time.time >= glitchAttackTime[e])
                windup[e] = Time.time + warningTime[e];
        }
        // Guardiao tem combate proprio, exaustao e ritual; nunca pergunta por proximidade.
        if (defeated >= 15 && boss != null && boss.activeSelf && !bossPurified) UpdateBoss();
        previousPlayerX = player.position.x;
        if (crystal != null && crystal.activeSelf && Vector2.Distance(player.position, crystal.transform.position) < 1.35f)
        { crystal.SetActive(false); crystalTaken = true; message = "Cristal Sudeste recuperado! Alcance o portal."; }
        if (crystalTaken && portal.activeSelf && Mathf.Abs(player.position.x - portal.transform.position.x) < 1.1f && Mathf.Abs(player.position.y - portal.transform.position.y) < 1.8f) Win();
        AtualizarCameraNorte(false);
    }
    // Usa o corpo fisico do Spark e um corpo logico do inimigo,
    // sem incluir margens transparentes ou efeitos do PNG.
    bool EmAlcanceCorporal(GameObject alvo, float altura, float meiaLargura)
    {
        Collider2D corpo = player.GetComponent<Collider2D>();
        Bounds limites = corpo != null ? corpo.bounds : new Bounds(player.position, new Vector3(.7f, 1f, 0f));
        float pes = enemyFeet.TryGetValue(alvo, out float y) ? y : alvo.transform.position.y - altura * .5f;
        float dx = (alvo.transform.position.x - limites.center.x) * direcaoGolpe;
        float distancia = Mathf.Max(0f, dx - limites.extents.x - meiaLargura);
        float alcance = combo == 3 ? Mathf.Min(alcanceChute, .48f) : Mathf.Min(alcanceSoco, .35f);
        if (dx < -.12f || distancia > alcance || !ClearBetween(alvo)) return false;
        if (golpeAereo)
            return limites.min.y <= pes + altura + .25f && limites.center.y >= pes + altura * .35f && limites.max.y >= pes;
        return limites.min.y < pes + altura && limites.max.y > pes && Mathf.Abs(limites.center.y - (pes + altura * .5f)) < .65f;
    }

    void ResolverGolpeSpark()
    {
        GameObject alvo = null;
        float melhor = float.MaxValue;
        foreach (GameObject e in enemies)
        {
            if (e == null || !e.activeSelf || !GlitchLiberado(e)) continue;
            float altura = maxHP[e] == 8 ? 1.85f : maxHP[e] == 4 ? 1.30f : 1.55f;
            if (!EmAlcanceCorporal(e, altura, maxHP[e] == 8 ? .42f : .30f)) continue;
            float d = Vector2.Distance(player.position, e.transform.position);
            if (d < melhor) { melhor = d; alvo = e; }
        }
        if (alvo != null)
        {
            glitchHP[alvo] = Mathf.Max(0, glitchHP[alvo] - 1);
            bool protegido = glitchHP[alvo] > 0 && (windup.ContainsKey(alvo) || impactosPesado.ContainsKey(alvo) || (estadoGlitch.TryGetValue(alvo, out int poseAtual) && poseAtual == 3 && poseUntil.TryGetValue(alvo, out float fimPose) && Time.time < fimPose));
            FeedbackGlitch(alvo, combo == 3 ? Color.yellow : Color.cyan, combo == 3);
            if (protegido) { message = "Glitch resistente! Vida: " + glitchHP[alvo]; return; }
            windup.Remove(alvo);
            impactosPesado.Remove(alvo);
            estadoGlitch.Remove(alvo);
            AnimarGlitch(alvo, 4);
            alvo.GetComponent<SpriteRenderer>().color = Color.white;
            poseUntil[alvo] = Time.time + .30f;
            if (glitchHP[alvo] > 0)
            {
                recuosGlitch[alvo] = direcaoGolpe * (combo == 3 ? 3.4f : 1.7f) * (maxHP[alvo] == 8 ? .55f : 1f);
                pausaImpacto = combo == 3 ? .045f : .025f;
            }
            if (glitchHP[alvo] == 0) { activeEnemy = alvo; bossFight = false; OpenQuestion(); }
            else message = "Golpe no Glitch! Energia inimiga: " + glitchHP[alvo] + "/" + maxHP[alvo];
        }
        else if (defeated >= 15 && boss != null && boss.activeSelf && entradaFeita && !bossPurified && !bossFinalRitual && AlcanceSparkBoss())
            HitBoss();
    }

    // Movimento vertical dos Glitches independente do tamanho dos sprites.
    void AlignEnemy(GameObject e)
    {
        var sr = e.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        float height = maxHP.ContainsKey(e) ? (maxHP[e] == 8 ? 1.85f : maxHP[e] == 4 ? 1.30f : 1.55f) : 1.55f;
        float scale = height * sr.sprite.pixelsPerUnit / 210f;
        e.transform.localScale = Vector3.one * scale;
        Vector3 p = e.transform.position;
        float margemPe = 8f;
        if (maxHP.TryGetValue(e, out int hp) && hp == 8)
        {
            // Margens inferiores medidas nos PNGs do pacote Pesado (320 x 256).
            string nome = sr.sprite.name;
            margemPe = nome.Contains("Aviso_00") || nome == "Pesado_Aviso" ? 23f :
                nome.Contains("Idle") ? 11f : nome.Contains("Atacar_00") || nome.Contains("Aviso") ? 8f :
                nome.Contains("Atacar_02") ? 10f : 9f;
        }
        p.y = enemyFeet[e] + (sr.sprite.pivot.y - margemPe) / sr.sprite.pixelsPerUnit * e.transform.lossyScale.y;
        e.transform.position = p;
    }
    void LateUpdate()
    {
        AtualizarHUDNovo();
        AtualizarPerguntasCanvas();
        if (!started) return;
        foreach (var e in enemies) if (e != null && e.activeSelf && enemyFeet.ContainsKey(e)) AlignEnemy(e);
        AnimarGuardiao();
    }
    bool ClearBetween(GameObject e)
    {
        return Physics2D.Linecast(player.position, e.transform.position, 1 << 8).collider == null;
    }
    float EnemyStopDistance(GameObject e) => maxHP[e] == 5 ? .85f : 1.3f;
    bool EnemyVerticalContact(GameObject e)
    {
        Collider2D body = player.GetComponent<Collider2D>();
        Bounds b = body != null ? body.bounds : new Bounds(player.position, new Vector3(.7f, 1f, 0f));
        float feet = enemyFeet[e];
        float height = maxHP[e] == 8 ? 1.85f : maxHP[e] == 4 ? 1.30f : 1.55f;
        return b.min.y < feet + height * .8f && b.max.y > feet + .15f;
    }
    // O impacto ocorre no terceiro quadro da martelada. A onda percorre o solo.
    readonly Dictionary<GameObject, float> impactosPesado = new Dictionary<GameObject, float>();
    class OndaPesado { public GameObject visual; public float x, y, lado, distancia; }
    readonly List<OndaPesado> ondasPesado = new List<OndaPesado>();
    Sprite spriteOndaPesado;
    void CriarOndasPesado(GameObject e)
    {
        float y = enemyFeet[e];
        if (Physics2D.Raycast(new Vector2(e.transform.position.x, y + .08f), Vector2.down, .2f, 1 << 8).collider == null) return;
        if (spriteOndaPesado == null)
        {
            var tex = new Texture2D(32, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int x = 0; x < 32; x++) for (int j = 0; j < 16; j++)
                {
                    float h = 2f + 10f * Mathf.Abs(Mathf.Sin(x * Mathf.PI / 16f));
                    tex.SetPixel(x, j, Mathf.Abs(j - h) < 1.6f ? new Color(1f, .3f, 1f, 1f) : Color.clear);
                }
            tex.Apply(); spriteOndaPesado = Sprite.Create(tex, new Rect(0, 0, 32, 16), new Vector2(.5f, 0f), 32f);
        }
        foreach (float lado in new float[] { -1f, 1f })
        {
            var obj = SpawnSprite("Onda de choque", spriteOndaPesado, new Vector3(e.transform.position.x, y, 0), 1f, 30, enemiesRoot);
            ondasPesado.Add(new OndaPesado { visual = obj, x = e.transform.position.x, y = y, lado = lado });
        }
    }
    void LimparOndasPesado()
    {
        foreach (var o in ondasPesado) if (o.visual != null) Destroy(o.visual);
        ondasPesado.Clear(); impactosPesado.Clear();
    }
    void AtualizarOndasPesado()
    {
        foreach (var e in new List<GameObject>(impactosPesado.Keys))
        {
            if (e == null || !e.activeSelf) { impactosPesado.Remove(e); continue; }
            if (Time.time >= impactosPesado[e]) { impactosPesado.Remove(e); CriarOndasPesado(e); }
        }
        var corpo = player.GetComponent<Collider2D>();
        float pe = corpo != null ? corpo.bounds.min.y : player.position.y - .51f;
        for (int i = ondasPesado.Count - 1; i >= 0; i--)
        {
            var o = ondasPesado[i]; float anterior = o.x;
            float passo = Mathf.Min(6f * Time.deltaTime, 4.5f - o.distancia);
            o.x += o.lado * passo; o.distancia += passo;
            var solo = Physics2D.Raycast(new Vector2(o.x, o.y + .15f), Vector2.down, .3f, 1 << 8);
            if (solo.collider == null || IsGap(o.x) || o.distancia >= 4.5f)
            {
                Destroy(o.visual); ondasPesado.RemoveAt(i); continue;
            }
            o.visual.transform.position = new Vector3(o.x, o.y, 0);
            if (player.position.x >= Mathf.Min(anterior, o.x) - .5f && player.position.x <= Mathf.Max(anterior, o.x) + .5f && Mathf.Abs(pe - o.y) < .28f && immunity <= 0f)
            {
                energy = Mathf.Max(0, energy - 20); immunity = .8f; electricEffectTimer = .3f;
                ReagirAoDano(player.position.x - o.lado);
                message = "Terremoto! -20 energia. Pule sobre a onda!";
                Destroy(o.visual); ondasPesado.RemoveAt(i);
                if (energy == 0) { Lose(); return; }
            }
        }
    }
    // Reserva uma faixa livre de 2.5 unidades em cada margem dos abismos.
    bool FaixaLivreGlitch(float x)
    {
        return (x >= 28f && x <= 48f) || (x >= 96f && x <= 114f) || (x >= 169f && x <= 187f);
    }
    int TrechoNorte(float x)
    {
        if (IsGap(x)) return -1;
        int trecho = 0; for (int i = 0; i < vaosNorte.GetLength(0); i++) if (x >= vaosNorte[i, 1]) trecho++; return trecho;
    }
    readonly HashSet<GameObject> glitchesAlertados = new HashSet<GameObject>();
    const float RaioAlertaGlitch = 8f;
    bool PodePerseguirGlitch(GameObject e)
    {
        if (!GlitchLiberado(e)) return false;
        float x = player.position.x;
        if (TrechoNorte(x) != TrechoNorte(e.transform.position.x) || IsGap(x)) return false;
        // Na chegada, espera o Spark pousar antes de atacar ou perseguir.
        if (!FaixaLivreGlitch(x)) return false;
        if (!glitchesAlertados.Contains(e) && Mathf.Abs(x - e.transform.position.x) <= RaioAlertaGlitch)
            glitchesAlertados.Add(e);
        return glitchesAlertados.Contains(e);
    }
    void MoveEnemyPlatform(GameObject e)
    {
        float x = e.transform.position.x, feet = enemyFeet[e], v = enemyVertical[e];
        float dx = player.position.x - x;
        bool near = PodePerseguirGlitch(e);
        bool busy = windup.ContainsKey(e) || (poseUntil.TryGetValue(e, out float until) && Time.time < until);
        var ground = Physics2D.Raycast(new Vector2(x, feet + .08f), Vector2.down, .18f, 1 << 8);
        bool onGround = ground.collider != null && v <= 0f;
        if (onGround) { feet = ground.point.y; v = 0f; }
        if (recuosGlitch.TryGetValue(e, out float recuo))
        {
            float nx = x + recuo * Time.deltaTime;
            if (onGround && FaixaLivreGlitch(nx) && !IsGap(nx - .45f) && !IsGap(nx + .45f) && !IsGap(nx) &&
                Physics2D.Raycast(new Vector2(nx, feet + .12f), Vector2.down, .25f, 1 << 8).collider != null)
                x = nx;
            recuo = Mathf.MoveTowards(recuo, 0f, 14f * Time.deltaTime);
            if (Mathf.Abs(recuo) < .01f) recuosGlitch.Remove(e); else recuosGlitch[e] = recuo;
        }
        if (near && !busy)
        {
            // So persegue verticalmente quando Spark esta apoiado numa plataforma superior.
            if (onGround && grounded && maxHP[e] != 8 && Mathf.Abs(dx) > 1.1f)
            {
                Collider2D corpoSpark = player.GetComponent<Collider2D>();
                float peSpark = corpoSpark != null ? corpoSpark.bounds.min.y : player.position.y - .51f;
                var plataforma = Physics2D.Raycast(new Vector2(player.position.x, peSpark + .08f), Vector2.down, .22f, 1 << 8);
                if (plataforma.collider != null && plataforma.collider.gameObject.name.StartsWith("Plataforma elevada") &&
                    plataforma.point.y > feet + .65f && plataforma.point.y < feet + 1.8f && Mathf.Abs(dx) < 2.5f)
                    v = 11f;
            }
            if (Mathf.Abs(dx) > EnemyStopDistance(e) || v > 0f)
            {
                float next = x + Mathf.Sign(dx) * Mathf.Min(Mathf.Max(0f, Mathf.Abs(dx) - EnemyStopDistance(e)), 1.85f * speedFactor[e] * Time.deltaTime);
                bool livre = true;
                foreach (var outro in enemies)
                {
                    if (outro == e || outro == null || !outro.activeSelf) continue;
                    if (Mathf.Abs(enemyFeet[outro] - feet) < .65f && Mathf.Abs(next - outro.transform.position.x) < .75f && Mathf.Abs(next - outro.transform.position.x) < Mathf.Abs(x - outro.transform.position.x)) { livre = false; break; }
                }
                if (livre && FaixaLivreGlitch(next) && !IsGap(next) && !IsGap(next - .45f) && !IsGap(next + .45f)) x = next;
            }
        }
        if (!onGround || v > 0f)
        {
            v -= 30f * Time.deltaTime;
            float next = feet + v * Time.deltaTime;
            if (v <= 0f)
            {
                var hit = Physics2D.Raycast(new Vector2(x, feet + .03f), Vector2.down, Mathf.Max(.04f, feet - next + .04f), 1 << 8);
                if (hit.collider != null) { next = hit.point.y; v = 0f; }
            }
            feet = next;
        }
        if (feet < -7f) { x = enemyX[enemies.IndexOf(e)]; feet = -3.25f; v = 0f; }
        enemyFeet[e] = feet; enemyVertical[e] = v;
        e.transform.position = new Vector3(x, e.transform.position.y, e.transform.position.z);
        AlignEnemy(e);
    }
    void ClearPulse()
    {
        if (pulse != null) Destroy(pulse);
        pulse = null;
    }
    void LaunchPurificationPulse()
    {
        if (hordaAtual < 0 || hordaAtual >= entradaArena.Length || cenaHorda >= 0f || defeated / 5 != hordaAtual) return;
        if (player.position.x < gatilhoHorda[hordaAtual] || player.position.x > saidaArena[hordaAtual]) return;
        alvosPulso.Clear();
        // O projétil só registra inimigos quando cruza seu corpo.
        pulseCharges--; CastRemaining = .32f; sparkAttackCooldown = .32f;
        pulseDirection = facing < 0f ? -1f : 1f; pulseLife = 24f / 22f;
        pulse = new GameObject("Pulso de Purificacao");
        pulse.transform.position = player.position + new Vector2(0f, .1f);
        SpriteRenderer sr = pulse.AddComponent<SpriteRenderer>(); sr.sortingOrder = 35;
        sr.sprite = Resources.Load<Sprite>("SparkAnim/Pulso");
        if (sr.sprite == null) { var tex = new Texture2D(32, 32); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)); tex.SetPixel(x, y, d < 8 ? Color.white : d < 14 ? new Color(.1f, .8f, 1f, 1f - d / 18f) : Color.clear); } tex.Apply(); sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 64f); }
        pulse.transform.localScale = Vector3.one * (.55f / Mathf.Max(.01f, sr.sprite.bounds.size.y));
        message = "Pulso de purificacao! Cargas: " + pulseCharges + "/3";
    }
    bool AbrirProximaPerguntaPulso()
    {
        while (alvosPulso.Count > 0)
        {
            GameObject e = alvosPulso.Dequeue();
            if (e == null || !e.activeInHierarchy) continue;
            ClearPulse(); activeEnemy = e; bossFight = false; glitchHP[e] = 0;
            windup.Remove(e); impactosPesado.Remove(e);
            perguntaPulso = true;
            OpenQuestion();
            return true;
        }
        return false;
    }
    void UpdatePurificationPulse()
    {
        if (pulse == null) return;
        float dt = Mathf.Min(Time.deltaTime, pulseLife);
        Vector3 antes = pulse.transform.position;
        Vector3 depois = antes + Vector3.right * pulseDirection * 22f * dt;
        // Varredura contínua: não depende de Collider2D nos Glitches.
        float minX = Mathf.Min(antes.x, depois.x) - .28f;
        float maxX = Mathf.Max(antes.x, depois.x) + .28f;
        var atingidos = new List<GameObject>();
        for (int i = 0; i < enemies.Count; i++)
        {
            GameObject e = enemies[i];
            if (e == null || !e.activeInHierarchy || i / 5 != hordaAtual || alvosPulso.Contains(e)) continue;
            float pes = enemyFeet.TryGetValue(e, out float y) ? y : e.transform.position.y - .7f;
            float altura = i >= 13 ? 1.85f : (i >= 7 && i <= 9 || i == 11 || i == 12) ? 1.30f : 1.55f;
            float x = e.transform.position.x;
            if (x + .45f >= minX && x - .45f <= maxX && antes.y + .28f >= pes && antes.y - .28f <= pes + altura)
                atingidos.Add(e);
        }
        atingidos.Sort((a, b) => (pulseDirection * a.transform.position.x).CompareTo(pulseDirection * b.transform.position.x));
        if (atingidos.Count > 0)
        {
            alvosPulso.Enqueue(atingidos[0]);
            ClearPulse();
            AbrirProximaPerguntaPulso();
            return;
        }
        pulse.transform.position = depois;
        pulseLife -= dt;
        if (pulseLife <= 0f) ClearPulse();
    }
    // Mantem a camera dentro do fundo ilustrado (x = 0 a 136).
    void AtualizarCameraNorte(bool imediato)
    {
        if (mainCam == null || player == null) return;
        float meiaTela = mainCam.orthographicSize * mainCam.aspect;
        float minimo = Mathf.Max(9f, meiaTela);
        float maximo = Mathf.Min(296f, 306f - meiaTela);
        float x = minimo <= maximo ? Mathf.Clamp(player.position.x + 3f, minimo, maximo) : 153f;
        Vector3 alvo = new Vector3(x, 0f, -10f);
        Vector3 pos = imediato ? alvo : Vector3.Lerp(mainCam.transform.position, alvo, Time.deltaTime * 5f);
        pos.x = minimo <= maximo ? Mathf.Clamp(pos.x, minimo, maximo) : 153f;
        if (!imediato && CombateArcadeAtivo && Time.time < tremorBossAte)
            pos.y += Mathf.Sin(Time.time * 105f) * tremorBossForca * Mathf.Clamp01((tremorBossAte - Time.time) / .16f);
        mainCam.transform.position = pos;
    }

    // Quando o centro do corpo passa da borda, libera o apoio residual
    // do colisor. Nao interfere em pulos ascendentes nem nas plataformas altas.
    void CorrigirBordasNorte()
    {
        Collider2D corpo = player.GetComponent<Collider2D>();
        if (corpo == null) return;
        Bounds b = corpo.bounds;
        if (b.min.x < 0f)
        {
            player.position += Vector2.right * (-b.min.x + .01f);
            if (player.linearVelocity.x < 0f) player.linearVelocity = new Vector2(0f, player.linearVelocity.y);
            if (currentMoveSpeed < 0f) currentMoveSpeed = 0f;
            return;
        }
        if (player.linearVelocity.y > .1f || Mathf.Abs(b.min.y + 3.25f) > .12f) return;
        float x = b.center.x;
        // As plataformas novas possuem colisores alinhados; nao deslocar Spark sobre os vaos.

    }

    void FixedUpdate()
    {
        if (!started) return;
        if (player != null && tempoRecuo > 0f && !quiz && !gameOver && !finished && !HistoriaAtiva && cenaHorda < 0f && entradaBoss <= 0f && finalNorteTempo < 0f)
        {
            tempoRecuo = Mathf.Max(0f, tempoRecuo - Time.fixedDeltaTime);
            float vx = LimitarMovimentoCorporal(recuoSpark);
            if (recoveryTimer > 0f && IsGap(player.position.x + vx * Time.fixedDeltaTime + Mathf.Sign(vx) * .55f)) vx = 0f;
            player.linearVelocity = new Vector2(vx, recoveryTimer > 0f ? 0f : player.linearVelocity.y);
            currentMoveSpeed = tempoRecuo > 0f ? vx : 0f;
            return;
        }
        if (player != null && !HistoriaAtiva && cenaHorda < 0f && finalNorteTempo < 0f && entradaBoss <= 0f && !quiz && recoveryTimer <= 0f && !gameOver && !finished)
        {
            CorrigirBordasNorte();
            if (pausaImpacto > 0f && grounded)
            {
                player.linearVelocity = new Vector2(0f, player.linearVelocity.y);
                return;
            }
            float target = horizontal * Mathf.Max(5.5f, velocidadeSpark);
            if (CombateBossAtivo) target *= 1.18f;
            if (sparkAttackVisual > 0f && grounded) target *= CombateArcadeAtivo ? .90f : .65f;
            if (tempoRecuo > 0f)
            {
                tempoRecuo -= Time.fixedDeltaTime;
                target = recuoSpark;
            }
            currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, target, (horizontal == 0f ? Deceleration : Acceleration) * Time.fixedDeltaTime);
            currentMoveSpeed = LimitarMovimentoCorporal(currentMoveSpeed);
            player.linearVelocity = new Vector2(currentMoveSpeed, player.linearVelocity.y);
        }
        else if (player != null && (HistoriaAtiva || cenaHorda >= 0f || entradaBoss > 0f || quiz || recoveryTimer > 0f || gameOver || finished)) player.linearVelocity = Vector2.zero;
    }
    // Bloqueio horizontal por corpos logicos, sem colisor que atrapalhe o pulo.
    float LimitarMovimentoCorporal(float velocidade)
    {
        if (Mathf.Abs(velocidade) < .001f) return 0f;
        Collider2D corpo = player.GetComponent<Collider2D>();
        Bounds b = corpo != null ? corpo.bounds : new Bounds(player.position, new Vector3(.7f, 1f, 0f));
        float lado = Mathf.Sign(velocidade);
        float passo = Mathf.Abs(velocidade) * Time.fixedDeltaTime;
        foreach (GameObject e in enemies)
        {
            if (e == null || !e.activeSelf || !GlitchLiberado(e)) continue;
            float altura = maxHP[e] == 8 ? 1.85f : maxHP[e] == 4 ? 1.30f : 1.55f;
            float largura = maxHP[e] == 8 ? .42f : .30f;
            float pes = enemyFeet[e];
            if (b.min.y >= pes + altura * .8f || b.max.y <= pes + .15f) continue;
            float dx = (e.transform.position.x - b.center.x) * lado;
            if (dx < 0f) continue;
            passo = Mathf.Min(passo, Mathf.Max(0f, dx - b.extents.x - largura));
        }
        if (entradaFeita && boss != null && !bossPurified && boss.activeSelf && b.min.y < soloBoss + 2.7f && b.max.y > soloBoss)
        {
            float dx = (boss.transform.position.x - b.center.x) * lado;
            if (dx >= 0f) passo = Mathf.Min(passo, Mathf.Max(0f, dx - b.extents.x - .8f));
        }
        return lado * passo / Time.fixedDeltaTime;
    }
    void ReagirAoDano(float origemX)
    {
        golpePendente = -1f;
        bufferAtaque = 0f;
        sparkAttackVisual = 0f;
        sparkAttackCooldown = Mathf.Max(sparkAttackCooldown, .25f);
        recuoSpark = (player.position.x >= origemX ? 1f : -1f) * 5.5f;
        tempoRecuo = .24f;
        jumpBuffer = 0f;
        electricEffectTimer = .45f;
        CriarFaiscasDano();
        currentMoveSpeed = recuoSpark;
    }
    void CriarFaiscasDano()
    {
        if (player == null) return;
        StartCoroutine(FaiscasDanoRotina());
    }
    System.Collections.IEnumerator FaiscasDanoRotina()
    {
        GameObject raiz = new GameObject("Spark - Faiscas de dano");
        raiz.transform.SetParent(transform, false);
        var pontos = new LineRenderer[14];
        var pos = new Vector3[14];
        var vel = new Vector3[14];
        Material mat = new Material(Shader.Find("Sprites/Default"));
        for (int i = 0; i < pontos.Length; i++)
        {
            var obj = new GameObject("Faisca"); obj.transform.SetParent(raiz.transform);
            var linha = obj.AddComponent<LineRenderer>(); pontos[i] = linha;
            linha.sharedMaterial = mat; linha.useWorldSpace = true; linha.positionCount = 2;
            linha.sortingOrder = sparkRenderer != null ? sparkRenderer.sortingOrder + 5 : 50;
            if (sparkRenderer != null) linha.sortingLayerID = sparkRenderer.sortingLayerID;
            linha.startWidth = .055f; linha.endWidth = .012f;
            linha.startColor = i % 3 == 0 ? Color.white : new Color(1f, .85f, .15f);
            linha.endColor = new Color(1f, .35f, .05f, .7f);
            pos[i] = player.transform.position + new Vector3(0f, .15f, 0f);
            float ang = i * Mathf.PI * 2f / pontos.Length;
            vel[i] = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(2f, 4f);
        }
        float t = 0f;
        while (t < .45f)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            for (int i = 0; i < pontos.Length; i++)
            {
                pos[i] += vel[i] * dt; vel[i] += Vector3.down * (5f * dt);
                pontos[i].SetPosition(0, pos[i]); pontos[i].SetPosition(1, pos[i] - vel[i].normalized * .16f);
                pontos[i].startWidth = .055f * Mathf.Clamp01(1f - t / .45f);
            }
            yield return null;
        }
        Destroy(raiz); Destroy(mat);
    }
    void FireShot(GameObject enemy)
    {
        if (enemy == null || !enemy.activeSelf || quiz) return;
        Vector2 origin = (Vector2)enemy.transform.position + new Vector2(0, .15f);
        // O projetil e sempre HORIZONTAL: mira apenas esquerda/direita no disparo.
        // Nao recalcula a direcao durante o voo, portanto nunca persegue o Spark.
        float side = player.position.x >= enemy.transform.position.x ? 1f : -1f;
        Vector2 direction = new Vector2(side, 0f);
        GameObject obj = new GameObject("Projetil do Glitch - desvie!");
        obj.transform.position = origin;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>(); sr.sortingOrder = 31;
        // Visual proprio do projetil, sem depender de materiais ou prefabs.
        Texture2D tex = new Texture2D(12, 12, TextureFormat.RGBA32, false); tex.filterMode = FilterMode.Point;
        Color32[] pixels = new Color32[144];
        for (int y = 0; y < 12; y++) for (int x = 0; x < 12; x++)
            {
                float d = (x - 5.5f) * (x - 5.5f) + (y - 5.5f) * (y - 5.5f);
                pixels[y * 12 + x] = d < 12 ? new Color32(255, 130, 255, 255) : d < 29 ? new Color32(177, 29, 242, 255) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(pixels); tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 12, 12), new Vector2(.5f, .5f), 12f);
        shots.Add(new EnergyShot { visual = obj, source = enemy, velocity = direction * 6.7f, lifetime = 2.5f });
        if (Frame(enemy, 3) != null) enemy.GetComponent<SpriteRenderer>().sprite = Frame(enemy, 3);
    }
    void UpdateShots()
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            EnergyShot shot = shots[i];
            if (shot.visual == null) { shots.RemoveAt(i); continue; }
            shot.visual.transform.position += (Vector3)(shot.velocity * Time.deltaTime);
            shot.lifetime -= Time.deltaTime;
            if (immunity <= 0f && Vector2.Distance(shot.visual.transform.position, player.position) < .65f)
            {
                Destroy(shot.visual); shots.RemoveAt(i);
                // A pergunta so abre quando o projetil realmente toca o Spark.
                GameObject closest = null; float best = float.MaxValue;
                foreach (GameObject e in enemies) if (e != null && e.activeSelf)
                    { float dist = Vector2.Distance(e.transform.position, player.position); if (dist < best) { best = dist; closest = e; } }
                energy = Mathf.Max(0, energy - 5);
                electricEffectTimer = .35f; immunity = .7f;
                ReagirAoDano(player.position.x - shot.velocity.x);
                message = "Glitch atingiu Spark! -5 energia. Desvie dos ataques!";
                if (energy <= 0) Lose();
                return;
            }
            if (shot.lifetime <= 0f) { Destroy(shot.visual); shots.RemoveAt(i); }
        }
    }
    void HitBoss()
    {
        if (bossPurified || bossFinalRitual || bossFinalQuiz) return;
        vidaBoss = Mathf.Max(bossStage < 4 ? 1 : 0, vidaBoss - (combo == 3 ? 2 : 1));
        FeedbackBoss(combo == 3 ? .13f : .065f, combo == 3 ? Color.yellow : Color.cyan);
        pausaImpacto = combo == 3 ? .055f : .025f;
        message = "Guardiao: " + vidaBoss + "/60";
        if (bossExhausted && bossStage < 4 && ++bossStrikeCount >= 3)
        {
            bossExhausted = false; bossStrikeCount = 0;
            OpenBossQuestion(false); return;
        }
        TentarRitual();
    }
    void TentarRitual()
    {
        if (vidaBoss > 0 || bossStage < 4 || bossFinalRitual || bossPurified) return;
        bossFinalRitual = true; bossFinalAsked = bossFinalCorrect = 0;
        OpenBossQuestion(true);
    }
    void UpdateBoss()
    {
        if (bossFinalQuiz || quiz || bossFinalRitual || boss == null || gameOver) return;
        if (!entradaFeita)
        {
            if (player.position.x < 249f) return;
            entradaFeita = true; entradaBoss = 2.8f;
            player.position = SafeLanding(250f);
            player.gravityScale = 0f; player.linearVelocity = Vector2.zero;
            horizontal = currentMoveSpeed = 0f; golpePendente = -1f; bufferAtaque = 0f;
            message = "GUARDIAO DO SUDESTE - CORROMPIDO POR BUG-X";
            return;
        }
        if (entradaBoss > 0f) return;
        float dt = Time.deltaTime;
        if (player.position.x < ArenaInicio || player.position.x > 286f)
        {
            player.position = new Vector2(Mathf.Clamp(player.position.x, ArenaInicio, 286f), player.position.y);
            player.linearVelocity = new Vector2(0f, player.linearVelocity.y);
        }
        float x = boss.transform.position.x, dx = player.position.x - x;
        float dist = Mathf.Abs(dx);
        tempoBoss -= dt;
        if (estadoBoss == EstadoBoss.Exausto)
        {
            if (tempoBoss <= 0f) { bossExhausted = false; bossStrikeCount = 0; estadoBoss = EstadoBoss.Perseguir; }
            return;
        }
        if (estadoBoss == EstadoBoss.Perseguir)
        {
            if (dist > .1f) ladoBoss = Mathf.Sign(dx);
            tipoAtaqueBoss = ataquesCiclo % 3;
            float alcance = tipoAtaqueBoss == 0 ? 1.55f : tipoAtaqueBoss == 1 ? 3.8f : 5f;
            if (dist > alcance) MoverBoss(Mathf.Sign(dx) * Mathf.Min(dist - alcance, (2.1f + bossStage * .15f) * dt));
            else
            {
                estadoBoss = EstadoBoss.Avisar; tempoBoss = tipoAtaqueBoss == 1 ? 1.05f : .75f;
                message = tipoAtaqueBoss == 0 ? "GOLPE CORPORAL! Afaste-se!" : tipoAtaqueBoss == 1 ? "IMPACTO! Prepare-se para pular!" : "INVESTIDA! Pule ou desvie!";
            }
            return;
        }
        if (estadoBoss == EstadoBoss.Avisar)
        {
            if (tempoBoss <= 0f) { estadoBoss = EstadoBoss.Atacar; tempoBoss = .95f; impactoBoss = false; }
            return;
        }
        if (estadoBoss == EstadoBoss.Atacar)
        {
            if (tipoAtaqueBoss == 2 && tempoBoss <= .45f)
            {
                float antes = boss.transform.position.x;
                MoverBoss(ladoBoss * 10f * dt);
                if (!impactoBoss && ContatoBoss(Mathf.Min(antes, boss.transform.position.x) - .85f, Mathf.Max(antes, boss.transform.position.x) + .85f, 1.25f))
                { impactoBoss = true; DanoBoss(15, antes); }
            }
            else if (tipoAtaqueBoss != 2 && !impactoBoss && tempoBoss <= .50f)
            {
                impactoBoss = true;
                if (tipoAtaqueBoss == 1) CriarOndasBoss();
                else if (ContatoBoss(Mathf.Min(x, x + ladoBoss * 2f) - .15f, Mathf.Max(x, x + ladoBoss * 2f) + .15f, 1.45f)) DanoBoss(10, x);
            }
            if (tempoBoss <= 0f) { estadoBoss = EstadoBoss.Recuperar; tempoBoss = Mathf.Max(.45f, .85f - bossStage * .10f); ataquesCiclo++; }
            return;
        }
        if (tempoBoss <= 0f)
        {
            if (ataquesCiclo >= 3 && bossStage < 4)
            {
                ataquesCiclo = 0; bossExhausted = true; bossStrikeCount = 0;
                estadoBoss = EstadoBoss.Exausto; tempoBoss = 7f;
                message = "GUARDIAO EXAUSTO! Acerte 3 golpes com J!";
            }
            else estadoBoss = EstadoBoss.Perseguir;
        }
    }
    void MoverBoss(float passo)
    {
        Vector3 p = boss.transform.position;
        p.x = Mathf.Clamp(p.x + passo, ArenaInicio + .8f, ArenaFim);
        Bounds b = CorpoSparkBoss();
        if (b.min.y < soloBoss + 1.25f && b.max.y > soloBoss)
        {
            if (passo > 0f && boss.transform.position.x < b.center.x) p.x = Mathf.Max(boss.transform.position.x, Mathf.Min(p.x, b.min.x - .8f));
            if (passo < 0f && boss.transform.position.x > b.center.x) p.x = Mathf.Min(boss.transform.position.x, Mathf.Max(p.x, b.max.x + .8f));
        }
        var solo = Physics2D.Raycast(new Vector2(p.x, -2.25f), Vector2.down, 2f, 1 << 8);
        if (solo.collider == null) return;
        soloBoss = solo.point.y; bossOriginalY = soloBoss + 1.22f; p.y = bossOriginalY;
        boss.transform.position = p;
    }
    Bounds CorpoSparkBoss()
    {
        var c = player.GetComponent<Collider2D>();
        return c != null ? c.bounds : new Bounds(player.position, new Vector3(.7f, 1f, 0f));
    }
    bool ContatoBoss(float esquerda, float direita, float altura)
    {
        Bounds b = CorpoSparkBoss();
        return b.max.x >= esquerda && b.min.x <= direita && b.min.y < soloBoss + altura && b.max.y > soloBoss && ClearBetween(boss);
    }
    bool AlcanceSparkBoss()
    {
        Bounds b = CorpoSparkBoss();
        float dx = (boss.transform.position.x - b.center.x) * direcaoGolpe;
        return dx >= -.15f && dx <= b.extents.x + .8f + (combo == 3 ? alcanceChute : alcanceSoco) && b.min.y < soloBoss + 2.7f && b.max.y > soloBoss && ClearBetween(boss);
    }
    void DanoBoss(int dano, float origem)
    {
        if (immunity > 0f || gameOver || quiz) return;
        energy = Mathf.Max(0, energy - dano); immunity = .85f; electricEffectTimer = .3f;
        ReagirAoDano(origem); message = "Guardiao atingiu Spark! -" + dano + " energia.";
        if (energy == 0) Lose();
    }
    Sprite spriteImpactoArena;
    void CriarOndasBoss()
    {
        const float fimImpacto = 286f, alturaImpacto = .48f;
        if (spriteImpactoArena == null)
        {
            var tex = new Texture2D(32, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int x = 0; x < 32; x++) for (int y = 0; y < 16; y++)
                {
                    float h = 3f + 10f * Mathf.Abs(Mathf.Sin(x * Mathf.PI / 16f));
                    tex.SetPixel(x, y, Mathf.Abs(y - h) < 1.6f ? new Color(1f, .35f, 1f, 1f) : y < 3 ? new Color(.8f, .2f, 1f, .65f) : Color.clear);
                }
            tex.Apply();
            spriteImpactoArena = Sprite.Create(tex, new Rect(0, 0, 32, 16), new Vector2(.5f, 0f), 32f, 0, SpriteMeshType.FullRect);
        }
        tremorBossAte = Time.time + .16f;
        tremorBossForca = .12f;
        StartCoroutine(AnimarImpactoArena(fimImpacto, alturaImpacto));
        Bounds b = CorpoSparkBoss();
        if (b.max.x >= ArenaInicio && b.min.x <= fimImpacto && b.min.y < soloBoss + alturaImpacto && b.max.y > soloBoss)
            DanoBoss(20, boss.transform.position.x);
    }
    System.Collections.IEnumerator AnimarImpactoArena(float fim, float altura)
    {
        var efeito = new GameObject("Impacto animado do Guardiao");
        efeito.transform.SetParent(enemiesRoot, false);
        float y = soloBoss;
        float largura = fim - ArenaInicio;
        efeito.transform.position = new Vector3((ArenaInicio + fim) * .5f, y, 0f);
        var r = efeito.AddComponent<SpriteRenderer>();
        r.sprite = spriteImpactoArena;
        r.sortingOrder = 30;
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = new Vector2(largura, altura);
        var brilho = new GameObject("Brilho residual");
        brilho.transform.SetParent(efeito.transform, false);
        var halo = brilho.AddComponent<SpriteRenderer>();
        halo.sprite = spriteImpactoArena;
        halo.drawMode = SpriteDrawMode.Tiled;
        halo.sortingOrder = 29;
        halo.size = new Vector2(largura, altura);
        float t = 0f;
        while (t < .48f && efeito != null && CombateBossAtivo && !quiz)
        {
            float k = Mathf.Clamp01(t / .48f);
            float queda = Mathf.SmoothStep(1f, 0f, k);
            r.size = new Vector2(largura, altura * Mathf.Lerp(.12f, 1f, queda));
            r.color = new Color(1f, Mathf.Lerp(.45f, 1f, queda), 1f, queda);
            halo.size = new Vector2(largura, altura * (.45f + .55f * Mathf.Sin(k * Mathf.PI)));
            halo.color = new Color(.65f, .2f, 1f, .45f * (1f - k));
            t += Time.deltaTime;
            yield return null;
        }
        if (efeito != null) Destroy(efeito);
    }

    readonly Dictionary<int, List<int>> sorteios = new Dictionary<int, List<int>>();
    int Sortear(int nivel, int quantidade)
    {
        if (!sorteios.TryGetValue(nivel, out var fila) || fila.Count == 0)
        {
            fila = new List<int>();
            for (int i = 0; i < quantidade; i++) fila.Add(i);
            sorteios[nivel] = fila;
        }
        int pos = UnityEngine.Random.Range(0, fila.Count);
        int valor = fila[pos]; fila.RemoveAt(pos); return valor;
    }
    void ExibirSorteada(string pergunta, string[] alternativas, int correta)
    {
        var ordem = new List<int> { 0, 1, 2, 3 };
        buttons = new string[4];
        for (int i = 0; i < 4; i++)
        {
            int p = UnityEngine.Random.Range(0, ordem.Count);
            int original = ordem[p]; ordem.RemoveAt(p);
            buttons[i] = alternativas[original];
            if (original == correta) rightAnswer = i;
        }
        enunciadoQuiz = message = pergunta;
    }
    readonly string[][] bancoNorte = {
        new string[] {
            "O que a Sociologia estuda?|A vida em sociedade|Os astros|As células|As rochas",
            "O que é uma norma social?|Regra de convivência|Lei da gravidade|Fórmula química|Medida de distância",
            "Qual é um grupo social?|Uma turma escolar|Uma montanha|Um rio|Uma pedra",
            "O que é cooperação?|Ação conjunta|Isolamento|Rivalidade constante|Indiferença",
            "O que é diversidade cultural?|Variedade de culturas|Uma cultura única|Ausência de costumes|Uniformidade social",
            "O que é cidadania?|Exercício de direitos e deveres|Acúmulo de riqueza|Isolamento político|Ausência de direitos",
            "Qual é um direito social?|Educação|Privilégio hereditário|Monopólio comercial|Censura",
            "O que é discriminação?|Tratamento desigual injusto|Respeito às diferenças|Participação coletiva|Diálogo aberto",
            "O que é comunidade?|Grupo com vínculos sociais|Objeto tecnológico|Fenômeno climático|Espécie mineral",
            "O que é participação política?|Atuar nas decisões coletivas|Ignorar questões públicas|Evitar toda discussão|Comprar produtos",
        },
        new string[] {
            "O que é socialização?|Aprender normas e valores|Herdar apenas genes|Medir renda|Mudar o clima",
            "Qual é um agente de socialização primária?|Família|Bolsa de valores|Banco central|Tribunal internacional",
            "O que integra a cultura imaterial?|Tradições orais|Edifícios|Ferramentas|Monumentos",
            "O que é etnocentrismo?|Julgar culturas pela própria|Respeitar contextos culturais|Pesquisar sem hierarquizar|Valorizar a diversidade",
            "O que é relativismo cultural?|Compreender culturas em seu contexto|Hierarquizar todos os povos|Negar diferenças culturais|Impor costumes próprios",
            "O que é identidade social?|Pertencimento a grupos|Código genético apenas|Endereço residencial|Peso corporal",
            "O que é instituição social?|Estrutura de normas e práticas|Objeto de decoração|Acidente natural|Preferência individual isolada",
            "O que é papel social?|Expectativas ligadas a uma posição|Renda mensal|Documento de identidade|Origem biológica",
            "O que é controle social informal?|Pressão de costumes e opiniões|Sentença judicial|Lei penal escrita|Decreto municipal",
            "O que é cultura material?|Objetos produzidos socialmente|Crenças religiosas|Valores morais|Lendas orais",
        },
        new string[] {
            "O que é estratificação social?|Divisão hierárquica da sociedade|Igualdade plena de renda|Ausência de grupos|Migração sazonal",
            "O que é mobilidade social vertical?|Mudança de posição social|Mudança de bairro apenas|Viagem turística|Troca de idioma",
            "O que é segregação urbana?|Separação espacial de grupos|Integração de bairros|Distribuição igual de serviços|Preservação de florestas",
            "O que é desigualdade social?|Acesso desigual a recursos|Diversidade de gostos|Diferença de clima|Variedade de idiomas",
            "Qual é um direito político?|Votar|Receber atendimento médico|Ter moradia|Frequentar a escola",
            "O que é movimento social?|Mobilização coletiva por causas|Deslocamento físico diário|Ação individual isolada|Mudança climática",
            "O que caracteriza o racismo estrutural?|Desigualdades raciais nas estruturas|Apenas conflitos individuais|Igualdade de oportunidades|Diferenças biológicas de valor",
            "O que é exclusão digital?|Acesso desigual à tecnologia|Uso de redes sociais|Criação de aplicativos|Automação industrial",
            "O que é trabalho informal?|Trabalho sem formalização adequada|Todo trabalho remoto|Todo emprego público|Trabalho voluntário apenas",
            "O que é democracia participativa?|Atuação direta da população|Poder hereditário|Ausência de debate|Decisão exclusiva de governantes",
        },
        new string[] {
            "Para Durkheim, como são os fatos sociais?|Exteriores e coercitivos|Puramente biológicos|Sempre voluntários|Apenas individuais",
            "Para Marx, o que impulsiona conflitos de classe?|Interesses materiais opostos|Diferenças climáticas|Preferências artísticas|Variações linguísticas",
            "Para Weber, o que define a ação social?|Sentido orientado a outros|Reflexo involuntário|Fenômeno natural|Movimento sem intenção",
            "Qual solidariedade predomina na divisão complexa do trabalho?|Orgânica|Mecânica|Carismática|Tradicional",
            "O que é mais-valia em Marx?|Valor produzido além do salário|Imposto sobre consumo|Renda de aposentadoria|Preço de matéria-prima",
            "Qual dominação se apoia em regras impessoais, segundo Weber?|Legal-racional|Carismática|Tradicional|Familiar",
            "O que é anomia em Durkheim?|Enfraquecimento das normas|Excesso de integração|Mobilidade geográfica|Herança cultural",
            "Quem escreveu As regras do método sociológico?|Émile Durkheim|Karl Marx|Max Weber|Auguste Comte",
            "O que é habitus em Bourdieu?|Disposições socialmente adquiridas|Instinto exclusivamente genético|Lei escrita|Renda monetária",
            "O que é capital cultural em Bourdieu?|Saberes e competências valorizados|Somente dinheiro|Propriedade industrial|Força física",
        },
        new string[] {
            "Uma fábrica separa o trabalhador do controle sobre sua produção. Qual conceito marxista se aplica?|Alienação|Anomia|Ação tradicional|Solidariedade mecânica",
            "Uma cidade concentra serviços em bairros ricos. Qual processo aparece?|Segregação socioespacial|Mobilidade horizontal|Socialização primária|Relativismo cultural",
            "Um líder é obedecido por sua personalidade excepcional. Qual dominação weberiana?|Carismática|Legal-racional|Tradicional|Burocrática",
            "Uma crise enfraquece as normas coletivas. Qual conceito de Durkheim explica isso?|Anomia|Mais-valia|Habitus|Capital cultural",
            "Uma escola valoriza saberes mais acessíveis às elites. Qual conceito ajuda a explicar isso?|Capital cultural|Solidariedade mecânica|Ação afetiva|Mobilidade horizontal",
            "Uma pessoa age por hábito familiar. Qual tipo de ação em Weber?|Tradicional|Racional por fins|Racional por valores|Afetiva",
            "Profissões especializadas dependem umas das outras. Qual solidariedade se manifesta?|Orgânica|Mecânica|Carismática|Patrimonial",
            "Um grupo impõe seus padrões culturais como superiores. Qual conceito se aplica?|Etnocentrismo|Relativismo cultural|Pluralismo|Integração social",
            "Um sindicato negocia melhores salários. Qual conceito marxista ajuda a interpretar a disputa?|Luta de classes|Anomia|Ação afetiva|Capital cultural",
            "Uma pessoa escolhe meios eficientes para atingir uma meta. Qual ação em Weber?|Racional por fins|Tradicional|Afetiva|Racional por valores",
        },
    };
    int EscolherNivel(int a, int b)
    {
        bool disponivelA = !sorteios.TryGetValue(a, out var filaA) || filaA.Count > 0;
        bool disponivelB = !sorteios.TryGetValue(b, out var filaB) || filaB.Count > 0;
        if (disponivelA != disponivelB) return disponivelA ? a : b;
        return UnityEngine.Random.Range(0, 2) == 0 ? a : b;
    }
    void PerguntaNorte(int nivel)
    {
        nivelQuiz = nivel;
        limiteQuiz = tempoQuiz = new float[] { 20f, 30f, 40f, 50f, 60f }[nivel];
        string[] linha = bancoNorte[nivel][Sortear(nivel, bancoNorte[nivel].Length)].Split('|');
        ExibirSorteada(linha[0], new[] { linha[1], linha[2], linha[3], linha[4] }, 0);
    }
    // Adaptacoes autorais de temas de itens do ENEM; referencias nos comentarios.
    readonly string[] bancoGuardiaoEnem = {
        // ENEM 2024 Verde 46
        "Em uma democracia, a autoridade política deriva de quem?|Da coletividade cidadã|De famílias hereditárias|De empresas privadas|De autoridades religiosas",
        // ENEM 2024 PPL Laranja 59
        "Na cidadania clássica, qual grupo tinha participação política reconhecida?|Homens livres|Pessoas escravizadas|Todas as mulheres|Todos os estrangeiros",
        // ENEM 2025 Laranja ledor 63
        "A combinação de tradições religiosas distintas no Brasil exemplifica o quê?|Sincretismo|Secularização|Isolamento cultural|Uniformização étnica",
        // ENEM 2025 Laranja ledor 61
        "Experiências sociais diferentes influenciam interpretações do passado. O que isso evidencia?|O lugar social do observador|A neutralidade absoluta|O determinismo biológico|A uniformidade das memórias",
        // ENEM 2024 PPL Laranja 56
        "Um museu comunitário preserva memórias de moradores de uma favela. Que objetivo social atende?|Reconhecer histórias plurais|Padronizar identidades|Apagar memórias locais|Privilegiar elites econômicas",
        // ENEM 2025 Azul D5 71
        "Por que a persistência de desigualdades dificulta a construção democrática?|Restringe a inclusão cidadã|Amplia a participação popular|Universaliza oportunidades|Elimina hierarquias sociais",
        // ENEM 2025 Laranja ledor 86
        "Qual ação estatal enfrenta desigualdades de gênero com atendimento direcionado?|Delegacias para mulheres|Redução da proteção trabalhista|Supressão de serviços públicos|Restrição do acesso à justiça",
        // ENEM 2025 Laranja ledor D3 59
        "Quando o consumo se torna meio de reconhecimento social, qual recurso ganha importância?|Prestígio social|Autoridade religiosa|Participação eleitoral|Autonomia jurídica",
        // ENEM 2025 Laranja ledor D3 62
        "Grandes intervenções urbanas voltadas ao espetáculo e ao investimento favorecem qual dinâmica?|Aumento do valor dos imóveis|Universalização da moradia|Fim da segregação|Gestão popular obrigatória",
    };
    void PerguntaGuardiaoEnem(bool final)
    {
        nivelQuiz = final ? 4 : 3;
        limiteQuiz = tempoQuiz = final ? 60f : 50f;
        string[] linha = bancoGuardiaoEnem[Sortear(100, bancoGuardiaoEnem.Length)].Split('|');
        ExibirSorteada(linha[0], new[] { linha[1], linha[2], linha[3], linha[4] }, 0);
    }
    void OpenBossQuestion(bool final)
    {
        LimparOndasPesado();
        recoveryTimer = 0f;
        bufferAtaque = 0f; tempoRecuo = 0f; pausaImpacto = 0f; golpePendente = -1f;
        bossFinalQuiz = true;
        bossFight = true;
        quiz = true;
        horizontal = 0f; currentMoveSpeed = 0f;
        quizSafePosition = player.position;
        player.gravityScale = 0f; player.linearVelocity = Vector2.zero;
        PerguntaGuardiaoEnem(final);
    }
    void AnswerBoss(int index)
    {
        if (!quiz || !bossFinalQuiz) return;
        bool correct = index == rightAnswer;
        quiz = false; bossFinalQuiz = false;
        player.gravityScale = originalGravity;
        player.position = quizSafePosition; player.linearVelocity = Vector2.zero; previousPlayerX = player.position.x;
        if (correct) energy = Mathf.Min(100, energy + 10);
        else
        {
            energy = Mathf.Max(0, energy - 20);
            electricEffectTimer = 1f; recoveryTimer = 1f; player.gravityScale = 0f;
            ReagirAoDano(boss != null ? boss.transform.position.x : player.position.x + facing);
            if (energy <= 0) { Lose(); return; }
        }
        if (!bossFinalRitual)
        {
            bossStage++;
            estadoBoss = EstadoBoss.Recuperar; tempoBoss = 1.2f; ataquesCiclo = 0;
            bossExhausted = false;
            boss.transform.localScale = bossOriginalScale;
            boss.transform.position = new Vector3(boss.transform.position.x, bossOriginalY, 0f);
            var sr = boss.GetComponent<SpriteRenderer>(); if (sr != null) sr.color = Color.white;
            bossAttackCooldown = 3.6f; bossNextExhaustAt = Time.time + 3f;
            message = correct ? "CRITICO! +10 energia. Exaustoes: " + bossStage + "/4" :
                "Sem critico! -20 energia. Exaustoes: " + bossStage + "/4";
            if (correct) { vidaBoss = Mathf.Max(bossStage < 4 ? 1 : 0, vidaBoss - 6); FeedbackBoss(.20f, Color.yellow); }
            TentarRitual();
        }
        else
        {
            bossFinalAsked++;
            if (correct) bossFinalCorrect++;
            if (bossFinalAsked >= 3)
            {
                if (bossFinalCorrect >= 2)
                {
                    if (guardianRestored != null) boss.GetComponent<SpriteRenderer>().sprite = guardianRestored;
                    boss.transform.localScale = bossOriginalScale;
                    bossFinalRitual = false;
                    bossPurified = true;
                    IniciarFinalNorte();
                }
                else
                {
                    bossFinalRound++;
                    bossFinalRitual = false; bossStage = 0; vidaBoss = 30; estadoBoss = EstadoBoss.Recuperar; tempoBoss = 1.5f; ataquesCiclo = 0;
                    bossAttackCooldown = 2.5f; bossNextExhaustAt = Time.time + 3f; bossExhausted = false;
                    message = "Ritual falhou (menos de 2 acertos). O Guardiao se reergueu!";
                }
            }
            else OpenBossQuestion(true);
        }
    }
    void OpenQuestion()
    {
        LimparOndasPesado();
        bufferAtaque = 0f; tempoRecuo = 0f; pausaImpacto = 0f;
        ClearPulse();
        golpePendente = -1f;
        quiz = true; horizontal = 0; currentMoveSpeed = 0f;
        foreach (EnergyShot shot in shots) if (shot.visual != null) Destroy(shot.visual);
        shots.Clear();
        quizSafePosition = player.position;
        player.gravityScale = 0f;
        player.linearVelocity = Vector2.zero;
        int horda = Mathf.Clamp(defeated / 5, 0, 2);
        PerguntaNorte(horda == 0 ? EscolherNivel(0, 1) : horda == 1 ? 2 : EscolherNivel(2, 3));
    }
    void Answer(int index)
    {
        if (bossFinalQuiz) { AnswerBoss(index); return; }
        if (!quiz) return; quiz = false;
        bool respostaPulso = perguntaPulso; perguntaPulso = false;
        player.gravityScale = originalGravity;
        player.position = quizSafePosition; previousPlayerX = player.position.x; currentMoveSpeed = 0f;
        player.linearVelocity = Vector2.zero;
        if (index == rightAnswer)
        {
            energy = Mathf.Min(100, energy + 10);
            if (bossFight)
            {
                bossHits++; message = "Guardiao purificado: " + bossHits + "/3 acertos!";
                if (bossHits >= 3) { boss.SetActive(false); crystal.SetActive(true); portal.SetActive(true); message = "Guardiao vencido! Pegue o cristal e atravesse o portal."; }
            }
            else
            {
                FeedbackGlitch(activeEnemy, new Color(.25f, 1f, .65f), true, true);
                activeEnemy.SetActive(false); defeated++;
                message = "Correto! +10 energia. Glitches: " + defeated + "/15";
                if (defeated == 5 || defeated == 10) message = "RODADA " + (defeated / 5) + " CONCLUIDA! Continue explorando.";
                if (defeated == 15) message = "3 RODADAS CONCLUIDAS! Enfrente o Guardiao no fim da fase.";
            }
            immunity = 0.35f;
        }
        else
        {
            energy = Mathf.Max(0, energy - 20);
            electricEffectTimer = 1.0f;
            if (!bossFight && activeEnemy != null && glitchHP.ContainsKey(activeEnemy)) glitchHP[activeEnemy] = maxHP[activeEnemy];
            message = "Resposta errada! -20 energia. O MESMO Glitch continua!";
            // Recuo obrigatorio: o Glitch permanece ativo e bloqueia o caminho.
            float enemyPosition = activeEnemy != null ? activeEnemy.transform.position.x : player.position.x + 2f;
            recoveryTimer = 1f;
            player.gravityScale = 0f;
            horizontal = 0f;
            ReagirAoDano(enemyPosition);
            if (!bossFight && activeEnemy != null && glitchAttackTime.ContainsKey(activeEnemy)) glitchAttackTime[activeEnemy] = Time.time + 1.65f;
            immunity = 0f;
            previousPlayerX = player.position.x;
            message = "Resposta errada! -20 energia. Spark recuou e ficou atordoado por 1 segundo.";
            if (energy == 0) Lose();
        }
    }
    float FindSafeX(float desired)
    {
        float x = Mathf.Clamp(desired, 1.5f, 289f);
        for (int i = 0; i < 50; i++)
        {
            if (!IsGap(x) && !IsGap(x - .55f) && !IsGap(x + .55f)) return x;
            x = Mathf.Max(1.5f, x - .35f);
        }
        return 2f;
    }
    Vector2 SafeLanding(float desiredX)
    {
        float x = FindSafeX(desiredX);
        // Busca a superficie real do solo, evitando retorno dentro de plataforma.
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, -2.25f), Vector2.down, 8f, 1 << 8);
        Collider2D body = player.GetComponent<Collider2D>();
        float halfHeight = body != null ? player.position.y - body.bounds.min.y : .51f;
        float y = hit.collider != null ? hit.point.y + halfHeight : -2.7f;
        return new Vector2(x, y + .05f);
    }
    void Lose() { ClearPulse(); gameOver = true; message = "ENERGIA ESGOTADA! Aperte R para reiniciar."; }
    void Win()
    {
        finished = true;
        if (modoTesteAtivo) return;
        PlayerPrefs.SetFloat("Nexa_Sudeste_Tempo", elapsed);
        PlayerPrefs.SetInt("Nexa_Sudeste_Moedas", money);
        PlayerPrefs.SetInt("Nexa_Sudeste_Cristal", 1);
        PlayerPrefs.Save();
    }
    string TimeText(float t) { int sec = Mathf.FloorToInt(t); return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00"); }
    void InitStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true }; titleStyle.normal.textColor = Color.white;
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, wordWrap = true }; labelStyle.normal.textColor = Color.white;
        bigStyle = new GUIStyle(titleStyle) { fontSize = 34 };
        avisoCompacto = new GUIStyle(labelStyle) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 21, fontStyle = FontStyle.Bold, wordWrap = true };
        narradorPixel = new GUIStyle(labelStyle);
        if (fontePixel != null) { narradorPixel.font = fontePixel; narradorPixel.fontStyle = FontStyle.Normal; }
        falaPixel = new GUIStyle(narradorPixel) { fontSize = 23, alignment = TextAnchor.UpperLeft, wordWrap = true };
        falaPixel.normal.textColor = new Color(.08f, .12f, .15f);
        nomePixel = new GUIStyle(falaPixel) { fontSize = 19 }; nomePixel.normal.textColor = new Color(.18f, .42f, .28f);
        dicaPixel = new GUIStyle(falaPixel) { fontSize = 15, alignment = TextAnchor.MiddleRight };

    }
    // Conecta o Canvas existente sem recriar os objetos ou alterar seus sprites.
    Transform hudNovo;
    UnityEngine.UI.Image energiaUI;
    UnityEngine.UI.Text energiaTextoUI, pulsosUI, moedasUI, cristaisUI, tempoUI;
    UnityEngine.UI.Text TextoHUD(string caminho)
    {
        var t = hudNovo.Find(caminho);
        return t != null ? t.GetComponent<UnityEngine.UI.Text>() : null;
    }
    void ConectarHUD()
    {
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            var h = canvas.transform.Find("HUD");
            if (h == null || h.Find("Energia/FundoBarra/Preenchimento") == null) continue;
            foreach (var texto in canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                string t = texto.text.ToUpperInvariant();
                if ((t.Contains("NORTE") && t.Contains("AMAZ")) || (t.Contains("SUL") && t.Contains("FILOSOFIA")))
                    texto.text = "SUDESTE • SOCIOLOGIA";
            }
            hudNovo = h;
            energiaUI = h.Find("Energia/FundoBarra/Preenchimento").GetComponent<UnityEngine.UI.Image>();
            energiaTextoUI = TextoHUD("Energia/Valor");
            pulsosUI = TextoHUD("Pulsos/Valor");
            moedasUI = TextoHUD("Moedas/Valor");
            cristaisUI = TextoHUD("Cristais/Valor");
            tempoUI = TextoHUD("Tempo/Valor");
            if (energiaUI == null || energiaTextoUI == null || pulsosUI == null || moedasUI == null || cristaisUI == null || tempoUI == null)
            { hudNovo = null; continue; }
            energiaUI.type = UnityEngine.UI.Image.Type.Filled;
            energiaUI.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            energiaUI.fillOrigin = 0;
            energiaUI.color = Color.white;
            var moldura = h.Find("Energia/FundoBarra").GetComponent<UnityEngine.UI.Image>();
            if (moldura != null) moldura.type = UnityEngine.UI.Image.Type.Simple;
            ConectarCristalComposto();
            ConectarPerguntas(canvas.transform);
            return;
        }
        Debug.LogWarning("Nexa: HUD novo nao encontrado. Interface antiga mantida.");
    }
    [Header("HUD - Cristal composto")]
    public Sprite cristalHUD4;
    public Sprite cristalHUD5;
    UnityEngine.UI.Image cristalCompostoUI;
    int TotalCristaisSudeste()
    {
        return crystalTaken || PlayerPrefs.GetInt("Nexa_Sudeste_Depositado", 0) == 1 ? 5 : 4;
    }
    void ConectarCristalComposto()
    {
        var grupo = hudNovo.Find("Cristais");
        if (grupo == null) return;
        foreach (var img in grupo.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (img.sprite != null && img.sprite.name.IndexOf("Cristal_HUD", System.StringComparison.OrdinalIgnoreCase) >= 0)
            { cristalCompostoUI = img; break; }
        }
#if UNITY_EDITOR
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/NexaSparkBrasil/Cristais/HUD" }))
        {
            foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)))
            {
                var sp = asset as Sprite;
                if (sp == null) continue;
                if (cristalHUD4 == null && (sp.name == "Cristal_HUD_04_0" || sp.name == "Cristal_HUD_04")) cristalHUD4 = sp;
                if (cristalHUD5 == null && (sp.name == "Cristal_HUD_05_0" || sp.name == "Cristal_HUD_05")) cristalHUD5 = sp;
            }
        }
#endif
        if (cristalCompostoUI == null || cristalHUD4 == null || cristalHUD5 == null)
            Debug.LogWarning("Nexa: confira os sprites compostos HUD 4 e 5 no Inspector.");
    }
    void AtualizarHUDNovo()
    {
        if (hudNovo == null) return;
        energiaUI.fillAmount = Mathf.Clamp01(energy / 100f);
        energiaTextoUI.text = energy + " / 100";
        pulsosUI.text = "K  " + pulseCharges + "/3";
        moedasUI.text = money.ToString("000");
        cristaisUI.text = TotalCristaisSudeste().ToString() + "/5";
        var visual = TotalCristaisSudeste() == 5 ? cristalHUD5 : cristalHUD4;
        if (cristalCompostoUI != null && visual != null)
        {
            cristalCompostoUI.sprite = visual;
            cristalCompostoUI.color = Color.white;
        }
        tempoUI.text = TimeText(elapsed);
    }
    GameObject painelPerguntas;
    UnityEngine.UI.Text tituloPerguntas, materiaPerguntas, tempoPerguntas, textoPerguntas;
    readonly UnityEngine.UI.Text[] textosAlternativas = new UnityEngine.UI.Text[4];
    UnityEngine.UI.Text TextoPergunta(Transform raiz, string caminho)
    {
        var t = raiz.Find(caminho);
        return t != null ? t.GetComponent<UnityEngine.UI.Text>() : null;
    }
    void ConectarPerguntas(Transform canvas)
    {
        var p = canvas.Find("Perguntas");
        if (p == null) return;
        p.gameObject.SetActive(false);
        tituloPerguntas = TextoPergunta(p, "Titulo");
        materiaPerguntas = TextoPergunta(p, "MateriaDificuldade");
        tempoPerguntas = TextoPergunta(p, "Tempo");
        textoPerguntas = TextoPergunta(p, "Enunciado");
        if (tituloPerguntas == null || materiaPerguntas == null || tempoPerguntas == null || textoPerguntas == null) return;
        var botoes = new UnityEngine.UI.Button[4];
        for (int i = 0; i < 4; i++)
        {
            var t = p.Find("Alternativa" + i);
            if (t == null) return;
            botoes[i] = t.GetComponent<UnityEngine.UI.Button>();
            textosAlternativas[i] = TextoPergunta(t, "Texto");
            if (botoes[i] == null || textosAlternativas[i] == null) return;
        }
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            var eventos = new GameObject("Nexa EventSystem");
            eventos.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventos.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        for (int i = 0; i < 4; i++)
        {
            int indice = i;
            botoes[i].onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            botoes[i].onClick.AddListener(() => { if (quiz) Answer(indice); });
            textosAlternativas[i].resizeTextForBestFit = true;
            textosAlternativas[i].resizeTextMinSize = 14;
            textosAlternativas[i].resizeTextMaxSize = 22;
        }
        textoPerguntas.resizeTextForBestFit = true;
        textoPerguntas.resizeTextMinSize = 15;
        textoPerguntas.resizeTextMaxSize = 26;
        painelPerguntas = p.gameObject;
    }
    void AtualizarPerguntasCanvas()
    {
        if (painelPerguntas == null) return;
        bool mostrar = quiz && !gameOver && !finished && buttons != null;
        if (painelPerguntas.activeSelf != mostrar) painelPerguntas.SetActive(mostrar);
        if (!mostrar) return;
        tituloPerguntas.text = bossFinalQuiz ? (bossFinalRitual ? "RITUAL DE PURIFICAÇÃO" : "DESAFIO DO GUARDIÃO") : "DESAFIO DE PURIFICAÇÃO";
        string[] niveis = { "MUITO FÁCIL", "FÁCIL", "INTERMEDIÁRIA", "DIFÍCIL", "NÍVEL ENEM" };
        materiaPerguntas.text = "SOCIOLOGIA • " + niveis[Mathf.Clamp(nivelQuiz, 0, 4)];
        tempoPerguntas.text = "TEMPO: " + Mathf.Max(0, Mathf.CeilToInt(tempoQuiz)) + "s";
        tempoPerguntas.color = tempoQuiz <= 5f ? Color.red : tempoQuiz <= 10f ? new Color(1f, .8f, .3f) : new Color(.3f, 1f, .65f);
        textoPerguntas.text = enunciadoQuiz;
        for (int i = 0; i < 4; i++) textosAlternativas[i].text = (i + 1) + " - " + buttons[i];
    }
    void OnGUI()
    {
        if (!started) return;
        // O Canvas tem prioridade visual durante as perguntas.
        if (quiz && painelPerguntas != null && painelPerguntas.gameObject.activeInHierarchy) return;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1)); InitStyles();
        if (hudNovo == null)
        {
            GUI.color = new Color(0.03f, 0.10f, 0.17f, 0.93f); GUI.Box(new Rect(10, 10, 1260, 82), GUIContent.none); GUI.color = Color.white;
            GUI.Label(new Rect(26, 14, 240, 28), "ENERGIA " + energy + "%", labelStyle);
            GUI.color = new Color(0.12f, 0.25f, 0.32f); GUI.DrawTexture(new Rect(25, 52, 280, 18), Texture2D.whiteTexture);
            GUI.color = energy > 40 ? new Color(0.2f, 0.84f, 1f) : new Color(1f, 0.4f, 0.2f); GUI.DrawTexture(new Rect(25, 52, 280 * energy / 100f, 18), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(360, 54, 280, 30), "PULSOS [K]: " + pulseCharges + "/3", labelStyle);
            for (int i = 0; i < 3; i++) { GUI.color = i < pulseCharges ? new Color(.2f, .9f, 1f) : new Color(.25f, .3f, .35f); GUI.DrawTexture(new Rect(590 + i * 16, 65, 12, 12), Texture2D.whiteTexture); }
            GUI.color = Color.white;
            GUI.Label(new Rect(360, 22, 300, 40), "MOEDAS: " + money, labelStyle);
            GUI.Label(new Rect(650, 22, 280, 40), "GLITCHES: " + defeated + "/15", labelStyle);
            GUI.Label(new Rect(930, 22, 320, 40), "TEMPO: " + TimeText(elapsed), labelStyle);
        }
        DesenharAvisoCompacto();
        if (entradaFeita && boss != null && boss.activeSelf && !bossPurified)
        {
            GUI.color = new Color(.15f, .06f, .2f); GUI.DrawTexture(new Rect(340, 145, 600, 16), Texture2D.whiteTexture);
            GUI.color = new Color(.85f, .2f, .7f); GUI.DrawTexture(new Rect(340, 145, 600 * Mathf.Clamp01(vidaBoss / 60f), 16), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(670, 99, 570, 32),
                bossFinalRitual ? "RITUAL: " + bossFinalCorrect + "/2 acertos | " + bossFinalAsked + "/3 perguntas" :
                "VIDA: " + vidaBoss + "/60 | " + bossStage + "/4 exaustoes" + (bossExhausted ? "  |  EXAUSTO! ATAQUE COM J" : ""), labelStyle);
            if (bossExhausted)
            {
                GUI.color = new Color(.08f, .12f, .17f, .95f);
                GUI.Box(new Rect(440, 174, 400, 66), GUIContent.none);
                GUI.color = Color.yellow;
                GUI.Label(new Rect(455, 178, 370, 30), "EXAUSTO! GOLPES: " + bossStrikeCount + "/3", labelStyle);
                GUI.DrawTexture(new Rect(455, 218, 370 * Mathf.Clamp01(tempoBoss / 7f), 8), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (estadoBoss == EstadoBoss.Avisar && entradaBoss <= 0f && !quiz && mainCam != null)
            {
                float x = boss.transform.position.x;
                float left = tipoAtaqueBoss == 1 ? ArenaInicio : Mathf.Min(x, x + ladoBoss * (tipoAtaqueBoss == 2 ? 4.5f : 2f)) - .15f;
                float right = tipoAtaqueBoss == 1 ? ArenaFim : Mathf.Max(x, x + ladoBoss * (tipoAtaqueBoss == 2 ? 4.5f : 2f)) + .15f;
                Vector3 a = mainCam.WorldToViewportPoint(new Vector3(left, soloBoss, 0f));
                Vector3 b = mainCam.WorldToViewportPoint(new Vector3(right, soloBoss, 0f));
                float l = Mathf.Clamp01(a.x) * 1280f, r = Mathf.Clamp01(b.x) * 1280f;
                GUI.color = new Color(1f, .3f, .08f, .55f + .2f * Mathf.PingPong(Time.time * 5f, 1f));
                GUI.DrawTexture(new Rect(l, (1f - a.y) * 720f - 8f, Mathf.Max(0f, r - l), 8f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Box(new Rect(465, 174, 350, 40), GUIContent.none);
                GUI.Label(new Rect(480, 178, 330, 32), tipoAtaqueBoss == 0 ? "AFASTE-SE!" : "PREPARE-SE PARA PULAR!", labelStyle);
            }
        }
        if (cenaHorda >= 0f)
        {
            GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, 1280, 105), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, 600, 1280, 120), Texture2D.whiteTexture); GUI.color = Color.white;
            if (!HistoriaAtiva) GUI.Label(new Rect(80, 610, 1120, 90), message, titleStyle);
        }
        if (entradaBoss > 0f)
        {
            GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, 1280, 105), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, 600, 1280, 120), Texture2D.whiteTexture); GUI.color = Color.white;
            if (!HistoriaAtiva) GUI.Label(new Rect(100, 610, 1080, 90), "GUARDIAO DO SUDESTE - CORROMPIDO", bigStyle);
        }
        if (finalNorteTempo >= 0f && !HistoriaAtiva)
        {
            string texto = message.StartsWith("Guardiao: ") ? message.Substring(10) : message;
            BalaoPersonagem("Guardião", texto, false);
        }
        if (HistoriaAtiva) DesenharHistoria();
        if (quiz && painelPerguntas == null)
        {
            GUI.color = new Color(0.02f, 0.08f, 0.15f, 0.98f); GUI.Box(new Rect(170, 130, 940, 465), GUIContent.none); GUI.color = Color.white;
            GUI.Label(new Rect(200, 153, 880, 95), bossFinalQuiz ? (bossFinalRitual ? "RITUAL FINAL - SOCIOLOGIA DIFICIL" : "GUARDIAO - ATAQUE CRITICO") : "GLITCH - DESAFIO DE SOCIOLOGIA", titleStyle);
            GUI.color = tempoQuiz <= 5f ? Color.red : tempoQuiz <= 10f ? Color.yellow : Color.green;
            GUI.DrawTexture(new Rect(215, 235, 850 * Mathf.Clamp01(tempoQuiz / limiteQuiz), 6), Texture2D.whiteTexture);
            GUI.Label(new Rect(920, 190, 150, 40), Mathf.CeilToInt(tempoQuiz) + " s", labelStyle); GUI.color = Color.white;
            GUI.Label(new Rect(205, 246, 870, 65), enunciadoQuiz, titleStyle);
            for (int i = 0; i < 4; i++) if (GUI.Button(new Rect(215, 322 + i * 65, 850, 54), (i + 1) + " - " + buttons[i], buttonStyle)) Answer(i);
        }
        if (finished || gameOver)
        {
            GUI.color = new Color(0.01f, 0.08f, 0.15f, 0.98f); GUI.Box(new Rect(235, 130, 810, 450), GUIContent.none); GUI.color = Color.white;
            GUI.Label(new Rect(255, 175, 770, 70), finished ? "FASE SUDESTE CONCLUIDA!" : "ENERGIA ESGOTADA", bigStyle);
            GUI.Label(new Rect(280, 270, 720, 55), "Tempo: " + TimeText(elapsed), titleStyle);
            GUI.Label(new Rect(280, 325, 720, 55), "Moedas: " + money + "     Cristais: " + TotalCristaisSudeste() + "/5", titleStyle);
            GUI.Label(new Rect(280, 415, 720, 80), finished ? (modoTesteAtivo ? "Modo teste: resultado nao salvo. Retorne a Base Central." : "Resultado salvo para a campanha. Retorne a Base Central.") : "Tente novamente!", labelStyle);
            if (finished && UnityEngine.Application.CanStreamedLevelBeLoaded("Base_Central")) { if (GUI.Button(new Rect(440, 510, 400, 52), "VOLTAR A BASE CENTRAL", buttonStyle)) UnityEngine.SceneManagement.SceneManager.LoadScene("Base_Central"); }
            else if (GUI.Button(new Rect(490, 510, 300, 52), "REINICIAR (R)", buttonStyle)) UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }
}




