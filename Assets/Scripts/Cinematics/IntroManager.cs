using System.Collections;
using UnityEngine;
using static GameLanguage;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // Bắt buộc phải có để chuyển cảnh

public class IntroManager : MonoBehaviour
{
    [Header("Giao diện Nhập Tên")]
    public GameObject namePanel;
    public CanvasGroup namePanelCanvasGroup;
    public TMP_InputField nameInputField;
    public Button submitButton;
    public CrosshairController crosshairController;

    [Header("Ảnh nền Chuyển cảnh")]
    public GameObject supermarketBg; // Kéo cái Image SupermarketBg vô đây

    [Header("Xử lý Âm thanh & Khung chữ")]
    public AudioSource bgmManager;   // Kéo cái BGM_Manager (loa phát nhạc FNAF 1) vô đây
    public GameObject dialoguePanel; // Kéo cái DialoguePanel (khung đen chứa chữ) vô đây

    [Header("Cài đặt Hiệu ứng")]
    public float fadeDuration = 1.5f;

    [Header("--- KỊCH BẢN TỰ GIỚI THIỆU ---")]
    public DialogueLine[] introLines;

    void Start()
    {
        // Khởi tạo trạng thái ban đầu chuẩn chỉnh
        namePanel.SetActive(true);
        SettingsMenu.Set(submitButton,V("Bắt đầu ca làm","Start shift","Comenzar turno"));
        if(nameInputField.placeholder is TMP_Text placeholder)
            placeholder.text=V("Nhập tên của bạn","Enter your name","Escribe tu nombre");
        foreach(var label in namePanel.GetComponentsInChildren<TMP_Text>(true))
            if(label.text.Trim()=="Nhập tên nhân vật")label.text=V("Tên nhân vật","Your name","Tu nombre");
        if (supermarketBg != null) supermarketBg.SetActive(false);

        if (namePanelCanvasGroup != null)
        {
            namePanelCanvasGroup.alpha = 1f;
            namePanelCanvasGroup.blocksRaycasts = true;
        }

        // Mở khóa chuột để người chơi nhập tên
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Khóa chân nhân vật không cho đi bậy lúc đang ở Menu
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player != null)
        {
            player.canWalk = false;
            player.canLook = false;
        }

        // Đăng ký sự kiện click chuột cho nút Xác nhận
        if (submitButton != null)
        {
            submitButton.onClick.AddListener(OnSubmitName);
        }
    }

    void OnSubmitName()
    {
        string rawInput = nameInputField.text;
        string playerName = rawInput.Replace("\u200B", "").Trim();

        // Kiểm tra nếu người chơi lười không thèm nhập tên
        if (string.IsNullOrEmpty(playerName))
        {
            Debug.LogWarning("Chưa nhập tên! Vui lòng nhập để tiếp tục.");
            return;
        }

        // Lưu tên vào bộ nhớ hệ thống
        PlayerPrefs.SetString("PlayerName", playerName);
        PlayerPrefs.Save();

        if (GameManager.instance != null)
        {
            GameManager.instance.playerName = playerName;
        }

        // THỰC THI YÊU CẦU: Tắt nhạc nền lập tức khi ấn nút Xác nhận
        if (bgmManager != null)
        {
            bgmManager.Stop();
        }

        Debug.Log("Đã lưu hồ sơ nhân viên: " + playerName);

        // Tiến hành hiệu ứng làm mờ và kích hoạt cốt truyện
        submitButton.interactable = false;
        nameInputField.interactable = false;
        SurvivalUI.Show(nameInputField.textComponent.font, V("BỆNH VIỆN    /    05:10","HOSPITAL    /    05:10","HOSPITAL    /    05:10"), V("Trước ca làm","Before work","Antes del turno"),
            V("Mẹ nắm lấy tay bạn. Cốc nước đầu giường đã cạn. Dưới chiếc gối, một tờ giấy gấp tư lộ ra góc đỏ.","Mum squeezes your hand. Her glass is empty. A folded sheet with a red corner peeks out from under her pillow.","Mamá te aprieta la mano. El vaso está vacío. Bajo su almohada asoma la esquina roja de un papel doblado."),
            V("Rót nước và đỡ mẹ ngồi dậy","Pour her a glass and help her sit up","Servirle agua y ayudarla a sentarse"), () =>
            {
                SurvivalUI.Show(nameInputField.textComponent.font, V("PHÒNG 306    /    GIẤY BÁO TẠM ỨNG","ROOM 306    /    DEPOSIT NOTICE","HABITACIÓN 306    /    ANTICIPO"), V("Hạn nộp vào sáng mai","Due tomorrow morning","Vence mañana por la mañana"),
                    V("Mẹ uống một ngụm nhỏ. “Con ăn sáng chưa?” Bạn gấp hóa đơn lại, nhét vào túi áo cùng hai tờ tiền lẻ. Quản lý siêu thị vừa nhắn hỏi ai nhận thêm ca.","Mum sips the water. “Have you eaten?” You put the bill in your pocket beside two small notes. The store needs someone for an extra shift.","Mamá da un sorbo. «¿Has desayunado?» Guardas la factura con los dos billetes que te quedan. La tienda necesita a alguien para otro turno."),
                    V("Đắp chăn cho mẹ rồi đi làm","Tuck her in and go to work","Arroparla e ir a trabajar"), () => StartCoroutine(FadeOutAndStartGame()));
            });
    }

    IEnumerator FadeOutAndStartGame()
    {
        // Khóa tương tác UI để tránh người chơi spam click
        submitButton.interactable = false;
        nameInputField.interactable = false;
        if (namePanelCanvasGroup != null) namePanelCanvasGroup.blocksRaycasts = false;

        // Vòng lặp làm mờ bảng nhập tên theo thời gian fadeDuration
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            if (namePanelCanvasGroup != null)
            {
                namePanelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsedTime / fadeDuration);
            }
            yield return null;
        }

        // Tắt hẳn bảng nhập tên sau khi đã mờ hẳn
        namePanel.SetActive(false);

        // Bật ảnh nền siêu thị mờ mờ lên tạo không khí bối cảnh mới
        if (supermarketBg != null)
        {
            supermarketBg.SetActive(true);
        }

        // Đợi 1 giây lấy cảm xúc trước khi chữ chạy
        yield return new WaitForSeconds(1.0f);

        // Ép cái hộp chữ DialoguePanel phải hiện hình lên màn hình
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
        }

        // KÍCH HOẠT HỘI THOẠI VÀ TRUYỀN HÀM CALLBACK CHUYỂN CẢNH VẠN NĂNG
        if (DialogueManager.instance != null)
        {
            // Truyền kịch bản vào và dặn DialogueManager: "Đọc xong thì tự gọi hàm ChuyenCanhSieuThi giùm tôi!"
            DialogueManager.instance.StartDialogue(StoryText.Intro(introLines), ChuyenCanhSieuThi);
        }
        else
        {
            Debug.LogError("Chưa gắn kịch bản DialogueManager vô scene!");
        }
    }

    // Hàm callback sẽ được tự động kích hoạt khi người chơi đọc đến câu cuối cùng
    private void ChuyenCanhSieuThi()
    {
        Debug.Log("Đã đọc xong kịch bản giới thiệu. Tiến hành chuyển sang scene siêu thị!");
        SceneManager.LoadScene("SupermarketScene");
    }
}