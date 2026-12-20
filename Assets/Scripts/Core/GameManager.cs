using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public enum GamePhase { Morning, Noon, Afternoon, Night }
public enum EndingType { None, TrueEscape, BadCredit, Arrested, RiotSurvivor, Death, Trapped, Savior, Traitor, Truth, LastPromise }

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("UI Ban Đêm")]
    public GameObject caughtPanelUI;

    [Header("Chế độ Dev (Dành cho Test Đêm 5)")]
    public bool enableDevMode = false;
    [Range(1, 6)] public int testStartDay = 5;
    public GamePhase testStartPhase = GamePhase.Night;

    [Header("Hack Vật Phẩm (Tích vào để test nhanh)")]
    public bool testHasNotebook = true;
    public bool testHasRope = true;
    public bool testHasNippers = true;
    public bool testHasKey = true;

    [Header("Thông định Nhân vật")]
    public string playerName = "Người chơi";

    [Header("Chỉ số Sinh tồn")]
    public int hp = 100;
    public int maxHp = 100;
    public bool hasAskedToContinue = false;

    [Header("Chỉ số Tiến trình & Tiền Bạc")]
    public float money = 0f;
    public float pendingMoneyToday = 0f; // Tiền nộp cho tổ chức (Sau khi đã rút hoa hồng)

    [Header("Hệ thống Lương & KPI")]
    public int currentDay = 1;
    public int maxDays = 5;
    public SurvivalState survival = new SurvivalState();
    public int ToolCount => (hasNotebook ? 1 : 0) + (hasNippers ? 1 : 0) + (hasRope ? 1 : 0) + (hasKey ? 1 : 0);
    public bool NightOver => caughtCountThisNight >= maxCaughtBeforeReset;
    public EndingType PlannedEnding => survival.ResolveEnding(hp, isBlackCreditActive, ToolCount,
        NightOver, totalSuccessfulScamsAllDays >= policeArrestThreshold);
    public int attemptedScamsToday = 0;
    public int successfulScamsToday = 0;

    public int totalSuccessfulScamsAllDays = 0;
    public int policeArrestThreshold = 15;

    public int targetKPI = 2;
    public int maxAttemptsPerDay = 5;
    public float currentCommissionRate = 0.1f;
    public float typingDifficultyMultiplier = 1.0f;
    public int exchangeRateVND = 25000;
    public int consecutiveScamFails = 0;

    [Header("Vật phẩm Vượt ngục")]
    public bool hasNotebook = false;
    public bool hasNippers = false;
    public bool hasRope = false;
    public bool hasKey = false;

    [Header("Hệ thống Mạng (Đêm thám thính)")]
    public int caughtCountThisNight = 0;
    public int maxCaughtBeforeReset = 3;

    [Header("--- KẾT NỐI CAMERA & ÂM THANH ---")]
    public Transform playerCamera;
    public AudioSource sfxSource;
    public AudioClip shockSound;

    [Header("--- HỆ THỐNG VÒNG LẶP ---")]
    public GamePhase currentPhase = GamePhase.Morning;
    public bool hasTalkedToNPC = false;
    public bool unlockedScouting = false;

    [Header("--- HỆ THỐNG SÒNG BẠC & TÍN DỤNG ĐEN ---")]
    public bool isCasinoLocked = false;
    public bool isBlackCreditActive = false;

    [Header("Sự kiện Đêm 5/6")]
    public bool isEscapeStart = false;
    public int escapeProgress = 0;
    public bool isRedAlert = false;

    public EndingType currentEnding = EndingType.None;
    public int catchCount = 0;

    void Awake()
    {
        if (instance == null) { instance = this; DontDestroyOnLoad(gameObject); }
        else
        {
            // Chuyển UI cảnh đêm sang GameManager đang tồn tại trước khi hủy bản sao.
            if (caughtPanelUI != null)
            {
                instance.caughtPanelUI = caughtPanelUI;
                instance.playerCamera = playerCamera;
                if (sfxSource != null && sfxSource.gameObject == gameObject)
                {
                    if (instance.sfxSource == null) instance.sfxSource = instance.gameObject.AddComponent<AudioSource>();
                    instance.sfxSource.playOnAwake = false;
                }
                else instance.sfxSource = sfxSource;
                instance.shockSound = shockSound;
                var next = caughtPanelUI.GetComponentInChildren<UnityEngine.UI.Button>(true);
                if (next != null) next.onClick.AddListener(instance.ClickSangNgayHomSau);
            }
            Destroy(gameObject);
            return;
        }

        if (enableDevMode)
        {
            Debug.Log("<color=magenta>--- DEV MODE KÍCH HOẠT: BƠM FULL 4 MÓN ĐỒ VÀO TÚI ---</color>");
            currentDay = testStartDay;
            currentPhase = testStartPhase;
            hasNotebook = testHasNotebook;
            hasRope = testHasRope;
            hasNippers = testHasNippers;
            hasKey = testHasKey;
            if (SceneManager.GetActiveScene().name.Contains("Night")) currentPhase = GamePhase.Night;
        }
        else
        {
            hasNotebook = PlayerPrefs.GetInt("HasNotebook", 0) == 1;
            hasNippers = PlayerPrefs.GetInt("HasNippers", 0) == 1;
            hasRope = PlayerPrefs.GetInt("HasRope", 0) == 1;
            hasKey = PlayerPrefs.GetInt("HasKey", 0) == 1;
        }

        SyncCasinoData();
        this.playerName = PlayerPrefs.GetString("PlayerName", "Người chơi");
    }

    public void SyncCasinoData()
    {
        isBlackCreditActive = PlayerPrefs.GetInt("Casino_IsIndebted", PlayerPrefs.GetInt("Casino_BlackCredit", 0)) == 1;
        isCasinoLocked = PlayerPrefs.GetInt("Casino_Locked", 0) == 1;
    }

    public void StartEscape()
    {
        isEscapeStart = true;
        isRedAlert = true;
        RenderSettings.ambientLight = Color.red;
    }

    public bool StartScammingVictim(int dummyStaminaCost = 0)
    {
        if (hp <= 0 && currentDay < 6) { CheckDeath(); return false; }
        return true;
    }

    public void OnScamSuccess(float rawVNDEarned, int dummyKarmaLost = 0)
    {
        if (hp <= 0 && currentDay < 6) return;

        attemptedScamsToday++;
        successfulScamsToday++;
        totalSuccessfulScamsAllDays++;
        survival.Adjust(3, -2);
        consecutiveScamFails = 0;

        // ==========================================
        // ĐÃ FIX: CHIA HOA HỒNG VÀ BỎ TÚI NGAY LẬP TỨC
        // ==========================================
        float tienCuaMinh = rawVNDEarned * currentCommissionRate;
        money += tienCuaMinh; // Tiền của mình bay thẳng vào ví
        pendingMoneyToday += (rawVNDEarned - tienCuaMinh); // Tiền nộp cho Boss

        CheckShiftProgress();
    }

    public void OnScamFail()
    {
        attemptedScamsToday++;
        consecutiveScamFails++;
        survival.Adjust(6, 5);

        TakeShockDamage(5); // Phạt cảnh cáo

        if (hp > 0 || currentDay >= 6) CheckShiftProgress();
    }

    private void CheckShiftProgress()
    {
        if (hp <= 0 && currentDay < 6) return;

        if (currentPhase == GamePhase.Morning && attemptedScamsToday >= 3)
            TransitionToPhase(GamePhase.Noon);
        else if (currentPhase == GamePhase.Afternoon && attemptedScamsToday >= maxAttemptsPerDay)
        {
            ShiftSummaryUI summaryUI = FindFirstObjectByType<ShiftSummaryUI>(FindObjectsInactive.Include);

            if (summaryUI != null) summaryUI.ShowForceEndShift();
            else
            {
                EndDaySummary();
                if (hp > 0 || currentDay >= 6) TransitionToPhase(GamePhase.Night);
            }
        }
        else
        {
            if (SaveManager.instance != null) SaveManager.instance.AutoSaveGameData();
            VictimSelectionManager vsm = FindFirstObjectByType<VictimSelectionManager>(FindObjectsInactive.Include);
            if (vsm != null) vsm.ShowSelectionUI(currentDay);
        }
    }

    public void EndDaySummary()
    {
        int baseKPI = 2;

        if (successfulScamsToday >= baseKPI)
        {
            if (successfulScamsToday >= targetKPI && successfulScamsToday > baseKPI)
            {
                targetKPI = successfulScamsToday + 1;
                if (targetKPI > 5) targetKPI = 5;

                currentCommissionRate += 0.05f;
                typingDifficultyMultiplier = Mathf.Max(0.5f, typingDifficultyMultiplier - 0.1f);
            }
            else if (successfulScamsToday < targetKPI)
            {
                targetKPI = 2;
                currentCommissionRate = 0.1f;
                typingDifficultyMultiplier = 1.0f;
            }
        }
        else
        {
            int shockDamage = (baseKPI - successfulScamsToday) * 30;
            TakeShockDamage(shockDamage);

            targetKPI = 2;
            currentCommissionRate = 0.1f;
            typingDifficultyMultiplier = 1.0f;
        }
    }

    // ==========================================
    // ĐÃ FIX: DỌN RÁC SẠCH SẼ KHI CHƠI LẠI NGÀY
    // ==========================================
    public void ResetDayForRetry()
    {
        currentPhase = GamePhase.Morning;
        hp = maxHp;
        currentEnding = EndingType.None;
        attemptedScamsToday = 0;
        successfulScamsToday = 0;
        consecutiveScamFails = 0;
        caughtCountThisNight = 0; // Xóa án tích đêm nay
        catchCount = 0;           // Xóa tổng án tích
        pendingMoneyToday = 0f;   // Trả lại tiền cho chủ
        isRedAlert = false;
        isEscapeStart = false;
        Time.timeScale = 1f;      // Đảm bảo thời gian chạy lại bình thường
    }

    public bool CanCollectItems() { return !(currentDay >= 2 && !hasNotebook); }

    public void TakeShockDamage(int damageAmount)
    {
        hp -= damageAmount;
        if (hp < 0) hp = 0;
        CheckDeath();
    }

    public bool OnPlayerCaught()
    {
        if (NightOver) return true;
        survival.Adjust(18, 12);
        catchCount++;
        caughtCountThisNight++;
        if (caughtCountThisNight >= maxCaughtBeforeReset)
        {
            CaughtByNightGuard();
            return true;
        }
        if (SaveManager.instance != null) SaveManager.instance.AutoSaveGameData();
        return false;
    }

    public void CaughtByNightGuard()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ConfiscateAllItems();
        StartCoroutine(ShockSequenceRoutine());
    }

    IEnumerator ShockSequenceRoutine()
    {
        if (sfxSource != null && shockSound != null) sfxSource.PlayOneShot(shockSound);

        if (playerCamera != null)
        {
            Vector3 originalPos = playerCamera.localPosition;
            Quaternion originalRot = playerCamera.localRotation;
            float elapsed = 0f;
            while (elapsed < 2f)
            {
                playerCamera.localPosition = new Vector3(originalPos.x + Random.Range(-0.2f, 0.2f), originalPos.y + Random.Range(-0.2f, 0.2f), originalPos.z);
                playerCamera.localRotation = originalRot * Quaternion.Euler(0, 0, Random.Range(-15f, 15f));
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            playerCamera.localPosition = originalPos;
            playerCamera.localRotation = originalRot;
        }
        else yield return new WaitForSeconds(2.0f);

        if (caughtPanelUI == null) { ClickSangNgayHomSau(); yield break; }
        Time.timeScale = 0f;
        caughtPanelUI.SetActive(true);
    }

    public void ClickSangNgayHomSau()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (currentDay < maxDays)
        {
            hp += 40;
            if (hp > maxHp) hp = maxHp;
        }

        AdvanceToNextDay();
    }

    public void FinishScoutingNight() { AdvanceToNextDay(); }

    public void SleepThroughNight()
    {
        survival.Adjust(-18, -6);
        if (currentDay < maxDays)
        {
            hp = Mathf.Min(maxHp, hp + 10);
        }
        AdvanceToNextDay();
    }

    public void AdvanceToNextDay()
    {
        if (currentDay > maxDays) return;
        SyncCasinoData();
        if (currentDay >= maxDays)
        {
            currentDay = maxDays + 1;
            EvaluateEndings();
            return;
        }

        currentDay++;
        pendingMoneyToday = 0f;
        catchCount = 0;
        isEscapeStart = isRedAlert = false;
        attemptedScamsToday = 0;
        successfulScamsToday = 0;
        consecutiveScamFails = 0;
        caughtCountThisNight = 0;
        hasTalkedToNPC = false;

        if (isBlackCreditActive)
        {
            currentPhase = GamePhase.Night;
            TransitionToPhase(GamePhase.Night, true);
        }
        else
        {
            currentPhase = GamePhase.Morning;
            TransitionToPhase(GamePhase.Morning, true);
        }
    }

    private void TriggerEndingTransition(EndingType ending)
    {
        currentEnding = ending;
        if (DayTransitionManager.instance != null)
        {
            DayTransitionManager.instance.StartTransition("EndingScene");
        }
        else
        {
            SceneManager.LoadScene("EndingScene");
        }
    }

    private void EvaluateEndings()
    {
        currentEnding = PlannedEnding;
        if(SurvivalState.NeedsBike(currentEnding))
        {
            currentDay=maxDays;
            if(RooftopCinematicManager.instance)RooftopCinematicManager.instance.Begin();
            else
            {
                RooftopCinematicManager.FromLastNight=true;
                SceneManager.LoadScene("NightStealthScene");
            }
        }
        else TriggerEndingTransition(currentEnding);
    }

    private void CheckDeath()
    {
        if (hp <= 0 && currentDay < 6)
        {
            hp = 0;
            currentEnding = EndingType.Death;
            SceneManager.LoadScene("EndingScene");
        }
    }

    public void TransitionToPhase(GamePhase newPhase, bool isNewDay = false)
    {
        if (hp <= 0 || currentEnding != EndingType.None) return;
        currentPhase = newPhase;
        string sceneName = "";

        switch (currentPhase)
        {
            case GamePhase.Morning: sceneName = "ScamScreen"; break;
            case GamePhase.Noon: sceneName = "NoonCanteenScene"; break;
            case GamePhase.Afternoon: sceneName = "ScamScreen"; break;
            case GamePhase.Night:
                if (isBlackCreditActive)
                    sceneName = "NightGameScreen";
                else
                    sceneName = "NightScreen";
                break;
        }

        if (isNewDay && DayTransitionManager.instance != null) DayTransitionManager.instance.StartTransition(sceneName);
        else SceneManager.LoadScene(sceneName);

        if (SaveManager.instance != null) SaveManager.instance.AutoSaveGameData();
    }

    public void ConfiscateAllItems()
    {
        if (currentDay >= 5) return;

        hasNotebook = false;
        hasNippers = false;
        hasRope = false;
        hasKey = false;

        PlayerPrefs.SetInt("HasNotebook", 0);
        PlayerPrefs.SetInt("HasNippers", 0);
        PlayerPrefs.SetInt("HasRope", 0);
        PlayerPrefs.SetInt("HasKey", 0);
        PlayerPrefs.Save();
    }
}