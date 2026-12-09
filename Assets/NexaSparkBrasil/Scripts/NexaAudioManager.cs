
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class NexaAudioManager : MonoBehaviour
{
    public static NexaAudioManager Instance;

    private AudioSource musica;
    private AudioSource efeitos;

    private string faixaAtual = "";
    private bool aberturaAtiva;
    private float volumeLocal = 1f;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CriarAutomaticamente()
    {
        if (Instance != null) return;

        GameObject obj = new GameObject("NexaAudioManager");
        obj.AddComponent<NexaAudioManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musica = gameObject.AddComponent<AudioSource>();
        musica.loop = true;
        musica.playOnAwake = false;
        musica.spatialBlend = 0f;

        efeitos = gameObject.AddComponent<AudioSource>();
        efeitos.playOnAwake = false;
        efeitos.spatialBlend = 0f;

        SceneManager.sceneLoaded += CenaCarregada;
    }

    void Start()
    {
        EscolherMusica(SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        musica.volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat("Nexa_Volume_Musica", 1f)
            * volumeLocal
        );

        efeitos.volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat("Nexa_Volume_Efeitos", 1f)
        );

        if (SceneManager.GetActiveScene().name
            == "Menu_Principal")
        {
            VideoPlayer[] videos =
                FindObjectsByType<VideoPlayer>(
                    FindObjectsSortMode.None
                );

            bool reproduzindo = false;

            foreach (VideoPlayer video in videos)
            {
                if (video.isPlaying)
                {
                    reproduzindo = true;
                    break;
                }
            }

            if (reproduzindo && !aberturaAtiva)
            {
                aberturaAtiva = true;
                Tocar("Musica_Cutscene01", false, 0.65f);
            }
            else if (!reproduzindo && aberturaAtiva)
            {
                aberturaAtiva = false;
                Tocar("Musica_Cutscene01", true, 0.25f);
            }
        }
    }

    void CenaCarregada(Scene cena, LoadSceneMode modo)
    {
        aberturaAtiva = false;
        EscolherMusica(cena.name);
    }

    void EscolherMusica(string cena)
    {
        string nome = cena.ToLowerInvariant();

        if (nome.Contains("bugx") ||
            nome.Contains("bug_x"))
        {
            Tocar("Musica_BugX", true, 0.65f);
        }
        else if (nome.Contains("nordeste"))
        {
            Tocar("Musica_Nordeste", true, 0.55f);
        }
        else if (nome.Contains("norte"))
        {
            Tocar("Musica_Norte", true, 0.55f);
        }
        else if (nome.Contains("centro"))
        {
            Tocar("Musica_Centro_Oeste", true, 0.55f);
        }
        else if (nome.Contains("sudeste") ||
                 nome.Contains("suldeste"))
        {
            Tocar("Musica_Sudeste", true, 0.55f);
        }
        else if (nome.Contains("sul"))
        {
            Tocar("Musica_Sul", true, 0.55f);
        }
        else if (nome.Contains("base"))
        {
            Tocar("Ambiente_BaseCentral", true, 0.40f);
        }
        else if (nome.Contains("menu"))
        {
            Tocar("Musica_Cutscene01", true, 0.25f);
        }
        else
        {
            musica.Stop();
            faixaAtual = "";
        }
    }

    public void Tocar(
        string arquivo,
        bool repetir = true,
        float volume = 0.55f)
    {
        AudioClip clip = Resources.Load<AudioClip>(
            "Audio/Musicas/" + arquivo
        );

        if (clip == null)
        {
            Debug.LogWarning(
                "NEXA AUDIO: Musica nao encontrada: " +
                arquivo
            );
            return;
        }

        musica.Stop();

        faixaAtual = arquivo;
        volumeLocal = volume;

        musica.clip = clip;
        musica.loop = repetir;

        musica.volume = Mathf.Clamp01(
            PlayerPrefs.GetFloat("Nexa_Volume_Musica", 1f)
            * volumeLocal
        );

        musica.Play();

        Debug.Log("NEXA AUDIO: Tocando " + arquivo);
    }

    public static void TocarEfeito(string arquivo)
    {
        if (Instance == null) return;

        AudioClip clip = Resources.Load<AudioClip>(
            "Audio/Efeitos/" + arquivo
        );

        if (clip != null)
            Instance.efeitos.PlayOneShot(clip);
    }

    public static void TocarSegundaCutscene()
    {
        if (Instance != null)
        {
            Instance.Tocar(
                "Musica_Cutscene02", true, 0.65f
            );
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= CenaCarregada;
            Instance = null;
        }
    }
}
