using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using TMPro;
using static FilmMesh;
using static GameLanguage;
using System.Collections;

public class RooftopCinematicManager : MonoBehaviour
{
    public static RooftopCinematicManager instance;

    [Header("--- Diễn Viên & Đạo Cụ ---")]
    public GameObject player;
    public GameObject coiledRopeRooftop;
    public GameObject coiledRopeWall;
    public GameObject bikeChainVisual;
    public GameObject bikeVisual;
    public Image blackScreenFade;

    [Header("--- UI Tương tác (QTE) ---")]
    public TextMeshProUGUI interactPromptText;

    [Header("--- Diễn Viên Phản Diện ---")]
    public GameObject[] cinematicEnemies;
    public Transform enemyGateStartPos;

    [Header("--- Tọa độ Đóng Phim ---")]
    public Transform climbDownStart;
    public Transform climbDownEnd;
    public Transform wallClimbStart;
    public Transform wallClimbEnd;
    public Transform wallDropEnd;
    public Transform bikePosition;

    [Header("--- Âm Thanh Cinematic ---")]
    public AudioSource cinematicAudio;
    public AudioClip ropeThrowSound;
    public AudioClip climbingSound;
    public AudioClip cutSound;
    public AudioClip alarmSound;
    public AudioClip bikeRideSound;
    public AudioClip caughtJumpscareSound; // MỚI: Tiếng tèng téng teng khi bị bắt

    [Header("Chuyển Scene")]
    public string nextSceneName = "EscapeBikeScene";

    private bool sequenceStarted = false;
    private Transform mainCameraTransform;

    void Awake() { instance = this; }

    void Start()
    {
        if (cinematicAudio == null)
        {
            cinematicAudio = GetComponent<AudioSource>();
            if (cinematicAudio == null) cinematicAudio = gameObject.AddComponent<AudioSource>();
        }
        if(Camera.main)mainCameraTransform=Camera.main.transform;
        foreach(var guard in FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None))
        {
            var anim=guard.GetComponentInChildren<Animator>();
            if(anim && anim.runtimeAnimatorController){motion=anim.runtimeAnimatorController;break;}
        }
        if(player && player.TryGetComponent<PlayerController>(out var pc))
        {
            Wing=new GameObject("Cánh Tây").AddComponent<OfficeAnnex>();
            Wing.Setup(pc,motion,interactPromptText?interactPromptText.font:null);
        }
    }

    RuntimeAnimatorController motion;
    public OfficeAnnex Wing {get;private set;}
    public string Beat {get;private set;}
    public bool Playing=>sequenceStarted;
    public static bool FromLastNight;
    void Update()
    {
        if(!FromLastNight || !mainCameraTransform)return;
        FromLastNight=false;
        StartCoroutine(FromBed());
    }
    IEnumerator FromBed()
    {
        yield return null;
        if(GameManager.instance)GameManager.instance.currentDay=GameManager.instance.maxDays;
        Begin();
    }
    bool pressed;
    Transform eye;
    Material paint;
    TMP_Text line;
    StreetActor chief;
    StreetActor[] crew;
    Vector3 outside,stand,back;
    public void Confirm(){pressed=true;}
    bool Accept()
    {
        if(Time.timeScale<=0)return false;
        bool ok=pressed||Input.GetKeyDown(KeyCode.E);
        pressed=false;
        return ok;
    }
    void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))Begin();
    }
    public void Begin()
    {
        var gm=GameManager.instance;
        if(!gm || sequenceStarted || gm.NightOver || gm.currentDay!=gm.maxDays || !SurvivalState.NeedsBike(gm.PlannedEnding))return;
        gm.currentEnding=gm.PlannedEnding;
        gm.isEscapeStart=true;
        sequenceStarted=true;
        Time.timeScale=1;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        var stamina=player.GetComponent<PlayerController>().staminaBar;
        if(stamina)stamina.gameObject.SetActive(false);
        foreach(var ui in FindObjectsByType<HeartUIManager>(FindObjectsSortMode.None))
        {
            ui.enabled=false;
            foreach(var heart in ui.heartIcons)if(heart)heart.SetActive(false);
        }
        GetComponent<Collider>().enabled=false;
        foreach(var patrol in FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None))
        {
            patrol.enabled=false;
            var agent=patrol.GetComponentInParent<NavMeshAgent>();
            if(agent && agent.enabled)agent.enabled=false;
        }
        foreach(var go in cinematicEnemies)if(go)go.SetActive(false);
        player.GetComponent<PlayerController>().enabled=false;
        player.GetComponent<CharacterController>().enabled=false;
        if(player.TryGetComponent<PlayerInteraction>(out var input))input.enabled=false;
        if(Camera.main)mainCameraTransform=Camera.main.transform;
        eye=mainCameraTransform;
        if(eye.TryGetComponent<MouseLook>(out var look))look.enabled=false;
        eye.SetParent(null,true);
        eye.localScale=Vector3.one;
        Camera.main.nearClipPlane=.044f;
        if(interactPromptText)interactPromptText.gameObject.SetActive(false);
        var hud=SurvivalUI.CanvasRoot("Sân thượng • BMX",930);
        var bar=SurvivalUI.Panel(hud,"Câu thoại",new Color(.024f,.047f,.061f,.89f),.122f,.063f,.756f,.082f);
        line=SurvivalUI.Label(bar.transform,interactPromptText?interactPromptText.font:null,29,.02f,0,.96f,1);
        line.alignment=TextAlignmentOptions.Center;
        paint=new Material(Resources.Load<Shader>("TGV/Film"));
        EscapeYard.FitFence(wallClimbStart);
        cords.Add(EscapeYard.Create(paint,bikePosition.position));
        StartCoroutine(PlayEscapeSequence());
    }

    void Say(string beat,string text="")
    {
        Beat=beat;
        line.text=text;
        line.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }
    void View(Vector3 position,Vector3 target,float sway=0)
    {
        eye.position=position;
        eye.rotation=Quaternion.LookRotation(target-position)*Quaternion.Euler(0,0,ReduceMotion?0:sway);
    }
    IEnumerator Animate(float duration,System.Action<float> sample)
    {
        for(float t=0;t<duration;t+=Time.deltaTime)
        {
            sample(t/duration);
            yield return null;
        }
        sample(1);
    }
    void Sound(AudioClip clip){if(clip && cinematicAudio)cinematicAudio.PlayOneShot(clip);}
    Transform Cord(Vector3 anchor,float length)
    {
        var b=new FilmMesh();
        b.Rod(0xc68949,Vector3.zero,Vector3.down*length,.047f,-1,9);
        for(float h=.24f;h<length;h+=.45f)b.Rod(0x794829,V(0,-h,0),V(0,-h-.084f,0),.062f,-1,8);
        var rope=b.Make("Dây thừng",null,paint).transform;
        rope.position=anchor;
        cords.Add(rope);
        return rope;
    }
    readonly System.Collections.Generic.List<Transform> cords=new();
    void OnDestroy()
    {
        if(instance==this)instance=null;
        foreach(var item in cords)if(item)RideArt.Remove(item);
        if(paint)Destroy(paint);
    }

    IEnumerator PlayEscapeSequence()
    {
        if(blackScreenFade)blackScreenFade.gameObject.SetActive(false);
        var top=climbDownStart.position+V(0,.43f,1.43f);
        const float eyes=EscapeYard.Ground+1.62f;
        var foot=climbDownEnd.position+V(0,eyes-climbDownEnd.position.y,1.43f);
        var crest=V(wallClimbEnd.position.x,EscapeYard.Ground+3.52f,wallClimbStart.position.z-.54f);
        var station=V(crest.x+.18f,eyes,crest.z-.52f);
        outside=V(station.x,eyes,wallDropEnd.position.z+1.04f);
        var cycle=bikePosition.position;
        stand=V(cycle.x-.09f,eyes,cycle.z+1.69f);
        back=V(outside.x,EscapeYard.Ground+.05f,outside.z);
        Vector3 focus=V(cycle.x,EscapeYard.Ground+.55f,cycle.z);
        var p=eye.position;
        var q=eye.rotation;
        var anchor=top+V(0,.46f,-.08f);
        var rail=new FilmMesh();
        var bar=anchor+V(0,0,-.73f);
        rail.Rod(0x63717c,bar-Vector3.right*5,bar+Vector3.right*5,.043f);
        for(int i=-3;i<=3;i++)
        {
            var post=bar+Vector3.right*(i*1.45f+.23f);
            rail.Rod(0x53626e,post-Vector3.up*1.6f,post,.042f);
        }
        cords.Add(rail.Make("Lan can buộc dây",null,paint).transform);
        Say("tie",V("[E]   Buộc dây vào lan can","[E]   Tie the rope","[E]   Atar la cuerda"));
        yield return Animate(.7f,k=>{
            eye.position=Vector3.Lerp(p,top+V(0,.99f,-1.61f),Mathf.SmoothStep(0,1,k));
            eye.rotation=Quaternion.Slerp(q,Quaternion.Euler(32,0,0),Mathf.SmoothStep(0,1,k));
        });
        yield return new WaitUntil(Accept);
        Say("rope");
        if(coiledRopeRooftop)coiledRopeRooftop.SetActive(true);
        var knot=new FilmMesh();
        for(int i=-2;i<=2;i++)
        {
            var a=bar+V(.041f*i,.072f,0);
            for(int j=1;j<=12;j++)
            {
                float angle=j*Mathf.PI/6;
                var b=bar+V(.041f*i,.072f*Mathf.Cos(angle),.072f*Mathf.Sin(angle));
                knot.Rod(0xc68949,a,b,.024f);
                a=b;
            }
        }
        knot.Rod(0xc68949,bar+V(0,.07f,0),anchor,.036f);
        cords.Add(knot.Make("Nút buộc",null,paint).transform);
        Sound(ropeThrowSound);
        var rope=Cord(anchor,anchor.y-foot.y+1.25f);
        yield return Animate(.92f,k=>{
            rope.localScale=V(1,Mathf.Max(.001f,k*k),1);
            View(top+V(.36f*k,.99f,-1.61f+1.11f*k),top+V(0,-1-3*k,1.36f));
        });
        Sound(climbingSound);
        var left=EscapeYard.Grip(paint,-1);
        var right=EscapeYard.Grip(paint,1);
        cords.Add(left);
        cords.Add(right);
        yield return Animate(3.45f,k=>{
            float s=Mathf.SmoothStep(0,1,k);
            var pos=Vector3.Lerp(top,foot,s)+V(.35f,.99f*(1-s),-.5f);
            float reach=.155f+(ReduceMotion?0:.056f*Mathf.Cos(k*34));
            var grip=V(anchor.x,pos.y-.63f+.39f*s,anchor.z);
            left.position=grip+Vector3.up*reach;
            right.position=grip-Vector3.up*reach;
            left.rotation=right.rotation=Quaternion.Euler(0,-25,0);
            View(pos,pos+V(-.26f,-1.17f+.93f*s,.6f),2*Mathf.Sin(k*31));
        });
        left.gameObject.SetActive(false);
        right.gameObject.SetActive(false);
        Say("yard");
        Vector3 start=eye.position;
        var facing=eye.rotation;
        yield return Animate(3.8f,k=>{
            var pos=Vector3.Lerp(start,station,Mathf.SmoothStep(0,1,k));
            pos.y+=ReduceMotion?0:.066f*Mathf.Sin(k*59);
            eye.position=pos;
            eye.rotation=Quaternion.Slerp(facing,Quaternion.LookRotation(station-start+Vector3.up*3),Mathf.SmoothStep(0,1,k*5));
        });
        Sound(climbingSound);
        Say("wall");
        Cord(crest,crest.y-EscapeYard.Ground);
        var bridge=new FilmMesh();
        // Two panels form the top of the wall. Give the crossing a visible surface.
        bridge.Box(0x495662,crest+V(0,-.146f,1.58f),V(2.08f,.19f,3.13f));
        for(int i=0;i<7;i++)bridge.Box(0x28313a,crest+V(0,-.038f,.21f+i*.45f),V(2.08f,.03f,.043f));
        for(int side=-1;side<=1;side+=2)bridge.Box(0xe6af49,crest+V(side*.94f,-.024f,1.58f),V(.084f,.04f,3.13f));
        bridge.Rod(0xc68949,crest,crest+V(0,0,3.28f),.047f,-1,9);
        bridge.Rod(0xc68949,crest+V(0,0,3.28f),crest+V(0,-3.46f,3.28f),.047f,-1,9);
        cords.Add(bridge.Make("Dây vắt qua tường",null,paint).transform);
        var startClimb=eye.rotation;
        left.gameObject.SetActive(true);
        right.gameObject.SetActive(true);
        left.rotation=right.rotation=Quaternion.identity;
        // Pull up on the near side before crossing. Keep the eye above both fence panels.
        yield return Animate(2.05f,k=>{
            float lift=Mathf.SmoothStep(0,1,k);
            eye.position=station+Vector3.up*((crest.y+.73f-eyes)*lift);
            eye.rotation=Quaternion.Slerp(startClimb,Quaternion.Euler(-28+54*lift,0,0),Mathf.SmoothStep(0,1,k*3.4f));
            float y=Mathf.Min(crest.y-.19f,eye.position.y-.12f);
            float reach=.154f+(ReduceMotion?0:.05f*Mathf.Cos(k*18));
            left.position=V(crest.x,y+reach,crest.z);
            right.position=V(crest.x,y-reach,crest.z);
        });
        left.gameObject.SetActive(false);
        right.gameObject.SetActive(false);
        var high=eye.position;
        var over=V(high.x,high.y,crest.z+3.77f);
        yield return Animate(1.12f,k=>{
            float u=Mathf.SmoothStep(0,1,k);
            var pos=Vector3.Lerp(high,over,u)+Vector3.up*(k*(1-k)*1.6f);
            View(pos,pos+V(.09f*u,-.488f-.49f*u,1));
        });
        yield return Animate(1.03f,k=>{
            var pos=Vector3.Lerp(over,outside,k);
            float fall=Mathf.Clamp01(k/.83f);
            pos.y=Mathf.Lerp(over.y,eyes,fall*fall);
            if(!ReduceMotion && k>.83f)pos.y-=.095f*Mathf.Sin((k-.83f)*Mathf.PI/.17f);
            View(pos,pos+Vector3.Slerp(V(.09f,-.978f,1).normalized,(focus-outside).normalized,Mathf.SmoothStep(0,1,k)));
        });
        chief=StreetActor.Spawn(Cast.Boss,null,motion,back,.256f);
        crew=new StreetActor[2];
        for(int i=0;i<2;i++)crew[i]=StreetActor.Spawn(Cast.Officer,null,motion,back,.245f);
        foreach(var actor in new[]{chief,crew[0],crew[1]})
        {
            var shade=new FilmMesh();
            shade.Oval(0x262331,V(0,-.16f,0),V(1.78f,.045f,1.31f),0,12,0);
            cords.Add(shade.Make("Bóng",actor.transform,paint).transform);
            actor.transform.rotation=Quaternion.LookRotation(stand-outside,Vector3.up);
        }
        var spot=new GameObject("Đèn bãi xe",typeof(Light)).GetComponent<Light>();
        spot.transform.position=cycle+V(-1,3,2);
        spot.range=12;
        spot.intensity=26;
        spot.color=new Color(1,.79f,.44f);
        while(true)
        {
            if(bikeChainVisual)bikeChainVisual.SetActive(true);
            var heading=(stand-outside).normalized;
            var across=Vector3.Cross(Vector3.up,heading);
            chief.gameObject.SetActive(false);
            foreach(var actor in crew)actor.gameObject.SetActive(false);
            Say("run");
            Sound(alarmSound);
            // Get ahead first. Footsteps close in before the rider looks back.
            yield return Animate(3.6f,k=>{
                var pos=Vector3.Lerp(outside,stand,k);
                pos.y+=ReduceMotion?0:.055f*Mathf.Sin(k*46)*(1-Mathf.SmoothStep(0,1,(k-.83f)/.17f));
                View(pos,focus+heading*1.33f*(1-Mathf.SmoothStep(0,1,(k-.64f)/.36f)),1.2f*Mathf.Sin(k*26)*(1-k));
                if(k>.39f)
                {
                    chief.gameObject.SetActive(true);
                    chief.Move(back+heading*((k-.39f)*14),heading,2);
                }
            });
            Say("order",V("Sếp   /   Nó lấy xe rồi! Đuổi theo!","Boss   /   He's got the bike! After him!","Jefe   /   ¡Tiene la bici! ¡Seguidlo!"));
            var startRot=eye.rotation;
            var bossStart=chief.transform.position;
            foreach(var actor in crew)actor.gameObject.SetActive(true);
            yield return Animate(3.35f,k=>{
                float run=Mathf.SmoothStep(0,1,Mathf.Min(1,k*1.69f));
                chief.Move(bossStart+heading*run*9.37f,heading,k<.52f?2:0,k>.44f && k<.88f?1:0);
                for(int i=0;i<2;i++)
                {
                    float rush=Mathf.Max(0,k-.44f-.062f*i);
                    crew[i].Move(bossStart+heading*(.6f+k*3.5f+15*rush)+across*(i==0?1.96f:-1.96f),
                        heading,2);
                }
                var look=Quaternion.LookRotation(chief.transform.position+Vector3.up*1.5f-eye.position);
                eye.rotation=Quaternion.Slerp(startRot,look,Mathf.SmoothStep(0,1,k*4.62f));
            });
            var from=eye.rotation;
            yield return Animate(.66f,k=>eye.rotation=Quaternion.Slerp(from,Quaternion.LookRotation(focus-eye.position),Mathf.SmoothStep(0,1,k)));
            Say("chain",V("[E]   CẮT XÍCH!","[E]   CUT THE CHAIN!","[E]   ¡CORTA LA CADENA!"));
            pressed=false;
            float timer=0;
            while(timer<3.5f && !Accept())
            {
                timer+=Time.deltaTime;
                for(int i=0;i<2;i++)
                {
                    var pursuer=crew[i];
                    var dest=stand+across*(i==0?1.1f:-1.1f)-Vector3.up*(stand.y-back.y);
                    pursuer.Move(Vector3.MoveTowards(pursuer.transform.position,dest,3.1f*Time.deltaTime),heading,2);
                }
                yield return null;
            }
            if(timer<3.5f)break;
            Say("retry",V("Bị túm rồi! Thử lại từ chân tường.","Caught! Retry from the wall.","¡Atrapado! Vuelve al muro."));
            Sound(caughtJumpscareSound);
            yield return new WaitForSeconds(1.3f);
        }
        Say("pedal");
        // Lean to the lock only once the player commits to cutting the chain.
        yield return Animate(.38f,k=>{
            float lean=Mathf.SmoothStep(0,1,k);
            View(stand+V(.095f,-.26f,-.46f)*lean,focus+V(.31f,-.13f,0)*lean);
        });
        Sound(cutSound);
        if(bikeChainVisual)bikeChainVisual.SetActive(false);
        var atLock=eye.position;
        var lockView=eye.rotation;
        yield return Animate(.34f,k=>{
            float rise=Mathf.SmoothStep(0,1,k);
            eye.position=Vector3.Lerp(atLock,stand,rise);
            eye.rotation=Quaternion.Slerp(lockView,Quaternion.LookRotation(focus-stand),rise);
        });
        if(bikeVisual)bikeVisual.SetActive(false);
        var bars=RiderView.Create(eye,paint);
        var cam=eye.GetComponent<Camera>();
        var launch=eye.rotation;
        Sound(bikeRideSound);
        yield return Animate(1.74f,k=>{
            float go=Mathf.SmoothStep(0,1,k);
            eye.rotation=Quaternion.Slerp(launch,Quaternion.Euler(9,140,0),go);
            eye.position=Vector3.Lerp(stand,V(cycle.x+5,EscapeYard.Ground+1.36f,cycle.z-6),k*k);
            RiderView.Place(bars,cam,.31f*(1-go),0,0,0,ReduceMotion);
            bars.localPosition-=Vector3.up*.36f*(1-Mathf.SmoothStep(0,1,k*2));
        });
        yield return FadeScreen(1,.37f);
        foreach(var mesh in bars.GetComponentsInChildren<MeshFilter>())Destroy(mesh.sharedMesh);
        if(GameManager.instance)GameManager.instance.currentDay=GameManager.instance.maxDays+1;
        SceneManager.LoadScene(nextSceneName);
    }

    IEnumerator FadeScreen(float targetAlpha, float duration)
    {
        if (blackScreenFade != null)
        {
            blackScreenFade.gameObject.SetActive(true);
            float startAlpha = blackScreenFade.color.a;
            float time = 0;
            while (time < duration)
            {
                time += Time.deltaTime;
                blackScreenFade.color = new Color(0, 0, 0, Mathf.Lerp(startAlpha, targetAlpha, time / duration));
                yield return null;
            }
            blackScreenFade.color = new Color(0, 0, 0, targetAlpha);
            if (targetAlpha == 0) blackScreenFade.gameObject.SetActive(false);
        }
    }
}