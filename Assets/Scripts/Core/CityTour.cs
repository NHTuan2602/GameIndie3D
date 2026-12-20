using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.IO;
using System;
using static FilmMesh;

// Opt-in, non-saving demonstration. The normal game never instantiates this controller.
public sealed class CityTour : MonoBehaviour
{
    public static bool Active {get;private set;}
    public static float Steering {get;private set;}
    public static bool Done {get;private set;}
    public static bool Ok {get;private set;}
    bool bus,west,rope,order,bicycle,ex,clear,cut,hook,over;
    string folder;
    float limit;
    bool background,bikeOnly,shift,extension;
    int hits;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState(){Active=Done=Ok=false;Steering=0;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CheckCommand()
    {
        bool go=Array.IndexOf(Environment.GetCommandLineArgs(),"-xemthu")>=0;
        bool call=Array.IndexOf(Environment.GetCommandLineArgs(),"-xem07")>=0;
        bool work=Array.IndexOf(Environment.GetCommandLineArgs(),"-xemca")>=0;
        bool bike=Array.IndexOf(Environment.GetCommandLineArgs(),"-xemxe")>=0;
#if UNITY_EDITOR
        work=UnityEditor.SessionState.GetBool("City.Shift",false);
        UnityEditor.SessionState.SetBool("City.Shift",false);
        bike=UnityEditor.SessionState.GetBool("City.Bike",false);
        UnityEditor.SessionState.SetBool("City.Bike",false);
        go=UnityEditor.SessionState.GetBool("City.Live",false);
        UnityEditor.SessionState.SetBool("City.Live",false);
#endif
        if(go || bike || work || call)
        {
            var tour=new GameObject("TGV • Chơi thử").AddComponent<CityTour>();
            tour.extension=call;tour.bikeOnly=bike;tour.shift=work;
        }
    }

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        background=Application.runInBackground;
        Application.runInBackground=true;
        Active=true;
        limit=Time.realtimeSinceStartup+240;
        folder=Path.Combine(Application.isEditor?"Logs":Application.persistentDataPath,"CityShots");
        Directory.CreateDirectory(folder);
        Debug.Log("[Tour] Start "+Path.GetFullPath(folder));
    }
    void Update()
    {
        if(!over && (Time.realtimeSinceStartup>limit || Input.GetKeyDown(KeyCode.F10)))
            Finish(false);
    }
    static T Find<T>()where T:UnityEngine.Object=>FindFirstObjectByType<T>();
    void Shot(string id)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,id+".png"));
        Debug.Log("[Tour] "+id);
    }
    static void Load(string scene)
    {
        Time.timeScale=1;
        SceneManager.LoadScene(scene);
    }
    IEnumerator Start()
    {
        yield return null;
        if(extension){yield return WatchExtension();yield break;}
        if(shift){yield return WatchShift();yield break;}
        if(!bikeOnly)yield return RideBus();
        if(!Find<RooftopCinematicManager>())Load("NightStealthScene");
        yield return new WaitUntil(()=>RooftopCinematicManager.instance && RooftopCinematicManager.instance.Wing);
        var roof=RooftopCinematicManager.instance;
        var gm=GameManager.instance;
        gm.currentDay=gm.maxDays;gm.hp=100;
        gm.isBlackCreditActive=false;
        gm.hasKey=gm.hasNotebook=gm.hasRope=gm.hasNippers=true;
        gm.currentPhase=GamePhase.Night;
        yield return new WaitForSeconds(.5f);
        var player=roof.player;
        var lens=Camera.main.transform;
        if(lens.TryGetComponent<MouseLook>(out var mouse))mouse.enabled=false;
        var cc=player.GetComponent<CharacterController>();
        if(!bikeOnly)yield return Scout(roof,cc,lens);
        // Jump to the last-night checkpoint after testing the normal lift.
        cc.enabled=false;
        player.transform.position=roof.transform.position;
        cc.enabled=true;
        yield return new WaitForSeconds(.22f);
        if(!roof.Playing)roof.Begin();
        yield return new WaitUntil(()=>roof.Beat=="tie");
        yield return new WaitForSeconds(1.48f);
        Shot("07-Tie");
        roof.Confirm();
        yield return new WaitForSeconds(2.58f);
        rope=roof.Beat=="rope";
        Shot("08-Rope");
        yield return new WaitUntil(()=>roof.Beat=="wall");
        yield return new WaitForSeconds(.93f);
        Shot("08b-Climb");
        yield return new WaitForSeconds(1.45f);
        Shot("08c-Fence");
        yield return new WaitUntil(()=>roof.Beat=="run");
        yield return new WaitForSeconds(3.14f);
        Shot("09-BMX");
        yield return new WaitUntil(()=>roof.Beat=="order");
        yield return new WaitForSeconds(2.32f);
        order=FindObjectsByType<StreetActor>(FindObjectsSortMode.None).Length>=3;
        Shot("10-Order");
        yield return new WaitUntil(()=>roof.Beat=="chain");
        yield return new WaitForSeconds(.92f);
        Shot("11-Chain");
        var meshes=roof.bikeVisual.GetComponentsInChildren<Renderer>();
        var bounds=meshes[0].bounds;
        foreach(var r in meshes)bounds.Encapsulate(r.bounds);
        float eyes=lens.position.y-EscapeYard.Ground;
        bool fits=bounds.size.x<1.9f && bounds.size.x>1.35f && bounds.size.y<1.28f &&
            bounds.max.y<lens.position.y-.29f && Mathf.Abs(bounds.min.y-EscapeYard.Ground)<.06f;
        Debug.Log($"[Tour] BMX={bounds.size:F3} ground={bounds.min.y:F3} eye={eyes:F2} fits={fits}");
        roof.Confirm();
        yield return new WaitForSeconds(.31f);
        Shot("11b-Lock");
        yield return new WaitUntil(()=>PursuitManager.instance);
        yield return null;
        if(bikeOnly)
        {
            yield return new WaitForSeconds(2.54f);
            bool riding=Find<RiderView>() && PursuitManager.instance.player.transform.Find("BMXBikeE");
            Shot("12-Bike");
            yield return new WaitForSeconds(2.3f);
            Debug.Log($"[Tour] Rooftop rope={rope} crew={order} ride={riding} fits={fits}");
            Finish(rope && order && riding && fits);
            yield break;
        }
        yield return Race();
    }
    IEnumerator WatchExtension()
    {
        var gm=GameManager.instance;
        if(!gm)gm=new GameObject("TGV • Máy lẻ 07").AddComponent<GameManager>();
        gm.currentDay=4;gm.currentPhase=GamePhase.Afternoon;
        gm.hp=100;gm.attemptedScamsToday=3;
        bool ok=true;
        for(int i=0;i<2;i++)
        {
            bool help=i==1;
            gm.survival=new SurvivalState();
            gm.survival.Decide(3,help);
            Load("ScamScreen");
            yield return new WaitForSeconds(.8f);
            var selection=Find<VictimSelectionManager>();
            var desk=selection.minigameController;
            selection.selectionPanel.SetActive(false);
            desk.StartMiniGame(new[]{new ScamRound{victimMessage="A lô?",scriptToType="A lo",timeLimit=10}},"07");
            yield return new WaitForSeconds(1.3f);
            ok&=desk.Mode==ScamMinigame.Stage.Extension;
            Shot(help?"32-Nam":"30-Solo");
            yield return new WaitForSeconds(4.38f);
            desk.Pick(0);
            yield return new WaitForSeconds(1.3f);
            ok&=desk.Mode==ScamMinigame.Stage.Reply && gm.survival.HasPartner==help;
            Shot(help?"33-Meet":"31-Rice");
            yield return new WaitForSeconds(4.8f);
            desk.Pick(0);
            yield return new WaitForSeconds(.43f);
            ok&=desk.Mode==ScamMinigame.Stage.Choose && gm.attemptedScamsToday==3;
            gm.currentPhase=GamePhase.Night;
            Load("NightStealthScene");
            yield return new WaitUntil(()=>RooftopCinematicManager.instance && RooftopCinematicManager.instance.Wing);
            var roof=RooftopCinematicManager.instance;
            var hero=roof.player;
            var cc=hero.GetComponent<CharacterController>();
            var cam=Camera.main.transform;
            if(cam.TryGetComponent<MouseLook>(out var look))look.enabled=false;
            yield return new WaitForSeconds(.5f);
            void Place(Vector3 pos)
            {
                cc.enabled=false;hero.transform.position=pos;cc.enabled=true;
            }
            Place(OfficeAnnex.Lobby);
            var wing=roof.Wing;
            wing.Use();
            Place(OfficeAnnex.Origin+V(8.41f,.96f,9.28f));
            cam.LookAt(OfficeAnnex.Origin+V(9.8f,1.66f,9.35f));
            yield return new WaitForSeconds(.68f);
            int before=gm.survival.suspicion;
            wing.Use();
            ok&=gm.survival.suspicion==before+3 && !gm.survival.crossedStore;
            yield return new WaitForSeconds(2.32f);
            Shot(help?"34-Guard":"31a-Alone");
            yield return new WaitUntil(()=>wing.DoorClear);
            yield return new WaitForSeconds(.24f);
            Shot(help?"35-Go":"31b-Go");
            yield return new WaitForSeconds(help?1.4f:.51f);
            wing.Use();
            ok&=gm.survival.crossedStore && hero.transform.position.x>OfficeAnnex.Origin.x+21;
            ok&=wing.NamHere==help;
            cam.LookAt(OfficeAnnex.Origin+(help?V(24.15f,1.22f,10.96f):V(23.6f,1.1f,11.3f)));
            yield return new WaitForSeconds(.48f);
            Shot(help?"36-Box":"31c-Box");
            Debug.Log($"[Tour07] saved={help} partner={gm.survival.HasPartner} crossed={gm.survival.crossedStore} ok={ok}");
            yield return new WaitForSeconds(2.55f);
            if(help)
            {
                Place(OfficeAnnex.Origin+V(18.84f,.96f,12));
                cam.LookAt(OfficeAnnex.Origin+V(20.3f,1,12));
                wing.Use();
                yield return new WaitForSeconds(.55f);
                ok&=wing.InCover;
                wing.Use();
                ok&=!wing.InCover;
                Place(OfficeAnnex.Origin+V(14,.96f,19.82f));
                cam.LookAt(OfficeAnnex.Origin+V(14,1.25f,21));
                wing.Use();
                yield return new WaitForSeconds(.36f);
                ok&=wing.PowerCut;
                Shot("36b-Power");
                Debug.Log($"[Tour07] locker & power={ok}");
                yield return new WaitForSeconds(1.75f);
                foreach(var point in new[]{V(6.13f,.96f,9.61f),V(25,.96f,5.7f),V(17,.96f,20.25f)})
                {
                    Place(OfficeAnnex.Origin+point);
                    wing.Use();
                    yield return null;
                }
                ok&=wing.Intel==7;
                Place(OfficeAnnex.Origin+V(7.98f,.96f,17.02f));
                cam.LookAt(OfficeAnnex.Origin+V(5.44f,1.13f,21.11f));
                yield return new WaitForSeconds(1.35f);
                Shot("36c-Canteen");
                yield return new WaitForSeconds(1.32f);
                Place(OfficeAnnex.Origin+V(5.12f,.96f,21.65f));
                wing.Use();
                ok&=gm.survival.lastRestDay==4;
                Place(OfficeAnnex.Origin+V(8.34f,.96f,22.43f));
                wing.Use();
                cam.LookAt(OfficeAnnex.Origin+V(5.73f,1.49f,31.54f));
                yield return new WaitForSeconds(1.37f);
                Shot("36d-Office");
                yield return new WaitForSeconds(1.23f);
                Place(OfficeAnnex.Origin+V(5.62f,.96f,30.17f));
                wing.Use();
                ok&=gm.survival.foundRoster;
                Place(OfficeAnnex.Origin+V(8.38f,.96f,26.84f));
                wing.Use();
                ok&=hero.transform.position.z<OfficeAnnex.Origin.z+24;
                Debug.Log($"[Tour07] tea={gm.survival.lastRestDay} clues={wing.Intel} roster={gm.survival.foundRoster} return={ok}");
                yield return new WaitForSeconds(.72f);
            }
            gm.currentPhase=GamePhase.Afternoon;
        }
        Load("MainMenu");
        yield return new WaitForSeconds(1.1f);
        var menu=Find<MainMenuManager>();
        Shot("37-Menu");
        yield return new WaitForSeconds(.86f);
        if(menu)menu.SendMessage("OpenGallery");
        yield return new WaitForSeconds(.64f);
        Shot("38-Gallery");
        ok&=GameObject.Find("Phòng chiếu")!=null;
        yield return new WaitForSeconds(2.05f);
        if(menu)
        {
            menu.SendMessage("CloseGallery");
            menu.SendMessage("OpenSettings");
            yield return new WaitForSeconds(.45f);
            Shot("39-Settings");
            yield return new WaitForSeconds(1.62f);
        }
        Debug.Log("[Tour07] "+(ok?"PASS":"FAIL"));
        Finish(ok);
    }
    IEnumerator WatchShift()
    {
        var gm=GameManager.instance;
        if(!gm)gm=new GameObject("TGV • Ca thử").AddComponent<GameManager>();
        gm.currentDay=2;gm.currentPhase=GamePhase.Morning;
        gm.hp=100;gm.money=gm.pendingMoneyToday=0;
        gm.attemptedScamsToday=gm.successfulScamsToday=0;
        gm.currentCommissionRate=.1f;
        gm.typingDifficultyMultiplier=1;
        Load("ScamScreen");
        yield return new WaitUntil(()=>Find<VictimSelectionManager>());
        yield return new WaitForSeconds(.8f);
        var selection=Find<VictimSelectionManager>();
        var desk=selection.minigameController;
        var profile=selection.allVictims.Find(v=>v && v.avatar);
        var sample=new[]{
            new ScamRound{victimMessage="Bên cậu có thật sự bán Wi-Fi đuổi muỗi không?",scriptToType="Wi-Fi nay chi duoi muoi, khong duoi sep.",timeLimit=17},
            new ScamRound{victimMessage="Tôi chỉ nghe tiếng ai gõ bàn phím thôi.",scriptToType="Da, con muoi dang go ban phim.",timeLimit=14,hasDistraction=true,distractionMessage="Sếp  /  Bàn số 07, gõ nhỏ thôi! Muỗi nó thức bây giờ."},
            new ScamRound{victimMessage="Thế hết giờ thì sao?",scriptToType="Het ca, toi cung muon ve nha.",timeLimit=13}
        };
        bool typo=false,erased=false,boss=false,signal=false,response=false,miss=false;
        int clipped=0;
        for(int pass=0;pass<2;pass++)
        {
            selection.selectionPanel.SetActive(false);
            desk.maxMoneyReward=10000;desk.bossBonus=5000;
            desk.StartMiniGame(sample,profile?profile.victimName:"Cô Tư",profile?profile.avatar:null);
            yield return new WaitForSeconds(.62f);
            if(pass==0)Shot("21-Desk");
            yield return new WaitForSeconds(1.36f);
            desk.Pick(pass);
            float last=Time.time,next=0;
            var previous=ScamMinigame.Stage.Off;
            int lastRound=-1;
            bool entered=false;
            while(desk.Mode!=ScamMinigame.Stage.Off)
            {
                var state=desk.Mode;
                if(previous!=state || lastRound!=desk.Round)
                {
                    entered=false;last=Time.time;previous=state;lastRound=desk.Round;
                }
                float age=Time.time-last;
                if(!entered && age>.27f)
                {
                    entered=true;
                    foreach(var t in desk.Desk.labels)
                        if(t && t.gameObject.activeInHierarchy && t.isTextTruncated)
                        {
                            Debug.Log("[Shift] Text clipped "+t.name+" "+t.fontSize);clipped++;
                        }
                    if(state==ScamMinigame.Stage.Tuning && !signal)Shot("25-Tune");
                    if(state==ScamMinigame.Stage.Call && !response)Shot("26-Call");
                    if(state==ScamMinigame.Stage.Report)Shot(pass==0?"24b-Pay":"27-Report");
                }
                if(state==ScamMinigame.Stage.Typing && Time.time>next && age>.16f)
                {
                    next=Time.time+(desk.Round==1?.255f:.109f);
                    if(desk.Index==8 && !typo)
                    {
                        desk.Letter('z');typo=desk.Errors.Length==1;
                        Shot("23-Error");next=Time.time+.86f;
                    }
                    else if(desk.Errors.Length>0)
                    {
                        desk.Letter('\b');erased=desk.Errors.Length==0;
                    }
                    else
                    {
                        if(desk.Index==19 && desk.Round==0)Shot("22-Type");
                        desk.Letter(desk.Target[desk.Index]);
                    }
                }
                if(state==ScamMinigame.Stage.Boss)
                {
                    if(!boss){Shot("24-Boss");boss=true;}
                    if(age>1.2f)desk.Pick(0);
                }
                if(state==ScamMinigame.Stage.Tuning && age>1.26f && desk.InBand)
                {
                    desk.Pick(0);signal=desk.Mode==ScamMinigame.Stage.Call;
                }
                if(state==ScamMinigame.Stage.Call && age>2f)
                {
                    bool wrong=desk.Round==1;
                    desk.Pick((desk.RightOption+(wrong?1:0))%3);
                    response=true;miss|=wrong;
                }
                if(state==ScamMinigame.Stage.Report && age>1.82f)desk.Pick(0);
                yield return null;
            }
            Debug.Log($"[Shift] Shift {pass+1} attempts={gm.attemptedScamsToday} success={gm.successfulScamsToday} money={gm.money} pool={gm.pendingMoneyToday}");
            yield return new WaitForSeconds(.7f);
        }
        Debug.Log($"[Shift] Best {gm.survival.bestStreak}");
        bool ok=gm.survival.bestStreak>=20 && typo && erased && boss && signal && response && miss && clipped==0 && gm.attemptedScamsToday==2 &&
            gm.successfulScamsToday==2 && Mathf.Approximately(gm.money,2000) && Mathf.Approximately(gm.pendingMoneyToday,18000);
        Debug.Log($"[Shift] error={typo} erase={erased} boss={boss} signal={signal} response={response} missed={miss} clipped={clipped}");
#if UNITY_EDITOR
        // Two consecutive timeouts must close the session once, without an extra reward.
        gm.currentPhase=GamePhase.Afternoon;
        gm.maxAttemptsPerDay=5;
        sample[0].timeLimit=sample[1].timeLimit=2;
        sample[1].hasDistraction=false;
        selection.selectionPanel.SetActive(false);
        desk.StartMiniGame(sample,"Kiểm tra hết giờ");
        yield return null;
        desk.Pick(0);
        yield return new WaitUntil(()=>desk.Mode==ScamMinigame.Stage.Report);
        yield return new WaitForSeconds(.4f);
        desk.Pick(0);
        desk.Pick(0);
        ok&=gm.attemptedScamsToday==3 && gm.successfulScamsToday==2 && gm.hp==95 && Mathf.Approximately(gm.money,2000);
        Debug.Log($"[Shift] Timeouts attempts={gm.attemptedScamsToday}, hp={gm.hp}");
        yield return null;
        selection.SendMessage("StartQueue");
        yield return new WaitUntil(()=>GameObject.Find("BtnAcceptMatch"));
        GameObject.Find("BtnAcceptMatch").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return new WaitUntil(()=>desk.Mode==ScamMinigame.Stage.Choose);
        yield return new WaitForSeconds(.4f);
        Shot("28-FromQueue");
        ok&=!selection.selectionPanel.activeSelf;
        desk.Pick(1);
        yield return null;
        bool fromQueue=desk.Mode==ScamMinigame.Stage.Tuning;
        ok&=fromQueue;
        Debug.Log($"[Shift] From queue={fromQueue}");
        yield return new WaitForSeconds(.55f);
#endif
        Finish(ok);
    }
    IEnumerator RideBus()
    {
        if(!Find<BusEventManager>())Load("BusScene");
        yield return new WaitUntil(()=>Find<BusEventManager>());
        yield return new WaitForSeconds(2.15f);
        Shot("01-Aisle");
        bool seated=false;
        while(!GameObject.Find("Drink"))
        {
            var dlg=DialogueManager.instance;
            if(dlg && dlg.dialoguePanel.activeSelf)
            {
                yield return new WaitForSeconds(.99f);
                if(!seated){Shot("02-Seat");seated=true;}
                if(dlg && dlg.dialoguePanel.activeSelf)
                {
                    dlg.StopAllCoroutines();
                    dlg.SendMessage("NextDialogueLine");
                }
            }
            yield return null;
        }
        yield return new WaitForSeconds(.57f);
        var manager=Find<BusEventManager>();
        var head=manager.friendAnimator.GetBoneTransform(HumanBodyBones.Head);
        var offset=head.position-manager.playerCamera.transform.position;
        bus=Mathf.Abs(offset.z)<.95f && Mathf.Abs(offset.x)<1.9f && Mathf.Abs(head.position.x)<2.1f;
        Debug.Log($"[Tour] Seat head={head.position} relative={offset} ok={bus}");
        Shot("03-Drink");
        yield return new WaitForSeconds(.63f);
        Find<PlayerMovement>().SendMessage("InteractWithObject");
        yield return new WaitUntil(()=>FilmPlayer.Running);
        yield return new WaitForSecondsRealtime(7.1f);
        Shot("04-Call");
        yield return new WaitUntil(()=>SceneManager.GetActiveScene().name!="BusScene");
    }
    IEnumerator Scout(RooftopCinematicManager roof,CharacterController cc,Transform lens)
    {
        var player=roof.player;
        var wing=roof.Wing;
        var guards=FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None);
        var origins=Array.ConvertAll(guards,g=>g.transform.position);
        wing.Use();
        lens.rotation=Quaternion.Euler(3,32,0);
        yield return new WaitForSeconds(.67f);
        Shot("05-West");
        foreach(var point in new[]{V(2,.95f,9.3f),V(5.91f,.95f,9.56f)})
        {
            var goal=OfficeAnnex.Origin+point;
            float t=0;
            while(t<3.4f)
            {
                var delta=goal-player.transform.position;delta.y=0;
                if(delta.magnitude<.16f)break;
                lens.rotation=Quaternion.RotateTowards(lens.rotation,Quaternion.LookRotation(delta),Time.deltaTime*110);
                cc.Move(delta.normalized*3.34f*Time.deltaTime);
                t+=Time.deltaTime;
                yield return null;
            }
        }
        wing.Use();
        lens.LookAt(OfficeAnnex.Origin+V(6.4f,1.49f,10.45f));
        yield return new WaitForSeconds(.39f);
        Shot("06-Note");
        int bound=0,moving=0;
        for(int i=0;i<guards.Length;i++)
        {
            if(!guards[i].isActiveAndEnabled || !guards[i].isOnNavMesh)continue;
            bound++;
            if(Vector3.Distance(origins[i],guards[i].transform.position)>.12f)moving++;
        }
        Debug.Log($"[Tour] Patrols on mesh={bound}/{guards.Length}, moved={moving}");
        west=wing.Inside && wing.Intel!=0 && bound>=3;
        Debug.Log($"[Tour] Annex {player.transform.position} notes={wing.Intel}");
        yield return new WaitForSeconds(1.2f);
        cc.enabled=false;
        player.transform.position=OfficeAnnex.Origin+V(2.5f,.96f,2.4f);
        cc.enabled=true;
        wing.Use();
        west &= !wing.Inside;
    }
    IEnumerator Race()
    {
        var race=PursuitManager.instance;
        var traffic=Find<ObstacleSpawner>();
        traffic.leftSpawnChance=traffic.rightSpawnChance=0;
        traffic.specialSpawnInterval=traffic.gateInterval=500;
        var fleet=Resources.Load<TrafficFleet>("TGV/TrafficFleet");
        var item=Array.Find(traffic.specialItems,p=>p.GetComponent<Obstacle>().type==ObstacleType.ItemPickup);
        var p=race.player;
        float next=0,drop=0;
        int car=0;
        bool thrown=false,bossSeen=false,bossHook=false,bossRamp=false,banked=false;
        while(race && !race.Finished)
        {
            float t=Time.timeSinceLevelLoad;
            float x=p.transform.position.x,z=p.transform.position.z;
            if(t>next && !hook)
            {
                bool left=car%2==0;
                fleet.Spawn(car%fleet.cars.Length,traffic.laneCenters[left?1:3],z+(left?176:114),left);
                car++;
                next=t+2.4f;
            }
            if(t>2.74f && !bicycle)
            {
                bicycle=Find<RiderView>() && p.transform.Find("BMXBikeE");
                Shot("12-Bike");
            }
            if(race.Rear && race.Rear.Danger)
            {
                float left=race.Rear.Remaining;
                if(!ex && left<1.23f){ex=true;Shot("13-Warning");}
                if(left<.92f && left>.35f)Steering=x<race.Rear.Line+5.1f?1:0;
                else Steering=0;
                if(x>4)Steering=0;
                if(left<.63f && left>.34f && Mathf.Abs(x-race.Rear.Line)<4.25f)Steering=1;
            }
            else
            {
                Steering=0;
                if(clear && t>11.8f && !race.Dodging && !hook)
                    Steering=Mathf.Clamp((traffic.laneCenters[2]-x)*.34f,-1,1);
                if(ex && !clear && race.Rear && race.Rear.Remaining<-.61f)
                {
                    clear=true;
                    Shot("14-Wheelie");
                }
            }
            if(hook && !race.Dodging)
            {
                float aim=race.HasRamp?race.RampLane:traffic.laneCenters[2];
                Steering=Mathf.Clamp((aim-x)*.34f,-1,1);
            }
            if(race.Boss && race.HasRamp && race.RampDistance<82 && !bossRamp)
            {
                Shot("17d-FinalRamp");bossRamp=true;
            }
            if(race.Dodging && race.WindowLeft<.59f)
            {
                bool spear=race.Hook;
                if(race.Boss && !bossSeen){Shot("17b-Boss");bossSeen=true;}
                if(race.Boss && spear && !bossHook){Shot("17c-BossHook");bossHook=true;}
                if(!spear && !cut){cut=true;Shot("15-Cut");}
                if(spear && !hook){hook=true;Shot("16-Hook");}
                if(race.WindowLeft<.27f)race.Respond(race.DodgeDirection);
            }
            if(!hook && clear && t>13 && !race.Dodging && !race.Rear && p.forwardSpeed>39 && race.Gap>17)
                p.Slow(7);
            if(hook && !race.Dodging && Mathf.Abs(race.Lean)<.02f && !race.Boss && race.Stones<2 && t>drop)
            {
                Instantiate(item,V(x,item.transform.position.y,z+23),item.transform.rotation);
                drop=t+1.17f;
                hits++;
            }
            if(race.Stones>0 && race.Total==race.enemiesRemaining)banked=true;
            if(!thrown && race.Total-race.enemiesRemaining==3 && race.ThrowPhase>.16f)
            {
                Shot("17-Throw");thrown=true;
            }
            yield return null;
        }
        if(!race || !race.Coasting)
        {
            yield return new WaitForSecondsRealtime(1.82f);
            Shot("20-Hit");
            yield return new WaitForSecondsRealtime(.35f);
            Finish(false);yield break;
        }
        Debug.Log($"[Tour] banked={banked} boss={bossSeen} hook={bossHook} ramp={bossRamp} dodge={race.BossDodges}");
        bool finale=banked && bossSeen && bossHook && bossRamp && race.BossDodges==2 && race.enemiesRemaining==0;
        Debug.Log($"[Tour] Road hits={race.Total-race.enemiesRemaining}, cars={car}, dodge={clear}/{cut}/{hook}");
        yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="EndingScene");
        yield return new WaitForSecondsRealtime(3.4f);
        Shot("18-Gate");
        yield return new WaitForSecondsRealtime(8.65f);
        Shot("19-End");
        yield return new WaitForSecondsRealtime(.92f);
        Finish(finale && bus && west && rope && order && bicycle && ex && clear && cut && hook && FilmPlayer.Running);
    }
    void Finish(bool ok)
    {
        if(over)return;
        over=true;
        Ok=ok; Done=true; Steering=0;
        if(extension)Debug.Log($"[Tour] {(ok?"PASS":"FAIL")} 07");
        else if(shift)Debug.Log($"[Tour] {(ok?"PASS":"FAIL")} shift");
        else if(bikeOnly)Debug.Log($"[Tour] {(ok?"PASS":"FAIL")} rooftop");
        else Debug.Log($"[Tour] {(ok?"PASS":"FAIL")} bus={bus} west={west} rope={rope} order={order} bike={bicycle} rear={ex}/{clear} qte={cut}/{hook} hits={hits} scene={SceneManager.GetActiveScene().name}");
        StopAllCoroutines();
        if(GameManager.instance)Destroy(GameManager.instance.gameObject);
        Application.runInBackground=background;
        AudioListener.pause=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        Active=false;
        Load("MainMenu");
        Destroy(gameObject);
    }
}
