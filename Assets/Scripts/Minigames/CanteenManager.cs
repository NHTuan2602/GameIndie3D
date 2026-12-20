using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CanteenManager : MonoBehaviour
{
    [Header("UI Căn Tin")]
    public GameObject dialoguePanel; // Bảng thoại của NPC
    public TextMeshProUGUI npcText;  // Chữ NPC nói
    public Button btnFinishLunch;    // Nút "Ăn xong, về làm việc"

    [Header("Âm thanh")]
    public AudioSource audioSource;
    public AudioClip eatingSound; // Tiếng nhai cơm/ồn ào (chạy trong 5s đầu)
    public AudioClip npcVoice;    // Tiếng "Hey" khi NPC xuất hiện

    // (Tùy chọn) Thêm một biến tiếng lạch cạch gõ chữ nếu có
    // public AudioClip typingSound; 

    private Coroutine typingCoroutine; // Biến lưu trữ tiến trình gõ chữ

    void Start()
    {
        Cursor.visible = true;
        SettingsMenu.Set(btnFinishLunch,GameLanguage.V("Ăn xong, trở lại làm việc","Finish lunch and return to work","Terminar y volver al trabajo"));
        Cursor.lockState = CursorLockMode.None;
        // Ẩn bảng thoại lúc mới vào
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (btnFinishLunch != null) btnFinishLunch.gameObject.SetActive(false);

        // Nối nút bấm với hàm kết thúc giờ nghỉ
        if (btnFinishLunch != null) btnFinishLunch.onClick.AddListener(FinishLunchAndGoToWork);

        // Bắt đầu ăn cơm
        StartCoroutine(LunchRoutine());
    }

    IEnumerator LunchRoutine()
    {
        // 1. Phát tiếng ồn ào/nhai cơm
        if (audioSource != null && eatingSound != null)
        {
            audioSource.PlayOneShot(eatingSound);
        }

        int day=GameManager.instance ? GameManager.instance.currentDay:1;
        if(day==1) yield return FilmPlayer.Play(FilmId.Lunch,npcText.font);
        else yield return new WaitForSeconds(2f);

        // 3. NPC CHỈ XUẤT HIỆN TỪ NGÀY 1 ĐẾN NGÀY 4
        if (day < 5)
        {
            if (audioSource != null && npcVoice != null) audioSource.PlayOneShot(npcVoice);
        }

        // Bật panel nền đen lên trước
        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        // ĐÃ FIX: Khoan bật nút Finish Lunch vội, ép người chơi đọc hết chữ đã!
        if (btnFinishLunch != null) btnFinishLunch.gameObject.SetActive(false);

        string finalDialogue = "";

        // 4. KIỂM TRA NGÀY VÀ LẤY CỐT TRUYỆN HỒN MA
        switch (day)
        {
            case 1:
                finalDialogue = "Này cậu sinh viên năm nhất... mới bị thằng bạn lừa bán lên Tam Giác Vàng đúng không? Tôi thấy nhiều đứa trẻ như cậu gục vì roi điện ở cái xưởng này rồi. Ráng nuốt miếng cơm đi mà còn sức trả tiền viện phí cho mẹ cậu.\nNghe kỹ đây: khu này vận hành theo chu kỳ <color=yellow>5 ngày đêm thanh trừng</color>. Đêm mai đợi cai ngục đổi ca, lẻn xuống <color=yellow>Tầng 1</color> tìm cuốn <color=yellow>Sổ tay</color> vẽ sơ đồ lối thoát!";
                break;
            case 2:
                finalDialogue = "Mắt cậu thâm quầng hết rồi, nhưng qua được ngày đầu không bị chích chết là còn hy vọng.\nKho nằm trên <color=yellow>Tầng 2</color>. Nhớ lấy <color=yellow>Sổ tay</color> dưới tầng 1 trước. Kềm được chuyển tới kho vào đêm 3, dây thừng vào đêm 4. Cẩn thận ánh đèn pin tuần tra — bị bắt 3 lần trong một đêm là chúng nó lôi ra giật điện tịch thu sạch đấy!";
                if (GameManager.instance != null) GameManager.instance.hasTalkedToNPC = true;
                break;
            case 3:
                finalDialogue = "Nghe tiếng còi ngoài hành lang không? Bọn quản lý đang siết chặt kiểm soát rồi. Hôm nay kho đã có kềm. Dây thừng phải đợi đến mai.\nMuốn mở được cổng sau để đào tẩu thì bắt buộc phải có <color=yellow>Chìa khóa</color>. Lão quản lý khóa nó trong tủ sắt ở phòng làm việc trên <color=yellow>Tầng 3</color>. Phải dùng Kềm mới phá được tủ!";
                break;
            case 4:
                // PLOT TWIST: Lời từ biệt của hồn ma
                finalDialogue = "Đủ cả 4 món chưa: <color=yellow>Sổ tay, Kềm, Dây thừng, Chìa khóa</color>... Nhìn cậu làm tôi nhớ bản thân mình nhiều năm trước. Tôi cũng từng trèo lên tới đỉnh bức tường rào khu tự trị này, nhưng... bọn lính gác phát hiện rồi chặt đứt dây thừng của tôi.\nĐêm nay tôi đi thật đây. <color=#EF476F>Đêm thứ 5</color> là hạn chót cuối cùng trước khi chúng nó thanh trừng toàn bộ trại. Hãy sống thay phần tôi và về gặp mẹ cậu đi!";
                break;
            case 5:
                // NGÀY 5: Không có NPC, chuyển sang độc thoại nội tâm (in nghiêng)
                finalDialogue = "<i>Ghế đối diện trống trơn... Ông lão hay ngồi kể chuyện vượt ngục suốt bốn ngày qua đã biến mất không một dấu vết.\nNgoài kia, tiếng roi điện nẹt liên hồi báo hiệu đêm thanh trừng sắp ập xuống. Không còn đường lui nữa — Đêm thứ 5 này mình PHẢI ĐÀO THOÁT khỏi Tam Giác Vàng!</i>";
                break;
            default:
                finalDialogue = "<i>Chỉ còn tiếng nhai cơm nguội lạnh lẽo giữa trại giam Tam Giác Vàng...</i>";
                break;
        }

        // Bắt đầu gõ chữ từ từ
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeDialogueRoutine(StoryText.Advice(day,finalDialogue)));
    }

    // ========================================================
    // ĐÃ FIX: MA THUẬT GÕ CHỮ CHO TEXTMESHPRO (KHÔNG LỖI THẺ MÀU)
    // ========================================================
    IEnumerator TypeDialogueRoutine(string dialogue)
    {
        npcText.text = dialogue; // Gán toàn bộ text (có cả thẻ màu)
        npcText.maxVisibleCharacters = 0; // Giấu hết chữ đi

        // Ép TextMeshPro tính toán lại số lượng chữ cái thực tế (không tính các thẻ <color>, <i>)
        npcText.ForceMeshUpdate();
        int totalCharacters = npcText.textInfo.characterCount;

        // Vòng lặp tăng dần số lượng chữ hiện ra màn hình
        for (int i = 0; i <= totalCharacters; i++)
        {
            if (Input.GetKeyDown(KeyCode.Space)) { npcText.maxVisibleCharacters = totalCharacters; break; }
            npcText.maxVisibleCharacters = i;

            // Bật âm thanh lạch cạch ở đây nếu có (Tùy chọn)
            // if (audioSource != null && typingSound != null) audioSource.PlayOneShot(typingSound, 0.2f);

            yield return new WaitForSeconds(0.04f); // Tốc độ gõ chữ (thay đổi số này để nhanh/chậm)
        }

        // Chạy xong chữ rồi thì mới hiện nút cho đi làm
        yield return new WaitForSeconds(0.5f);
        if (btnFinishLunch != null)
        {
            var caption = btnFinishLunch.GetComponentInChildren<TMP_Text>(true);
            if (caption != null) caption.text = "Đứng dậy khỏi bàn ăn";
            btnFinishLunch.gameObject.SetActive(true);
        }
    }

    public void FinishLunchAndGoToWork()
    {
        var gm = GameManager.instance;
        if (gm == null) return;
        btnFinishLunch.interactable = false;
        if (gm.survival.Decided(gm.currentDay)) { GoToWork(); return; }

        (string title, string story, string act, string leave) = gm.currentDay switch
        {
            1 => ("Nửa phần cơm", "Nam “Bao Cơm” kéo ghế sát lại. “Họ cũng hứa cho tớ làm thu ngân.” Cậu cầm chiếc thìa nhựa, vét mãi chiếc khay rỗng. Người quản lý đang nhìn về phía này.",
                  "Chia cơm cho Nam", "Cất phần cơm của mình"),
            2 => ("Cũng là tiền viện phí", "Trên tờ kê chuyển tiền, một người mẹ viết tay “Tiền mổ tim cho con, xin đừng giữ lại”. Nét chữ giống hệt chữ mẹ. Nam vừa nghe thấy tiếng chìa khóa ở cửa.",
                  "Chép lại sổ làm bằng chứng", "Trả sổ trước khi bị phát hiện"),
            3 => ("Chiếc ghế bỏ trống", "Nam bị bắt khi tìm đường ra ngoài. Quản lý đặt trước mặt bạn một tờ giấy. “Chỉ chỗ nó giấu chìa khóa, tao sẽ cho mày qua chốt.” Bạn biết cách mở phòng kỷ luật khi lính gác đổi ca.",
                  "Lén thả Nam lúc đổi ca", "Khai chỗ giấu chìa khóa"),
            4 => ("Bảy năm trước", "Sau khay cơm là tờ khai tử. Đúng khuôn mặt ông lão vừa nói chuyện với bạn. Ngày mất cách đây bảy năm, trên cổ tay trong ảnh vẫn buộc sợi chỉ đỏ. Sau lưng bạn có tiếng kéo ghế.",
                  "Giữ tờ khai tử làm bằng chứng", "Gấp lại và cố trấn tĩnh"),
            _ => ("Chuyến xe cuối", "Bảnh bước xuống xe, dẫn theo mười hai người mới. Một cậu đeo chiếc ba lô giống hệt bạn hôm đầu. Muốn mở cổng cho họ cần ít nhất ba món đồ. Để cùng thoát, bạn cần Nam, cả bốn món và phải tránh bị bắt lần cuối.",
                  "Hứa mở cổng cho mọi người", "Giữ đường thoát cho mình")
        };
        if(GameLanguage.Index!=0)(title,story,act,leave)=StoryText.Choice(gm.currentDay);
        string header=GameLanguage.V("CĂNG TIN    /    NGÀY","CANTEEN    /    DAY","COMEDOR    /    DÍA");
        string stress=GameLanguage.V("CĂNG THẲNG","STRESS","ESTRÉS");
        string suspicion=GameLanguage.V("NGHI NGỜ","SUSPICION","SOSPECHA");
        SurvivalUI.Show(npcText.font,$"{header} 0{gm.currentDay}     •     {stress} {gm.survival.stress}     •     {suspicion} {gm.survival.suspicion}",
            title, story, act, () => Decide(true), leave, () => Decide(false));
    }

    void Decide(bool intervene)
    {
        var gm = GameManager.instance;
        if (gm.survival.Decide(gm.currentDay, intervene)) GoToWork();
    }

    void GoToWork()
    {
        // Phục hồi một chút máu khi ăn cơm
        if (GameManager.instance != null)
        {
            GameManager.instance.hp += 20;
            if (GameManager.instance.hp > GameManager.instance.maxHp)
                GameManager.instance.hp = GameManager.instance.maxHp;

            // Chuyển lại ca Chiều
            GameManager.instance.TransitionToPhase(GamePhase.Afternoon);
        }
    }
}