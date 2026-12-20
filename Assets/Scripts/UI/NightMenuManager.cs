using UnityEngine;
using static GameLanguage;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class NightMenuManager : MonoBehaviour
{
    [Header("--- HIỂN THỊ CHỮ ---")]
    public TextMeshProUGUI txtTieuDe;
    [Tooltip("Hiển thị thông tin tổng quan chỉ số người chơi trong đêm")]
    public TextMeshProUGUI txtThongTinNhanVat;

    [Header("--- KẾT NỐI NÚT BẤM ---")]
    public Button btnNgu;
    public Button btnDanhBac;
    public Button btnThamThinh;

    [Header("--- GIAO DIỆN ---")]
    public GameObject nightMenuPanel;

    private CanvasGroup menuCanvasGroup;

    void Start()
    {
        if (nightMenuPanel != null)
        {
            menuCanvasGroup = nightMenuPanel.GetComponent<CanvasGroup>();
            if (menuCanvasGroup == null) menuCanvasGroup = nightMenuPanel.AddComponent<CanvasGroup>();
        }

        UpdateNightMenuDisplay();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (btnNgu != null) btnNgu.onClick.AddListener(ChonNgu);
        if (btnDanhBac != null) btnDanhBac.onClick.AddListener(ChonDanhBac);
        if (btnThamThinh != null) btnThamThinh.onClick.AddListener(ChonThamThinh);

        // Ẩn nút đánh bạc nếu cờ isCasinoLocked được bật
        if (GameManager.instance != null && GameManager.instance.isCasinoLocked)
        {
            if (btnDanhBac != null) btnDanhBac.gameObject.SetActive(false);
        }

        // Tự động thêm hiệu ứng phản hồi nút bấm
        UIButtonJuice.EnhanceAllButtonsIn(gameObject);

        OpenNightMenu();
        var gm = GameManager.instance;
        if (gm != null && gm.survival.stress >= 70 && gm.survival.lastNightmareDay != gm.currentDay)
        {
            gm.survival.lastNightmareDay = gm.currentDay;
            if(Index!=0)
                SurvivalUI.Show(txtTieuDe.font,V("","NIGHTMARE","PESADILLA"),V("","Room 306","Habitación 306"),
                    V("","Every hospital room has your work desk. Even awake, you hear the heart monitor. Sleep reduces stress. While scouting, crouch and hold R to calm down.",
                    "En cada habitación está tu mesa de trabajo. Al despertar aún oyes el monitor. Dormir reduce el estrés. Al explorar, agáchate y mantén R para calmarte."),V("","Wake up","Despertar"),null);
            else SurvivalUI.Show(txtTieuDe.font, $"ĐÊM 0{gm.currentDay}    /    ÁC MỘNG", "Chuông báo ở phòng 306",
                "Bạn chạy dọc hành lang bệnh viện. Sau mỗi cánh cửa là chiếc bàn máy tính của mình. Khi choàng tỉnh, bạn vẫn nghe tiếng máy đo nhịp tim.\n\nNgủ sớm giúp hạ căng thẳng. Khi thám thính, ngồi yên và giữ R để điều hòa nhịp thở.",
                "Mở mắt", null);
        }
    }

    private void UpdateNightMenuDisplay()
    {
        int day = GameManager.instance != null ? GameManager.instance.currentDay : 1;
        int hp = GameManager.instance != null ? GameManager.instance.hp : 100;
        int maxHp = GameManager.instance != null ? GameManager.instance.maxHp : 100;
        float money = GameManager.instance != null ? GameManager.instance.money : 0f;

        if (txtTieuDe != null)
        {
            txtTieuDe.text = $"<size=75%><color=#A8DADC>22:00 ĐÊM — KHU TỰ TRỊ TAM GIÁC VÀNG</color></size>\n" +
                             $"<b><color=#EF476F>ĐÊM THỨ {day}/5</color></b> - BẠN MUỐN LÀM GÌ?";
        }

        var gm = GameManager.instance;
        if (gm != null && txtTieuDe != null)
        {
            var run = gm.survival;
            txtTieuDe.enableAutoSizing = true;
            txtTieuDe.fontSizeMin = 14f;
            txtTieuDe.text += $"\n<size=60%>Căng thẳng {run.stress}    /    Nghi ngờ {run.suspicion}    /    " +
                (run.CanSignal(day) ? "Nam sẵn sàng giúp [Q]" : "Tự tìm đường") + "</size>";
        }

        if (txtThongTinNhanVat != null)
        {
            txtThongTinNhanVat.text = $"Thể lực: <color=#06D6A0><b>{hp}/{maxHp} HP</b></color>  |  Tài sản: <color=#FFD166><b>{money:N0} VNĐ</b></color>";
        }

        if(Index!=0)
        {
            if(txtTieuDe)
            {
                txtTieuDe.text=V("",$"22:00     /     NIGHT {day} OF 5     /     WHAT WILL YOU DO?",
                    $"22:00     /     NOCHE {day} DE 5     /     ¿QUÉ HARÁS?");
                if(gm)
                {
                    var run=gm.survival;
                    txtTieuDe.text+="\n<size=62%>"+V("",$"Stress {run.stress}    /    Suspicion {run.suspicion}",$"Estrés {run.stress}    /    Sospecha {run.suspicion}")+
                        (run.CanSignal(day)?V("","    /    [Q] Nam can help","    /    [Q] Nam puede ayudar"):"")+"</size>";
                }
            }
            if(txtThongTinNhanVat)txtThongTinNhanVat.text=$"{hp}/{maxHp} HP    /    {money:N0} VND";
        }
        FormatButtonLabel(btnNgu,V("ĐI NGỦ SỚM","SLEEP","DORMIR"),V("Hồi phục thể lực để chuẩn bị cho ca ngày mai","Rest and recover for tomorrow","Recupera fuerzas para mañana"));
        FormatButtonLabel(btnDanhBac,V("SÒNG BẠC NGẦM","CASINO","CASINO"),V("Nguy cơ nợ nần và bị bắt","Risk of debt and arrest","Riesgo de deudas y arresto"));
        FormatButtonLabel(btnThamThinh,V("LÉN ĐI THÁM THÍNH","SCOUT","EXPLORAR"),V("Tìm chìa khóa và đường thoát","Look for the key and a way out","Busca la llave y una salida"));
    }

    private void FormatButtonLabel(Button btn, string title, string sub)
    {
        if (btn == null) return;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null && !tmp.text.Contains(sub))
        {
            tmp.text = $"<b>{title}</b>\n<size=65%><color=#D1D5DB>{sub}</color></size>";
        }
    }

    public void OpenNightMenu()
    {
        if (nightMenuPanel != null)
        {
            nightMenuPanel.SetActive(true);
            if (menuCanvasGroup != null)
            {
                StopAllCoroutines();
                StartCoroutine(FadeInRoutine());
            }
        }
    }

    IEnumerator FadeInRoutine()
    {
        menuCanvasGroup.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.deltaTime;
            menuCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.25f);
            yield return null;
        }
        menuCanvasGroup.alpha = 1f;
    }

    private void CloseNightMenu()
    {
        if (nightMenuPanel != null) nightMenuPanel.SetActive(false);
    }

    private void ChonNgu()
    {
        CloseNightMenu();
        if (GameManager.instance != null) GameManager.instance.SleepThroughNight();
    }

    private void ChonDanhBac()
    {
        var gm = GameManager.instance;
        if (gm != null && gm.currentDay == 1)
        {
            var offer = FindFirstObjectByType<RoommateCasinoEvent>();
            if (offer != null && offer.Offer()) return;
        }
        CloseNightMenu();
        SceneManager.LoadScene("NightGameScreen");
    }

    private void ChonThamThinh()
    {
        CloseNightMenu();
        SceneManager.LoadScene("NightStealthScene");
    }
}
