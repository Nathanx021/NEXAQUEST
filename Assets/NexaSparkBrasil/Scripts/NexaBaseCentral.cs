




using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class NexaBaseCentral : MonoBehaviour
{
    public Transform spark;
    public Transform centralCristais;

    public SpriteRenderer[] portais = new SpriteRenderer[5];
    public SpriteRenderer[] cristaisDepositados = new SpriteRenderer[5];

    public float alcancePortal = 1.2f;
    public float alcanceCentral = 1.5f;

    readonly string[] regioes = {
        "Norte", "Nordeste", "Centro_Oeste",
        "Sul", "Sudeste"
    };

    readonly string[] nomes = {
        "NORTE", "NORDESTE", "CENTRO-OESTE",
        "SUL", "SUDESTE"
    };

    readonly string[] materias = {
        "Geografia", "Literatura", "História",
        "Filosofia", "Sociologia"
    };

    readonly string[] cenas = {
        "Fase_Norte",
        "Fase_Nordeste",
        "Fase_Centro_Oeste",
        "Fase_Sul",
        "Fase_Suldeste"
    };

    public Sprite cristalCinza;
    public float duracaoDesbloqueio = 1.8f;

    Sprite[] spritesOriginais = new Sprite[5];
    Color[] coresCristais = new Color[5];
    Color[] coresOriginais = new Color[5];

    [Header("Teste de deposito - somente Editor")]
    public bool testarDepositoSul;
    public bool testarDepositoSudeste;

    bool depositoSudesteSimulado;
    bool depositoSulSimulado;

    bool capturaAtiva;
    UnityEngine.Video.VideoPlayer videoCaptura;
    float inicioCaptura;
    bool carregandoFinal;
    bool animando;

    void IniciarCaptura()
    {
        if (capturaAtiva || carregandoFinal) return;
        if (!Application.CanStreamedLevelBeLoaded("fase_bugX")) { Avisar("Fase final fora do Build."); return; }
        capturaAtiva = true;
        inicioCaptura = Time.realtimeSinceStartup;
        Time.timeScale = 0f;
        videoCaptura = gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
        videoCaptura.playOnAwake = false;
        videoCaptura.source = UnityEngine.Video.VideoSource.Url;
        videoCaptura.url = Application.streamingAssetsPath + "/NexaQuest_Captura_V6.mp4";
        videoCaptura.renderMode = UnityEngine.Video.VideoRenderMode.APIOnly;
        videoCaptura.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.Direct;
        videoCaptura.isLooping = false;
        videoCaptura.loopPointReached += v => EncerrarCaptura();
        videoCaptura.errorReceived += (v, erro) => { Debug.LogError(erro); EncerrarCaptura(); };
        videoCaptura.prepareCompleted += v => { if (capturaAtiva) v.Play(); };
        videoCaptura.Prepare();
    }
    void EncerrarCaptura()
    {
        if (carregandoFinal) return;
        carregandoFinal = true;
        if (videoCaptura) videoCaptura.Stop();
        Time.timeScale = 1f;
        SceneManager.LoadScene("fase_bugX");
    }
    bool TeclaCaptura(bool teste)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (teste ? Keyboard.current.f8Key.wasPressedThisFrame : Keyboard.current.escapeKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(teste ? KeyCode.F8 : KeyCode.Escape)) return true;
#endif
        return false;
    }

    int depositados;

    string aviso = "";
    float avisoAte;

    void Start()
    {
        Time.timeScale = 1f;

        if (!spark || !centralCristais ||
            portais == null || portais.Length != 5)
        {
            Debug.LogError(
                "Configure Spark, Central Cristais e os cinco portais.",
                this
            );

            enabled = false;
            return;
        }

        for (int i = 0; i < 5; i++)
        {
            if (!portais[i])
            {
                Debug.LogError(
                    "Portal ausente no indice " + i,
                    this
                );

                enabled = false;
                return;
            }

            coresOriginais[i] = portais[i].color;
        }

        if (cristaisDepositados == null ||
            cristaisDepositados.Length != 5)
        {
            Debug.LogError(
                "Configure os cinco cristais.",
                this
            );

            enabled = false;
            return;
        }

        for (int i = 0; i < 5; i++)
        {
            if (!cristaisDepositados[i] ||
                !cristaisDepositados[i].sprite)
            {
                Debug.LogError(
                    "Cristal ausente no indice " + i,
                    this
                );

                enabled = false;
                return;
            }

            spritesOriginais[i] =
                cristaisDepositados[i].sprite;

            coresCristais[i] =
                cristaisDepositados[i].color;
        }

        depositados = 0;

        while (
            depositados < 5 &&
            PlayerPrefs.GetInt(
                Chave(depositados, "Depositado"), 0
            ) == 1
        )
        {
            depositados++;
        }

#if UNITY_EDITOR

        if (testarDepositoSudeste)
        {
            depositados = 4;
            depositoSudesteSimulado = true;
        }
        else if (testarDepositoSul)
        {
            depositados = 3;
            depositoSulSimulado = true;
        }

#endif

        Atualizar();

        NexaSparkBaseMovimento movimento =
            spark.GetComponent<NexaSparkBaseMovimento>();

        if (movimento != null)
            movimento.enabled = true;

        if (depositados == 0 && !Pendente())
        {
            Avisar(
                "Aproxime-se do portal Norte e pressione E."
            );
        }
    }

    string Chave(int i, string sufixo)
    {
        return "Nexa_" + regioes[i] + "_" + sufixo;
    }

    bool Pendente()
    {
        if (depositoSudesteSimulado)
            return depositados == 4;

        if (depositoSulSimulado)
            return depositados == 3;

        return depositados < 5 &&
            PlayerPrefs.GetInt(
                Chave(depositados, "Cristal"), 0
            ) == 1;
    }

    Color CorPortalBloqueado(int i)
    {
        return new Color(
            .35f,
            .35f,
            .35f,
            coresOriginais[i].a
        );
    }

    void Atualizar()
    {
        for (int i = 0; i < 5; i++)
        {
            bool liberado = i <= depositados;

            portais[i].color = liberado
                ? coresOriginais[i]
                : CorPortalBloqueado(i);

            bool recuperado = i < depositados;

            cristaisDepositados[i].sprite =
                spritesOriginais[i];

            cristaisDepositados[i].color =
                coresCristais[i];

            // Cristais ainda nao recuperados
            // ficam invisiveis, deixando os encaixes vazios.

            cristaisDepositados[i].enabled =
                recuperado;
        }
    }

    void Avisar(string texto)
    {
        aviso = texto;
        avisoAte = Time.unscaledTime + 4f;
    }

    int PortalProximo()
    {
        int melhor = -1;
        float distancia = alcancePortal;

        for (int i = 0; i < 5; i++)
        {
            float d = Mathf.Abs(
                spark.position.x -
                portais[i].transform.position.x
            );

            if (d <= distancia)
            {
                melhor = i;
                distancia = d;
            }
        }

        return melhor;
    }

    bool PertoCentral()
    {
        return Mathf.Abs(
            spark.position.x -
            centralCristais.position.x
        ) <= alcanceCentral;
    }

    void Update()
    {
        if (capturaAtiva)
        {
            if (TeclaCaptura(false) || Time.realtimeSinceStartup - inicioCaptura > 60f) EncerrarCaptura();
            return;
        }
#if UNITY_EDITOR
        if (TeclaCaptura(true)) { IniciarCaptura(); return; }
#endif
        if (animando) return;

        bool interagir = false;

#if ENABLE_INPUT_SYSTEM

        interagir =
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER

        interagir = Input.GetKeyDown(KeyCode.E);

#endif

        if (!interagir) return;

        if (depositados == 5 && PertoCentral())
        {
            if (
                Application.CanStreamedLevelBeLoaded(
                    "fase_bugX"
                )
            )
            {
                IniciarCaptura();
            }
            else
            {
                Avisar(
                    "Confronto final ainda em desenvolvimento."
                );
            }

            return;
        }

        if (PertoCentral() && Pendente())
        {
            StartCoroutine(AnimarDeposito());
            return;
        }

        if (
            Pendente() &&
            (depositoSulSimulado ||
             depositoSudesteSimulado)
        )
        {
            Avisar(
                "Aproxime-se da central e pressione E."
            );

            return;
        }

        int i = PortalProximo();

        if (i < 0)
        {
            Avisar("Aproxime-se de um portal.");
            return;
        }

        if (i > depositados)
        {
            Avisar(
                "Deposite o cristal da região anterior."
            );

            return;
        }

        if (i == depositados && Pendente())
        {
            Avisar(
                "Deposite seu cristal na central primeiro."
            );

            return;
        }

        string cena = cenas[i];

        if (!Application.CanStreamedLevelBeLoaded(cena))
        {
            Avisar(
                "Região fora da lista de cenas do Build."
            );

            return;
        }

        SceneManager.LoadScene(cena);
    }

    System.Collections.IEnumerator AnimarDeposito()
    {
        animando = true;

        int indice = depositados;

        SpriteRenderer cristal =
            cristaisDepositados[indice];

        Vector3 escala =
            cristal.transform.localScale;

        if (
            !depositoSulSimulado &&
            !depositoSudesteSimulado
        )
        {
            PlayerPrefs.SetInt(
                Chave(indice, "Depositado"), 1
            );

            PlayerPrefs.Save();
        }

        cristal.sprite = spritesOriginais[indice];
        cristal.color = coresCristais[indice];
        cristal.enabled = true;

        float t = 0f;

        while (t < .55f)
        {
            t += Time.unscaledDeltaTime;

            float pulso = Mathf.Sin(
                Mathf.Clamp01(t / .55f) * Mathf.PI
            );

            cristal.transform.localScale =
                escala * (1f + .25f * pulso);

            cristal.color = Color.Lerp(
                coresCristais[indice],
                Color.white,
                pulso
            );

            yield return null;
        }

        cristal.transform.localScale = escala;
        cristal.color = coresCristais[indice];

        depositados++;

        if (depositados < 5)
        {
            SpriteRenderer portal =
                portais[depositados];

            Color final =
                coresOriginais[depositados];

            Color inicio = portal.color;

            Vector3 escalaPortal =
                portal.transform.localScale;

            float duracao = Mathf.Max(
                .2f, duracaoDesbloqueio
            );

            Avisar(
                "DESBLOQUEANDO " +
                nomes[depositados] + "..."
            );

            t = 0f;

            while (t < duracao)
            {
                t += Time.unscaledDeltaTime;

                float k =
                    Mathf.Clamp01(t / duracao);

                float pulso =
                    Mathf.Sin(k * Mathf.PI);

                portal.color = Color.Lerp(
                    inicio,
                    final,
                    Mathf.SmoothStep(0f, 1f, k)
                );

                portal.transform.localScale =
                    escalaPortal *
                    (1f + .08f * pulso);

                yield return null;
            }

            portal.transform.localScale =
                escalaPortal;
        }

        Atualizar();

        animando = false;

        if (depositados < 5)
        {
            Avisar(
                nomes[depositados] +
                " DESBLOQUEADO!"
            );
        }
        else
        {
            Avisar(
                "Cinco cristais recuperados!"
            );
            IniciarCaptura();
        }
    }

    void OnGUI()
    {
        if (capturaAtiva)
        {
            GUI.depth = -10000;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (videoCaptura && videoCaptura.texture)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), videoCaptura.texture, ScaleMode.ScaleToFit);
            return;
        }
        if (!enabled || !spark) return;

        Matrix4x4 anterior = GUI.matrix;

        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(
                Screen.width / 1280f,
                Screen.height / 720f,
                1
            )
        );

        GUIStyle titulo = new GUIStyle(
            GUI.skin.label
        )
        {
            fontSize = 25,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };

        titulo.normal.textColor = Color.white;

        GUIStyle texto = new GUIStyle(titulo)
        {
            fontSize = 18,
            wordWrap = true
        };

        GUI.Label(
            new Rect(0, 8, 1280, 38),
            "BASE CENTRAL — CRISTAIS: " +
            depositados + "/5",
            titulo
        );

        int i = PortalProximo();

        string instrucao =
            "A/D ou setas: mover | E: interagir";

        if (depositados == 5)
        {
            instrucao =
                "Cinco cristais recuperados! " +
                "Vá à central e pressione E " +
                "para o confronto final.";
        }

        if (Pendente())
        {
            instrucao =
                "Vá à central e pressione E " +
                "para depositar o cristal.";
        }
        else if (i >= 0 && depositados < 5)
        {
            instrucao =
                nomes[i] + " — " + materias[i] +
                (
                    i > depositados
                    ? " | Bloqueado"
                    : " | E: entrar"
                );
        }

        if (Time.unscaledTime < avisoAte)
            instrucao = aviso;

        GUI.Label(
            new Rect(20, 665, 1240, 45),
            instrucao,
            texto
        );

        GUI.matrix = anterior;
    }
}




