#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

public static class NexaNorteBuilder
{
    const string Base = "Assets/NexaSparkBrasil/Art/";
    [MenuItem("Nexa Spark Brasil/1 - MONTAR FASE NORTE COMPLETA")]
    public static void Build()
    {
        if(!EditorUtility.DisplayDialog("Nexa Spark Brasil", "Criar uma NOVA cena Fase_Norte_Automatica? A cena atual nao sera apagada.", "CRIAR", "Cancelar")) return;
        PrepareAssets();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Sprite bg=Load("Amazonia_Futurista.png");
        Sprite ground=Load("Chao_Pixel.png");
        Sprite platform=Load("Plataforma_Pixel.png");
        Sprite spark=Load("Spark_Provisorio.png");
        Sprite glitch=Load("Glitch_Novo.png");
        Sprite boss=Load("Guardiao.png");
        Sprite coin=Load("Moeda.png");
        Sprite crystal=Load("Cristal.png");
        Sprite portal=Load("Portal.png");
        Transform world=new GameObject("FASE NORTE - AMAZONIA FUTURISTA").transform;
        Transform bgRoot=new GameObject("01 - Fundo ilustrado").transform;bgRoot.parent=world;
        Transform groundRoot=new GameObject("02 - Chao e plataformas (colisao)").transform;groundRoot.parent=world;
        Transform decoRoot=new GameObject("03 - Moedas e cristal").transform;decoRoot.parent=world;
        Transform enemyRoot=new GameObject("04 - Glitches e guardiao").transform;enemyRoot.parent=world;
        for(int i=0;i<4;i++)
        {
            GameObject b=SpriteObj("Amazonia Futurista "+(i+1),bg,bgRoot,new Vector3(17f+i*34f,0,0),-100);
            float ratio=34f/(bg.rect.width/64f);b.transform.localScale=Vector3.one*ratio;
        }
        // Chao principal com tres buracos de 3 unidades. Topo em Y=-3.25.
        Ground(groundRoot,ground,0f,25f);
        Ground(groundRoot,ground,28f,55f);
        Ground(groundRoot,ground,58f,86f);
        Ground(groundRoot,ground,89f,139f);
        float[] platforms={11,19,34,42,49,64,72,80,96,103,112,119};
        foreach(float x in platforms) Platform(groundRoot,platform,x, -1.45f, 2.8f);
        // Spark
        GameObject player=SpriteObj("SPARK - substitua o sprite se desejar",spark,world,new Vector3(2f,-2.2f,0),30);
        player.transform.localScale=Vector3.one*1.2f;
        Rigidbody2D rb=player.AddComponent<Rigidbody2D>();rb.gravityScale=3.3f;rb.freezeRotation=true;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.interpolation=RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D pc=player.AddComponent<BoxCollider2D>();pc.size=new Vector2(.55f,.85f);
        // Camera
        GameObject camObj=new GameObject("Main Camera");camObj.tag="MainCamera";
        Camera cam=camObj.AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=5.5f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.22f,.7f,.9f);camObj.AddComponent<AudioListener>();camObj.transform.position=new Vector3(9,0,-10);
        GameObject manager=new GameObject("NEXA - Sistema completo da Fase Norte");
        NexaNorteGame game=manager.AddComponent<NexaNorteGame>();game.player=rb;game.cameraTarget=player.transform;game.glitchSprite=glitch;game.bossSprite=boss;game.coinSprite=coin;game.crystalSprite=crystal;game.portalSprite=portal;game.enemiesRoot=enemyRoot;game.collectiblesRoot=decoRoot;
        Directory.CreateDirectory("Assets/NexaSparkBrasil/Scenes");
        string scenePath="Assets/NexaSparkBrasil/Scenes/Fase_Norte_Automatica.unity";
        EditorSceneManager.SaveScene(scene,scenePath);
        var scenes=EditorBuildSettings.scenes;
        bool found=false;foreach(var s in scenes)if(s.path==scenePath)found=true;
        if(!found){var list=new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);list.Insert(0,new EditorBuildSettingsScene(scenePath,true));EditorBuildSettings.scenes=list.ToArray();}
        Selection.activeGameObject=manager;
        EditorUtility.DisplayDialog("FASE NORTE CRIADA", "Pronto! Aperte PLAY. A/D ou setas para mover, ESPACO para pular, 1-4 para responder. O jogo tem 15 Glitches, Guardiao, moedas, energia e cronometro.","OK");
    }
    static void PrepareAssets()
    {
        string[] files={"Amazonia_Futurista.png","Chao_Pixel.png","Plataforma_Pixel.png","Spark_Provisorio.png","Glitch_Novo.png","Guardiao.png","Moeda.png","Cristal.png","Portal.png"};
        foreach(string file in files)
        {
            string path=Base+file;
            TextureImporter imp=AssetImporter.GetAtPath(path) as TextureImporter;
            if(imp==null)continue;
            bool bg=file=="Amazonia_Futurista.png";
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
            imp.spritePixelsPerUnit=64;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled=false;imp.alphaIsTransparency=!bg;
            imp.SaveAndReimport();
        }
    }
    static Sprite Load(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(Base+file);
    static GameObject SpriteObj(string name,Sprite sprite,Transform parent,Vector3 position,int order)
    {
        GameObject o=new GameObject(name);o.transform.parent=parent;o.transform.position=position;
        SpriteRenderer r=o.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;
        return o;
    }
    static void Ground(Transform root,Sprite sprite,float start,float end)
    {
        // 2 units thick; texture stretched via tiled renderer with 64px-per-unit sprite
        float width=end-start;
        GameObject g=SpriteObj("Chao "+start+" ate "+end,sprite,root,new Vector3((start+end)/2f,-4.15f,0),10);
        var sr=g.GetComponent<SpriteRenderer>();sr.drawMode=SpriteDrawMode.Tiled;sr.size=new Vector2(width,1.8f);
        BoxCollider2D bc=g.AddComponent<BoxCollider2D>();bc.size=new Vector2(width,1.8f);
        g.layer=8;
    }
    static void Platform(Transform root,Sprite sprite,float x,float y,float width)
    {
        GameObject p=SpriteObj("Plataforma elevada "+x,sprite,root,new Vector3(x,y,0),12);
        var sr=p.GetComponent<SpriteRenderer>();sr.drawMode=SpriteDrawMode.Tiled;sr.size=new Vector2(width,.42f);
        BoxCollider2D bc=p.AddComponent<BoxCollider2D>();bc.size=new Vector2(width,.42f);
        p.layer=8;
    }
}
#endif
