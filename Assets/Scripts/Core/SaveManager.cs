using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager instance;

    void Awake()
    {
        if (instance == null) { instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); }
    }

    private const string SaveKey = "Saved_Run_v2";
    private const string MorningKey = "Saved_Morning_v2";

    [System.Serializable]
    public class Progress
    {
        public int day, hp, attempts, successes, total, target, limit, fails, caught;
        public float cash, pending, commission, difficulty;
        public GamePhase phase;
        public bool notebook, nippers, rope, key, talked, locked, debt;
        public int gambles;
        public SurvivalState survival;

        public static Progress Capture(GameManager gm)
        {
            return new Progress {
                day = gm.currentDay, phase = gm.currentPhase, hp = gm.hp, cash = gm.money,
                attempts = gm.attemptedScamsToday, successes = gm.successfulScamsToday,
                pending = gm.pendingMoneyToday, total = gm.totalSuccessfulScamsAllDays,
                target = gm.targetKPI, limit = gm.maxAttemptsPerDay, fails = gm.consecutiveScamFails,
                commission = gm.currentCommissionRate, difficulty = gm.typingDifficultyMultiplier,
                caught = gm.caughtCountThisNight, talked = gm.hasTalkedToNPC,
                notebook = gm.hasNotebook, nippers = gm.hasNippers, rope = gm.hasRope, key = gm.hasKey,
                locked = gm.isCasinoLocked, debt = gm.isBlackCreditActive,
                gambles = PlayerPrefs.GetInt("Casino_GambleCount", 0), survival = gm.survival
            };
        }

        public void Apply(GameManager gm)
        {
            gm.currentDay = day;
            gm.currentPhase = phase;
            gm.hp = hp;
            gm.money = cash;
            gm.attemptedScamsToday = attempts;
            gm.successfulScamsToday = successes;
            gm.pendingMoneyToday = pending;
            gm.totalSuccessfulScamsAllDays = total;
            gm.targetKPI = target;
            gm.maxAttemptsPerDay = limit;
            gm.consecutiveScamFails = fails;
            gm.currentCommissionRate = commission;
            gm.typingDifficultyMultiplier = difficulty;
            gm.catchCount = gm.caughtCountThisNight = caught;
            gm.hasTalkedToNPC = talked;
            gm.hasNotebook = notebook;
            gm.hasNippers = nippers;
            gm.hasRope = rope;
            gm.hasKey = key;
            gm.isCasinoLocked = locked;
            gm.isBlackCreditActive = debt;
            gm.survival = survival ?? new SurvivalState();
            gm.currentEnding = EndingType.None;
            gm.isRedAlert = gm.isEscapeStart = false;
            gm.escapeProgress = 0;
        }

        public void SyncPrefs()
        {
            PlayerPrefs.SetInt("HasNotebook", notebook ? 1 : 0);
            PlayerPrefs.SetInt("HasNippers", nippers ? 1 : 0);
            PlayerPrefs.SetInt("HasRope", rope ? 1 : 0);
            PlayerPrefs.SetInt("HasKey", key ? 1 : 0);
            PlayerPrefs.SetInt("Casino_Locked", locked ? 1 : 0);
            PlayerPrefs.SetInt("Casino_IsIndebted", debt ? 1 : 0);
            PlayerPrefs.SetInt("Casino_BlackCredit", debt ? 1 : 0);
            PlayerPrefs.SetInt("Casino_GambleCount", gambles);
        }
    }

    public static void NewGame(GameManager gm)
    {
        PlayerPrefs.DeleteKey("Saved_HasData");
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.DeleteKey(MorningKey);
        var fresh = new Progress {
            day = 1, phase = GamePhase.Morning, hp = gm.maxHp, target = 2, limit = 5,
            commission = 0.1f, difficulty = 1f, survival = new SurvivalState()
        };
        fresh.Apply(gm);
        fresh.SyncPrefs();
        PlayerPrefs.Save();
        Time.timeScale = 1;
    }

    public void AutoSaveGameData()
    {
        if(CityTour.Active)return;
        var gm = GameManager.instance;
        if (gm == null || gm.hp <= 0 || gm.currentDay > gm.maxDays || gm.currentEnding != EndingType.None) return;
        string data = JsonUtility.ToJson(Progress.Capture(gm));
        PlayerPrefs.SetString(SaveKey, data);
        if (gm.currentPhase == GamePhase.Morning && gm.attemptedScamsToday == 0)
            PlayerPrefs.SetString(MorningKey, data);
        PlayerPrefs.SetInt("Saved_HasData", 1);
        PlayerPrefs.Save();
    }

    private Progress LegacyProgress()
    {
        var phase = (GamePhase)PlayerPrefs.GetInt("Saved_CurrentPhase");
        return new Progress {
            day = PlayerPrefs.GetInt("Saved_CurrentDay", 1), phase = phase,
            hp = PlayerPrefs.GetInt("Saved_HP", 100), cash = PlayerPrefs.GetFloat("Saved_Money"),
            notebook = PlayerPrefs.GetInt("Saved_HasNotebook") == 1,
            nippers = PlayerPrefs.GetInt("Saved_HasNippers") == 1,
            rope = PlayerPrefs.GetInt("Saved_HasRope") == 1, key = PlayerPrefs.GetInt("Saved_HasKey") == 1,
            total = PlayerPrefs.GetInt("Saved_TotalScams"), target = 2, limit = 5,
            attempts = phase == GamePhase.Morning ? 0 : phase == GamePhase.Night ? 5 : 3,
            commission = 0.1f, difficulty = 1f, gambles = PlayerPrefs.GetInt("Casino_GambleCount"),
            locked = PlayerPrefs.GetInt("Casino_Locked") == 1, debt = PlayerPrefs.GetInt("Casino_IsIndebted") == 1
        };
    }

    public bool LoadGameData(bool restartDay = false)
    {
        var gm = GameManager.instance;
        if (PlayerPrefs.GetInt("Saved_HasData") != 1 || gm == null) return false;
        string key = restartDay ? MorningKey : SaveKey;
        if (restartDay && !PlayerPrefs.HasKey(key)) return false;
        Progress saved;
        try
        {
            saved = PlayerPrefs.HasKey(key) ? JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(key)) : LegacyProgress();
        }
        catch (System.ArgumentException) { return false; }
        if (saved == null || saved.hp <= 0 || saved.day < 1 || saved.day > gm.maxDays ||
            !System.Enum.IsDefined(typeof(GamePhase), saved.phase) || saved.limit < 1 ||
            (restartDay && saved.day != gm.currentDay)) return false;
        saved.Apply(gm);
        saved.SyncPrefs();
        Time.timeScale = 1;
        gm.TransitionToPhase(gm.currentPhase);
        return true;
    }

    void Update()
    {
        if (GameManager.instance == null || !GameManager.instance.enableDevMode) return;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.LeftControl))
        {
            if (Input.GetKeyDown(KeyCode.F1)) WarpToEscapeBike();
            if (Input.GetKeyDown(KeyCode.F2)) WarpToStealthNight(3);
            if (Input.GetKeyDown(KeyCode.F3)) WarpToScamScreen(1);
            if (Input.GetKeyDown(KeyCode.F4)) WarpToTaiXiu();
        }
    }

    public void WarpToEscapeBike()
    {
        Debug.Log("<color=orange><b>[WARP]</b> Đang nạp dữ liệu khẩn cấp để vào màn Đua xe máy...</color>");

        // ĐÃ FIX: Chỉ bơm đồ nếu GameManager thực sự tồn tại
        if (GameManager.instance != null)
        {
            SetupDebugGameManager(6, GamePhase.Night, 100, 500000);
            GameManager.instance.hasNotebook = true;
            GameManager.instance.hasNippers = true;
            GameManager.instance.hasRope = true;
            GameManager.instance.hasKey = true;
        }
        else
        {
            Debug.LogWarning("Warp không có GameManager! Bạn sẽ chuyển cảnh chay mà không có tiền/đồ.");
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene("EscapeBikeScene"); // Dùng đúng tên màn đua xe
    }

    public void WarpToStealthNight(int dayNumber)
    {
        Debug.Log($"<color=orange><b>[WARP]</b> Đang tua tới Đêm stealth lén lút Ngày {dayNumber}...</color>");
        if (GameManager.instance != null) SetupDebugGameManager(dayNumber, GamePhase.Night, 100, 150000);

        Time.timeScale = 1f;
        SceneManager.LoadScene("NightStealthScene");
    }

    public void WarpToScamScreen(int dayNumber)
    {
        Debug.Log($"<color=orange><b>[WARP]</b> Đang tua tới Ca làm việc Ngày {dayNumber}...</color>");
        if (GameManager.instance != null) SetupDebugGameManager(dayNumber, GamePhase.Morning, 100, 0);

        Time.timeScale = 1f;
        SceneManager.LoadScene("ScamScreen");
    }

    // MỚI: TUA NHANH VÀO SÒNG BẠC TÀI XỈU
    public void WarpToTaiXiu()
    {
        Debug.Log("<color=orange><b>[WARP]</b> Đang tua tới Mini-game Tài Xỉu...</color>");

        // Bơm sẵn 5 triệu VNĐ cho bạn đánh bạc thả ga
        if (GameManager.instance != null) SetupDebugGameManager(2, GamePhase.Night, 100, 5000000);

        Time.timeScale = 1f;
        SceneManager.LoadScene("NightGameScreen");
    }

    private void SetupDebugGameManager(int day, GamePhase phase, int hp, float money)
    {
        if (GameManager.instance == null) return;
        GameManager.instance.currentEnding = EndingType.None;
        GameManager.instance.currentDay = day;
        GameManager.instance.currentPhase = phase;
        GameManager.instance.hp = hp;
        GameManager.instance.money = money;
        GameManager.instance.caughtCountThisNight = 0;
        GameManager.instance.attemptedScamsToday = 0;
        GameManager.instance.successfulScamsToday = 0;
    }
}