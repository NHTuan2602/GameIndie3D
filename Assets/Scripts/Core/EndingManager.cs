using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;
using System;

public class EndingManager : MonoBehaviour
{
    [Header("--- DEV TEST ---")]
    public bool enableTestMode = false;
    public EndingType testEndingToPlay;

    [Header("--- UI CHỮ ---")]
    public TextMeshProUGUI txtDayLabel;
    public TextMeshProUGUI txtDialogue;

    [Header("--- UI NÚT BẤM ---")]
    public Button btnReturnMenu;
    public Button btnRestartDay;

    [Header("--- TÊN SCENE CHƠI GAME CHÍNH ---")]
    public string mainGameplaySceneName = "ScamScreen";

    [Header("--- UI HÌNH ẢNH ENDING ---")]
    public Image imgEndingCard;
    public Sprite sprArrested;
    public Sprite sprRiotSurvivor;
    public Sprite sprDeath;
    public Sprite sprTrueEscape;

    [Header("--- NHẠC NỀN RIÊNG CHO TỪNG ENDING ---")]
    public AudioClip bgmArrested;
    public AudioClip bgmRiotSurvivor;
    public AudioClip bgmDeath;
    public AudioClip bgmTrueEscape;

    [Header("Cài đặt Âm thanh Hiệu ứng")]
    public AudioSource bgmAudioSource;
    public AudioSource sfxAudioSource;
    public AudioClip typingSound;
    public AudioClip riotSound;
    public AudioClip restartSound;

    static EndingType replay;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetReplay()=>replay=EndingType.None;

    public static void Replay(EndingType kind)
    {
        if(kind==EndingType.None || PlayerPrefs.GetInt("Ending_"+kind)!=1 || replay!=EndingType.None)return;
        replay=kind;
        SceneManager.LoadScene("EndingScene");
    }
    void Start()
    {
        // Rã đông thời gian
        Time.timeScale = 1f;

        // Hiện chuột
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (btnReturnMenu != null) btnReturnMenu.gameObject.SetActive(false);
        if (btnRestartDay != null) btnRestartDay.gameObject.SetActive(false);

        if (txtDayLabel != null) txtDayLabel.gameObject.SetActive(false);
        if (txtDialogue != null) txtDialogue.gameObject.SetActive(false);

        EndingType endingToPlay = GameManager.instance != null ? GameManager.instance.currentEnding : EndingType.None;

        if (enableTestMode && Application.isEditor)
        {
            endingToPlay = testEndingToPlay;
        }

        bool gallery=replay!=EndingType.None;
        if(gallery)
        {
            endingToPlay=replay;
            replay=EndingType.None;
        }
        if (!gallery && !CityTour.Active && !enableTestMode && endingToPlay != EndingType.None)
        {
            PlayerPrefs.SetInt("Ending_" + endingToPlay, 1);
            PlayerPrefs.Save();
        }
        var gm=GameManager.instance;
        var clip=Film.Outcome(endingToPlay,gallery?4:gm!=null ? gm.ToolCount:0);
        AudioClip score=clip switch
        {
            FilmId.Arrested => bgmArrested,
            FilmId.RiotSurvivor or FilmId.RiotLoss => bgmRiotSurvivor,
            FilmId.Savior or FilmId.TrueEscape or FilmId.Truth => bgmTrueEscape,
            _ => bgmDeath
        };
        if(bgmAudioSource && score)
        {
            bgmAudioSource.clip=score;
            bgmAudioSource.Play();
        }
        if((clip==FilmId.RiotSurvivor || clip==FilmId.RiotLoss) && sfxAudioSource && riotSound)
            sfxAudioSource.PlayOneShot(riotSound,.55f);
        bool retry=!gallery && endingToPlay==EndingType.Death && (!gm || gm.currentDay<6);
        StartCoroutine(FilmPlayer.Play(clip,txtDialogue ? txtDialogue.font : null,ReturnToMainMenu,
            retry ? (Action)RestartCurrentDay : null));
    }

    void RestartCurrentDay()
    {
        StartCoroutine(PlaySoundAndRestartRoutine());
    }

    IEnumerator PlaySoundAndRestartRoutine()
    {
        if (btnRestartDay != null) btnRestartDay.interactable = false;
        if (btnReturnMenu != null) btnReturnMenu.interactable = false;

        if (sfxAudioSource != null && restartSound != null)
        {
            sfxAudioSource.PlayOneShot(restartSound, 1f);
            yield return new WaitForSeconds(1.5f);
        }

        if (GameManager.instance != null)
        {
            if (SaveManager.instance != null && SaveManager.instance.LoadGameData(true)) yield break;
            GameManager.instance.ResetDayForRetry();
        }

        try
        {
            SceneManager.LoadScene(mainGameplaySceneName);
        }
        catch (Exception e)
        {
            Debug.LogError($"[LỖI CHƯA ADD SCENE]: Bạn chưa kéo file Scene '{mainGameplaySceneName}' vào File -> Build Settings! Lỗi gốc: {e.Message}");
        }
    }

    void ReturnToMainMenu()
    {
        Debug.Log("---> Đã bấm nút! Đang tải Scene: MainMenu");
        try
        {
            SceneManager.LoadScene("MainMenu");
        }
        catch (Exception e)
        {
            Debug.LogError($"[LỖI CHƯA ADD SCENE]: Bạn chưa kéo file Scene 'MainMenu' vào File -> Build Settings! Hãy ấn Ctrl + Shift + B để kéo vào. Lỗi gốc: {e.Message}");
        }
    }
}