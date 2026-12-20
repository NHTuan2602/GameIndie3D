using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static SurvivalUI;
using static GameLanguage;

public sealed class ChaseHUD
{
    readonly RectTransform root,notice,warning,sign;
    readonly RectTransform[] feeds=new RectTransform[3];
    readonly TMP_Text[] victims=new TMP_Text[3];
    readonly float[] lives=new float[3];
    readonly Image[] marks;
    readonly TMP_FontAsset font;
    readonly PursuitManager race;
    readonly TMP_Text scoreLabel,speed,distance,count,headline,detail,button,command,range;
    readonly Image lead,window,alert;
    readonly Transform emblem;
    readonly Camera camera;
    readonly string rider;
    static readonly Color Dark=new Color32(11,26,33,239);
    static readonly Color Light=new Color32(255,239,199,255);
    static readonly Color Teal=new Color32(92,243,204,255);
    static readonly Color Red=new Color32(255,108,64,255);
    static readonly Color Brass=new Color32(249,184,62,255);
    float noticeLeft;
    int lastSpeed=-1,lastDistance=-1;

    RectTransform Box(string name,Vector2 anchor,float x,float y,float w,float h)
    {
        var box=Panel(root,name,Dark,0,0,1,1).rectTransform;
        box.anchorMin=box.anchorMax=box.pivot=anchor;
        box.anchoredPosition=new Vector2(x,y);
        box.sizeDelta=new Vector2(w,h);
        return box;
    }
    TMP_Text Text(Transform parent,float size,float x,float y,float w,float h,string message,Color color,
        TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var tmp=Label(parent,font,size,x,y,w,h,message);
        tmp.color=color;
        tmp.alignment=align;
        tmp.richText=false;
        return tmp;
    }
    static void Brick(Transform parent,float x,float y,float width,float height)
    {
        var icon=Panel(parent,"Đất nung",new Color32(155,52,33,255),x,y,width,height).rectTransform;
        icon.localEulerAngles=Vector3.forward*13;
        Panel(icon,"Mặt",Red,0,.24f,1,.76f);
        Panel(icon,"Gờ",Brass,0,.88f,1,.12f);
        for(int i=0;i<3;i++)Panel(icon,"Lỗ",Dark,.104f+i*.304f,.42f,.16f,.31f);
    }

    public ChaseHUD(TMP_FontAsset face,PursuitManager source)
    {
        font=face;
        race=source;
        camera=Camera.main;
        root=CanvasRoot("TGV / Truy đuổi",460);
        string name=GameManager.instance ? GameManager.instance.playerName : null;
        rider=string.IsNullOrWhiteSpace(name)?V("BẠN","YOU","TÚ"):name;
        var board=Box("Đội bám đuôi",Vector2.up,31,-28,319,96);
        Panel(board,"Viền",Brass,0,0,.017f,1);
        scoreLabel=Text(board,24,.073f,.465f,.55f,.452f,V("ĐÃ HẠ","TAKEDOWNS","BAJAS"),Light,TextAlignmentOptions.MidlineLeft);
        count=Text(board,29,.60f,.444f,.34f,.49f,"",Brass,TextAlignmentOptions.MidlineRight);
        marks=new Image[race.Total];
        float stride=.87f/marks.Length;
        for(int i=0;i<marks.Length;i++)
        {
            marks[i]=Panel(board,"Xe "+i,Dark,.073f+stride*i,.19f,stride-.012f,.136f);
            marks[i].transform.localEulerAngles=Vector3.forward*13;
        }
        Score(0);
        var dash=Box("Tốc độ",Vector2.up,31,-133,319,109);
        Panel(dash,"Strip",Teal,0,0,.017f,1);
        speed=Text(dash,49,.07f,.395f,.35f,.606f,"",Light,TextAlignmentOptions.MidlineLeft);
        Text(dash,21,.433f,.466f,.415f,.32f,"KM/H",Brass,TextAlignmentOptions.MidlineLeft);
        distance=Text(dash,21,.07f,.158f,.872f,.285f,"",Light,TextAlignmentOptions.MidlineLeft);
        Panel(dash,"Rail",new Color32(54,73,81,255),.073f,.082f,.85f,.053f);
        lead=Panel(dash,"Khoảng cách",Teal,.073f,.082f,.85f,.053f);
        for(int i=0;i<3;i++)
        {
            var row=feeds[i]=Box("Lịch sử "+i,Vector2.one,-31,-28-53*i,409,46);
            Panel(row,"Line",Red,.989f,0,.011f,1);
            Text(row,19,.032f,.04f,.345f,.92f,rider,Teal,TextAlignmentOptions.MidlineRight);
            Brick(row,.427f,.252f,.091f,.469f);
            victims[i]=Text(row,19,.575f,.04f,.38f,.92f,"",Light,TextAlignmentOptions.MidlineLeft);
            row.gameObject.SetActive(false);
        }
        notice=Box("Thông báo",new Vector2(.5f,1),0,-51,512,110);
        Panel(notice,"Rule",Brass,0,.965f,1,.035f);
        Panel(notice,"Rule",Brass,.14f,0,.72f,.022f);
        for(int i=0;i<2;i++)
        {
            var tip=Panel(notice,"Tai",Brass,i==0?-.016f:.981f,.421f,.035f,.163f);
            tip.transform.localRotation=Quaternion.Euler(0,0,45);
        }
        emblem=Panel(notice,"Huy hiệu",new Color32(52,49,36,255),.055f,.201f,.124f,.59f).transform;
        Brick(emblem,.148f,.297f,.704f,.386f);
        headline=Text(notice,32,.202f,.426f,.753f,.516f,"",Brass);
        detail=Text(notice,21,.198f,.051f,.765f,.389f,"",Light);
        notice.gameObject.SetActive(false);
        warning=Box("Phản xạ",new Vector2(.5f,0),0,217,522,108);
        alert=Panel(warning,"Phím",Brass,.023f,.135f,.159f,.753f);
        button=Text(alert.transform,55,.035f,.03f,.93f,.94f,"",Dark);
        command=Text(warning,27,.205f,.374f,.756f,.562f,"",Light);
        window=Panel(warning,"Hạn",Brass,.221f,.198f,.73f,.102f);
        warning.gameObject.SetActive(false);
        sign=Box("Dốc",new Vector2(.5f,.5f),0,0,148,44);
        Panel(sign,"Mark",Teal,0,0,1,.075f);
        range=Text(sign,21,.04f,.077f,.92f,.9f,"",Teal);
        sign.gameObject.SetActive(false);
    }
    void Score(int total)
    {
        count.text=total.ToString("00")+" / "+race.Total;
        for(int i=0;i<marks.Length;i++)marks[i].color=i<total?Brass:new Color32(70,84,88,255);
    }
    public void Localize()
    {
        scoreLabel.text=V("ĐÃ HẠ","TAKEDOWNS","BAJAS");
        lastDistance=lastLoad=-1;
        if(race.Dodging)Prompt(race.Hook,race.DodgeDirection);
    }
    public void Visible(bool show)=>root.gameObject.SetActive(show);
    public void Dispose(){if(root)Object.Destroy(root.gameObject);}
    public void Prompt(bool hook,int dir)
    {
        warning.gameObject.SetActive(true);
        notice.gameObject.SetActive(false);
        sign.gameObject.SetActive(false);
        button.text=dir<0?"A":"D";
        window.rectTransform.anchorMax=new Vector2(.221f+.73f*race.WindowLeft,.30f);
        alert.color=hook?Red:Brass;
        command.text=(hook?V("MÓC SƯỜN","HOOK","GANCHO"):V("TẠT ĐẦU","CUT IN","CIERRE"))+"   /   "+
            (dir<0?V("NÉ TRÁI","GO LEFT","IZQUIERDA"):V("NÉ PHẢI","GO RIGHT","DERECHA"));
    }
    public void HidePrompt()=>warning.gameObject.SetActive(false);

    public void Flash(string title,string sub,bool good,float duration=1.5f)
    {
        headline.text=title;
        headline.color=good?Teal:Red;
        detail.text=sub;
        emblem.gameObject.SetActive(false);
        headline.rectTransform.anchorMin=new Vector2(.05f,.426f);
        detail.rectTransform.anchorMin=new Vector2(.05f,.051f);
        noticeLeft=duration;
        notice.gameObject.SetActive(true);
    }
    public void Knock(string victim,int chain,int index)
    {
        Score(index);
        for(int i=2;i>0;i--)
        {
            lives[i]=lives[i-1];
            victims[i].text=victims[i-1].text;
        }
        lives[0]=9;
        victims[0].text=victim;
        string title=chain>=3?V("MƯA GẠCH","BRICK STORM","LLUVIA DE LADRILLOS"):
            chain==2?V("MỘT CẶP GẠCH","DOUBLE HIT","BAJA DOBLE"):
            index==1?V("GẠCH MỞ MÀN","FIRST BRICK","PRIMER LADRILLO"):V("ĐO ĐƯỜNG!","WIPEOUT!","¡AL SUELO!");
        Flash(title,V("Đã hạ  ","Took down  ","Baja  ")+victim+(chain>1?"   x"+chain:""),true,2.15f);
        headline.color=Brass;
        headline.rectTransform.anchorMin=new Vector2(.202f,.426f);
        detail.rectTransform.anchorMin=new Vector2(.198f,.051f);
        emblem.gameObject.SetActive(true);
    }
    int lastLoad=-1;
    public void Tick(float dt,Transform ramp)
    {
        int load=race.Coasting?20:race.Boss?10+race.BossDodges:race.Stones;
        if(lastLoad!=load)
        {
            lastLoad=load;
            scoreLabel.text=race.Coasting?V("ĐÃ THOÁT","CLEAR","A SALVO"):race.Boss?(race.BossDodges==2?V("LÊN DỐC","RAMP","RAMPA"):
                V("SẾP ","BOSS ","JEFE ")+race.BossDodges+"/2"):
                V("GẠCH ","BRICK ","PIEDRA ")+race.Stones+"/2";
        }
        int km=Mathf.RoundToInt(race.player.forwardSpeed*.9f),gap=Mathf.RoundToInt(race.Gap);
        if(lastSpeed!=km){lastSpeed=km;speed.text=km.ToString("00");}
        if(lastDistance!=gap)
        {
            lastDistance=gap;
            distance.text=V("BÁM ĐUÔI","PURSUIT","DISTANCIA")+"     "+gap+" M";
            lead.rectTransform.anchorMax=new Vector2(.073f+.85f*gap/95,.135f);
            lead.color=gap<15?Red:Teal;
        }
        if(noticeLeft>0)
        {
            noticeLeft-=dt;
            notice.localScale=Vector3.one*Mathf.SmoothStep(.79f,1,noticeLeft/.17f);
            if(noticeLeft<=0)notice.gameObject.SetActive(false);
        }
        if(race.Dodging)
        {
            window.rectTransform.anchorMax=new Vector2(.221f+.73f*race.WindowLeft,.30f);
            window.color=race.WindowLeft<.4f?Red:Brass;
        }
        for(int i=0;i<3;i++)
        {
            lives[i]-=dt;
            feeds[i].gameObject.SetActive(lives[i]>0);
        }
        bool show=ramp && race.RampDistance>8 && !race.Dodging;
        sign.gameObject.SetActive(show);
        if(show && camera)
        {
            Vector3 p=camera.WorldToViewportPoint(ramp.position+new Vector3(0,5.4f,10));
            sign.anchorMin=sign.anchorMax=new Vector2(Mathf.Clamp(p.x,.07f,.93f),Mathf.Clamp(p.y+.04f,.29f,.72f));
            range.text=V("DỐC","RAMP","RAMPA")+"  "+Mathf.RoundToInt(race.RampDistance)+" M";
        }
    }
}
