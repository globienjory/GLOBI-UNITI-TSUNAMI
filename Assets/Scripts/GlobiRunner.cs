using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class GlobiRunner : MonoBehaviour
{
    const float Lane=2.4f, SpawnZ=38f;
    Transform player; Rigidbody body; Camera cam;
    Text hud, banner; Button again;
    readonly List<GameObject> items=new List<GameObject>();
    int lane, coins, score; float speed=11f, spawn, scoreTick, slide;
    bool dead, sliding; Vector2 touch;
    Material road, blue, red, gold;
    void Start(){ BuildWorld(); BuildUI(); }
    void Update(){
        if(dead)return;
        InputMove(); speed+=.10f*Time.deltaTime; scoreTick+=Time.deltaTime;
        if(scoreTick>.15f){score++;scoreTick=0;}
        spawn-=Time.deltaTime;if(spawn<=0){SpawnRow();spawn=Mathf.Max(.65f,1.4f-speed*.025f);}
        player.position=Vector3.Lerp(player.position,new Vector3(lane*Lane,player.position.y,3),13*Time.deltaTime);
        if(sliding&&(slide-=Time.deltaTime)<=0)EndSlide();
        for(int i=items.Count-1;i>=0;i--){
            var x=items[i];if(!x){items.RemoveAt(i);continue;}
            x.transform.position+=Vector3.back*speed*Time.deltaTime;
            if(x.name=="COIN")x.transform.Rotate(0,200*Time.deltaTime,0);
            if(Vector3.Distance(x.transform.position,player.position)<1.15f){
                if(x.name=="COIN"){coins++;Destroy(x);items.RemoveAt(i);}
                else Die();
            }else if(x.transform.position.z<player.position.z-4){Destroy(x);items.RemoveAt(i);}
        }
        cam.transform.position=Vector3.Lerp(cam.transform.position,new Vector3(player.position.x*.25f,6,-8),4*Time.deltaTime);
        hud.text="СЧЁТ  "+score+"     МОНЕТЫ  "+coins+"     СКОРОСТЬ  "+speed.ToString("0");
        if(player.position.y< -2)Die();
    }
    void BuildWorld(){
        road=Mat(new Color(.10f,.17f,.27f));blue=Mat(new Color(.04f,.48f,.95f));red=Mat(new Color(.9f,.12f,.15f));gold=Mat(new Color(1f,.72f,.05f),true);
        RenderSettings.ambientLight=new Color(.55f,.62f,.72f);
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;sun.transform.rotation=Quaternion.Euler(48,-28,0);
        Cube("Ocean",new Vector3(0,-.8f,80),new Vector3(80,1,220),Mat(new Color(.02f,.10f,.16f)));
        Cube("Road",new Vector3(0,-.18f,80),new Vector3(8,.35f,220),road);
        for(int i=0;i<2;i++)for(int z=0;z<220;z+=8)Cube("Line",new Vector3((i==0?-1:1)*Lane/2,0,z),new Vector3(.05f,.03f,3),gold);
        player=GameObject.CreatePrimitive(PrimitiveType.Capsule).transform;player.name="PLAYER";player.position=new Vector3(0,1.05f,3);player.localScale=new Vector3(.78f,1.05f,.78f);player.GetComponent<Renderer>().material=blue;
        body=player.gameObject.AddComponent<Rigidbody>();body.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionZ;
        cam=Camera.main;if(!cam)cam=new GameObject("Main Camera").AddComponent<Camera>();cam.transform.position=new Vector3(0,6,-8);cam.transform.rotation=Quaternion.Euler(22,0,0);cam.fieldOfView=65;
        var wave=GameObject.CreatePrimitive(PrimitiveType.Cube);wave.name="TSUNAMI";wave.transform.localScale=new Vector3(13,5,1.2f);wave.transform.position=new Vector3(0,2,-13);wave.GetComponent<Renderer>().material=blue;
    }
    void BuildUI(){
        if(!FindObjectOfType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        var c=new GameObject("GLOBI HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));c.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        c.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;c.GetComponent<CanvasScaler>().referenceResolution=new Vector2(1080,1920);
        hud=Label(c.transform,"HUD",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-85),new Vector2(950,100),32,Color.white);
        banner=Label(c.transform,"BANNER",new Vector2(.5f,.58f),new Vector2(.5f,.58f),Vector2.zero,new Vector2(950,260),52,new Color(1,.82f,.12f));banner.text="GLOBI TEAM\nПОБЕГ ОТ ЦУНАМИ";
        MakeButton(c.transform,"◀",new Vector2(.08f,.18f),()=>LaneMove(-1));MakeButton(c.transform,"▶",new Vector2(.92f,.18f),()=>LaneMove(1));
        MakeButton(c.transform,"⬆",new Vector2(.72f,.18f),Jump);MakeButton(c.transform,"⬇",new Vector2(.55f,.18f),Slide);
        again=MakeButton(c.transform,"ИГРАТЬ СНОВА",new Vector2(.5f,.39f),Restart);again.gameObject.SetActive(false);
        Invoke(nameof(HideBanner),2.2f);
    }
    Text Label(Transform p,string n,Vector2 a,Vector2 b,Vector2 pos,Vector2 size,int fs,Color col){
        var g=new GameObject(n,typeof(RectTransform),typeof(Text));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=a;r.anchorMax=b;r.anchoredPosition=pos;r.sizeDelta=size;
        var t=g.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=fs;t.color=col;t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Wrap;return t;
    }
    Button MakeButton(Transform p,string s,Vector2 a,UnityEngine.Events.UnityAction fn){
        var g=new GameObject(s,typeof(RectTransform),typeof(Image),typeof(Button));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=a;r.anchorMax=a;r.sizeDelta=s=="ИГРАТЬ СНОВА"?new Vector2(460,115):new Vector2(125,125);
        g.GetComponent<Image>().color=new Color(.03f,.20f,.36f,.92f);var b=g.GetComponent<Button>();b.onClick.AddListener(fn);
        var t=Label(g.transform,"Text",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,s=="ИГРАТЬ СНОВА"?30:48,Color.white);t.text=s;t.rectTransform.offsetMin=Vector2.zero;t.rectTransform.offsetMax=Vector2.zero;return b;
    }
    void HideBanner(){if(!dead)banner.gameObject.SetActive(false);}
    void InputMove(){
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))LaneMove(-1);
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))LaneMove(1);
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.UpArrow))Jump();
        if(Input.GetKeyDown(KeyCode.DownArrow))Slide();
        if(Input.touchCount>0){var t=Input.GetTouch(0);if(t.phase==TouchPhase.Began)touch=t.position;
            if(t.phase==TouchPhase.Ended){Vector2 d=t.position-touch;if(d.magnitude>45){if(Mathf.Abs(d.x)>Mathf.Abs(d.y))LaneMove(d.x>0?1:-1);else if(d.y>0)Jump();else Slide();}}}
    }
    void LaneMove(int d){lane=Mathf.Clamp(lane+d,-1,1);}
    void Jump(){if(Mathf.Abs(player.position.y-1.05f)<.2f&&!sliding)body.AddForce(Vector3.up*8.5f,ForceMode.VelocityChange);}
    void Slide(){if(sliding)return;sliding=true;slide=.7f;player.localScale=new Vector3(.9f,.52f,.9f);}
    void EndSlide(){sliding=false;player.localScale=new Vector3(.78f,1.05f,.78f);}
    void SpawnRow(){int safe=Random.Range(-1,2);for(int l=-1;l<=1;l++){if(l==safe){if(Random.value<.8f)Spawn(l,true);continue;}Spawn(l,Random.value<.72f);}}
    void Spawn(int l,bool obstacle){var o=GameObject.CreatePrimitive(obstacle?PrimitiveType.Cube:PrimitiveType.Sphere);o.name=obstacle?"BLOCK":"COIN";o.transform.position=new Vector3(l*Lane,obstacle?.75f:1.25f,SpawnZ);o.transform.localScale=obstacle?new Vector3(1.35f,1.5f,1.15f):Vector3.one*.55f;o.GetComponent<Renderer>().material=obstacle?red:gold;items.Add(o);}
    void Die(){if(dead)return;dead=true;banner.gameObject.SetActive(true);banner.text="🌊 ЦУНАМИ ДОГНАЛО!\nСЧЁТ: "+score+"\nМОНЕТЫ: "+coins;again.gameObject.SetActive(true);}
    void Restart(){foreach(var x in items)if(x)Destroy(x);items.Clear();lane=coins=score=0;speed=11;dead=false;sliding=false;player.position=new Vector3(0,1.05f,3);EndSlide();banner.gameObject.SetActive(false);again.gameObject.SetActive(false);spawn=.5f;}
    Material Mat(Color c,bool e=false){var m=new Material(Shader.Find("Standard"));m.color=c;if(e){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.5f);}return m;}
    void Cube(string n,Vector3 p,Vector3 s,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.position=p;g.transform.localScale=s;g.GetComponent<Renderer>().material=m;}
}