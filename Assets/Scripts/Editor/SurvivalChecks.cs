using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class SurvivalChecks
{
    const string Running = "TGV.SurvivalChecks";
    static int stage;
    static double after;
    static double timeout;

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[TGV] " + message);
    }

    [MenuItem("Tools/Tam Giác Vàng/Kiểm tra tiến trình")]
    public static void Verify()
    {
        foreach(bool saved in new[]{false,true})
        foreach(bool talk in new[]{false,true})
        {
            var case07=new SurvivalState();
            Require(!case07.TakeCall(talk),"early call");
            case07.Decide(3,saved);
            int previous=case07.suspicion;
            Require(case07.TakeCall(talk) && !case07.TakeCall(!talk),"extension must trigger once");
            var copy=JsonUtility.FromJson<SurvivalState>(JsonUtility.ToJson(case07));
            Require(copy.suspicion==previous+(talk?5:0) && copy.HasPartner==(saved && talk) &&
                copy.StoreWindow==(saved && talk?3f:1.3f),"store timing after load");
        }
        var state = new SurvivalState();
        Require(state.Decide(1, true) && state.CanSignal(1), "Nam không thể giúp sau khi chia cơm");
        Require(!state.Decide(1, false) && state.trust == 1, "Quyết định bị tính hai lần");
        state.lastSignalDay = 1;
        Require(!state.CanSignal(1) && state.CanSignal(2), "Giới hạn tín hiệu");
        state.Decide(2, true);
        state.Decide(3, true);
        state.Decide(4, true);
        state.Decide(5, false);
        state.phone = true;
        Require(state.Evidence == 3 && state.trust == 2, "Thiếu bằng chứng hoặc lòng tin");

        state.TakeCall(true);state.westNotes=5;state.crossedStore=true;state.bestStreak=31;
        var go = new GameObject("TGV test");
        go.SetActive(false);
        try
        {
            var gm = go.AddComponent<GameManager>();
            gm.currentDay = 4;
            gm.currentPhase = GamePhase.Afternoon;
            gm.attemptedScamsToday = 4;
            gm.successfulScamsToday = 3;
            gm.targetKPI = 4;
            gm.currentCommissionRate = .25f;
            gm.typingDifficultyMultiplier = .8f;
            gm.pendingMoneyToday = 46000f;
            gm.caughtCountThisNight = 1;
            gm.hasNippers = true;
            gm.survival = state;
            var json = JsonUtility.ToJson(SaveManager.Progress.Capture(gm));
            gm.survival = new SurvivalState();
            gm.attemptedScamsToday = gm.successfulScamsToday = gm.targetKPI = 0;
            gm.currentCommissionRate = gm.pendingMoneyToday = 0;
            gm.currentDay = 1;
            JsonUtility.FromJson<SaveManager.Progress>(json).Apply(gm);
            Require(gm.currentDay == 4 && gm.currentPhase == GamePhase.Afternoon &&
                gm.attemptedScamsToday == 4 && gm.successfulScamsToday == 3 &&
                gm.targetKPI == 4 && gm.currentCommissionRate == .25f &&
                gm.typingDifficultyMultiplier == .8f && gm.pendingMoneyToday == 46000f &&
                gm.caughtCountThisNight == 1 && gm.hasNippers && gm.survival.Evidence == 3 &&
                gm.survival.stress == state.stress && gm.survival.suspicion == state.suspicion &&
                gm.survival.HasPartner && gm.survival.westNotes==5 && gm.survival.crossedStore && gm.survival.bestStreak==31 && gm.survival.Decided(3) && gm.survival.trust == 2, "Sai dữ liệu sau khi khôi phục");
        }
        finally { Object.DestroyImmediate(go); }

        Require(state.ResolveEnding(20, false, 4, false, false) == EndingType.Truth, "Sự thật");
        state.rescueGroup = true;
        Require(state.ResolveEnding(20, false, 4, false, false) == EndingType.Savior, "Người cứu rỗi");
        Require(state.ResolveEnding(20, false, 4, true, false) == EndingType.LastPromise, "Lời hứa cuối");
        Require(state.ResolveEnding(19, false, 4, false, false) == EndingType.Death, "Giới hạn HP");
        Require(state.ResolveEnding(90, true, 4, false, false) == EndingType.BadCredit, "Tín dụng đen");
        var alone = new SurvivalState();
        Require(alone.ResolveEnding(70, false, 4, false, false) == EndingType.TrueEscape, "Đào thoát");
        Require(alone.ResolveEnding(70, false, 3, false, false) == EndingType.RiotSurvivor, "Bạo loạn");
        Require(alone.ResolveEnding(70, false, 0, false, true) == EndingType.Arrested, "Bị bắt");
        Require(alone.ResolveEnding(70, false, 1, false, false) == EndingType.Trapped, "Mắc kẹt");
        alone.Decide(3, false);
        Require(!alone.CanSignal(4) && alone.ResolveEnding(80, false, 4, false, false) == EndingType.Traitor, "Phản bội");
        Require(EnemyPatrol.HearingRadius(true, false, 1) < EnemyPatrol.HearingRadius(false, false, 0)
            && EnemyPatrol.HearingRadius(false, false, 1) < EnemyPatrol.HearingRadius(false, true, 0), "Tiếng bước chân");
        state.Adjust(-500, 500);
        Require(state.stress == 0 && state.suspicion == 100, "Giới hạn chỉ số");
        Debug.Log("[TGV] PASS: 10 endings, choices, save round trip, hearing, limits");
    }

    // Chạy bằng Unity -batchmode -executeMethod SurvivalChecks.Play (không thêm -quit).
    // Bắt đầu ở cảnh đêm để không khởi tạo SaveManager hoặc ghi đè bản lưu của người chơi.
    public static void Play()
    {
        Require(Application.isBatchMode, "Chỉ dùng trong batch mode");
        Verify();
        EditorSceneManager.OpenScene("Assets/Scenes/NightStealthScene.unity");
        var gm = Object.FindFirstObjectByType<GameManager>();
        Require(gm != null && gm.maxDays == 5, "Cấu hình 5 đêm");
        SessionState.SetBool(Running, true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void PrepareNight()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Running, false)) return;
        var gm = GameManager.instance;
        gm.currentDay = 5;
        gm.currentPhase = GamePhase.Night;
        gm.hasNotebook = gm.hasKey = gm.hasNippers = true;
        gm.hasRope = false;
        Debug.Log("[TGV] Test data ready");
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Running, false)) return;
        timeout = EditorApplication.timeSinceStartup + 120;
        EditorApplication.update += Tick;
    }

    static void Finish(int result)
    {
        SessionState.EraseBool(Running);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(result);
    }

    static void VerifyCover(LayerMask mask)
    {
        var observer = new GameObject("TGV visibility test");
        var blocker = new GameObject("TGV cover");
        try
        {
            observer.transform.position = Vector3.up * 1000;
            var guard = observer.AddComponent<EnemyPatrol>();
            guard.obstacleMask = mask;
            Vector3 eye = observer.transform.position + Vector3.up * guard.headHeightOffset;
            Vector3 point = eye + Vector3.forward * 4f;
            Require(guard.HasLineOfSight(point), "Mất dấu khi hành lang trống");
            blocker.transform.position = eye + Vector3.forward * 2f;
            blocker.AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            Require(!guard.HasLineOfSight(point), "Nhìn xuyên tường ở lớp Default");
            blocker.layer = LayerMask.NameToLayer("Interactable");
            Physics.SyncTransforms();
            Require(!guard.HasLineOfSight(point), "Nhìn xuyên cửa");
            Require(!guard.HasLineOfSight(eye - Vector3.forward * 2f), "Nhìn ra sau lưng");
        }
        finally { Object.DestroyImmediate(observer); Object.DestroyImmediate(blocker); }
    }

    static void Tick()
    {
        try
        {
            double now = EditorApplication.timeSinceStartup;
            Require(now < timeout, $"Hết thời gian ở bước {stage}");
            if (!EditorApplication.isPlaying || Time.frameCount < 5 || now < after) return;
            var gm = GameManager.instance;
            Require(gm != null && SaveManager.instance == null, "Cần chạy riêng với bản lưu tách biệt");
            string scene = SceneManager.GetActiveScene().name;
            switch (stage)
            {
                case 0:
                    Require(gm.currentDay == 5 && gm.ToolCount == 3, $"Dữ liệu thử đêm 5 ({gm.currentDay}, {gm.ToolCount})");
                    var player = Object.FindFirstObjectByType<NightSurvival>();
                    var patrols = Object.FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None)
                        .Where(g => g.playerTarget != null && g.GetComponent<NavMeshAgent>().isOnNavMesh).ToArray();
                    Debug.Log($"[TGV] {patrols.Length} active patrols on NavMesh");
                    Require(patrols.Length > 0 && player != null, "Lính canh hoặc HUD chưa khởi tạo");
                    Require(Object.FindFirstObjectByType<RooftopCinematicManager>() != null, "Thiếu kịch bản sân thượng");
                    VerifyCover(patrols[0].obstacleMask);
                    var rope = Object.FindFirstObjectByType<RopeCoil>();
                    Require(rope != null && rope.GetComponent<Collider>() != null &&
                        rope.GetComponent<MeshFilter>().sharedMesh.vertexCount > 100 &&
                        rope.GetComponent<InteractableItem>().data.itemID == "rope", "Cuộn dây không thể nhặt");
                    Require(Object.FindFirstObjectByType<DoorController>() != null, "Thiếu liên kết cửa");
                    var phone = Object.FindObjectsByType<InteractableItem>(FindObjectsSortMode.None)
                        .FirstOrDefault(i => i.data != null && i.data.itemID == "phone");
                    Require(phone != null, "Thiếu điện thoại");
                    gm.survival.Decide(1, true);
                    Require(EnemyPatrol.SignalNam(patrols[0].transform.position, gm.survival.trust), "Nam chưa thể đánh lạc hướng");
                    gm.survival.stress = 80;
                    phone.Interact();
                    Require(gm.survival.phone && gm.survival.stress == 55 && Time.timeScale == 0, "Đọc điện thoại");
                    break;
                case 1:
                    var page = GameObject.Find("Survival dialogue");
                    Require(page != null, "Thiếu trang tin nhắn");
                    page.GetComponentsInChildren<Button>()[1].onClick.Invoke();
                    break;
                case 2:
                    GameObject.Find("Survival dialogue").GetComponentsInChildren<Button>()[0].onClick.Invoke();
                    Require(Time.timeScale == 1, "Đóng nhật ký");
                    gm.currentDay = 3;
                    gm.currentPhase = GamePhase.Noon;
                    SceneManager.LoadScene("NoonCanteenScene");
                    break;
                case 3:
                    if (scene != "NoonCanteenScene") return;
                    Object.FindFirstObjectByType<CanteenManager>().FinishLunchAndGoToWork();
                    GameObject.Find("Survival dialogue").GetComponentsInChildren<Button>()[0].onClick.Invoke();
                    Require(gm.survival.savedNam && gm.currentPhase == GamePhase.Afternoon, "Cứu Nam");
                    break;
                case 4:
                    if (scene != "ScamScreen") return;
                    gm.currentDay = 1;
                    gm.currentPhase = GamePhase.Night;
                    SceneManager.LoadScene("NightScreen");
                    break;
                case 5:
                    if (scene != "NightScreen") return;
                    var menu = Object.FindFirstObjectByType<NightMenuManager>();
                    menu.btnDanhBac.onClick.Invoke();
                    var offer = Object.FindFirstObjectByType<RoommateCasinoEvent>();
                    Require(offer != null && offer.dialoguePanel.activeInHierarchy, "Lời mời");
                    Time.timeScale = 30;
                    break;
                case 6:
                    var roommate = Object.FindFirstObjectByType<RoommateCasinoEvent>();
                    if (!roommate.btnRefuse.gameObject.activeInHierarchy) return;
                    Time.timeScale = 1;
                    roommate.btnRefuse.onClick.Invoke();
                    Require(!roommate.dialoguePanel.activeSelf && roommate.btnNgu.gameObject.activeInHierarchy &&
                        roommate.btnThamThinh.gameObject.activeInHierarchy, "Từ chối sòng bạc");
                    gm.currentDay = 4;
                    gm.AdvanceToNextDay();
                    Require(gm.currentDay == 5 && gm.currentEnding == EndingType.None, "Không được kết thúc sau đêm 4");
                    Debug.Log("[TGV] PASS: Play Mode, cover, patrols, Nam signal, rope, doors, phone, journal, canteen, casino refusal, night 4 to day 5");
                    Finish(0);
                    return;
            }
            Debug.Log($"[TGV] Step {stage} passed in {scene}");
            stage++;
            after = now + .45;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish(1);
        }
    }
}
