
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

public class NexaInstaladorAudio
{
    static bool instalando;

    [MenuItem("Nexa Spark Brasil/Instalar todas as musicas")]
    public static async void Instalar()
    {
        if (instalando) return;

        instalando = true;

        string pasta = "Assets/Resources/Audio/Musicas";
        Directory.CreateDirectory(pasta);

        string[,] musicas =
        {
            {"bamboo-blitz", "bamboo_blitz.flac", "Musica_Norte"},
            {"feel-good-island-loop", "feel_good_island_loop.ogg", "Musica_Nordeste"},
            {"exploration-theme", "", "Musica_Centro_Oeste"},
            {"sunset-plains", "sunset_plains.wav", "Musica_Sul"},
            {"specular-city", "specular_city.mp3", "Musica_Sudeste"},
            {"dark-sci-fi-audio-pack", "airy.mp3", "Ambiente_BaseCentral"},
            {"at-home-orchestral", "cinematic-calm.wav", "Musica_Cutscene01"},
            {"dark-sci-fi-audio-pack", "urgent.mp3", "Musica_Cutscene02"},
            {"determined-pursuit-epic-orchestra-loop", "determined_pursuit_loop.wav", "Musica_BugX"}
        };

        int sucesso = 0;

        try
        {
            using (WebClient web = new WebClient())
            {
                web.Headers["User-Agent"] = "Mozilla/5.0";

                for (int i = 0; i < musicas.GetLength(0); i++)
                {
                    string nome = musicas[i, 2];

                    try
                    {
                        EditorUtility.DisplayProgressBar(
                            "Nexa - Instalando audio",
                            nome,
                            (float)i / musicas.GetLength(0)
                        );

                        string pagina =
                            "https://opengameart.org/content/" +
                            musicas[i, 0];

                        string html = await web.DownloadStringTaskAsync(
                            new Uri(pagina)
                        );

                        var links = Regex.Matches(
                            html,
                            @"href\s*=\s*[""']([^""']+\.(?:ogg|mp3|wav|flac))[""']",
                            RegexOptions.IgnoreCase
                        );

                        string endereco = null;
                        string alternativa = null;

                        foreach (Match link in links)
                        {
                            string url = WebUtility.HtmlDecode(
                                link.Groups[1].Value
                            );

                            if (musicas[i, 1] != "" &&
                                url.EndsWith(
                                    musicas[i, 1],
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                endereco = url;
                                break;
                            }

                            if (musicas[i, 0] != "dark-sci-fi-audio-pack")
                            {
                                if (alternativa == null)
                                    alternativa = url;

                                if (url.EndsWith(
                                    ".ogg",
                                    StringComparison.OrdinalIgnoreCase))
                                {
                                    alternativa = url;
                                }
                            }
                        }

                        if (endereco == null)
                            endereco = alternativa;

                        if (endereco == null)
                            throw new Exception("Arquivo nao localizado.");

                        Uri uri = new Uri(new Uri(pagina), endereco);

                        string extensao =
                            Path.GetExtension(uri.AbsolutePath);

                        string destino = Path.Combine(
                            pasta, nome + extensao
                        );

                        string temporario = destino + ".tmp";

                        if (File.Exists(destino))
                        {
                            sucesso++;
                            Debug.Log("NEXA: Ja instalado " + nome);
                            continue;
                        }

                        await web.DownloadFileTaskAsync(
                            uri, temporario
                        );

                        File.Move(temporario, destino);

                        sucesso++;

                        Debug.Log("NEXA: Instalado " + nome);

                        if (extensao.ToLower() == ".flac")
                        {
                            Debug.LogWarning(
                                "NEXA: " + nome +
                                " pode precisar de conversao para OGG."
                            );
                        }
                    }
                    catch (Exception erro)
                    {
                        Debug.LogWarning(
                            "NEXA: Falha em " + nome +
                            ": " + erro.Message
                        );
                    }
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();

            AssetDatabase.Refresh();

            instalando = false;

            EditorUtility.DisplayDialog(
                "Nexa Audio",
                sucesso + " de 9 musicas baixadas.",
                "OK"
            );
        }
    }
}
