using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using System.IO;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class RideTest
{
    [MenuItem("Tools/Tam Giác Vàng/Chạy thử rượt đuổi")]
    public static void Demo()=>StartRide(false);

    [MenuItem("Tools/Tam Giác Vàng/Kiểm tra rượt đuổi tự động")]
    public static void Run()=>StartRide(true);

    static void StartRide(bool automatic)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/EscapeBikeScene.unity");
        SessionState.SetBool("Ride.Run",automatic);
        EditorApplication.EnterPlaymode();
    }

    // The automatic run must not add an ending to the player's save.
    static void PreviewEnding(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="EndingScene")return;
        var ending=Object.FindFirstObjectByType<EndingManager>();
        ending.enableTestMode=true;
        ending.testEndingToPlay=EndingType.TrueEscape;
    }

    static int step;
    static double deadline;
    static bool background,running;
    static float next,peak,normalStep,initialGap,dodgeX;
    static RideTest(){EditorApplication.playModeStateChanged+=OnState;}
    static void OnState(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.ExitingPlayMode)
        {
            if(running)Application.runInBackground=background;
            running=false;
            EditorApplication.update-=Tick;
            EditorApplication.update-=CatchThrow;
            EditorApplication.update-=CatchDodge;
            SceneManager.sceneLoaded-=PreviewEnding;
            return;
        }
        if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("Ride.Run",false))return;
        Directory.CreateDirectory("Logs/Chase");
        SessionState.SetBool("Ride.Run",false);
        running=true;
        background=Application.runInBackground;
        Application.runInBackground=true;
        SceneManager.sceneLoaded+=PreviewEnding;
        step=0;
        normalStep=Time.fixedDeltaTime;
        next=.5f;
        peak=0;
        deadline=EditorApplication.timeSinceStartup+165;
        EditorApplication.update+=Tick;
    }
    static void Shot(string id)
    {
        if(id=="Cut" || id=="Double" || id=="Approach")CheckLayout(id);
        ScreenCapture.CaptureScreenshot("Logs/Chase/"+id+".png");
    }

    static void CheckLayout(string id)
    {
        Canvas canvas=Array.Find(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None),
            item=>item.name=="TGV / Truy đuổi");
        Check(canvas,"HUD");
        var copy=Object.Instantiate(canvas);
        try
        {
            copy.GetComponent<UnityEngine.UI.CanvasScaler>().enabled=false;
            copy.renderMode=RenderMode.WorldSpace;
            var rect=(RectTransform)copy.transform;
            var labels=copy.GetComponentsInChildren<TMPro.TMP_Text>();
            var sizes=new Vector2Int[]{new(1024,768),new(1280,720),new(1366,768),new(1440,900),new(1920,1080),new(2560,1080)};
            foreach(var size in sizes)
            {
                rect.sizeDelta=(Vector2)size/Mathf.Min(size.x/1600f,size.y/900f);
                rect.ForceUpdateRectTransforms();
                Canvas.ForceUpdateCanvases();
                foreach(var label in labels)
                {
                    label.ForceMeshUpdate();
                    Check(!label.isTextOverflowing && !label.isTextTruncated,id+" "+size+" "+label.text);
                }
            }
            Debug.Log($"[Ride] Layout {id}: {labels.Length} labels x {sizes.Length} sizes");
        }
        finally{Object.DestroyImmediate(copy.gameObject);}
    }
    static void CatchThrow()
    {
        var race=PursuitManager.instance;
        if(EditorApplication.isPlaying && race && step==6 && race.ThrowPhase<.31f)return;
        EditorApplication.update-=CatchThrow;
        if(race && race.ThrowPhase>0)Shot("Throw");
    }
    static void CatchDodge()
    {
        var race=PursuitManager.instance;
        if(EditorApplication.isPlaying && race && step==9 && Mathf.Abs(race.Lean)>.71f)return;
        EditorApplication.update-=CatchDodge;
        if(race && step==9)Shot("Dodge");
    }
    static void Stop()
    {
        EditorApplication.update-=Tick;
        EditorApplication.ExitPlaymode();
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying){EditorApplication.update-=Tick;SceneManager.sceneLoaded-=PreviewEnding;return;}
        var race=PursuitManager.instance;
        try
        {
            Check(EditorApplication.timeSinceStartup<deadline,"timeout");
            if(step==17)
            {
                if(SceneManager.GetActiveScene().name!="EndingScene" || !FilmPlayer.Running || Time.timeSinceLevelLoad<2.05f)return;
                Shot("Finish");
                step++;
                return;
            }
            if(step==18)
            {
                if(Time.timeSinceLevelLoad<11.55f)return;
                Check(FilmPlayer.Running,"ending screen");
                var action=Object.FindFirstObjectByType<FilmPlayer>().GetComponentInChildren<UnityEngine.UI.Button>();
                Check(action && action.interactable,"return button");
                Shot("EndMenu");
                step++;
                return;
            }
            if(step==19)
            {
                if(Time.timeSinceLevelLoad<12.25f)return;
                var action=Object.FindFirstObjectByType<FilmPlayer>().GetComponentInChildren<UnityEngine.UI.Button>();
                action.onClick.Invoke();
                step++;
                return;
            }
            if(step==20)
            {
                if(SceneManager.GetActiveScene().name!="MainMenu" || Time.timeSinceLevelLoad<.65f)return;
                Debug.Log("[Ride] PASS ramp, gap, pickup, streak, cut-in, pause, dodge, hook, miss, game over, retry, win, ending, menu");
                Stop();
                return;
            }
            if(!race)return;
            race.ScriptedControls=true;
            if(Time.timeSinceLevelLoad<next)return;
            var p=race.player;
            var spawner=Object.FindFirstObjectByType<ObstacleSpawner>();
            if(step<14)Check(!race.Finished,"stopped early");
            float delay=.18f;
            switch(step)
            {
                case 0:
                    spawner.leftSpawnChance=spawner.rightSpawnChance=0;
                    spawner.specialSpawnInterval=300;
                    spawner.gateInterval=300;
                    Debug.Log($"[Ride] Ground {p.RoadY} hero {p.transform.position} FOV {Camera.main.fieldOfView}");
                    Shot("Start");
                    break;
                case 1:
                    if(!race.HasRamp || race.RampDistance>68)return;
                    Shot("Approach");
                    initialGap=race.Gap;
                    break;
                case 2:
                    if(!p.Airborne)return;
                    delay=.41f;
                    break;
                case 3:
                    Check(p.Airborne && p.forwardSpeed>p.baseSpeed && p.Height>1,"jump");
                    Shot("Flight");
                    break;
                case 4:
                    peak=Mathf.Max(peak,p.Height);
                    if(p.Airborne)return;
                    Check(race.Gap>initialGap && peak>2,"gap");
                    Debug.Log($"[Ride] Jump peak {peak:F1}m, gap {initialGap:F1} to {race.Gap:F1}");
                    var item=Array.Find(spawner.specialItems,prefab=>prefab.GetComponent<Obstacle>().type==ObstacleType.ItemPickup);
                    Object.Instantiate(item,new Vector3(p.transform.position.x,item.transform.position.y,p.transform.position.z+15),item.transform.rotation);
                    delay=1.21f;
                    break;
                case 5:
                    Check(race.enemiesRemaining==race.Total,"no target, no takedown");
                    race.UseItemImmediately();
                    EditorApplication.update+=CatchThrow;
                    delay=.3f;
                    break;
                case 6:
                    if(race.enemiesRemaining>race.Total-2)return;
                    Check(race.Stones==0,"both stones used on visible riders");
                    Shot("Double");
                    spawner.enabled=false;
                    p.Slow(13);
                    break;
                case 7:
                    if(!race.Dodging)return;
                    Check(!race.Hook && Time.timeScale<.4f,"cut in");
                    Shot("Cut");
                    delay=.052f;
                    break;
                case 8:
                    var menu=Object.FindFirstObjectByType<PauseMenuManager>();
                    menu.PauseGame();
                    Check(Time.timeScale==0 && race.Dodging,"pause");
                    menu.ResumeGame();
                    Check(Time.timeScale>0 && Time.timeScale<.4f && race.Dodging,"resume");
                    dodgeX=p.transform.position.x;
                    race.Respond(race.DodgeDirection);
                    Check(!race.Dodging && race.Gap>=34 && Time.timeScale==1 && Mathf.Approximately(Time.fixedDeltaTime,normalStep),"dodge");
                    EditorApplication.update+=CatchDodge;
                    delay=1;
                    break;
                case 9:
                    Check((p.transform.position.x-dodgeX)*race.DodgeDirection>1,"side step");
                    p.Slow(10);
                    break;
                case 10:
                    if(!race.Dodging)return;
                    Check(race.Hook,"hook");
                    delay=.17f;
                    break;
                case 11:
                    Shot("Hook");
                    delay=.26f;
                    break;
                case 12:
                    if(race.Dodging)return;
                    Check(p.forwardSpeed<p.baseSpeed && Time.timeScale==1 && Mathf.Approximately(Time.fixedDeltaTime,normalStep),"miss");
                    Shot("Hit");
                    break;
                case 13:
                    if(!race.Dodging)return;
                    race.GameOver("TEST");
                    Check(!race.Dodging && Mathf.Approximately(Time.fixedDeltaTime,normalStep),"restore step");
                    break;
                case 14:
                    if(!race.gameOverPanel.activeSelf)return;
                    Shot("Retry");
                    race.RetryGame();
                    next=0;
                    break;
                case 15:
                    if((race.Finished && !race.Coasting) || Time.timeSinceLevelLoad<.36f)return;
                    spawner.gateInterval=500;
                    spawner.leftSpawnChance=spawner.rightSpawnChance=0;
                    if(!race.Boss && race.Total==race.enemiesRemaining)Check(Time.timeScale==1,"retry");
                    Check(GameManager.instance,"manager");
                    GameManager.instance.currentEnding=EndingType.TrueEscape;
                    if(!race.Finished && !race.Boss){race.UseItemImmediately();return;}
                    if(race.Dodging)race.Respond(race.DodgeDirection);
                    if(!race.Finished)return;
                    Check(race.Finished && race.Coasting && race.enemiesRemaining==0,"win");
                    break;
                case 16:
                    if(Time.timeSinceLevelLoad<1.07f)return;
                    Shot("Win");
                    break;
            }
            Debug.Log($"[Ride] step {step} t={Time.timeSinceLevelLoad:F1} speed={p.forwardSpeed:F1} gap={race.Gap:F1} position={p.transform.position} scale={Time.timeScale:F2}");
            next=step>=13?0:Time.timeSinceLevelLoad+delay;
            step++;
        }
        catch(Exception ex){Debug.LogError("[Ride] FAIL "+step+" "+ex.Message);Stop();}
    }
}
