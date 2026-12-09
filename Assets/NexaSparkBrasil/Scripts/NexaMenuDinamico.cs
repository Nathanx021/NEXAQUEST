
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

public class NexaMenuDinamico : MonoBehaviour
{
    NexaMenuPrincipal menu;
    RectTransform capa;
    Font fonte;
    GameObject grupo;
    GameObject modal;
    static Sprite arte;
    bool ultimoSave;

    Color ciano = new Color32(40, 225, 255, 255);
    Color azul = new Color32(5, 27, 58, 255);

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Inicializar()
    {
        SceneManager.sceneLoaded -= Carregar;
        SceneManager.sceneLoaded += Carregar;
    }

    static void Carregar(Scene cena, LoadSceneMode modo)
    {
        if (cena.name != "Menu_Principal") return;

        GameObject obj = new GameObject("Menu Dinamico");
        obj.AddComponent<NexaMenuDinamico>();
    }

    void Start()
    {
        menu = FindFirstObjectByType<NexaMenuPrincipal>();

        GameObject objetoCapa = GameObject.Find("Capa");

        if (menu == null || objetoCapa == null)
        {
            Debug.LogError("NEXA: Menu ou Capa ausente.");
            return;
        }

        capa = objetoCapa.GetComponent<RectTransform>();
        fonte = Resources.GetBuiltinResource<Font>(
            "LegacyRuntime.ttf");

        string[] antigos = {
            "Jogar", "Continuar",
            "Configuracoes", "Creditos"
        };

        foreach (string nome in antigos)
        {
            Transform filho = capa.Find(nome);
            if (filho != null)
                filho.gameObject.SetActive(false);
        }

        MontarMenu();
    }

    void Update()
    {
        if (grupo == null || !grupo.activeSelf || modal != null) return;
        if (ultimoSave == TemSave()) return;

        grupo.SetActive(false);
        Destroy(grupo);
        MontarMenu();
    }

    bool TemSave()
    {
        if (PlayerPrefs.GetInt(
            "Nexa_Introducao_Vista", 0) == 1)
            return true;

        string[] regioes = {
            "Norte", "Nordeste",
            "Centro_Oeste", "Sul", "Sudeste"
        };

        foreach (string r in regioes)
        {
            if (PlayerPrefs.GetInt(
                "Nexa_" + r + "_Cristal", 0) == 1)
                return true;

            if (PlayerPrefs.GetInt(
                "Nexa_" + r + "_Depositado", 0) == 1)
                return true;
        }

        return false;
    }

    void MontarMenu()
    {
        grupo = Area(
            capa, "Botoes Dinamicos",
            0, 0, 1, 1).gameObject;

        RectTransform raiz =
            grupo.GetComponent<RectTransform>();

        bool salvo = TemSave();
        ultimoSave = salvo;

        float y = .54f;
        float altura = salvo ? .082f : .102f;
        float espaco = salvo ? .091f : .116f;

        Botao(raiz, "JOGAR", y, altura, NovoJogo);
        y -= espaco;

        if (salvo)
        {
            Botao(raiz, "CONTINUAR", y, altura,
                menu.Continuar);

            y -= espaco;
        }

        Botao(raiz, "OPÇÕES", y, altura,
            menu.Configuracoes);

        y -= espaco;

        Botao(raiz, "SAIR", y, altura, ConfirmarSaida);

        y -= espaco;

        Botao(raiz, "CRÉDITOS", y, altura,
            menu.Creditos);

        if (menu.painel != null)
            menu.painel.transform.SetAsLastSibling();
    }

    void NovoJogo()
    {
        if (TemSave())
        {
            Confirmar(
                "INICIAR NOVO JOGO?\nO progresso anterior será apagado.",
                menu.Jogar
            );
        }
        else
        {
            menu.Jogar();
        }
    }

    void ConfirmarSaida()
    {
        Confirmar(
            "DESEJA SAIR DO JOGO?",
            Sair
        );
    }

    void Sair()
    {
        PlayerPrefs.Save();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        grupo.SetActive(false);

        AudioListener.pause = true;

        RectTransform tela = Area(
            capa, "Sessao Encerrada",
            0, 0, 1, 1);

        tela.gameObject.AddComponent<Image>().color =
            new Color32(3, 12, 28, 255);

        Texto(tela,
            "OBRIGADO POR JOGAR!\n\nNEXA QUEST\n\nVocê pode fechar esta aba.",
            .15f, .40f, .85f, .80f);

        Botao(tela, "VOLTAR AO MENU", .30f, .09f,
            () =>
            {
                AudioListener.pause = false;
                Destroy(tela.gameObject);
                grupo.SetActive(true);
            });
#else
        Application.Quit();
#endif
    }

    void Confirmar(string mensagem, UnityAction acao)
    {
        if (modal != null) return;

        RectTransform painel = Area(
            capa, "Confirmacao", 0, 0, 1, 1);

        modal = painel.gameObject;

        painel.gameObject.AddComponent<Image>().color =
            new Color32(0, 8, 22, 245);

        Texto(painel, mensagem,
            .15f, .56f, .85f, .80f);

        Botao(painel, "CONFIRMAR", .40f, .10f,
            () =>
            {
                modal.SetActive(false);
                Destroy(modal);
                modal = null;
                acao.Invoke();
            });

        Botao(painel, "CANCELAR", .26f, .10f,
            () =>
            {
                modal.SetActive(false);
                Destroy(modal);
                modal = null;
            });
    }

    void Botao(RectTransform pai, string nome,
        float y, float altura, UnityAction acao)
    {
        RectTransform r = Area(
            pai, nome,
            .36f, y - altura,
            .66f, y);

        Image borda = r.gameObject.AddComponent<Image>();
        borda.sprite = Arte();
        borda.color = Color.white;

        RectTransform interior = Area(
            r, "Interior", .015f, .065f, .985f, .935f);

        Image fundo =
            interior.gameObject.AddComponent<Image>();

        fundo.color = azul;
        fundo.enabled = false;
        fundo.raycastTarget = false;

        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = borda;

        ColorBlock cores = b.colors;
        cores.normalColor = Color.white;
        cores.highlightedColor =
            new Color(.75f, 1f, 1f);
        cores.pressedColor =
            new Color(.45f, .8f, 1f);
        b.colors = cores;

        b.onClick.AddListener(acao);

        string simbolo = nome == "JOGAR" ? "▶" :
            nome == "CONTINUAR" ? "▣" :
            nome == "OPÇÕES" ? "⚙" :
            nome == "SAIR" ? "↪" :
            nome == "CRÉDITOS" ? "★" : "";

        if (simbolo != "")
        {
            Texto(interior, simbolo,
                .04f, .08f, .22f, .92f);

            interior.GetChild(
                interior.childCount - 1
            ).GetComponent<Text>().color = ciano;
        }

        Texto(interior, nome,
            simbolo == "" ? .03f : .23f,
            .08f, .97f, .92f);
    }

    RectTransform Area(Transform pai, string nome,
        float x1, float y1, float x2, float y2)
    {
        GameObject obj = new GameObject(
            nome, typeof(RectTransform));

        RectTransform r =
            obj.GetComponent<RectTransform>();

        r.SetParent(pai, false);
        r.anchorMin = new Vector2(x1, y1);
        r.anchorMax = new Vector2(x2, y2);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;

        return r;
    }

    void Texto(Transform pai, string valor,
        float x1, float y1, float x2, float y2)
    {
        RectTransform r = Area(
            pai, "Texto", x1, y1, x2, y2);

        Text t = r.gameObject.AddComponent<Text>();

        t.font = fonte;
        t.text = valor;
        t.color = Color.white;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 10;
        t.resizeTextMaxSize = 48;
        t.raycastTarget = false;

        Outline contorno =
            r.gameObject.AddComponent<Outline>();

        contorno.effectColor = Color.black;
        contorno.effectDistance = new Vector2(2, -2);
    }

    static Sprite Arte()
    {
        if (arte != null) return arte;

        int w = 512, h = 96;

        Texture2D t = new Texture2D(
            w, h, TextureFormat.RGBA32, false);

        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;

        Color32[] p = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float a = Mathf.Min(x, w - 1 - x);
                float b = Mathf.Min(y, h - 1 - y);

                float d = Mathf.Min(
                    Mathf.Min(a, b),
                    (a + b - 23f) * .7071f
                );

                Color c = Color.clear;

                if (d >= 0 && d < 4)
                    c = new Color32(3, 10, 29, 255);

                else if (d >= 4 && d < 8)
                    c = new Color32(0, 96, 170, 255);

                else if (d >= 8 && d < 12)
                    c = new Color32(80, 245, 255, 255);

                else if (d >= 12 && d < 15)
                    c = new Color32(0, 155, 235, 255);

                else if (d >= 15)
                    c = Color.Lerp(
                        new Color32(4, 17, 39, 255),
                        new Color32(10, 57, 105, 255),
                        Mathf.Exp(-(d - 15) / 9f)
                    );

                p[y * w + x] = c;
            }
        }

        t.SetPixels32(p);
        t.Apply();

        arte = Sprite.Create(
            t,
            new Rect(0, 0, w, h),
            new Vector2(.5f, .5f)
        );

        return arte;
    }
}
