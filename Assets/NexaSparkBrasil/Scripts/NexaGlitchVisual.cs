using UnityEngine;
public class NexaGlitchVisual : MonoBehaviour {
 SpriteRenderer sr; float height, floor, phase; float lastX; bool ready;
 public void Configure(float h,float y){height=h;floor=y;sr=GetComponent<SpriteRenderer>();lastX=transform.position.x;ready=true;phase=Random.value*6f;}
 void LateUpdate(){if(!ready||!sr||!sr.sprite)return; float dx=transform.position.x-lastX;lastX=transform.position.x;bool moving=Mathf.Abs(dx)>.0001f;phase+=Time.deltaTime*(moving?15f:3f);float squash=1f+Mathf.Sin(phase)*(moving?.035f:.018f);float scale=height*sr.sprite.pixelsPerUnit/210f;transform.localScale=new Vector3(scale/squash,scale*squash,1);Vector3 p=transform.position;p.y=floor+(sr.sprite.pivot.y-8f)/sr.sprite.pixelsPerUnit*transform.lossyScale.y;transform.position=p; }
}
