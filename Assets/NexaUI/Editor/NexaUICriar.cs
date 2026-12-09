using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
public static class NexaUICriar {
 const string P="Assets/NexaUI/";
 static Font font;
 static Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(P+"Sprites/"+n+".png");
 static RectTransform R(Transform p,string n,float x,float y,float w,float h){var g=new GameObject(n,typeof(RectTransform));g.transform.SetParent(p,false);var r=(RectTransform)g.transform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
 static Image I(Transform p,string n,float x,float y,float w,float h,string s){var r=R(p,n,x,y,w,h);var i=r.gameObject.AddComponent<Image>();i.sprite=S(s);i.raycastTarget=false;if(s=="Painel"||s=="Botao"||s=="Dourado"||s=="Boss")i.type=Image.Type.Sliced;else i.preserveAspect=true;return i;}
 static Text T(Transform p,string n,string v,float x,float y,float w,float h,int size=22){var t=R(p,n,x,y,w,h).gameObject.AddComponent<Text>();t.font=font;t.text=v;t.fontSize=size;t.fontStyle=FontStyle.Bold;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
 static Transform Panel(Transform p,string n,float x,float y,float w,float h,string s="Painel")=>I(p,n,x,y,w,h,s).transform;
 static void B(Transform p,string n,string v,float x,float y,float w,float h,string s="Botao"){var i=I(p,n,x,y,w,h,s);i.raycastTarget=true;var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;T(i.transform,"Texto",v,10,0,w-20,h);}
 [MenuItem("Nexa Spark Brasil/Instalar Canvas Norte")]
 public static void Criar(){
 foreach(var f in System.IO.Directory.GetFiles(P+"Sprites","*.png")){var a=(TextureImporter)AssetImporter.GetAtPath(f);a.textureType=TextureImporterType.Sprite;a.spriteImportMode=SpriteImportMode.Single;a.filterMode=FilterMode.Point;a.textureCompression=TextureImporterCompression.Uncompressed;a.mipmapEnabled=false;if(f.EndsWith("Painel.png")||f.EndsWith("Botao.png")||f.EndsWith("Dourado.png")||f.EndsWith("Boss.png"))a.spriteBorder=new Vector4(18,18,18,18);a.SaveAndReimport();}
 font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
 var root=new GameObject("Nexa UI Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=100;var sc=root.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1280,720);sc.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;sc.matchWidthOrHeight=0.5f;
 var hud=R(root.transform,"HUD",0,0,1280,100);var e=Panel(hud,"Energia",12,10,355,78);I(e,"Spark",8,5,65,65,"Spark");T(e,"Nome","SPARK",78,2,260,24,19);var bar=I(e,"FundoBarra",85,29,250,18,"Botao");var fill=R(bar.transform,"Preenchimento",4,4,242,10).gameObject.AddComponent<Image>();fill.color=new Color(.2f,.9f,.3f);fill.raycastTarget=false;T(e,"Valor","100 / 100",85,48,250,23,18);
 string[] names={"Pulsos","Moedas","Cristais","Tempo"}, vals={"K  3/3","000","0/5","00:00"};for(int j=0;j<4;j++){var q=Panel(hud,names[j],380+j*220,10,210,60);if(j==1||j==2)I(q,"Icone",8,9,42,42,j==1?"Moeda":"Cristal");T(q,"Valor",vals[j],j==1||j==2?52:5,0,j==1||j==2?150:200,60,25);}
 T(hud,"Regiao","NORTE • AMAZÔNIA",15,90,300,28,18);
 var quiz=Panel(root.transform,"Perguntas",170,125,940,470);T(quiz,"Titulo","DESAFIO DE PURIFICAÇÃO",30,15,880,48,30);T(quiz,"Tempo","30 s",740,65,165,40,26);T(quiz,"Enunciado","Qual bioma predomina na região Norte?",35,105,870,90,26);for(int j=0;j<4;j++)B(quiz,"Alternativa"+j,"ABCD"[j]+"  Alternativa",35+(j%2)*440,210+(j/2)*85,430,72);quiz.gameObject.SetActive(false);
 var d=Panel(root.transform,"Dialogo",25,505,1230,190);I(d,"RetratoEsquerda",12,15,150,160,"Spark");I(d,"RetratoDireita",1068,15,150,160,"Padrao");T(d,"Nome","SPARK",175,8,880,35,24);T(d,"Fala","Texto do diálogo",175,45,880,95,23);T(d,"Continuar","ENTER  >",850,145,190,30,18);d.gameObject.SetActive(false);
 var boss=Panel(root.transform,"Guardiao",350,105,580,85,"Boss");T(boss,"Nome","GUARDIÃO DA AMAZÔNIA",10,5,560,30,24);var bf=R(boss,"Vida",20,40,540,15).gameObject.AddComponent<Image>();bf.color=new Color(.95f,.12f,.55f);bf.raycastTarget=false;T(boss,"Valor","60/60",10,56,560,24,18);boss.gameObject.SetActive(false);
 foreach(string n in new[]{"Vitoria","Derrota","Pausa"}){var a=Panel(root.transform,n,240,145,800,430);T(a,"Titulo",n=="Vitoria"?"FASE CONCLUÍDA!":n=="Derrota"?"ENERGIA ESGOTADA":"PAUSA",20,20,760,60,38);if(n=="Vitoria")I(a,"Cristal",35,100,190,190,"Cristal");T(a,"Resultado","Tempo: 00:00   Moedas: 000",240,110,520,170,25);B(a,"Principal",n=="Vitoria"?"CONTINUAR PARA A BASE":n=="Pausa"?"CONTINUAR":"TENTAR NOVAMENTE",100,300,600,55,"Dourado");B(a,"Reiniciar","JOGAR NOVAMENTE",100,365,600,48);a.gameObject.SetActive(false);}
 var path=P+"NexaCanvasNorte.prefab";PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(path);EditorGUIUtility.PingObject(Selection.activeObject);Debug.Log("Nexa UI: prefab criado. Arraste para a Hierarchy para editar. A integração com o jogo ainda não está conectada.");
 }
}
