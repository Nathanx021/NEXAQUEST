




using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class NexaGeradorAnimacoesSudeste
{
    const string Pasta = "Assets/NexaSparkBrasil/Resources/GuardiaoSudeste";
    static readonly string[] Nomes = { "Idle", "Andar", "Atacar", "Exausto", "RestauradoIdle", "RestauradoAndar", "Dano" };
    static readonly int[] Quantidades = { 7, 6, 7, 4, 7, 8, 4 };
    static readonly float[] Fps = { 2f, 7f, 7f / .95f, 2f, 2f, 7f, 6f };

    [MenuItem("Nexa Spark Brasil/Gerar Animator Sudeste")]
    public static void Gerar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Saia do Play antes de gerar."); return; }
        var sequencias = new List<Sprite[]>();
        for (int i = 0; i < Nomes.Length; i++)
        {
            var frames = new Sprite[Quantidades[i]];
            for (int j = 0; j < frames.Length; j++)
            {
                string caminho = Pasta + "/Guardiao_" + Nomes[i] + "_" + j.ToString("00") + ".png";
                var importer = AssetImporter.GetAtPath(caminho) as TextureImporter;
                if (importer == null) { Debug.LogError("Arquivo ausente: " + caminho); return; }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
                frames[j] = AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
                if (frames[j] == null) { Debug.LogError("Sprite invalido: " + caminho); return; }
            }
            sequencias.Add(frames);
        }
        string pastaAnim = Pasta + "/Animations";
        if (!AssetDatabase.IsValidFolder(pastaAnim)) AssetDatabase.CreateFolder(Pasta, "Animations");
        string caminhoController = Pasta + "/GuardiaoSudeste.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(caminhoController);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(caminhoController);
        var maquina = controller.layers[0].stateMachine;
        for (int i = 0; i < Nomes.Length; i++)
        {
            string caminho = pastaAnim + "/" + Nomes[i] + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, caminho); }
            clip.frameRate = 60f;
            var frames = sequencias[i];
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int j = 0; j < frames.Length; j++) keys[j] = new ObjectReferenceKeyframe { time = j / Fps[i], value = frames[j] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / Fps[i], value = frames[frames.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = i != 2 && i != 6;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AnimatorState estado = null;
            foreach (var existente in maquina.states) if (existente.state.name == Nomes[i]) { estado = existente.state; break; }
            if (estado == null) estado = maquina.AddState(Nomes[i], new Vector3(250 + (i % 2) * 240, 50 + (i / 2) * 85));
            estado.motion = clip;
            estado.writeDefaultValues = false;
            if (i == 0) maquina.defaultState = estado;
            EditorUtility.SetDirty(estado);
            EditorUtility.SetDirty(clip);
        }
        EditorUtility.SetDirty(maquina);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = controller;
        Debug.Log("Guardiao Sudeste: 7 Animation Clips e Animator Controller salvos.");
    }
}




