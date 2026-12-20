using static GameLanguage;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

[System.Serializable]
public class ScamRound
{
    public string victimMessage;
    [TextArea(2, 3)]
    public string scriptToType;
    public float timeLimit;

    [Header("Cản trở (Pop-up)")]
    public bool hasDistraction;
    public string distractionMessage;
}

public class ScamMinigame : MonoBehaviour
{
    [Header("Giao diện Điện thoại (CƠ BẢN)")]
    public GameObject phonePanel;
    public RectTransform phoneScreenRect;
    public TextMeshProUGUI chatHistoryText;

    public GameObject playerChatBubble;
    public TextMeshProUGUI typingAreaText;
    public Slider timerSlider;

    [Header("Giao diện Điện thoại (MESSENGER)")]
    public Image headerAvatarImage;
    public Image chatAvatarImage;
    public TextMeshProUGUI victimNameText;
    public Button btnBlockVictim;

    [Header("Giao diện Pop-up Cản trở")]
    public GameObject distractionPanel;
    public TextMeshProUGUI distractionText;
    public Button closeDistractionButton;

    [Header("--- HIỆU ỨNG CĂNG THẲNG (THEME) ---")]
    public Image dangerVignette;
    public AudioSource bgmSource;
    public AudioClip bgmOfficeIdle;
    public AudioClip bgmNormal;
    public AudioClip tickTockSound;
    public AudioClip errorKeystrokeSound;

    [Header("Âm thanh (Audio)")]
    public AudioSource audioSource;
    public AudioClip typingSound;
    public AudioClip waitingSound;
    public AudioClip messageSound;
    public AudioClip shockSound;

    [Header("Phần thưởng / Hình phạt")]
    public float maxMoneyReward = 10000f;
    public float bossBonus = 5000f;
    public int karmaPenalty = 20;
    public int shockDamage = 30;

    [Header("--- CÔNG CỤ DEV ---")]
    public Button btnHiddenSkip;
    public Button btnHiddenFail;

    internal enum Stage { Off, Extension, Reply, Choose, Ready, Typing, Boss, Tuning, Call, Feedback, Report }
    public static bool Active {get;private set;}
    public static int ClosedFrame {get;private set;}=-1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetDesk(){Active=false;ClosedFrame=-1;}
    internal Stage Mode {get;private set;}
    internal int Round {get;private set;}
    internal int Count=>call?5:rounds.Length;
    internal int Index {get;private set;}
    internal bool InBand=>Mathf.Abs(needle-band)<width*.5f;
    internal int RightOption {get;private set;}
    internal string Target=>rounds[Round].scriptToType;
    internal string Errors=>errors;
    internal ShiftDesk Desk {get;private set;}
    ScamRound[] rounds;
    ShiftCall exchange;
    bool call,troll,interrupted;
    int best,bonusSeconds;
    string customer;
    Sprite photo;
    TMP_FontAsset deskFont;
    int wins,fails,hits,pressed,streak,story,frame;
    float duration,remaining,delay,autoTimer,needle,band,width,award;
    string errors="",question;
    AudioClip dial,good,bad;
    AudioSource speech;

    void Start()
    {
        if(phonePanel)phonePanel.SetActive(false);
        if(distractionPanel)distractionPanel.SetActive(false);
        if(btnBlockVictim)btnBlockVictim.gameObject.SetActive(false);
        if(dangerVignette)dangerVignette.color=Color.clear;
        if(!audioSource)audioSource=gameObject.AddComponent<AudioSource>();
        dial=Tone(440,480,.34f);good=Tone(660,880,.14f);bad=Tone(158,132,.18f);
        Music(bgmOfficeIdle);
    }
    static AudioClip Tone(float low,float high,float duration)
    {
        const int hz=22050;
        float[] samples=new float[(int)(hz*duration)];
        for(int i=0;i<samples.Length;i++)
        {
            float t=(float)i/hz;
            samples[i]=.105f*(Mathf.Sin(t*low*2*Mathf.PI)+Mathf.Sin(t*high*2*Mathf.PI))*Mathf.Clamp01(Mathf.Min(t,duration-t)*70);
        }
        var sound=AudioClip.Create("Tổng đài",samples.Length,1,hz,false);sound.SetData(samples,0);
        return sound;
    }
    void Music(AudioClip clip)
    {
        if(!bgmSource)return;
        if(!clip){bgmSource.Stop();return;}
        if(bgmSource.clip==clip && bgmSource.isPlaying)return;
        bgmSource.clip=clip;bgmSource.loop=true;bgmSource.Play();
    }
    void Play(AudioClip clip,float volume=1f){if(audioSource && clip)audioSource.PlayOneShot(clip,volume);}
    void OnDestroy()
    {
        Active=false;
        Desk?.Dispose();
        if(good)Destroy(good);
        if(bad)Destroy(bad);
        if(dial)Destroy(dial);
    }
    void Change(Stage next,float seconds=0)
    {
        Mode=next;frame=Time.frameCount;duration=remaining=seconds;
    }
    string Header=>call?V("CUỘC GỌI","VOICE CALL","LLAMADA"):V("TIN NHẮN","MESSAGES","MENSAJES");
    string Reward=>V("THƯỞNG TỐI ĐA","TOP PAYOUT","PREMIO MÁXIMO")+"\n"+(maxMoneyReward+bossBonus).ToString("N0")+" VNĐ";
    string Topic=>story==2?V("BÁO THỨC TRỄ","LATE ALARM","ALARMA TARDÍA"):
        story==3?V("HỘP CƠM RỖNG","EMPTY LUNCH BOX","FIAMBRERA VACÍA"):story==0?V("WI-FI ĐUỔI MUỖI","MOSQUITO WI-FI","WIFI ANTIMOSQUITOS"):V("BẢO HÀNH GIẤC MƠ","DREAM WARRANTY","GARANTÍA DE SUEÑOS");
    public void StartMiniGame(ScamRound[] roundsData,string vName,Sprite vAvatar=null,bool isTroll=false)
    {
        if(Mode!=Stage.Off)return;
        Active=true;
        rounds=System.Array.FindAll(roundsData??System.Array.Empty<ScamRound>(),r=>r!=null&&!string.IsNullOrEmpty(r.scriptToType));
        Round=wins=fails=hits=pressed=streak=Index=0;
        award=0;errors="";troll=isTroll;call=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        var font=typingAreaText?typingAreaText.font:chatHistoryText?chatHistoryText.font:null;
        Music(bgmNormal);
        best=bonusSeconds=0;
        customer=vName;photo=vAvatar;deskFont=font;
        var gm=GameManager.instance;
        if(gm && gm.currentDay==4 && gm.currentPhase==GamePhase.Afternoon &&
            gm.survival.Decided(3) && gm.survival.extension07==0)
        {
            var run=gm.survival;
            Change(Stage.Extension);
            Desk=new ShiftDesk(font,V("Nam “Bao Cơm”","Nam “Free Lunch”","Nam “Menú Gratis”"),null,Pick,Letter);
            Play(dial);
            speech=Narration.Create(gameObject);
            Narration.Say(speech,run.savedNam?"NamHello":"NamAlone");
            Desk.Status(V("MÁY LẺ 07","EXTENSION 07","EXTENSIÓN 07"),V("NỘI BỘ","INTERNAL","INTERNA"),
                run.savedNam?V("Căng tin hôm nay có hai món. Trứng chiên… với trứng chiên lật mặt. Cậu ăn gì?",
                    "Two specials today. Fried egg… and the other side of the egg. Which one?",
                    "Hay dos platos. Huevo frito… y el otro lado del huevo. ¿Cuál quieres?"):
                  V("Họ lấy chìa khóa trong hộp cơm. Chỗ đó… tớ chỉ kể với mỗi cậu.",
                    "They found the key in my lunch box. You were the only one I told.",
                    "Hallaron la llave en mi fiambrera. Solo te lo dije a ti."),
                V("Có tiếng giày của sếp. Nói tiếp sẽ tăng nghi ngờ.","Footsteps behind you. Talking raises suspicion.","Se oyen pasos. Hablar levanta sospechas."),
                V("Không tốn lượt","Free call","Sin coste"));
            Desk.Menu(run.savedNam?V("Để tớ một suất. Tối gặp đâu?","Save me one. Where do we meet?","Guárdame uno. ¿Dónde nos vemos?"):
                V("Ừ, tớ đã khai. Tớ xin lỗi.","I told them. I’m sorry.","Fui yo. Perdona."),
                V("Gác máy trước khi sếp tới.","Hang up before the boss arrives.","Colgar antes de que llegue el jefe."));
            return;
        }
        ChooseChannel();
    }
    void Reply(bool listen)
    {
        var run=GameManager.instance.survival;
        if(!run.TakeCall(listen))return;
        Change(Stage.Reply);
        SaveManager.instance?.AutoSaveGameData();
        Play(listen?good:bad);
        if(listen)Narration.Say(speech,run.HasPartner?"NamMeet":"NamBye");
        else speech.Stop();
        Desk.Status(V("MÁY LẺ 07","EXTENSION 07","EXTENSIÓN 07"),V("CÁNH TÂY","WEST WING","ALA OESTE"),
            run.HasPartner?V("Cửa kho 03. Tớ dụ bảo vệ đi mua cơm. Ba giây thôi, ông ấy ăn nhanh lắm!",
                "Store 03. I’ll distract the guard with lunch. Three seconds. He eats fast!",
                "Almacén 03. Lo distraigo con comida. ¡Solo tres segundos, come rápido!"):
            listen?V("Phần cơm của cậu vẫn ở trên bàn. Tối nay… cậu tự đi nhé.",
                "Your dinner is on the table. Tonight… you’re on your own.",
                "Tu cena está en la mesa. Esta noche… ve por tu cuenta."):
                V("Bạn gác máy. Đêm nay phải tự canh đèn pin ở cửa kho.",
                "You hang up. Watch the flashlight on your own tonight.",
                "Cuelgas. Vigila la linterna sin ayuda esta noche."),
            V("Đêm 4   /   Thang hàng > Cánh Tây > Kho 03","Night 4   /   Freight lift > West wing > Store 03","Noche 4   /   Montacargas > Ala oeste > Almacén 03"),
            listen?V("Nghi ngờ +5","Suspicion +5","Sospecha +5"):V("An toàn","Safe","A salvo"));
        Desk.Menu(V("Trở lại ca trực    [Enter]","Back to work    [Enter]","Volver al trabajo    [Enter]"));
    }
    void ChooseChannel()
    {
        Desk?.Dispose();
        if(speech){speech.Stop();Destroy(speech);speech=null;}
        Desk=new ShiftDesk(deskFont,customer,photo,Pick,Letter);
        Change(Stage.Choose);
        Desk.Status(V("CHỌN KÊNH","CHOOSE A CHANNEL","ELIGE UN CANAL"),V("CHỜ KẾT NỐI","STANDBY","EN ESPERA"),
            V("Sếp vừa đặt tai nghe lên bàn. Ca này cậu muốn dùng bàn phím hay thử gọi?","There's a headset on your desk. Type or call?","Tienes auriculares. ¿Escribes o llamas?"),
            V("Bấm 1 hoặc 2  /  Có thể chọn bằng chuột","Press 1 or 2  /  Click to choose","Pulsa 1 o 2  /  Haz clic para elegir"),Reward);
        Desk.Menu(troll?V("Tin nhắn   /   Xem màn troll","Messages   /   Prank","Mensajes   /   Broma"):V("Nhắn tin   /   Gõ theo mẫu","Messages   /   Type the line","Mensajes   /   Copia la frase"),
            V("Gọi điện   /   Bắt sóng và đối đáp","Call   /   Tune in and answer","Llamada   /   Conecta y responde"));
        if(rounds.Length==0)StartCall();
    }
    void Update()
    {
        if(Mode==Stage.Off || Time.timeScale<=0)return;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        Desk.Pulse();
        if(frame==Time.frameCount)return;
        float dt=Time.deltaTime;
        if(!CityTour.Active)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(Input.GetKeyDown(KeyCode.F9)){CheatSkipMinigame();return;}
            if(Input.GetKeyDown(KeyCode.F10)){CheatFailMinigame();return;}
#endif
            if(Mode==Stage.Call || Mode==Stage.Choose || Mode==Stage.Extension)
            {
                for(int n=0;n<3;n++)
                    if(Input.GetKeyDown(KeyCode.Alpha1+n)||Input.GetKeyDown(KeyCode.Keypad1+n)){Pick(n);return;}
            }
            if((Mode==Stage.Reply || Mode==Stage.Report || Mode==Stage.Tuning || Mode==Stage.Boss) &&
               (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)||
                (Mode!=Stage.Tuning && (Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1)))||
                Mode==Stage.Boss && Input.GetKeyDown(KeyCode.Escape))){Pick(0);return;}
        }
        if(Mode is Stage.Boss or Stage.Report or Stage.Choose or Stage.Extension or Stage.Reply)return;
        if(Mode==Stage.Typing && troll)
        {
            autoTimer-=dt;
            if(autoTimer<=0){autoTimer=.058f;Type(Target[Index]);}
            return;
        }
        float old=remaining;
        remaining-=dt;
        if(Mode==Stage.Ready || Mode==Stage.Feedback)
        {
            if(remaining>0)return;
            if(Mode==Stage.Ready)BeginTyping();
            else Advance();
            return;
        }
        Desk.Tick(remaining,duration);
        if(remaining<=0){Resolve(false,V("Hết giờ!","Time's up!","¡Tiempo!"));return;}
        if(old>3 && remaining<=3)Play(tickTockSound?tickTockSound:bad,.46f);
        if(Mode==Stage.Tuning)
        {
            needle=Mathf.PingPong((duration-remaining)*.78f,1);
            Desk.Tuning(band-width*.5f,width,needle);
            return;
        }
        if(Mode!=Stage.Typing)return;
        if(!interrupted && rounds[Round].hasDistraction && duration-remaining>=delay)
        {
            interrupted=true;
            Mode=Stage.Boss;frame=Time.frameCount;Play(bad);
            Desk.Status(V("SẾP ĐANG NHÌN","BOSS ALERT","EL JEFE TE MIRA"),Header,rounds[Round].distractionMessage,
                V("Đồng hồ đang dừng","Timer paused","Reloj en pausa"),Reward);
            Desk.Menu(V("Rõ, thưa sếp!    [Enter]","Yes, boss!    [Enter]","¡Sí, jefe!    [Enter]"));
            return;
        }
        if(!CityTour.Active)foreach(char input in Input.inputString)
        {
            Letter(input);
            if(Mode!=Stage.Typing)break;
        }
    }
    internal void Pick(int index)
    {
        if(Time.timeScale<=0 || index<0 || index>2 || frame==Time.frameCount)return;
        switch(Mode)
        {
            case Stage.Extension:if(index<2)Reply(index==0);break;
            case Stage.Reply:if(index==0)ChooseChannel();break;
            case Stage.Choose:
                if(index==0)PrepareLine();
                if(index==1)StartCall();
                break;
            case Stage.Boss:CloseDistraction();break;
            case Stage.Tuning:
                if(InBand){Play(good);NextQuestion();}
                else Resolve(false,V("Rè quá, mất một nhịp rồi.","Static! One beat lost.","Interferencias. Pierdes un turno."));
                break;
            case Stage.Call:
                bool ok=index==RightOption;
                Resolve(ok,ok?exchange.reply:V("Ủa alo? Tôi hỏi một đằng, cậu trả lời một nẻo!","Hello? That's not what I asked!","¡Eso no es lo que pregunté!"));
                break;
            case Stage.Report:EndGame(award>0,award);break;
        }
    }
    void PrepareLine()
    {
        Index=0;errors="";interrupted=false;autoTimer=0;
        question=rounds[Round].victimMessage;
        if(fails>0)question=V("Bàn phím hỏng à? ","Broken keyboard? ","¿Teclado roto? ")+question;
        Play(messageSound?messageSound:good);
        Change(Stage.Ready,Round==0?1.6f:.95f);
        Desk.Status(Header,V("ĐANG ĐỌC","READING","LEYENDO"),question,"",Reward);
        Desk.Result("...",V("Chuẩn bị gõ...","Get ready...","Prepárate..."),ShiftDesk.Muted);
        Desk.Rounds(Round,Count,wins);
    }
    float Difficulty=>GameManager.instance?Mathf.Max(.2f,GameManager.instance.typingDifficultyMultiplier):1f;
    void BeginTyping()
    {
        Change(Stage.Typing,Mathf.Max(2,rounds[Round].timeLimit*Difficulty));
        delay=Random.Range(.24f,.55f)*duration;
        DisplayLine();
    }
    void DisplayLine()
    {
        Desk.Status(Header,troll?V("TỰ GÕ","AUTO","AUTO"):V("ĐANG SOẠN","TYPING","ESCRIBIENDO"),question,"",Reward);
        Desk.Rounds(Round,Count,wins);
        if(!troll)Desk.Tick(remaining,duration);
        ShowKeys();
    }
    public void CloseDistraction()
    {
        if(Mode!=Stage.Boss)return;
        Mode=Stage.Typing;frame=Time.frameCount;DisplayLine();
    }
    void ShowKeys()=>Desk.Write(Target,Index,errors,streak,hits,pressed,troll);
    internal void Letter(char c)
    {
        if(Mode!=Stage.Typing || troll || Time.timeScale<=0 || frame==Time.frameCount)return;
        if(c=='\b'){if(errors.Length>0)errors=errors.Substring(0,errors.Length-1);ShowKeys();return;}
        if(!char.IsControl(c))Type(c);
    }
    void Type(char c)
    {
        if(errors.Length>=15)return;
        pressed++;
        if(errors.Length==0 && char.ToLowerInvariant(c)==char.ToLowerInvariant(Target[Index]))
        {
            Index++;hits++;streak++;
            if(!troll)
            {
                best=Mathf.Max(streak,best);
                if(streak%20==0 && bonusSeconds<3)
                {
                    bonusSeconds++;remaining+=1;duration+=1;Play(good,.65f);
                    Desk.Tick(remaining,duration);
                }
            }
            Play(typingSound?typingSound:good,.28f);
        }
        else
        {
            errors+=c;streak=0;Play(errorKeystrokeSound?errorKeystrokeSound:bad,.55f);
        }
        ShowKeys();
        if(Index==Target.Length)Resolve(true,V("Đã gửi!","Sent!","¡Enviado!"));
    }

    void StartCall()
    {
        call=true;
        var gm=GameManager.instance;
        // Rotate all four conversations before repeating, even across day boundaries.
        story=gm?((gm.currentDay-1)*gm.maxAttemptsPerDay+gm.attemptedScamsToday)%4:0;
        Tune();
    }
    void Tune()
    {
        exchange=default;
        Change(Stage.Tuning,7);
        band=Random.Range(.31f,.79f);width=ReduceMotion?.36f:.26f;needle=0;
        Play(dial);
        Desk.Status(Header,V("ĐANG KẾT NỐI","CONNECTING","CONECTANDO"),
            V("Đường dây chập chờn. Bấm Space khi vạch vàng nằm trong vùng xanh.","Press Space when the yellow bar is in the green zone.","Pulsa Espacio cuando la barra amarilla esté en la zona verde."),
            V("Căn đúng nhịp để nối máy.","Time the connection.","Conecta en el momento justo."),Topic);
        Desk.Tuning(band-width*.5f,width,0);
        Desk.Rounds(Round,Count,wins);
    }
    void NextQuestion()
    {
        Change(Stage.Call,Mathf.Clamp(13*Difficulty,9f,20f));
        exchange=ShiftCall.Pick(story,Round);
        RightOption=Random.Range(0,3);
        string[] lines=new string[3];
        lines[RightOption]=exchange.line;
        lines[(RightOption+1)%3]=exchange.joke;
        lines[(RightOption+2)%3]=exchange.other;
        Desk.Status(Header,V("ĐANG GỌI","ON AIR","EN LÍNEA"),exchange.prompt,
            V("Chọn câu hợp lý bằng 1, 2, 3   /   Sai liên tiếp 2 lần sẽ mất kết nối","Choose 1, 2 or 3   /   Two misses in a row end the call","Elige 1, 2 o 3   /   Dos fallos seguidos terminan la llamada"),Topic);
        Desk.Menu(lines);Desk.Rounds(Round,Count,wins);
        Desk.Tick(remaining,duration);
    }
    void Resolve(bool success,string reaction)
    {
        Change(Stage.Feedback,call?1.72f:success?.92f:1.85f);
        if(success){wins++;fails=0;Play(good);}
        else{fails++;streak=0;Play(fails>=2 && shockSound?shockSound:bad);}
        string status=success?V("ĐẠT","OK","BIEN"):V("LỠ NHỊP","MISS","FALLO");
        Desk.Status(Header,status,call?exchange.prompt??Topic:question,"",call?Topic:Reward);
        Desk.Rounds(Round,Count,wins);
        Desk.Result(success?"OK":"!",reaction,success?ShiftDesk.Mint:ShiftDesk.Red);
    }
    void Advance()
    {
        if(++Round>=Count || fails>=2)
        {
            award=fails>=2?0:wins==Count?maxMoneyReward+bossBonus:wins*2>=Count?maxMoneyReward*.5f:0;
            Change(Stage.Report);
            string result=award>0?V("HOÀN THÀNH","COMPLETE","COMPLETADO"):V("MẤT KẾT NỐI","DISCONNECTED","DESCONECTADO");
            string summary=award>0?V("Doanh thu ","Revenue ","Ingresos ")+award.ToString("N0")+" VNĐ":
                V("Sếp vừa gõ vào lưng ghế...  -5 HP","The boss taps your chair...  -5 HP","El jefe golpea tu silla...  -5 HP");
            Desk.Status(result,Header,summary,V("Nhấn Enter để chốt lượt","Press Enter to finish","Pulsa Intro para terminar"),award>0?V("Hoa hồng","Commission","Comisión")+"\n"+(award*(GameManager.instance?GameManager.instance.currentCommissionRate:0)).ToString("N0")+" VNĐ":"-5 HP");
            Desk.Totals(wins,Count,award>0);
            if(!call && !troll)Desk.Stats(best,hits,pressed,bonusSeconds);
            Desk.Menu(call?V("Gác máy    [Enter]","Hang up    [Enter]","Colgar    [Enter]"):V("Chặn và nộp báo cáo    [Enter]","Block and report    [Enter]","Bloquear y enviar    [Enter]"));
            return;
        }
        if(!call)PrepareLine();
        else if(fails==1)Tune();
        else NextQuestion();
    }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void CheatSkipMinigame(){if(Mode!=Stage.Off && Mode!=Stage.Extension && Mode!=Stage.Reply)EndGame(true,maxMoneyReward+bossBonus);}
    public void CheatFailMinigame(){if(Mode==Stage.Typing)Resolve(false,V("Hết giờ!","Time's up!","¡Tiempo!"));}
#endif
    void EndGame(bool success,float earned)
    {
        if(Mode==Stage.Off)return;
        Active=false;ClosedFrame=Time.frameCount;
        Change(Stage.Off);
        Desk?.Dispose();Desk=null;
        Music(bgmOfficeIdle);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        var gm=GameManager.instance;
        if(!gm)return;
        if(!call && !troll && best>=20)SurvivalState.Earn(SurvivalState.Medal.Typist);
        if(!call && !troll)gm.survival.bestStreak=Mathf.Max(gm.survival.bestStreak,best);
        if(success)gm.OnScamSuccess(earned,karmaPenalty);
        else gm.OnScamFail();
    }
}
