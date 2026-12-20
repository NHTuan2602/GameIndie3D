using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

[DefaultExecutionOrder(-15)]
public class BossIntroManager : MonoBehaviour
{
    [Header("--- UI QUẢN LÝ DẰN MẶT ---")]
    public GameObject introPanel; // Tấm nền đen che toàn màn hình
    public TextMeshProUGUI txtDialogue;
    public Button btnStartWork; // Nút: "Rõ, thưa sếp!"

    [Header("--- ÂM THANH ---")]
    public AudioSource audioSource;
    public AudioClip slamDeskSound; // Tiếng đập bàn hoặc roi điện nẹt tạch tạch
    public AudioClip typingSound;

    void Start()
    {
        // 1. CHỈ KÍCH HOẠT VÀO SÁNG NGÀY 1
        if (GameManager.instance != null && GameManager.instance.currentDay == 1 && GameManager.instance.currentPhase == GamePhase.Morning && GameManager.instance.attemptedScamsToday == 0)
        {
            introPanel.SetActive(true);
            btnStartWork.gameObject.SetActive(false);
            StartCoroutine(PlayIntroRoutine());
        }
        else
        {
            introPanel.SetActive(false);
        }

    }

    IEnumerator PlayIntroRoutine()
    {
        if(txtDialogue)txtDialogue.text="";
        if(audioSource && slamDeskSound)audioSource.PlayOneShot(slamDeskSound);
        yield return FilmPlayer.Play(FilmId.Boss,txtDialogue.font);
        CloseIntro();
    }

    void CloseIntro()
    {
        introPanel.SetActive(false);

        // Khi đóng bảng thoại, trả lại quyền ẩn chuột cho game chơi bình thường
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }
}