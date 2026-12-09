





using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class NexaMenuPrincipal : MonoBehaviour
{
    public GameObject painel;
    public Text mensagem;
    public Slider volume;

    private VideoPlayer videoIntro;
    private GameObject telaIntro;
    private RawImage imagemIntro;
    private bool introIniciada;
    private bool introFinalizada;

    private GameObject interfaceNova;
    private Font fonte;

    private static readonly Color Ciano =
        new Color32(40, 220, 245, 255);

    public static float VolumeMusica =>
        PlayerPrefs.GetFloat("Nexa_Volume_Musica", 1f);

    public static float VolumeEfeitos =>
        PlayerPrefs.GetFloat("Nexa_Volume_Efeitos", 1f);

    void Awake()
    {
        AudioListener.volume = 1f;

        fonte = Resources.GetBuiltinResource<Font>(
            "LegacyRuntime.ttf"
        );

        if (painel != null)
            painel.SetActive(false);
    }

    public string siteNexaQuest = "https://nexa-play-api-7ida.onrender.com/";
    const string SiteOficial = "https://nexa-play-api-7ida.onrender.com/";
    void Start()
    {
        if (PlayerPrefs.GetInt("Nexa_AbrirCreditos", 0) == 1)
        {
            PlayerPrefs.DeleteKey("Nexa_AbrirCreditos"); PlayerPrefs.Save();
            StartCoroutine(AbrirCreditosAutomaticos());
        }
    }
    System.Collections.IEnumerator AbrirCreditosAutomaticos()
    {
        yield return null;
        Creditos();
    }
    public void Jogar()
    {
        if (introIniciada) return;

        if (!Application.CanStreamedLevelBeLoaded("Base_Central"))
        {
            Debug.LogError(
                "Adicione Base_Central a lista de cenas do Build."
            );
            return;
        }

        introIniciada = true;
        introFinalizada = false;

        string[] regioes = {
            "Norte",
            "Nordeste",
            "Centro_Oeste",
            "Sul",
            "Sudeste"
        };

        string[] dados = {
            "Cristal",
            "Depositado",
            "Tempo",
            "Moedas"
        };

        foreach (string regiao in regioes)
        {
            foreach (string dado in dados)
            {
                PlayerPrefs.DeleteKey(
                    "Nexa_" + regiao + "_" + dado
                );
            }
        }

        PlayerPrefs.SetInt("Nexa_Introducao_Vista", 0);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        if (painel != null)
            painel.SetActive(false);

        ReproduzirIntroducao();
    }

    private void ReproduzirIntroducao()
    {
        telaIntro = new GameObject(
            "Cutscene_Abertura",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(GraphicRaycaster)
        );

        Canvas canvas = telaIntro.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;

        Image fundo = Bloco(
            telaIntro.transform,
            "Fundo Preto",
            0, 0, 1, 1,
            Color.black
        );

        fundo.raycastTarget = true;

        imagemIntro = Area(
            "Video",
            telaIntro.transform,
            0, 0, 1, 1
        ).gameObject.AddComponent<RawImage>();

        imagemIntro.color = Color.black;
        imagemIntro.raycastTarget = true;

        AspectRatioFitter proporcao =
            imagemIntro.gameObject.AddComponent<AspectRatioFitter>();

        proporcao.aspectMode =
            AspectRatioFitter.AspectMode.FitInParent;

        proporcao.aspectRatio = 16f / 9f;

        Text carregando = Texto(
            telaIntro.transform,
            "CARREGANDO INTRODUCAO...",
            .15f, .40f, .85f, .60f,
            32,
            Color.white
        );

        videoIntro = telaIntro.AddComponent<VideoPlayer>();

        videoIntro.playOnAwake = false;
        videoIntro.source = VideoSource.Url;
        videoIntro.renderMode = VideoRenderMode.APIOnly;
        videoIntro.isLooping = false;
        videoIntro.waitForFirstFrame = true;
        videoIntro.audioOutputMode = VideoAudioOutputMode.None;

        string caminho = Application.streamingAssetsPath
            .TrimEnd('/', '\\');

        videoIntro.url =
            caminho + "/NexaQuest_Abertura_V9.mp4";

        videoIntro.prepareCompleted += (vp) =>
        {
            if (vp.height > 0)
            {
                proporcao.aspectRatio =
                    (float)vp.width / vp.height;
            }

            vp.Play();
        };

        videoIntro.started += (vp) =>
        {
            imagemIntro.texture = vp.texture;
            imagemIntro.color = Color.white;

            if (carregando != null)
                carregando.gameObject.SetActive(false);
        };

        videoIntro.loopPointReached += (vp) =>
        {
            FinalizarIntroducao();
        };

        videoIntro.errorReceived += (vp, erro) =>
        {
            Debug.LogError(
                "Erro na cutscene de abertura: " + erro
            );

            if (introFinalizada) return;

            if (telaIntro != null)
                Destroy(telaIntro);

            videoIntro = null;
            telaIntro = null;
            imagemIntro = null;
            introIniciada = false;
        };

        videoIntro.Prepare();
    }

    void Update()
    {
        if (introIniciada &&
            !introFinalizada &&
            videoIntro != null &&
            imagemIntro != null &&
            videoIntro.isPrepared &&
            videoIntro.texture != null)
        {
            imagemIntro.texture = videoIntro.texture;
            imagemIntro.color = Color.white;
        }
    }

    private void FinalizarIntroducao()
    {
        if (introFinalizada) return;

        introFinalizada = true;

        PlayerPrefs.SetInt("Nexa_Introducao_Vista", 1);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        // Mantem a tela da cutscene visivel
        // durante o carregamento da Base Central.

        if (imagemIntro != null)
        {
            imagemIntro.texture = null;
            imagemIntro.color = Color.black;
        }

        // A tela e o VideoPlayer serao removidos
        // automaticamente quando a cena mudar.

        SceneManager.LoadSceneAsync(
            "Base_Central",
            LoadSceneMode.Single
        );
    }

    public void Continuar()
    {
        if (introIniciada) return;

        AbrirBase();
    }

    void AbrirBase()
    {
        if (Application.CanStreamedLevelBeLoaded("Base_Central"))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Base_Central");
        }
        else
        {
            Debug.LogError(
                "Base_Central nao esta na lista de cenas do Build."
            );
        }
    }

    public void Configuracoes()
    {
        if (!introIniciada)
            AbrirPainel(false);
    }

    public void Creditos()
    {
        if (!introIniciada)
            AbrirPainel(true);
    }

    public void Fechar()
    {
        if (painel != null)
            painel.SetActive(false);
    }

    public void Volume(float valor)
    {
        SalvarVolume("Nexa_Volume_Musica", valor);
    }

    void SalvarVolume(string chave, float valor)
    {
        PlayerPrefs.SetFloat(
            chave,
            Mathf.Clamp01(valor)
        );

        PlayerPrefs.Save();
    }

    void AbrirPainel(bool creditos)
    {
        if (painel == null) return;

        painel.SetActive(true);
        painel.transform.SetAsLastSibling();

        foreach (Transform filho in painel.transform)
            filho.gameObject.SetActive(false);

        if (interfaceNova != null)
            Destroy(interfaceNova);

        Image fundo = painel.GetComponent<Image>();

        if (fundo != null)
        {
            fundo.color = new Color32(5, 12, 28, 255);
            fundo.raycastTarget = true;
        }

        RectTransform raiz =
            painel.GetComponent<RectTransform>();

        raiz.anchorMin = new Vector2(.16f, .12f);
        raiz.anchorMax = new Vector2(.84f, .88f);
        raiz.offsetMin = raiz.offsetMax = Vector2.zero;

        interfaceNova = Area(
            "Interface Nexa",
            raiz,
            0, 0, 1, 1
        ).gameObject;

        RectTransform ui =
            interfaceNova.GetComponent<RectTransform>();

        Bloco(
            ui, "Moldura",
            .015f, .025f, .985f, .975f,
            Ciano
        );

        Bloco(
            ui, "Interior",
            .021f, .035f, .979f, .965f,
            new Color32(9, 24, 47, 255)
        );

        Bloco(
            ui, "Cabecalho",
            .04f, .78f, .96f, .94f,
            new Color32(15, 52, 78, 255)
        );

        Texto(
            ui,
            creditos ? "CREDITOS" : "CONFIGURACOES",
            .06f, .79f, .94f, .93f,
            42,
            Ciano
        );

        if (creditos)
        {
            Texto(
                ui, "NEXAQUEST",
                .08f, .49f, .92f, .73f,
                48, Color.white
            );

            Texto(
                ui, "Projeto educacional - Nexa Play",
                .08f, .30f, .92f, .48f,
                28, Ciano
            );
            if (!string.IsNullOrWhiteSpace(SiteOficial))
            {
                Image link = Bloco(ui, "Site", .25f, .21f, .75f, .30f, new Color32(12, 53, 78, 255));
                link.raycastTarget = true;
                Button b = link.gameObject.AddComponent<Button>(); b.targetGraphic = link;
                b.onClick.AddListener(() => Application.OpenURL(SiteOficial));
                Texto(link.rectTransform, "ACESSAR SITE NEXAQUEST", 0, 0, 1, 1, 22, Ciano);
            }
        }
        else
        {
            Controle(
                ui,
                "MUSICA DE FUNDO",
                "Nexa_Volume_Musica",
                VolumeMusica,
                .52f
            );

            Controle(
                ui,
                "EFEITOS SONOROS",
                "Nexa_Volume_Efeitos",
                VolumeEfeitos,
                .27f
            );
        }

        Image voltar = Bloco(
            ui, "Voltar",
            .34f, .07f, .66f, .20f,
            Ciano
        );

        voltar.raycastTarget = true;

        Button botao =
            voltar.gameObject.AddComponent<Button>();

        botao.targetGraphic = voltar;
        botao.onClick.AddListener(Fechar);

        Bloco(
            voltar.rectTransform,
            "Interior",
            .025f, .07f, .975f, .93f,
            new Color32(12, 53, 78, 255)
        );

        Texto(
            voltar.rectTransform,
            "VOLTAR",
            0, 0, 1, 1,
            30,
            Color.white
        );
    }

    RectTransform Area(
        string nome,
        Transform pai,
        float x,
        float y,
        float X,
        float Y)
    {
        GameObject obj =
            new GameObject(nome, typeof(RectTransform));

        RectTransform r =
            obj.GetComponent<RectTransform>();

        r.SetParent(pai, false);

        r.anchorMin = new Vector2(x, y);
        r.anchorMax = new Vector2(X, Y);

        r.offsetMin = r.offsetMax = Vector2.zero;

        return r;
    }

    Image Bloco(
        Transform pai,
        string nome,
        float x,
        float y,
        float X,
        float Y,
        Color cor)
    {
        Image img = Area(
            nome, pai, x, y, X, Y
        ).gameObject.AddComponent<Image>();

        img.color = cor;
        img.raycastTarget = false;

        return img;
    }

    Text Texto(
        Transform pai,
        string texto,
        float x,
        float y,
        float X,
        float Y,
        int tamanho,
        Color cor)
    {
        Text t = Area(
            "Texto", pai, x, y, X, Y
        ).gameObject.AddComponent<Text>();

        t.font = fonte;
        t.text = texto;
        t.fontSize = tamanho;
        t.color = cor;

        t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = FontStyle.Bold;

        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = tamanho;

        t.raycastTarget = false;

        return t;
    }

    void Controle(
        Transform pai,
        string titulo,
        string chave,
        float valor,
        float y)
    {
        Bloco(
            pai, titulo,
            .07f, y, .93f, y + .22f,
            new Color32(15, 37, 62, 255)
        );

        Texto(
            pai, titulo,
            .09f, y + .11f, .68f, y + .21f,
            28, Color.white
        );

        Text porcentagem = Texto(
            pai,
            Mathf.RoundToInt(valor * 100) + "%",
            .72f, y + .11f, .91f, y + .21f,
            28, Ciano
        );

        RectTransform r = Area(
            "Slider " + titulo,
            pai,
            .12f, y + .025f, .88f, y + .10f
        );

        Image trilho =
            r.gameObject.AddComponent<Image>();

        trilho.color = new Color32(38, 70, 94, 255);

        Slider s =
            r.gameObject.AddComponent<Slider>();

        RectTransform faixa = Area(
            "Faixa", r,
            .02f, .2f, .98f, .8f
        );

        Image preenchimento = Bloco(
            faixa,
            "Preenchimento",
            0, 0, 1, 1,
            Ciano
        );

        RectTransform curso = Area(
            "Curso", r,
            .02f, 0, .98f, 1
        );

        Image cursor = Bloco(
            curso,
            "Cursor",
            0, 0, 0, 1,
            Color.white
        );

        cursor.rectTransform.sizeDelta =
            new Vector2(22, 8);

        cursor.raycastTarget = true;

        s.fillRect = preenchimento.rectTransform;
        s.handleRect = cursor.rectTransform;
        s.targetGraphic = cursor;

        s.minValue = 0;
        s.maxValue = 1;

        s.SetValueWithoutNotify(valor);

        s.onValueChanged.AddListener(v =>
        {
            porcentagem.text =
                Mathf.RoundToInt(v * 100) + "%";

            SalvarVolume(chave, v);
        });
    }
}




