using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static SurvivalUI;

// Shared by the title and pause screens. Keep edits local until the player applies them.
public sealed class SettingsMenu : MonoBehaviour
{
    const string Width="TGV.Width",Height="TGV.Height",Fullscreen="TGV.Fullscreen";
    static readonly string[] Names={"Tiếng Việt","English","Español"};
    readonly List<Vector2Int> modes=new List<Vector2Int>();
    readonly TMP_Text[] labels=new TMP_Text[8], values=new TMP_Text[8];
    TMP_Text heading,apply,back;
    int language,size,volume,sensitivity;
    bool fullscreen,subs,calm,voice,displayEdited;
    float savedVolume;
    Action onApply;
    public static bool Showing {get;private set;}
    public static int ClosedFrame {get;private set;}=-1;
    string T(string vi,string en,string es)=>language==1?en:language==2?es:vi;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        Showing=false;
        ClosedFrame=-1;
        AudioListener.volume=PlayerPrefs.GetFloat("MasterVolume",1);
        if(!Application.isEditor && PlayerPrefs.HasKey(Width))
            DisplayMode(PlayerPrefs.GetInt(Width),PlayerPrefs.GetInt(Height),PlayerPrefs.GetInt(Fullscreen)!=0);
    }

    static void DisplayMode(int w,int h,bool full)
    {
        if(!Application.isEditor && w>=640 && h>=360)
            Screen.SetResolution(w,h,full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
    }

    public static void Set(Button button,string caption)
    {
        if(!button)return;
        var tmp=button.GetComponentInChildren<TMP_Text>(true);
        if(tmp)tmp.text=caption;
    }

    public static SettingsMenu Open(TMP_FontAsset font,Action applied)
    {
        var root=CanvasRoot("TGV / Settings",1200);
        var menu=root.gameObject.AddComponent<SettingsMenu>();
        menu.onApply=applied;
        menu.Create(root,font);
        if(Application.isPlaying)Showing=true;
        return menu;
    }

    void Create(RectTransform root,TMP_FontAsset font)
    {
        language=GameLanguage.Index;
        savedVolume=AudioListener.volume;
        volume=Mathf.RoundToInt(savedVolume*100);
        sensitivity=Mathf.RoundToInt(PlayerPrefs.GetFloat("MouseSensitivity",300));
        subs=GameLanguage.Subtitles;
        calm=GameLanguage.ReduceMotion;
        voice=Narration.Enabled;
        fullscreen=PlayerPrefs.GetInt(Fullscreen,Screen.fullScreen?1:0)==1;
        void Add(int x,int y)
        {
            Vector2Int pair=new Vector2Int(x,y);
            if(!modes.Contains(pair))modes.Add(pair);
        }
        Add(1024,768); Add(1280,720); Add(1280,800); Add(1366,768); Add(1440,900); Add(1600,900); Add(1920,1080);
        foreach(var r in Screen.resolutions)if(r.width>=960 && r.height>=540)Add(r.width,r.height);
        var current=new Vector2Int(PlayerPrefs.GetInt(Width,Screen.width),PlayerPrefs.GetInt(Height,Screen.height));
        Add(current.x,current.y);
        modes.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
        size=modes.IndexOf(current);

        Panel(root,"Shade",new Color(.008f,.025f,.044f,.93f),0,0,1,1).raycastTarget=true;
        var box=Panel(root,"Safe area",Ink,0,0,1,1).rectTransform;
        var fit=box.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=16/9f;
        var card=Panel(box,"Options",new Color32(17,32,39,255),.164f,.053f,.672f,.894f).transform;
        Panel(card,"Line",Gold,.05f,.829f,.9f,.003f);
        heading=Label(card,font,55,.05f,.837f,.61f,.133f);
        heading.fontStyle=FontStyles.Bold;
        var brand=Label(card,font,20,.674f,.846f,.276f,.106f,"TAM GIÁC VÀNG    /    01");
        brand.alignment=TextAlignmentOptions.MidlineRight;
        brand.color=Gold;
        for(int i=0;i<labels.Length;i++)
        {
            int field=i;
            float y=.737f-.081f*i;
            var row=Panel(card,"Row "+i,new Color32(23,43,50,255),.05f,y,.9f,.073f).transform;
            labels[i]=Label(row,font,27,.023f,.046f,.47f,.91f);
            values[i]=Label(row,font,26,.595f,.046f,.301f,.91f);
            values[i].alignment=TextAlignmentOptions.Center;
            values[i].color=i==0?Gold:new Color32(163,228,212,255);
            FilmPlayer.ActionButton(row,font,"<",.52f,.057f,.073f,.886f,()=>Adjust(field,-1));
            FilmPlayer.ActionButton(row,font,">",.899f,.057f,.073f,.886f,()=>Adjust(field,1));
        }
        back=FilmPlayer.ActionButton(card,font,"",.05f,.045f,.315f,.093f,()=>Close(false)).GetComponentInChildren<TMP_Text>();
        apply=FilmPlayer.ActionButton(card,font,"",.635f,.045f,.315f,.093f,()=>Close(true)).GetComponentInChildren<TMP_Text>();
        apply.color=Gold;
        Refresh();
    }

    void Refresh()
    {
        heading.text=T("CÀI ĐẶT","SETTINGS","AJUSTES");
        labels[0].text=T("Ngôn ngữ","Language","Idioma");
        labels[1].text=T("Chế độ màn hình","Display mode","Modo de pantalla");
        labels[2].text=T("Độ phân giải","Resolution","Resolución");
        labels[3].text=T("Âm lượng","Master volume","Volumen general");
        labels[4].text=T("Độ nhạy chuột","Mouse sensitivity","Sensibilidad del ratón");
        labels[5].text=T("Phụ đề phim","Film subtitles","Subtítulos de vídeo");
        labels[6].text=T("Giảm rung camera","Reduce camera motion","Reducir movimiento");
        labels[7].text=T("Đọc thoại tiếng Việt","Vietnamese narration","Narración en vietnamita");
        values[0].text=Names[language];
        values[1].text=fullscreen?T("Toàn màn hình","Fullscreen","Pantalla completa"):T("Cửa sổ","Windowed","Ventana");
        values[2].text=$"{modes[size].x} x {modes[size].y}";
        values[3].text=volume+" %";
        values[4].text=sensitivity.ToString();
        string Toggle(bool value)=>value?T("Bật","On","Sí"):T("Tắt","Off","No");
        values[5].text=Toggle(subs);
        values[6].text=Toggle(calm);
        values[7].text=language==0?Toggle(voice):T("","Vietnamese only","Solo en vietnamita");
        apply.text=T("Áp dụng","Apply","Aplicar");
        back.text=T("Hủy","Cancel","Cancelar")+"  [ESC]";
    }

    void Adjust(int i,int step)
    {
        switch(i)
        {
            case 0: language=(language+step+Names.Length)%Names.Length;break;
            case 1: fullscreen=!fullscreen;displayEdited=true;break;
            case 2: size=(size+step+modes.Count)%modes.Count;displayEdited=true;break;
            case 3: volume=Mathf.Clamp(volume+step*5,0,100);AudioListener.volume=volume/100f;break;
            case 4: sensitivity=Mathf.Clamp(sensitivity+25*step,50,1000);break;
            case 5: subs=!subs;break;
            case 6: calm=!calm;break;
            case 7: if(language==0)voice=!voice;break;
        }
        Refresh();
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))Close(false);
    }
    void OnDestroy(){if(Application.isPlaying)Showing=false;}
    void Close(bool commit)
    {
        if(commit)
        {
            PlayerPrefs.SetInt("TGV.Language",language);
            PlayerPrefs.SetInt("TGV.ReduceMotion",calm?1:0);
            PlayerPrefs.SetInt(Narration.Key,voice?1:0);
            PlayerPrefs.SetInt("TGV.Subtitles",subs?1:0);
            PlayerPrefs.SetFloat("MasterVolume",volume/100f);
            PlayerPrefs.SetFloat("MouseSensitivity",sensitivity);
            if(displayEdited)
            {
                var mode=modes[size];
                PlayerPrefs.SetInt(Width,mode.x);
                PlayerPrefs.SetInt(Height,mode.y);
                PlayerPrefs.SetInt(Fullscreen,fullscreen?1:0);
                DisplayMode(mode.x,mode.y,fullscreen);
            }
            PlayerPrefs.Save();
            onApply?.Invoke();
        }
        else AudioListener.volume=savedVolume;
        ClosedFrame=Time.frameCount;
        Showing=false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
