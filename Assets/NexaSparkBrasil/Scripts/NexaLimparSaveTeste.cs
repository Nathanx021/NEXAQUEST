#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class NexaLimparSaveTeste
{
    [MenuItem("Nexa/Simular Primeiro Acesso")]
    public static void Limpar()
    {
        string[] regioes = {
            "Norte", "Nordeste",
            "Centro_Oeste", "Sul", "Sudeste"
        };

        string[] dados = {
            "Cristal", "Depositado",
            "Tempo", "Moedas"
        };

        foreach (string regiao in regioes)
        {
            foreach (string dado in dados)
            {
                PlayerPrefs.DeleteKey(
                    "Nexa_" + regiao + "_" + dado);
            }
        }

        PlayerPrefs.DeleteKey("Nexa_Introducao_Vista");
        PlayerPrefs.Save();

        Debug.Log("NEXA: Primeiro acesso restaurado.");
    }
}
#endif