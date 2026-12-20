using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class RoommateCasinoEvent : MonoBehaviour
{
    [Header("--- KẾT NỐI MENU 3 NÚT (ĐỂ ẨN ĐI VÀ CHẶN LỆNH) ---")]
    [Tooltip("Kéo object chứa chữ '22:00...' và 3 nút vào đây để tắt nó đi")]
    public GameObject nightMenuUI;
    public Button btnNgu;
    public Button btnDanhBac;
    public Button btnThamThinh;

    [Header("--- UI HỘI THOẠI RỦ RÊ ---")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI txtDialogue;
    public Button btnJoinCasino;
    public Button btnRefuse;

    [Header("--- ÂM THANH ---")]
    public AudioSource audioSource;
    public AudioClip typingSound;
    public AudioClip laughSound;

    [TextArea(3, 5)]
    public string inviteText = "Ê thằng sinh viên mới vào! Nghe nói mẹ mày đang nằm viện chờ đóng tiền đúng không? Ngồi gõ lừa cả ngày chắc đủ ăn cơm thiu thôi. Lại đây làm vài ván Tài Xỉu với anh em, thắng đậm là có tiền chuộc thân gửi về bệnh viện ngay!";
    void Start()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    public bool Offer()
    {
        if (dialoguePanel == null || txtDialogue == null || btnJoinCasino == null || btnRefuse == null)
            return false;
        if (nightMenuUI != null) nightMenuUI.SetActive(false);
        StartCoroutine(TriggerEventRoutine());
        return true;
    }

    IEnumerator TriggerEventRoutine()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (btnJoinCasino != null) btnJoinCasino.gameObject.SetActive(false);
        if (btnRefuse != null) btnRefuse.gameObject.SetActive(false);

        txtDialogue.text = "";
        foreach (char letter in inviteText.ToCharArray())
        {
            if (Input.GetKeyDown(KeyCode.Space)) { txtDialogue.text = inviteText; break; }
            txtDialogue.text += letter;
            if (audioSource != null && typingSound != null) audioSource.PlayOneShot(typingSound, 0.4f);
            yield return new WaitForSeconds(0.04f);
        }

        yield return new WaitForSeconds(0.5f);

        if (btnJoinCasino != null)
        {
            btnJoinCasino.gameObject.SetActive(true);
            btnJoinCasino.onClick.RemoveAllListeners();
            btnJoinCasino.onClick.AddListener(GoToCasinoScene);
        }
        if (btnRefuse != null)
        {
            btnRefuse.gameObject.SetActive(true);
            btnRefuse.onClick.RemoveAllListeners();
            btnRefuse.onClick.AddListener(OnRefuseClicked);
        }
    }

    void OnRefuseClicked()
    {
        StopAllCoroutines();
        dialoguePanel.SetActive(false);
        if (nightMenuUI != null) nightMenuUI.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void GoToCasinoScene()
    {
        if (DayTransitionManager.instance != null)
        {
            DayTransitionManager.instance.StartTransition("NightGameScreen");
        }
        else
        {
            SceneManager.LoadScene("NightGameScreen");
        }
    }
}