using UnityEngine;
using static GameLanguage;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class PursuitManager : MonoBehaviour
{
    public static PursuitManager instance;

    [Header("Chỉ số Sinh tồn & Chiến đấu")]
    public float distanceRan = 0f;
    public float winDistance = 10f;
    public int enemiesRemaining = 10;

    [Header("Kết nối UI & Object")]
    public EscapeBikeController player;
    public GameObject projectilePrefab;
    public TextMeshProUGUI statusUI;
    public Slider healthBar;
    public GameObject killNotificationUI;
    public TextMeshProUGUI killMessageText;
    public GameObject gameOverPanel;

    [Header("Âm thanh UI")]
    public AudioSource uiAudioSource;
    public AudioClip retrySound;

    public float Gap {get;private set;}=42;
    public bool Dodging {get;private set;}
    // Only the scripted Editor rehearsal supplies its own steering and dodge events.
#if UNITY_EDITOR
    public bool ScriptedControls {get;set;}
#else
    public bool ScriptedControls=>false;
#endif
    public bool Finished {get;private set;}
    public bool Coasting {get;private set;}
    public void ShowRoad(bool visible)
    {
        hud?.Visible(visible);
        if(visible && !Finished)hud?.Localize();
    }
    public int DodgeDirection {get;private set;}
    public float WindowLeft {get;private set;}
    public Material Paint {get;private set;}
    public int Total {get;private set;}
    public float Lean {get;private set;}
    public float Hit {get;private set;}
    public float ThrowPhase {get;private set;}
    public RearRush Rear {get;private set;}
    float rearTimer=8;
    public int Stones {get;private set;}
    public bool Boss=>Total>1 && enemiesRemaining==1;
    public int BossDodges {get;private set;}
    public float RampLane=>ramp?ramp.position.x:player.transform.position.x;
    bool throwing;
    float bossIntro;
    bool LastJump=>Boss && BossDodges>=2;
    public bool ReserveRoad=>Rear || Dodging || rival || ramp && ramp.position.z-player.transform.position.z<112;
    public bool HasRamp=>ramp;
    public bool Hook {get;private set;}
    public float RampDistance=>ramp?ramp.position.z-player.transform.position.z:-1;
    public string RiderName=>names[Mathf.Clamp(Total-enemiesRemaining,0,names.Length-1)];
    readonly string[] names={"Tí Pô Độ","Tèo Tạt Đầu","Bảy Đầu Trần","Tư Hết Xăng","Hải Bốc Đầu","Anh Áo Mưa","Dũng Xi Nhan","Út Còi Hơi","Lộc Lạc Tay","Sếp Chốt Sổ"};
    bool isRetrying,first=true,hookNext,ownsTime;
    float rampTime=.7f,cooldown,returnTime,returnStep,streakClock;
    int streak;
    float side,scanDelay;
    ObstacleSpawner traffic;
    RecklessBiker rival;
    Transform ramp;
    ChaseHUD hud;
    const float Window=1.32f;

    void Awake()
    {
        instance=this;
        Paint=new Material(Resources.Load<Shader>("TGV/Film"));
        Total=enemiesRemaining;
        if(healthBar)healthBar.gameObject.SetActive(false);
        if(statusUI)statusUI.gameObject.SetActive(false);
        if(killNotificationUI)killNotificationUI.SetActive(false);
    }
    void Start()
    {
        if(!uiAudioSource)uiAudioSource=GetComponent<AudioSource>();
        traffic=FindFirstObjectByType<ObstacleSpawner>();
        StreetBlocks.SetUp(player.transform,false);
        hud=new ChaseHUD(statusUI?statusUI.font:null,this);
        hud.Flash(V("NHẶT GẠCH","GRAB BRICKS","RECOGE LADRILLOS"),
            V("Giữ 2 viên • Tự ném khi xe tới gần","Carry 2 • Auto-throw at nearby bikes","Guarda 2 • Lanzamiento al acercarse"),true,2.85f);
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    void Update()
    {
        if(Finished)
        {
            if(!ScriptedControls && gameOverPanel && gameOverPanel.activeSelf && Input.GetKeyDown(KeyCode.Space))RetryGame();
            return;
        }
        if(Time.timeScale<=0)return;
        float dt=Time.deltaTime;
        distanceRan+=player.forwardSpeed*dt/1000f;
        if(player.forwardSpeed<=15){GameOver(V("BỊ TÓM","CAUGHT","ATRAPADO"));return;}
        Hit=Mathf.MoveTowards(Hit,0,dt*1.8f);
        Lean=Mathf.MoveTowards(Lean,0,dt*1.55f);
        if(Dodging)
        {
            WindowLeft=Mathf.Max(0,WindowLeft-Mathf.Min(.1f,Time.unscaledDeltaTime)/Window);
            int press=(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow)?-1:0)
                     +(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow)?1:0);
            if(!ScriptedControls && press!=0)Respond(press);
            else if(WindowLeft<=0 || !rival)Respond(0);
        }
        else
        {
            cooldown-=dt;
            streakClock-=dt;
            if(!rival)Gap=Mathf.Clamp(Gap+(player.forwardSpeed-player.baseSpeed-4.1f)*dt,0,95);
            if(traffic)
            {
                rearTimer-=dt;
                if(Boss)
                {
                    if(bossIntro>0 && (bossIntro-=dt)<=0)
                        hud.Flash(V("SẾP CHỐT SỔ","THE BOSS","EL JEFE"),V("Né 2 đòn rồi nhảy dốc!","Dodge twice, then hit the ramp!","¡Esquiva dos veces y salta!"),false,2.25f);
                }
                else if(!throwing && Stones>0)
                {
                    // Lock the actual vehicle. Do not redirect an in-flight stone to a new spawn.
                    if(rival && rival.InRange)StartCoroutine(Toss(rival,null));
                    else if(Rear && Rear.Danger && Rear.Remaining>.7f)StartCoroutine(Toss(null,Rear));
                }
                if(!Boss && !ScriptedControls && !Rear && !rival && !ramp && !player.Airborne && cooldown<=0 && traffic.OpenRoad && traffic.recklessBikerPrefab && rearTimer<=0)
                {
                    if(traffic.CanPass(player.forwardSpeed))
                    {
                        var ex=Instantiate(traffic.recklessBikerPrefab,player.transform.position+Vector3.back*54,Quaternion.identity);
                        Rear=ex.AddComponent<RearRush>();
                        Rear.Begin(this,ex.GetComponent<RecklessBiker>());
                        rearTimer=CityTour.Active?100:18;
                    }
                    else rearTimer=.45f;
                }
                if(!Rear && (!Boss || LastJump || ramp))UpdateRamp(dt);
                scanDelay-=dt;
                if(!Rear && !rival && !ramp && !player.Airborne && player.Height<.35f && cooldown<=0 && !LastJump && (Gap<13 || Boss || Stones>0) && traffic.OpenRoad && scanDelay<=0)
                {
                    scanDelay=.25f;
                    if(traffic.CanPass(player.forwardSpeed))SendRider();
                }
            }
        }
        hud.Tick(dt,ramp);
    }

    void UpdateRamp(float dt)
    {
        rampTime-=dt;
        if(!ramp)
        {
            if(rampTime>0 || !traffic.RoomForRamp || rival || player.Airborne || player.Height>.35f || (!LastJump && Gap<14) || traffic.laneCenters.Length<4)return;
            int start=traffic.isReversed?0:2;
            int slot=start+(first?0:Random.Range(0,2));
            if(LastJump)
                slot=Mathf.Abs(player.transform.position.x-traffic.laneCenters[start]) <
                     Mathf.Abs(player.transform.position.x-traffic.laneCenters[start+1])?start:start+1;
            Vector3 p=new Vector3(traffic.laneCenters[slot],player.RoadY+.055f,player.transform.position.z+144);
            if(Physics.CheckBox(p+new Vector3(0,2,9),new Vector3(3.6f,1.75f,13),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
            {rampTime=.5f;return;}
            ramp=RideArt.Ramp(Paint,transform);
            ramp.position=p;
            first=false;
            rampTime=LastJump?3:CityTour.Active?100:15.5f;
        }
        float dz=RampDistance;
        if(dz<=2.6f && dz>=-4 && Mathf.Abs(player.transform.position.x-ramp.position.x)<3.89f && !player.Airborne)
            player.Launch();
        if(dz < -27)
        {
            RideArt.Remove(ramp);ramp=null;
            if(LastJump && !Finished)hud.Flash(V("TRƯỢT DỐC","MISSED RAMP","RAMPA PERDIDA"),
                V("Bám làn thuận, thử dốc kế tiếp","Stay on your side. Try the next ramp.","Sigue por tu carril. Prueba otra rampa."),false);
        }
    }
    public void OnJump()
    {
        if(LastJump && ramp && Mathf.Abs(RampDistance)<6 && Mathf.Abs(player.transform.position.x-RampLane)<4)
        {
            if(!ScriptedControls)SurvivalState.Earn(SurvivalState.Medal.Cyclist);
            RecordKnock();
            hud.Flash(V("SẾP CHỐT SỔ… HỤT!","BOSS LEFT BEHIND","¡ADIÓS, JEFE!"),
                V("BMX   1  /  0   SẾP","BMX   1  /  0   BOSS","BMX   1  /  0   JEFE"),true,2);
            return;
        }
        hud?.Flash(V("BAY LUÔN!","AIR TIME!","¡AL AIRE!"),V("Tăng tốc, kéo giãn khoảng cách","Boost • Opening the gap","Impulso • Más distancia"),true);
        if(rival)FinishAttack(true,false);
    }
    public void Pothole()
    {
        Hit=.82f;
        Gap=Mathf.Max(0,Gap-5);
        hud?.Flash(V("Ổ GÀ!","POTHOLE!","¡BACHE!"),V("Mất tốc độ","Speed lost","Pierdes velocidad"),false);
    }

    public void EvadedRear()
    {
        cooldown=2.75f;
        hud.Flash(V("HỤT RỒI EM!","NICE TRY!","¡CASI!"),V("Đã né xe bốc đầu","EX dodged","EX esquivada"),true);
    }

    void SendRider()
    {
        if(!traffic.recklessBikerPrefab)return;
        if(Boss)hookNext=BossDodges==1;
        side=hookNext?1:-1;
        // Alternate the direction, but always dodge back onto the road at the verge.
        if(player.transform.position.x<traffic.laneCenters[0]+1)side=-1;
        if(player.transform.position.x>traffic.laneCenters[3]-1)side=1;
        Hook=hookNext;
        hookNext=!hookNext;
        var go=Instantiate(traffic.recklessBikerPrefab,player.transform.position+Vector3.back*14,Quaternion.identity);
        rival=go.GetComponent<RecklessBiker>();
        if(!rival){Destroy(go);cooldown=6;return;}
        rival.StartPass(this,Hook,side);
        Gap=0;
        hud.Flash(side>0?V("BÊN PHẢI!","RIGHT!","¡DERECHA!"):V("BÊN TRÁI!","LEFT!","¡IZQUIERDA!"),RiderName,false,1.3f);
    }

    public void Ask(RecklessBiker source,bool hook,float direction)
    {
        if(Finished||rival!=source||Dodging||Time.timeScale<=0)return;
        Hook=hook;
        DodgeDirection=direction>0?-1:1;
        WindowLeft=1;
        Dodging=ownsTime=true;
        returnTime=Time.timeScale;
        returnStep=Time.fixedDeltaTime;
        Time.timeScale=returnTime*.22f;
        Time.fixedDeltaTime=returnStep*.22f;
        hud.Prompt(hook,DodgeDirection);
    }
    public void Respond(int input)
    {
        if(!Dodging || Finished || Time.timeScale<=0)return;
        FinishAttack(input==DodgeDirection && WindowLeft>0,true);
    }
    void EndSlowMotion()
    {
        Dodging=false;
        if(!ownsTime)return;
        ownsTime=false;
        Time.fixedDeltaTime=returnStep;
        if(Time.timeScale>0)Time.timeScale=returnTime;
        hud?.HidePrompt();
    }
    void FinishAttack(bool success,bool notify)
    {
        EndSlowMotion();
        if(rival)rival.Resolve(success);
        rival=null;
        cooldown=Boss?1.75f:notify?(success?6:4.4f):1.12f;
        Gap=success?39:21;
        if(!notify)return;
        if(success)
        {
            Lean=DodgeDirection;
            if(Boss)
            {
                BossDodges++;
                if(LastJump)
                {
                    rampTime=.3f;
                    hud.Flash(V("CẮT ĐUÔI SẾP","LOSE THE BOSS","PIERDE AL JEFE"),
                        V("Nhắm dốc có biển xanh!","Aim for the marked ramp!","¡Busca la rampa señalada!"),true,2.8f);
                }
                else hud.Flash(V("SẾP   1 / 2","BOSS   1 / 2","JEFE   1 / 2"),
                    V("Coi chừng cú móc sườn!","Watch for the hook!","¡Cuidado con el gancho!"),true);
                return;
            }
            hud.Flash(V("LÁCH ĐẸP!","CLEAN DODGE!","¡BUENA ESQUIVA!"),V("Thoát cú áp sát","Rider evaded","Atacante esquivado"),true);
        }
        else
        {
            Hit=1;
            BikeAudioManager.instance?.PlayHit();
            player.Slow(12);
            hud.Flash(V("SƯỢT RỒI!","CLIPPED!","¡ROCE!"),V("Giảm tốc","Speed lost","Pierdes velocidad"),false);
        }
    }
    public void UseItemImmediately()
    {
        if(Finished || Boss || Stones>=2)return;
        BikeAudioManager.instance?.PlayPickup();
        Stones++;
        if(!rival && !Rear && !Dodging)cooldown=Mathf.Min(cooldown,1.2f);
    }
    IEnumerator Toss(RecklessBiker sideBike,RearRush rearBike)
    {
        throwing=true;
        Stones--;
        BikeAudioManager.instance?.PlayThrow();
        var brick=RideArt.Brick(Paint,transform);
        Transform target=sideBike?sideBike.transform:rearBike.transform;
        var view=Camera.main?Camera.main.GetComponent<RiderView>():null;
        var origin=new Vector3(.49f,3.45f,3.59f);
        if(view && view.Grip)
        {
            brick.SetParent(view.Grip,false);
            brick.localScale=Vector3.one*.29f;
            brick.localPosition=new Vector3(.327f,.089f,.019f);
            brick.localRotation=Quaternion.Euler(8,-12,5);
        }
        for(float t=0;t<.56f && !Finished && target;t+=Time.deltaTime)
        {
            ThrowPhase=t/.56f;
            if(ThrowPhase>.4f)
            {
                if(brick.parent!=transform)
                {
                    origin=brick.position-player.transform.position;
                    brick.SetParent(transform,true);
                }
                float k=(ThrowPhase-.4f)/.6f;
                Vector3 a=player.transform.position+origin;
                Vector3 b=target.position+Vector3.up*2;
                brick.position=Vector3.Lerp(a,b,k*k)+new Vector3(8,6,0)*(k*(1-k));
                brick.localRotation=Quaternion.Euler(410*k,760*k,15);
            }
            yield return null;
        }
        ThrowPhase=0;
        RideArt.Remove(brick);
        throwing=false;
        if(Finished)yield break;
        if(sideBike && sideBike==rival)FinishAttack(true,false);
        else if(rearBike && rearBike==Rear && rearBike.Danger)rearBike.Wreck();
        else
        {
            Stones=Mathf.Min(2,Stones+1);
            yield break;
        }
        RecordKnock();
    }
    void RecordKnock()
    {
        if(Finished||enemiesRemaining<=0)return;
        string victim=RiderName;
        enemiesRemaining--;
        Gap=Mathf.Min(95,Gap+8);
        if(healthBar)healthBar.value=enemiesRemaining;
        BikeAudioManager.instance?.PlayEnemyHurt();
        streak=streakClock>0?streak+1:1;
        streakClock=8;
        hud?.Knock(victim,streak,Total-enemiesRemaining);
        if(Boss)
        {
            Stones=0;cooldown=3.8f;bossIntro=1.55f;
        }
        if(enemiesRemaining==0)WinGame();
    }
    public void RetryGame()
    {
        if(isRetrying)return;
        isRetrying=true;
        EndSlowMotion();
        BikeAudioManager.instance?.StopAllSounds();
        if(uiAudioSource && retrySound)
        {
            uiAudioSource.ignoreListenerPause=true;
            uiAudioSource.PlayOneShot(retrySound);
        }
        StartCoroutine(ReloadSceneDelayed());
    }
    IEnumerator ReloadSceneDelayed()
    {
        yield return new WaitForSecondsRealtime(.5f);
        Time.timeScale=1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    void OnDisable()
    {
        EndSlowMotion();
        if(Finished && Time.timeScale==0)Time.timeScale=1;
    }
    void OnDestroy()
    {
        if(instance==this)instance=null;
        if(Paint)Destroy(Paint);
        hud?.Dispose();
    }

    public void GameOver(string r)
    {
        if (Finished) return;
        EndSlowMotion();
        Finished = true;

        if (BikeAudioManager.instance != null)
        {
            if (BikeAudioManager.instance.bgmSource != null) BikeAudioManager.instance.bgmSource.Stop();
            BikeAudioManager.instance.PlayHit();
        }

        loss=r;
        StartCoroutine(ShowGameOverDelayed());
    }

    IEnumerator ShowGameOverDelayed()
    {
        hud?.Visible(false);
        Time.timeScale = 0; // Đóng băng TỨC THÌ
        yield return new WaitForSecondsRealtime(1.5f);

        ShowRetry();
    }

    // ========================================================
    // 1. Hiển thị nút chơi lại sau khi dừng xe.
    string loss;
    void ShowRetry()
    {
        if (!gameOverPanel) return;
        foreach(var label in gameOverPanel.GetComponentsInChildren<TMP_Text>(true))
        {
            bool retry=label.name=="RetryText";
            if(label.TryGetComponent<BlinkUI>(out var blink))blink.enabled=false;
            var box=label.rectTransform;
            box.anchorMin=new Vector2(.07f,retry?.18f:.42f);
            box.anchorMax=new Vector2(.93f,retry?.27f:.61f);
            box.offsetMin=box.offsetMax=Vector2.zero;
            label.enableAutoSizing=true;
            label.fontSizeMin=12;
            label.fontSizeMax=retry?41:78;
            if(retry)label.color=new Color32(253,202,94,255);
            label.text=retry?V("ẤN SPACE ĐỂ CHƠI LẠI","PRESS SPACE TO RETRY","ESPACIO PARA REINTENTAR")
                :loss??V("HẾT ĐƯỜNG CHẠY","END OF THE ROAD","FIN DEL CAMINO");
        }
        gameOverPanel.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ========================================================
    // 2. GAME OVER DO RỚT VỰC (ĐỢI RƠI XONG MỚI ĐÓNG BĂNG)
    // ========================================================
    public void FallGameOver(string r)
    {
        if (Finished) return; // Chống spam lỗi Double Trigger
        EndSlowMotion();
        Finished = true;

        if (BikeAudioManager.instance != null)
        {
            if (BikeAudioManager.instance.bgmSource != null) BikeAudioManager.instance.bgmSource.Stop();
            // Có thể thêm âm thanh la hét lúc rớt vực ở đây nếu có
        }

        StartCoroutine(ShowFallGameOverDelayed());
    }

    IEnumerator ShowFallGameOverDelayed()
    {
        // KHÔNG đóng băng Time.timeScale ở đây để xe có thời gian rớt xuống bởi trọng lực

        // Chờ 1.5 giây thời gian trong game cho xe rớt khuất màn hình
        yield return new WaitForSeconds(1.5f);

        // Lúc này mới đóng băng thời gian và hiện bảng Game Over
        hud?.Visible(false);
        Time.timeScale = 0;

        ShowRetry();
    }

    public void WinGame()
    {
        if (Finished) return;
        EndSlowMotion();
        Finished = true;

        if (GameManager.instance != null)
        {
            if (!SurvivalState.NeedsBike(GameManager.instance.currentEnding))
                GameManager.instance.currentEnding = EndingType.TrueEscape;
        }

        if (BikeAudioManager.instance != null && BikeAudioManager.instance.bgmSource != null)
        {
            BikeAudioManager.instance.bgmSource.Stop();
        }

        Coasting=true;
        if(traffic)traffic.enabled=false;
        StartCoroutine(TransitionToEndingScene());
    }

    IEnumerator TransitionToEndingScene()
    {
        var curtain=SurvivalUI.CanvasRoot("Đường về",1100);
        var black=SurvivalUI.Panel(curtain,"Chuyển cảnh",Color.clear,0,0,1,1);
        for(float t=0;t<2.2f;t+=Time.deltaTime)
        {
            hud.Tick(Time.deltaTime,null);
            if(t>1.42f)hud.Visible(false);
            black.color=new Color(0,0,0,Mathf.SmoothStep(0,1,(t-1.34f)/.73f));
            yield return null;
        }
        SceneManager.LoadScene("EndingScene");
    }
}