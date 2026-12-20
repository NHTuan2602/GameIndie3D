using UnityEngine;
using static GameLanguage;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MainMenuManager : MonoBehaviour
{
    [Header("--- Liên kết Cốt truyện Intro ---")]
    public GameObject mainMenuCanvas;
    public GameObject introManagerObj;

    [Header("--- Nút Menu Chính ---")]
    public Button btnNewGame;
    public Button btnContinue;
    public Button btnSettings;
    public Button btnExit;

    [Header("--- Panel Cài Đặt ---")]
    public GameObject settingsPanel;
    public Slider volumeSlider;
    public Slider mouseSenseSlider;
    public Button btnCloseSettings;

    [Header("--- Nhãn Hiển Thị Giá Trị (Tùy chọn) ---")]
    public TextMeshProUGUI volumeLabelText;
    public TextMeshProUGUI mouseSenseLabelText;

    private CanvasGroup settingsCanvasGroup;
    private CanvasGroup menuCanvasGroup;

    void Start()
    {
        if (GameManager.instance == null) new GameObject("GameManager").AddComponent<GameManager>();
        Time.timeScale = 1f;
        if (mainMenuCanvas != null)
        {
            menuCanvasGroup = mainMenuCanvas.GetComponent<CanvasGroup>();
            if (menuCanvasGroup == null) menuCanvasGroup = mainMenuCanvas.AddComponent<CanvasGroup>();
        }

        if (settingsPanel != null)
        {
            settingsCanvasGroup = settingsPanel.GetComponent<CanvasGroup>();
            if (settingsCanvasGroup == null) settingsCanvasGroup = settingsPanel.AddComponent<CanvasGroup>();
            settingsPanel.SetActive(false);
        }

        StyleMenu();

        // GẮN SỰ KIỆN CHO CÁC NÚT
        if (btnNewGame != null) btnNewGame.onClick.AddListener(StartNewGame);
        if (btnContinue != null) btnContinue.onClick.AddListener(ContinueGame);
        if (btnSettings != null) btnSettings.onClick.AddListener(OpenSettings);
        if (btnExit != null) btnExit.onClick.AddListener(ExitGame);
        if (btnCloseSettings != null) btnCloseSettings.onClick.AddListener(CloseSettings);

        // TẢI CÀI ĐẶT
        LoadSettings();
        Localize();

        // Tự động thêm Juice cho toàn bộ nút bấm trong Menu
        UIButtonJuice.EnhanceAllButtonsIn(gameObject);
        if (mainMenuCanvas != null) UIButtonJuice.EnhanceAllButtonsIn(mainMenuCanvas);
        if (settingsPanel != null) UIButtonJuice.EnhanceAllButtonsIn(settingsPanel);

        // Mở chuột cho Menu
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    void Update()
    {
        if(gallery)
        {
            if(Input.GetKeyDown(KeyCode.Escape))CloseGallery();
            return;
        }
        if(SettingsMenu.Showing || SettingsMenu.ClosedFrame==Time.frameCount)return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                CloseSettings();
            }
        }
    }

    public void StartNewGame()
    {
        SaveManager.NewGame(GameManager.instance);

        if (mainMenuCanvas != null)
        {
            StartCoroutine(FadeOutAndActivateIntro());
        }
        else if (introManagerObj != null)
        {
            introManagerObj.SetActive(true);
        }
    }

    IEnumerator FadeOutAndActivateIntro()
    {
        if (menuCanvasGroup != null)
        {
            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                menuCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / 0.2f);
                yield return null;
            }
            menuCanvasGroup.alpha = 0f;
        }

        mainMenuCanvas.SetActive(false);
        if (introManagerObj != null) introManagerObj.SetActive(true);
    }

    void ContinueGame()
    {
        if (PlayerPrefs.GetInt("Saved_HasData", 0) == 1)
        {
            if (SaveManager.instance != null)
            {
                if (!SaveManager.instance.LoadGameData())
                    Debug.LogWarning("Không đọc được bản lưu. Dữ liệu gốc vẫn được giữ lại.");
            }
            else
            {
                Debug.LogError("Thiếu SaveManager trong Scene!");
            }
        }
        else
        {
            Debug.Log("<color=yellow>Chưa có file lưu! Khởi động game mới.</color>");
            StartNewGame();
        }
    }

    Button archive;
    RectTransform gallery;
    void CloseGallery()
    {
        if(gallery)Destroy(gallery.gameObject);
        if(menuCanvasGroup)menuCanvasGroup.interactable=true;
    }
    static string Hint(EndingType route)=>route switch
    {
        EndingType.TrueEscape=>V("Bốn món, một chiếc xe","Four tools and a bike","Cuatro objetos y una bici"),
        EndingType.BadCredit=>V("Tờ giấy vay nợ","An unpaid loan","Una deuda pendiente"),
        EndingType.Arrested=>V("Một cái tên bị truy nã","A wanted name","En busca y captura"),
        EndingType.RiotSurvivor=>V("Thiếu đúng một món","One tool short","Falta un objeto"),
        EndingType.Death=>V("Khi tim ngừng đập","The last heartbeat","El último latido"),
        EndingType.Trapped=>V("Không đủ đồ mở đường","Too few tools","Faltan herramientas"),
        EndingType.Savior=>V("Nam và chuyến xe cuối","Nam and the last bus","Nam y el último autobús"),
        EndingType.Traitor=>V("Bí mật trong hộp cơm","The lunch box secret","El secreto de la fiambrera"),
        EndingType.Truth=>V("Ba bằng chứng","Three clues to the truth","Tres pruebas"),
        _=>V("Lời hứa ở cổng","A promise at the gate","Una promesa en la puerta")
    };
    void OpenGallery()
    {
        if(gallery || FilmPlayer.Running)return;
        var font=btnSettings.GetComponentInChildren<TMP_Text>(true).font;
        gallery=SurvivalUI.CanvasRoot("TGV / Phòng chiếu",840);
        if(menuCanvasGroup)menuCanvasGroup.interactable=false;
        var bg=SurvivalUI.Panel(gallery,"Nền",new Color32(6,18,27,248),0,0,1,1);
        bg.raycastTarget=true;
        var holder=SurvivalUI.Panel(bg.transform,"Phòng chiếu",Color.clear,0,0,1,1);
        var fit=holder.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9;
        var root=holder.transform;
        int found=0,n=0;
        foreach(EndingType kind in System.Enum.GetValues(typeof(EndingType)))
        {
            if(kind==EndingType.None)continue;
            bool known=PlayerPrefs.GetInt("Ending_"+kind)==1;
            if(known)found++;
            string title=known?new Film(Film.Outcome(kind,4)).title:"?   "+Hint(kind);
            float x=.093f+(n/5)*.42f,y=.696f-(n%5)*.118f;
            var card=FilmPlayer.ActionButton(root,font,(n+1).ToString("00")+"     /     "+title,
                x,y,.392f,.096f,()=>EndingManager.Replay(kind));
            var colors=card.colors;
            colors.disabledColor=new Color32(26,44,57,255);
            card.colors=colors;
            card.interactable=known;
            card.navigation=new Navigation{mode=Navigation.Mode.None};
            SurvivalUI.Panel(card.transform,"Cue",known?ShiftDesk.Mint:ShiftDesk.Muted,0,0,.012f,1);
            var label=card.GetComponentInChildren<TMP_Text>();
            label.color=known?ShiftDesk.Paper:new Color32(191,209,213,255);
            label.alignment=TextAlignmentOptions.MidlineLeft;
            label.margin=new Vector4(28,0,5,0);
            n++;
        }
        var header=SurvivalUI.Label(root,font,46,.094f,.832f,.8f,.094f,
            V("PHÒNG CHIẾU","SCREENING ROOM","SALA DE CINE")+"     /     "+found+" / "+n);
        header.color=SurvivalUI.Gold;
        var achievements=new[]{
            V("Gõ liền 20 phím","20 clean keys","20 aciertos"),
            V("Đọc 3 manh mối","3 west clues","3 pistas del ala"),
            V("Qua kho cùng Nam","Through with Nam","Pasar con Nam"),
            V("Cắt đuôi sếp","Lose the boss","Escapar del jefe")
        };
        for(int i=0;i<achievements.Length;i++)
        {
            var won=PlayerPrefs.GetInt("TGV.Medal."+i)==1;
            var badge=SurvivalUI.Label(root,font,21,.094f+.209f*i,.143f,.205f,.064f,(won?"[+] ":"[  ] ")+achievements[i]);
            badge.color=won?ShiftDesk.Mint:ShiftDesk.Muted;
        }
        SurvivalUI.Label(root,font,23,.094f,.041f,.55f,.079f,
            V("?  Gợi ý kết thúc chưa mở     /     [+]  Đã đạt","?  Locked ending hint     /     [+]  Earned","?  Pista del final     /     [+]  Logrado"));
        FilmPlayer.ActionButton(root,font,V("QUAY LẠI","BACK","VOLVER")+"    [ESC]",.695f,.041f,.21f,.078f,CloseGallery);
    }

    void StyleMenu()
    {
        if(!mainMenuCanvas)return;
        var root=mainMenuCanvas.transform;
        var shade=SurvivalUI.Panel(root,"Shade",new Color(.011f,.035f,.054f,.21f),0,0,1,1);
        shade.transform.SetAsFirstSibling();
        var strip=SurvivalUI.Panel(root,"Sidebar",new Color32(9,24,31,235),0,0,.387f,1);
        strip.transform.SetSiblingIndex(1);
        SurvivalUI.Panel(strip.transform,"Rule",SurvivalUI.Gold,.149f,.673f,.117f,.005f);
        var font=btnSettings.GetComponentInChildren<TMP_Text>(true).font;
        var stamp=SurvivalUI.Label(strip.transform,font,22,.149f,.054f,.79f,.052f,"NHT2602     /     TAM GIÁC VÀNG");
        stamp.color=new Color32(152,181,182,255);
        foreach(var title in mainMenuCanvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if(!title.text.Contains("KHU ĐẶC QUYỀN"))continue;
            title.gameObject.name="TGV Title";
            var rect=title.rectTransform;
            rect.SetParent(root,false);
            rect.localScale=Vector3.one;
            rect.anchorMin=new Vector2(.0575f,.702f);
            rect.anchorMax=new Vector2(.37f,.943f);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            title.alignment=TextAlignmentOptions.MidlineLeft;
            title.fontSizeMax=80;
        }
        archive=FilmPlayer.ActionButton(root,font,"",0,0,.3f,.08f,OpenGallery);
        Button[] actions={btnNewGame,btnContinue,archive,btnSettings,btnExit};
        for(int i=0;i<actions.Length;i++)
        {
            var button=actions[i];
            if(!button)continue;
            var rect=(RectTransform)button.transform;
            rect.SetParent(root,false);
            rect.localScale=Vector3.one;
            rect.anchorMin=new Vector2(.0575f,.545f-.098f*i);
            rect.anchorMax=new Vector2(.335f,.623f-.098f*i);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var background=button.GetComponent<Image>();
            if(background)
            {
                background.sprite=null;
                background.color=Color.white;
                button.targetGraphic=background;
            }
            var colors=button.colors;
            colors.normalColor=i==0?new Color32(183,106,37,255):new Color32(30,53,60,245);
            colors.disabledColor=new Color32(25,38,43,255);
            colors.highlightedColor=colors.selectedColor=new Color32(40,110,106,255);
            colors.pressedColor=new Color32(49,68,75,255);
            button.colors=colors;
            var text=button.GetComponentInChildren<TMP_Text>(true);
            if(!text)continue;
            text.rectTransform.localScale=Vector3.one;
            text.rectTransform.anchorMin=new Vector2(.082f,.077f);
            text.rectTransform.anchorMax=new Vector2(.969f,.923f);
            text.rectTransform.offsetMin=text.rectTransform.offsetMax=Vector2.zero;
            text.alignment=TextAlignmentOptions.MidlineLeft;
            text.fontSizeMax=38;
            text.color=i==1 && !PlayerPrefs.HasKey("Saved_HasData")?new Color32(152,169,172,255):Color.white;
        }
    }

    void OpenSettings()
    {
        SettingsMenu.Open(btnSettings.GetComponentInChildren<TMP_Text>(true).font, Localize);
    }

    void Localize()
    {
        SettingsMenu.Set(archive,V("PHÒNG CHIẾU","SCREENING ROOM","SALA DE CINE"));
        SettingsMenu.Set(btnSettings,V("CÀI ĐẶT","SETTINGS","AJUSTES"));
        SettingsMenu.Set(btnNewGame,V("BẮT ĐẦU MỚI","NEW GAME","NUEVA PARTIDA"));
        SettingsMenu.Set(btnExit,V("THOÁT","QUIT","SALIR"));
        bool save=PlayerPrefs.GetInt("Saved_HasData",0)==1;
        btnContinue.interactable=save;
        SettingsMenu.Set(btnContinue,V("CHƠI TIẾP","CONTINUE","CONTINUAR")+(save?"":"   <size=63%>"+V("(Chưa có bản lưu)","(No save)","(Sin partida)")+"</size>"));
        foreach(var label in mainMenuCanvas.GetComponentsInChildren<TMP_Text>(true))
            if(label.text.Contains("KHU ĐẶC QUYỀN") || label.gameObject.name=="TGV Title")
                label.text="<b><color=#F4B25C>TAM GIÁC VÀNG</color></b>\n<size=42%><color=#B6ECE1>"+
                    V("NĂM ĐÊM TÌM ĐƯỜNG VỀ","FIVE NIGHTS TO GET HOME","CINCO NOCHES PARA VOLVER")+"</color></size>";
    }

    void CloseSettings()
    {
        if (settingsPanel != null)
        {
            StartCoroutine(FadeCanvasGroup(settingsCanvasGroup, 1f, 0f, 0.1f, () =>
            {
                settingsPanel.SetActive(false);
            }));
        }
        PlayerPrefs.Save();
    }

    void ExitGame()
    {
        Application.Quit();
    }

    void LoadSettings()
    {
        if (volumeSlider != null)
        {
            volumeSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
            volumeSlider.onValueChanged.AddListener(SetVolume);
            SetVolume(volumeSlider.value);
        }

        if (mouseSenseSlider != null)
        {
            mouseSenseSlider.value = PlayerPrefs.GetFloat("MouseSensitivity", 300f);
            mouseSenseSlider.onValueChanged.AddListener(SetMouseSensitivity);
            SetMouseSensitivity(mouseSenseSlider.value);
        }
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("MasterVolume", value);
        if (volumeLabelText != null)
        {
            volumeLabelText.text = $"Âm Lượng: <color=#00F5D4>{Mathf.RoundToInt(value * 100f)}%</color>";
        }
    }

    public void SetMouseSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
        if (mouseSenseLabelText != null)
        {
            mouseSenseLabelText.text = $"Độ Nhạy Chuột: <color=#FFD166>{Mathf.RoundToInt(value)}</color>";
        }
    }

    IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration, System.Action onComplete = null)
    {
        if (cg == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        float timer = 0f;
        cg.alpha = from;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, timer / duration);
            yield return null;
        }

        cg.alpha = to;
        onComplete?.Invoke();
    }
}
