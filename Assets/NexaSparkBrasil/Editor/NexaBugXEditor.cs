using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
public static class NexaBugXEditor {
 const string Root="Assets/NexaSparkBrasil/Art/BugX/Boss";
 [MenuItem("Nexa Spark Brasil/Bug X/Configurar animacoes e personagem")]
 static void Setup(){
 if(!UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant().Contains("bugx")){EditorUtility.DisplayDialog("Bug X","Abra a cena fase_bugX primeiro.","OK");return;}
 var spark=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).FirstOrDefault(s=>s.name.ToLowerInvariant().StartsWith("spark"));
 var floor=GameObject.Find("Chao_BugX");
 if(!spark || !floor){EditorUtility.DisplayDialog("Bug X","Spark ou Chao_BugX nao encontrado.","OK");return;}
 string[] names={"Idle","Walk","Attack","Pulse","Teleport","Hurt","Exhausted","Death"}; int[] fps={8,12,14,12,15,12,6,10};
 string dir=Root+"/Animations"; if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root,"Animations");
 string path=dir+"/BugX.controller"; var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(path);
 var machine=controller.layers[0].stateMachine; Sprite first=null;
 for(int j=0;j<names.Length;j++){
 var files=Directory.GetFiles(Root+"/Frames/"+names[j],"*.png").OrderBy(x=>x).ToArray();
 var sprites=files.Select(f=>{string p=f.Replace('\\','/');var t=(TextureImporter)AssetImporter.GetAtPath(p);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.filterMode=FilterMode.Point;t.textureCompression=TextureImporterCompression.Uncompressed;t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(p);}).ToArray();
 if(j==0)first=sprites[0]; string cp=dir+"/BugX_"+names[j]+".anim"; var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,cp);}clip.frameRate=fps[j];
 var keys=sprites.Select((s,i)=>new ObjectReferenceKeyframe{time=(float)i/fps[j],value=s}).ToList();keys.Add(new ObjectReferenceKeyframe{time=(float)sprites.Length/fps[j],value=sprites.Last()});AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=j==0||j==1||j==6;AnimationUtility.SetAnimationClipSettings(clip,settings);
 var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==names[j]);if(!state)state=machine.AddState(names[j]);state.motion=clip;if(j==0)machine.defaultState=state;EditorUtility.SetDirty(clip);
 }
 var boss=GameObject.Find("BugX");if(!boss){boss=new GameObject("BugX");Undo.RegisterCreatedObjectUndo(boss,"Bug X");}var sr=boss.GetComponent<SpriteRenderer>();if(!sr)sr=boss.AddComponent<SpriteRenderer>();sr.sprite=first;sr.sortingOrder=30;sr.flipX=true;
 var anim=boss.GetComponent<Animator>();if(!anim)anim=boss.AddComponent<Animator>();anim.runtimeAnimatorController=controller;
 float scale=spark.bounds.size.y*2.5f/first.bounds.size.y;boss.transform.localScale=Vector3.one*scale;var col=floor.GetComponent<Collider2D>();float top=col?col.bounds.max.y:floor.GetComponent<SpriteRenderer>().bounds.max.y;boss.transform.position=new Vector3(5,top+sr.bounds.extents.y,0);spark.transform.position=new Vector3(-5,top+spark.bounds.extents.y+0.1f,0);
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(boss.scene);Selection.activeGameObject=boss;Debug.Log("Bug X configurado. Confira os recortes e salve a cena.");
 }
}
