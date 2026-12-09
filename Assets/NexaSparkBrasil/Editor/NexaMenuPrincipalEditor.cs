


using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class NexaMenuPrincipalEditor
{
    static Font fonte;
    [MenuItem("Nexa Spark Brasil/Menu/Criar menu principal")]
    static void Criar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        const string pasta = "Assets/NexaSparkBrasil/Art/MenuPrincipal";
        const string destino = "Assets/NexaSparkBrasil/Scenes/Menu_Principal.unity";
        var sprite = AssetDatabase.FindAssets("t:Sprite", new[] { pasta })
            .Select(g => AssetDatabase.GUIDToAssetPath(g))
            .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>()).FirstOrDefault();
        if (!sprite) { Debug.LogError("Importe a capa como Sprite na pasta MenuPrincipal."); return; }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(destino)) { Debug.LogWarning("Menu ja existe. Abra a cena para editar."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var camera = new GameObject("Main Camera", typeof(Camera));
        camera.tag = "MainCamera";
        camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        camera.GetComponent<Camera>().backgroundColor = Color.black;
        var raiz = new GameObject("Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(NexaMenuPrincipal));
        raiz.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = raiz.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(sprite.rect.width, sprite.rect.height);
        var fundo = Imagem("Capa", raiz.transform, Color.white);
        fundo.sprite = sprite;
        fundo.raycastTarget = false;
        var fit = fundo.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = sprite.rect.width / sprite.rect.height;
        var menu = raiz.GetComponent<NexaMenuPrincipal>();
        // Posicoes iniciais aproximadas: ajuste os RectTransforms sobre a arte.
        Botao("Jogar", fundo.transform, new Vector2(.5f, .48f), new Vector2(.29f, .075f), menu.Jogar, false);
        Botao("Continuar", fundo.transform, new Vector2(.5f, .37f), new Vector2(.29f, .075f), menu.Continuar, false);
        Botao("Configuracoes", fundo.transform, new Vector2(.5f, .26f), new Vector2(.29f, .075f), menu.Configuracoes, false);
        Botao("Creditos", fundo.transform, new Vector2(.5f, .15f), new Vector2(.29f, .075f), menu.Creditos, false);
        var painel = Imagem("Painel", fundo.transform, new Color(.025f, .06f, .12f, .98f));
        Pos(painel.rectTransform, new Vector2(.5f, .5f), new Vector2(.65f, .65f));
        menu.painel = painel.gameObject;
        menu.mensagem = Texto("Mensagem", painel.transform, "", 34);
        Pos(menu.mensagem.rectTransform, new Vector2(.5f, .65f), new Vector2(.9f, .55f));
        var sliderGO = new GameObject("Volume", typeof(RectTransform), typeof(Slider));
        sliderGO.transform.SetParent(painel.transform, false);
        var slider = sliderGO.GetComponent<Slider>();
        Pos(sliderGO.GetComponent<RectTransform>(), new Vector2(.5f, .32f), new Vector2(.65f, .07f));
        var trilho = Imagem("Trilho", sliderGO.transform, Color.gray);
        Pos(trilho.rectTransform, new Vector2(.5f, .5f), new Vector2(1, .3f));
        var handle = Imagem("Controle", sliderGO.transform, Color.cyan);
        Pos(handle.rectTransform, new Vector2(.5f, .5f), new Vector2(.06f, 1));
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        menu.volume = slider;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, menu.Volume);
        Botao("Voltar", painel.transform, new Vector2(.5f, .12f), new Vector2(.35f, .12f), menu.Fechar, true);
        painel.gameObject.SetActive(false);
        var eventos = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        eventos.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        eventos.AddComponent<StandaloneInputModule>();
#endif
        EditorSceneManager.SaveScene(cena, destino);
        var cenas = EditorBuildSettings.scenes.Where(s => s.path != destino).ToList();
        cenas.Insert(0, new EditorBuildSettingsScene(destino, true));
        EditorBuildSettings.scenes = cenas.ToArray();
        Debug.Log("Menu criado. Confira o alinhamento dos botoes antes de publicar.");
    }
    static void Pos(RectTransform r, Vector2 centro, Vector2 tamanho)
    {
        r.anchorMin = centro - tamanho / 2; r.anchorMax = centro + tamanho / 2;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }
    static Image Imagem(string nome, Transform pai, Color cor)
    {
        var g = new GameObject(nome, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(pai, false);
        var i = g.GetComponent<Image>(); i.color = cor;
        Pos(i.rectTransform, new Vector2(.5f, .5f), Vector2.one); return i;
    }
    static Text Texto(string nome, Transform pai, string texto, int tamanho)
    {
        var g = new GameObject(nome, typeof(RectTransform), typeof(Text));
        g.transform.SetParent(pai, false);
        var t = g.GetComponent<Text>(); t.font = fonte; t.text = texto; t.fontSize = tamanho;
        t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.raycastTarget = false;
        Pos(t.rectTransform, new Vector2(.5f, .5f), Vector2.one); return t;
    }
    static void Botao(string nome, Transform pai, Vector2 centro, Vector2 tamanho, UnityAction acao, bool visivel)
    {
        var i = Imagem(nome, pai, visivel ? new Color(.05f, .35f, .45f, 1) : new Color(0, 0, 0, 0));
        Pos(i.rectTransform, centro, tamanho);
        var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i;
        var c = b.colors; c.normalColor = i.color; c.highlightedColor = new Color(0, .9f, 1, .25f); c.pressedColor = new Color(0, .9f, 1, .45f); c.selectedColor = c.highlightedColor; b.colors = c;
        // Image branca permite que o ColorTint controle a transparencia.
        i.color = Color.white;
        UnityEventTools.AddPersistentListener(b.onClick, acao);
        if (visivel) Texto("Texto", i.transform, nome, 28);
    }
}




