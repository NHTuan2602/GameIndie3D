using TMPro;
using static GameLanguage;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class NightSurvival : MonoBehaviour
{
    private GameManager gm;
    private PlayerController player;
    private RectTransform hud;
    private TextMeshProUGUI status, prompt, notice;
    private TMP_FontAsset font;
    private AudioSource pulse;
    private AudioClip heartbeat, ringing;
    private GameObject page;
    private float nextPulse, nextCheck, nextWhisper, noticeUntil;
    private int lastDay = -1, lastLang = -1, lastStress = -1, lastSuspicion = -1;
    private string lastPrompt;
    private int whisperIndex;
    static string Echo(int i) => i switch
    {
        0 => V("“Con ăn cơm chưa?”     Tiếng mẹ vọng từ căn phòng khóa trái.","“Have you eaten?” Mum’s voice comes from a locked room.","«¿Has comido?» La voz de mamá llega desde un cuarto cerrado."),
        1 => V("Có tiếng kéo ghế. Hành lang trước mặt vẫn trống trơn.","A chair scrapes. The corridor is empty.","Se arrastra una silla. El pasillo está vacío."),
        _ => V("“Đừng nhìn lại.”     Giọng ông lão ở ngay sau gáy.","“Don’t look back.” The old man is right behind you.","«No mires atrás». El anciano está a tu espalda.")
    };

    void Start()
    {
        gm = GameManager.instance;
        player = GetComponent<PlayerController>();
        if (gm == null) { enabled = false; return; }
        gm.currentPhase = GamePhase.Night;
        var interaction = GetComponent<PlayerInteraction>();
        if (interaction != null && interaction.interactUI != null) font = interaction.interactUI.font;
        hud = SurvivalUI.CanvasRoot("Night HUD", 20);
        var strip = SurvivalUI.Panel(hud, "Condition", new Color32(9, 17, 20, 216), .022f, .025f, .34f, .092f).transform;
        SurvivalUI.Panel(strip, "Rule", SurvivalUI.Gold, 0, 0, .006f, 1);
        status = SurvivalUI.Label(strip, font, 20, .04f, .5f, .93f, .41f);
        status.color = SurvivalUI.Gold;
        prompt = SurvivalUI.Label(strip, font, 17, .04f, .085f, .93f, .39f);
        notice = SurvivalUI.Label(hud, font, 24, .18f, .75f, .64f, .1f);
        notice.alignment = TextAlignmentOptions.Center;
        pulse = gameObject.AddComponent<AudioSource>();
        pulse.playOnAwake = false;
        pulse.spatialBlend = 0;
        heartbeat = CreateSound(false);
        ringing = CreateSound(true);
        nextWhisper = Time.time + 10;
        Notify(gm.currentDay == 5 ? V("Tìm điện thoại bị tịch thu. Đọc lại tin nhắn trong nhật ký [J].","Find the confiscated phone. Read your messages in the journal [J].","Busca el teléfono confiscado. Lee tus mensajes en el diario [J].")
            : V("Giữ Ctrl để đi khom. Khi đã khuất tầm nhìn, ngồi yên và giữ R để thở chậm.","Hold Ctrl to crouch. Out of sight, stay still and hold R to steady your breath.","Mantén Ctrl para agacharte. A cubierto, detente y mantén R para respirar despacio."));
    }

    // Hai nhịp tim ngắn và một âm ù nhẹ, tạo một lần khi vào cảnh.
    static AudioClip CreateSound(bool tone)
    {
        const int hz = 22050;
        var data = new float[tone ? hz : hz / 3];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / hz;
            if (tone)
                data[i] = .09f * Mathf.Sin(2 * Mathf.PI * 1160 * t) * Mathf.Sin(Mathf.PI * t);
            else
            {
                float beat = t < .145f ? t : t - .145f;
                float amplitude = t < .145f ? 1f : .58f;
                data[i] = amplitude * Mathf.Exp(-30 * beat) * Mathf.Sin(2 * Mathf.PI * (81 - 110 * beat) * beat);
            }
        }
        var clip = AudioClip.Create(tone ? "Distant ringing" : "Pulse", data.Length, 1, hz, false);
        clip.SetData(data, 0);
        return clip;
    }

    public void Notify(string message)
    {
        if (notice == null) return;
        notice.text = message;
        noticeUntil = Time.time + 4;
    }

    void Update()
    {
        if (gm == null || !player.enabled || gm.NightOver || gm.isEscapeStart)
        {
            hud.gameObject.SetActive(false);
            return;
        }
        if (page != null)
        {
            if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape)) ClosePage();
            return;
        }
        if (Time.timeScale == 0) return;
        var run = gm.survival;
        if (Input.GetKeyDown(KeyCode.J)) { ShowPage(false); return; }
        if (Time.time > noticeUntil && notice.text.Length > 0) notice.text = "";

        bool hunted = EnemyPatrol.totalChasingEnemies > 0;
        bool steady = !hunted && player.Resting && Input.GetKey(KeyCode.R);
        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (!run.CanSignal(gm.currentDay)) Notify(V("Nam không thể giúp lúc này.","Nam can’t help right now.","Nam no puede ayudarte ahora."));
            else if (EnemyPatrol.SignalNam(transform.position, run.trust))
            {
                run.lastSignalDay = gm.currentDay;
                run.Adjust(-8);
                if (SaveManager.instance != null) SaveManager.instance.AutoSaveGameData();
                Notify(V("Nam vừa gây tiếng động ở đầu hành lang. Tranh thủ đi!","Nam made a noise down the hall. Go!","Nam ha hecho ruido en el pasillo. ¡Corre!"));
            }
            else Notify(V("Không có lính tuần tra phù hợp ở gần. Vẫn còn lượt gọi Nam.","No guards nearby. You can still call Nam.","No hay guardias cerca. Aún puedes llamar a Nam."));
        }

        float distance = EnemyPatrol.NearestDistance(transform.position);
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + 1;
            if (hunted) run.Adjust(3);
            else if (steady && run.stress > 12) run.Adjust(-Mathf.Min(4, run.stress - 12));
            else if (distance < 4f) run.Adjust(1);
        }
        if (Time.time >= nextPulse && (distance < 8 || hunted || run.stress >= 60))
        {
            float urgency = hunted ? 1 : Mathf.Max(run.stress * .007f, Mathf.InverseLerp(9, 1, distance));
            nextPulse = Time.time + Mathf.Lerp(.95f, .43f, urgency);
            pulse.PlayOneShot(heartbeat, .14f + .35f * urgency);
        }
        if (run.stress >= 70 && Time.time >= nextWhisper && Time.time >= noticeUntil && !steady)
        {
            nextWhisper = Time.time + Random.Range(19, 33);
            pulse.PlayOneShot(ringing, .45f);
            Notify(Echo(whisperIndex++ % 3));
        }
        if (lastDay!=gm.currentDay || lastLang!=Index || lastStress != run.stress || lastSuspicion != run.suspicion)
        {
            lastStress = run.stress;
            lastSuspicion = run.suspicion;
            lastDay=gm.currentDay;
            lastLang=Index;
            status.text=V("ĐÊM","NIGHT","NOCHE")+$" 0{gm.currentDay}     "+V("CĂNG THẲNG","STRESS","ESTRÉS")+
                $" {run.stress}     "+V("NGHI NGỜ","SUSPICION","SOSPECHA")+$" {run.suspicion}";
            status.color = run.stress >= 70 ? new Color32(255, 145, 124, 255) : SurvivalUI.Gold;
        }
        string hint = hunted ? V("Đang bị đuổi   /   Rẽ khuất tầm nhìn","Chased   /   Break line of sight","Te persiguen   /   Busca cobertura") :
            steady ? V("Đang thở chậm…","Steadying breath…","Respirando despacio…") : run.CanSignal(gm.currentDay) ?
            V("[J] Nhật ký     [Q] Gọi Nam     [Ctrl + R] Thở chậm","[J] Journal    [Q] Call Nam    [Ctrl + R] Breathe","[J] Diario    [Q] Llamar a Nam    [Ctrl + R] Respirar") : V("[J] Nhật ký     [Tab] Túi đồ     [Ctrl + R] Thở chậm","[J] Journal    [Tab] Bag    [Ctrl + R] Breathe","[J] Diario    [Tab] Bolsa    [Ctrl + R] Respirar");
        if (lastPrompt != hint) prompt.text = lastPrompt = hint;
    }

    public void ShowPage(bool messages)
    {
        var run = gm.survival;
        Time.timeScale = 0;
        pulse.Stop();
        if (page != null) Destroy(page);
        string title = messages ? V("Ba tin nhắn chưa đọc","Three unread messages","Tres mensajes sin leer") : V("Nhật ký đêm ","Night journal ","Diario de noche ")+gm.currentDay;
        string heading = messages ? V("ĐIỆN THOẠI    /    MẸ","PHONE    /    MUM","TELÉFONO    /    MAMÁ") :
            $"SỔ TAY    /    DỤNG CỤ {gm.ToolCount}/4    •    BẰNG CHỨNG {run.Evidence}/3    •    LÒNG TIN {run.trust}/2";
        if(!messages && Index!=0)heading=V("",$"TOOLS {gm.ToolCount}/4    •    EVIDENCE {run.Evidence}/3    •    TRUST {run.trust}/2",
            $"OBJETOS {gm.ToolCount}/4    •    PRUEBAS {run.Evidence}/3    •    CONFIANZA {run.trust}/2");
        if(!messages)title+="     /     "+run.WestNote(gm.currentDay);
        page = SurvivalUI.Show(font, heading, title,
            messages ? SurvivalState.Messages : run.Journal(gm.currentDay),
            V("Gấp lại    [J]","Close    [J]","Cerrar    [J]"), ClosePage, run.phone ? (messages ? V("Nhật ký","Journal","Diario") : V("Tin nhắn của mẹ","Mum’s messages","Mensajes de mamá")) : null,
            () => ShowPage(!messages));
    }

    void ClosePage()
    {
        if (page != null) Destroy(page);
        page = null;
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDestroy()
    {
        if (heartbeat != null) Destroy(heartbeat);
        if (ringing != null) Destroy(ringing);
        if (hud != null) Destroy(hud.gameObject);
    }
}
