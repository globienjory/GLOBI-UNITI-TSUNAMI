using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class GlobiRunner : MonoBehaviour
{
    public Transform PlayerTransform => player;
    const float LaneWidth = 2.4f;
    const float SpawnZ = 38f;
    public float forwardSpeed = 11f;
    public float speedIncrease = 0.12f;
    public float laneSmooth = 13f;
    public float jumpForce = 8.5f;
    public float slideTime = 0.75f;

    Transform player;
    Rigidbody rb;
    Camera cam;
    int lane = 0, coins = 0, score = 0, bestScore = 0, totalCoins = 0;
    bool dead, sliding;
    float slideLeft, spawnTimer, scoreTimer, startY;
    Vector2 touchStart;
    bool touchHeld;
    Text hud, message, hint, bestLabel;
    Button restartButton;
    readonly List<GameObject> spawned = new List<GameObject>();
    Material roadMat, coinMat, hazardMat, playerMat, groundMat;

    void Start() { bestScore = PlayerPrefs.GetInt("globi_best_score", 0); totalCoins = PlayerPrefs.GetInt("globi_total_coins", 0); BuildWorld(); BuildUI(); }
    void Update()
    {
        if (dead) return;
        HandleInput();
        forwardSpeed += speedIncrease * Time.deltaTime;
        scoreTimer += Time.deltaTime;
        if (scoreTimer >= .15f) { score += 1; scoreTimer = 0; }
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0) { SpawnRow(); spawnTimer = Mathf.Max(.72f, 1.45f - forwardSpeed * .025f); }
        MoveWorld();
        Vector3 target = new Vector3(lane * LaneWidth, player.position.y, player.position.z);
        player.position = Vector3.Lerp(player.position, target, laneSmooth * Time.deltaTime);
        if (sliding) { slideLeft -= Time.deltaTime; if (slideLeft <= 0) EndSlide(); }
        hud.text = $"СЧЁТ  {score}     🪙 {coins}     ⚡ {forwardSpeed:0}";
        if (bestLabel) bestLabel.text = $"РЕКОРД {bestScore}   ВСЕГО МОНЕТ {totalCoins}";
        if (player.position.y < -3) Die();
    }

    void BuildWorld()
    {
        roadMat = Mat(new Color(.12f,.18f,.28f)); groundMat = Mat(new Color(.035f,.09f,.14f));
        coinMat = Mat(new Color(1f,.72f,.05f), true); hazardMat = Mat(new Color(.92f,.12f,.13f));
        playerMat = Mat(new Color(.05f,.55f,1f));
        RenderSettings.ambientLight = new Color(.55f,.62f,.72f);
        var light = new GameObject("Sun").AddComponent<Light>(); light.type=LightType.Directional; light.intensity=1.25f; light.transform.rotation=Quaternion.Euler(48,-28,0);
        MakeCube("Ocean floor", new Vector3(0,-.8f,80), new Vector3(80,1,220), groundMat);
        MakeCube("Three-lane road", new Vector3(0,-.18f,80), new Vector3(8,.35f,220), roadMat);
        for(int i=0;i<2;i++) for(int z=0;z<220;z+=8)
            MakeCube("Lane marker", new Vector3((i==0?-1:1)*LaneWidth/2,-.0f,z), new Vector3(.045f,.025f,3.2f), Mat(new Color(.65f,.76f,.9f)));
        for(int side=-1;side<=1;side+=2)
            MakeCube("Road edge",new Vector3(side*4.05f,.05f,80),new Vector3(.18f,.3f,220),coinMat);

        player = GameObject.CreatePrimitive(PrimitiveType.Capsule).transform;
        player.name="ГЛЕБ — игрок"; player.position=new Vector3(0,1.05f,3); player.localScale=new Vector3(.78f,1.05f,.78f);
        player.GetComponent<Renderer>().material=playerMat;
        rb=player.gameObject.AddComponent<Rigidbody>(); rb.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionZ; rb.mass=1;
        var col=player.GetComponent<CapsuleCollider>(); col.height=1.8f;
        cam=Camera.main;
        if(cam==null) cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.transform.position=new Vector3(0,6,-8); cam.transform.rotation=Quaternion.Euler(22,0,0);
        cam.fieldOfView=65;
        startY=player.position.y;
        var wave=GameObject.CreatePrimitive(PrimitiveType.Cube); wave.name="Цунами"; wave.transform.localScale=new Vector3(13,5,1.2f);
        wave.transform.position=new Vector3(0,2,-48); wave.GetComponent<Renderer>().material=Mat(new Color(.02f,.55f,.95f,.8f));
        var tsunami = wave.AddComponent<TsunamiFollow>(); tsunami.target=player; tsunami.speed=7.5f;
    }

    void BuildUI()
    {
        var canvasGO=new GameObject("GLOBI HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null) new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        var canvas=canvasGO.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1080,1920);
        hud=Label(canvas.transform,"HUD",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-90),new Vector2(900,90),34,Color.white,TextAnchor.MiddleCenter);
        hud.text="СЧЁТ  0     🪙 0";
        message=Label(canvas.transform,"Title",new Vector2(.5f,.58f),new Vector2(.5f,.58f),Vector2.zero,new Vector2(900,230),52,new Color(1,.82f,.12f),TextAnchor.MiddleCenter);
        message.text="GLOBI TEAM\nПОБЕГ ОТ ЦУНАМИ"; message.gameObject.SetActive(false);
        hint=Label(canvas.transform,"Controls",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,100),new Vector2(900,65),24,Color.white,TextAnchor.MiddleCenter);
        hint.text="СВАЙП ← →: ПОЛОСА     ↑: ПРЫЖОК     ↓: ПОДКАТ";
        bestLabel=Label(canvas.transform,"Best",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-145),new Vector2(900,55),22,new Color(.65f,.85f,1f),TextAnchor.MiddleCenter);
        bestLabel.text=$"РЕКОРД {bestScore}   ВСЕГО МОНЕТ {totalCoins}";
        MakeControl(canvas.transform,"◀",new Vector2(.08f,.18f),()=>ChangeLane(-1));
        MakeControl(canvas.transform,"▶",new Vector2(.92f,.18f),()=>ChangeLane(1));
        MakeControl(canvas.transform,"⬆",new Vector2(.76f,.18f),Jump);
        MakeControl(canvas.transform,"⬇",new Vector2(.58f,.18f),Slide);
        restartButton=MakeControl(canvas.transform,"ИГРАТЬ СНОВА",new Vector2(.5f,.39f),Restart);
        restartButton.gameObject.SetActive(false);
        message.gameObject.SetActive(true);
        Invoke(nameof(HideTitle),2.3f);
    }
    void HideTitle(){ if(message && !dead) message.gameObject.SetActive(false); }

    Text Label(Transform parent,string name,Vector2 amin,Vector2 amax,Vector2 pos,Vector2 size,float font,Color color,TextAnchor align)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>(); rt.anchorMin=amin;rt.anchorMax=amax;rt.anchoredPosition=pos;rt.sizeDelta=size;
        var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.fontSize=(int)font;t.color=color;t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
    }
    Button MakeControl(Transform parent,string title,Vector2 anchor,UnityEngine.Events.UnityAction action)
    {
        var go=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>();rt.anchorMin=anchor;rt.anchorMax=anchor;rt.sizeDelta=title=="ИГРАТЬ СНОВА"?new Vector2(440,110):new Vector2(125,125);
        var img=go.GetComponent<Image>();img.color=new Color(.04f,.22f,.38f,.9f);
        var b=go.GetComponent<Button>();b.onClick.AddListener(action);
        var txt=Label(go.transform,"Text",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,title=="ИГРАТЬ СНОВА"?30:48,Color.white,TextAnchor.MiddleCenter);
        txt.text=title;var tr=txt.rectTransform;tr.offsetMin=Vector2.zero;tr.offsetMax=Vector2.zero;return b;
    }

    void HandleInput()
    {
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))ChangeLane(-1);
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))ChangeLane(1);
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W))Jump();
        if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S))Slide();
        if(Input.touchCount>0)
        {
            var t=Input.GetTouch(0);
            if(t.phase==TouchPhase.Began){touchStart=t.position;touchHeld=true;}
            if(t.phase==TouchPhase.Ended && touchHeld)
            {
                Vector2 d=t.position-touchStart;touchHeld=false;
                if(d.magnitude>45){if(Mathf.Abs(d.x)>Mathf.Abs(d.y))ChangeLane(d.x>0?1:-1);else if(d.y>0)Jump();else Slide();}
            }
        }
    }
    void ChangeLane(int dir){lane=Mathf.Clamp(lane+dir,-1,1);}
    void Jump(){if(rb && Mathf.Abs(player.position.y-startY)<.18f && !sliding)rb.AddForce(Vector3.up*jumpForce,ForceMode.VelocityChange);}
    void Slide(){if(sliding)return;sliding=true;slideLeft=slideTime;player.localScale=new Vector3(.9f,.52f,.9f);}
    void EndSlide(){sliding=false;if(player)player.localScale=new Vector3(.78f,1.05f,.78f);}

    void SpawnRow()
    {
        int safe=Random.Range(-1,2);
        for(int l=-1;l<=1;l++)
        {
            if(l==safe) { if(Random.value<.8f) SpawnCoin(l,SpawnZ); continue; }
            if(Random.value<.72f) SpawnObstacle(l,SpawnZ);
            else SpawnCoin(l,SpawnZ);
        }
    }
    void SpawnObstacle(int l,float z)
    {
        var o=GameObject.CreatePrimitive(Random.value>.5f?PrimitiveType.Cube:PrimitiveType.Cylinder);
        o.name="Препятствие";o.transform.position=new Vector3(l*LaneWidth,.75f,z);
        o.transform.localScale=new Vector3(1.35f,1.5f,1.15f);o.GetComponent<Renderer>().material=hazardMat;
        o.AddComponent<RunnerItem>().owner=this;spawned.Add(o);
    }
    void SpawnCoin(int l,float z)
    {
        var c=GameObject.CreatePrimitive(PrimitiveType.Sphere);c.name="Монета";
        c.transform.position=new Vector3(l*LaneWidth,1.25f,z);c.transform.localScale=Vector3.one*.55f;
        c.GetComponent<Renderer>().material=coinMat;c.AddComponent<RunnerItem>().owner=this;spawned.Add(c);
    }
    void MoveWorld()
    {
        for(int i=spawned.Count-1;i>=0;i--)
        {
            var g=spawned[i];if(!g){spawned.RemoveAt(i);continue;}
            g.transform.position+=Vector3.back*forwardSpeed*Time.deltaTime;
            if(g.name=="Монета")g.transform.Rotate(0,180*Time.deltaTime,0);
            if(g.transform.position.z<player.position.z-4){Destroy(g);spawned.RemoveAt(i);}
        }
        cam.transform.position=Vector3.Lerp(cam.transform.position,new Vector3(player.position.x*.25f,6,-8),4*Time.deltaTime);
    }
    public void Hit(GameObject item)
    {
        if(item.name=="Монета"){coins+=1;totalCoins+=1;PlayerPrefs.SetInt("globi_total_coins",totalCoins);PlayerPrefs.Save();Destroy(item);spawned.Remove(item);}
        else Die();
    }
    void Die()
    {
        if(dead)return;dead=true;
        if(score>bestScore){bestScore=score;PlayerPrefs.SetInt("globi_best_score",bestScore);PlayerPrefs.Save();}
        if(bestLabel)bestLabel.text=$"РЕКОРД {bestScore}   ВСЕГО МОНЕТ {totalCoins}";
        message.gameObject.SetActive(true);message.text="🌊 ЦУНАМИ ДОГНАЛО!\nСЧЁТ: "+score+"\nМОНЕТЫ: "+coins;
        restartButton.gameObject.SetActive(true);
    }
    void Restart()
    {
        foreach(var g in spawned)if(g)Destroy(g);spawned.Clear();
        lane=coins=score=0;forwardSpeed=11;dead=false;sliding=false;player.position=new Vector3(0,1.05f,3);player.localScale=new Vector3(.78f,1.05f,.78f);
        message.gameObject.SetActive(false);restartButton.gameObject.SetActive(false);spawnTimer=.5f;
    }
    Material Mat(Color c,bool emission=false){var m=new Material(Shader.Find("Standard"));m.color=c;if(emission){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.5f);}return m;}
    GameObject MakeCube(string n,Vector3 p,Vector3 s,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.position=p;g.transform.localScale=s;g.GetComponent<Renderer>().material=m;return g;}
}

public class RunnerItem : MonoBehaviour
{
    public GlobiRunner owner;
    bool consumed;
    void OnTriggerEnter(Collider other){if(!consumed && other.GetComponent<Rigidbody>() && owner){consumed=true;owner.Hit(gameObject);}}
    void Update(){if(!consumed && owner && Vector3.Distance(transform.position,owner.PlayerTransform.position)<1.25f){consumed=true;owner.Hit(gameObject);}}
}
public class TsunamiFollow : MonoBehaviour
{
    public Transform target;
    public float speed = 7.5f;
    void Update()
    {
        if (!target) return;
        transform.position += Vector3.forward * speed * Time.deltaTime;
        transform.position = new Vector3(Mathf.Lerp(transform.position.x, target.position.x, Time.deltaTime * .35f), 2f, transform.position.z);
        if (transform.position.z >= target.position.z - 1.6f)
        {
            var runner = FindObjectOfType<GlobiRunner>();
            if (runner) runner.Hit(gameObject);
        }
    }
}