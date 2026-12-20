using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static GameLanguage;
using static SurvivalUI;

// One camera, one render target. All overlays are anchored inside the same 16:9 frame.
public sealed class FilmPlayer : MonoBehaviour
{
    static FilmPlayer active;
    public static bool Running => active!=null;
    FilmStage stage;
    AudioClip pulse;
    bool skip;
    bool decided;

    public static IEnumerator Play(FilmId id,TMP_FontAsset font,System.Action menu=null,System.Action retry=null)
    {
        var root=CanvasRoot("TGV / "+id,1400);
        var player=root.gameObject.AddComponent<FilmPlayer>();
        active=player;
        yield return player.Run(root,id,font,menu,retry);
        root.gameObject.SetActive(false);
        Destroy(root.gameObject);
        if(active==player)active=null;
    }

    void OnDestroy()
    {
        if(active==this)active=null;
        stage?.Dispose();
        if(pulse) Destroy(pulse);
    }

    static TextMeshProUGUI Caption(Transform parent,TMP_FontAsset font,float pts,float y,float h,string text)
    {
        var txt=Label(parent,font,pts,.035f,y,.93f,h,text);
        txt.alignment=TextAlignmentOptions.Center;
        return txt;
    }

    public static Button ActionButton(Transform parent,TMP_FontAsset font,string caption,float x,float y,float w,float h,UnityEngine.Events.UnityAction click)
    {
        var image=Panel(parent,"Action",Color.white,x,y,w,h);
        image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();
        button.targetGraphic=image;
        var colors=button.colors;
        colors.normalColor=new Color32(32,55,59,247);
        colors.highlightedColor=colors.selectedColor=new Color32(47,106,103,255);
        colors.pressedColor=new Color32(130,92,47,255);
        button.colors=colors;
        Caption(image.transform,font,24,0,1,caption);
        button.onClick.AddListener(click);
        return button;
    }

    AudioSource Pulse()
    {
        const int sampleRate=24000;
        pulse=AudioClip.Create("Pulse",sampleRate,1,sampleRate,false);
        var data=new float[sampleRate];
        for(int i=0;i<data.Length;i++)
        {
            float t=i/(float)sampleRate;
            float x=t>.24f?t-.24f:t;
            data[i]=Mathf.Sin(2*Mathf.PI*(80-60*x)*x)*Mathf.Exp(-x*20)*Mathf.Min(1,x*100)*(t>.24f?.19f:.32f);
        }
        pulse.SetData(data,0);
        var audio=gameObject.AddComponent<AudioSource>();
        audio.loop=true;
        audio.clip=pulse;
        audio.Play();
        return audio;
    }

    IEnumerator Run(RectTransform root,FilmId id,TMP_FontAsset font,System.Action menu,System.Action retry)
    {
        var story=new Film(id);
        var speech=Narration.Create(gameObject);
        bool ending=story.Ending;
        var backdrop=Panel(root,"Letterbox",Color.black,0,0,1,1);
        backdrop.raycastTarget=true;
        var frame=Panel(root,"Scope",Color.black,0,0,1,1).rectTransform;
        var fit=frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=16f/9;
        var bus=id==FilmId.Bus?FindFirstObjectByType<BusEventManager>():null;
        bool live=bus && bus.playerCamera;
        if(live)
        {
            backdrop.color=Color.clear;
            frame.GetComponent<Image>().color=Color.clear;
        }
        else
        {
            stage=new FilmStage(story,Mathf.Clamp(Screen.width/16*16,960,1920));
            var image=new GameObject("Reel",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(frame,false);
            image.rectTransform.anchorMin=Vector2.zero;
            image.rectTransform.anchorMax=Vector2.one;
            image.rectTransform.sizeDelta=Vector2.zero;
            image.texture=stage.texture;
        }
        var fade=Panel(live?root:frame,"Blackout",Color.black,0,0,1,1);
        if(live)fade.transform.SetSiblingIndex(frame.GetSiblingIndex());
        var track=Panel(frame,"Captions",new Color(.014f,.039f,.059f,.89f),0,0,1,.15f);
        var sub=Caption(track.transform,font,34,.07f,.86f,"");
        track.gameObject.SetActive(Subtitles);
        var progress=Panel(frame,"Time",Gold,0,0,1,.004f);
        var tag=Panel(frame,"Location",Ink,.032f,.881f,.32f,.069f);
        Panel(tag.transform,"Mark",Gold,0,0,.012f,1);
        Caption(tag.transform,font,23,0,1,story.title).color=Gold;
        tag.gameObject.SetActive(!ending && id!=FilmId.Bus);
        var title=Caption(frame,font,77,.402f,.176f,story.title);
        title.fontStyle=FontStyles.Bold;
        title.color=Gold;
        title.gameObject.SetActive(false);
        var next=ActionButton(frame,font,V("Bỏ qua","Skip","Saltar")+"   [SPACE]",.788f,.881f,.182f,.069f,()=>skip=true);
        var sound=id==FilmId.Bus || id==FilmId.Death || id==FilmId.RiotLoss ? Pulse():null;
        Cursor.visible=true;
        Cursor.lockState=CursorLockMode.None;
        int last=-1;
        float t=0;
        while(t<story.Length)
        {
            if(skip || (t>.24f && Input.GetKeyDown(KeyCode.Space)))break;
            if(live)bus.SampleBlackout(t);
            else stage.Sample(t);
            int shot=live?Mathf.Min(2,(int)(t/Film.Beat)):stage.Shot;
            if(last!=shot)
            {
                last=shot;
                sub.text=story.lines[last];
                Narration.Say(speech,id.ToString()+last,Film.Beat-.12f);
            }
            fade.color=new Color(0,0,0,live?FilmStage.Blackout(t):stage.Fade);
            if(id==FilmId.Bus)
            {
                title.gameObject.SetActive(t>9.22f);
                sound.pitch=1.16f-.051f*t;
            }
            progress.rectTransform.anchorMax=new Vector2(t/story.Length,.004f);
            yield return null;
            t+=Time.unscaledDeltaTime;
        }
        speech.Stop();
        if(sound)sound.Stop();
        if(!ending)yield break;
        stage.Sample(story.Length);
        yield return new WaitForEndOfFrame();
        stage.camera.enabled=false;
        fade.color=new Color(0,0,0,.54f);
        next.gameObject.SetActive(false);
        track.gameObject.SetActive(false);
        progress.gameObject.SetActive(false);
        title.gameObject.SetActive(true);
        int unlocked=0;
        foreach(EndingType route in System.Enum.GetValues(typeof(EndingType)))
            if(route!=EndingType.None && PlayerPrefs.GetInt("Ending_"+route)==1)unlocked++;
        string count=V("KẾT THÚC ĐÃ MỞ","ENDINGS FOUND","FINALES DESBLOQUEADOS");
        Caption(frame,font,26,.59f,.08f,id==FilmId.Refuse?V("ĐOẠN KẾT SỚM","EARLY ENDING","FINAL ANTICIPADO"):$"{count}     {unlocked} / 10");
        Panel(frame,"Rule",Gold,.453f,.388f,.094f,.004f);
        void Choose(System.Action action)
        {
            if(decided)return;
            decided=true;
            action?.Invoke();
        }
        ActionButton(frame,font,V("Về menu","Main menu","Menú principal"),retry==null?.38f:.246f,.174f,.24f,.089f,()=>Choose(menu));
        if(retry!=null)ActionButton(frame,font,id==FilmId.Refuse?V("Chọn lại","Choose again","Elegir de nuevo"):V("Chơi lại ngày này","Retry day","Repetir el día"),.514f,.174f,.24f,.089f,()=>Choose(retry));
        while(!decided)yield return null;
    }
}
