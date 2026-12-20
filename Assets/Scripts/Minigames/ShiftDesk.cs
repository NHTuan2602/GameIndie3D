using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;
using static GameLanguage;
using static SurvivalUI;

// Draw in one 16:9 working area. Keep the layout independent of the old world-space monitor.
internal sealed class ShiftDesk
{
    public static readonly Color Mint=C(0x6ce7bd), GoldKey=C(0xffc363), Red=C(0xff786b), Paper=C(0xfff6d9),
        Muted=C(0xa6baca), Void=C(0x101925), Mid=C(0x1b2b39), Slate=C(0x273e4b);
    public static Color C(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    readonly RectTransform root,face;
    readonly TMP_FontAsset font;
    readonly Image time,progress,window,cursor;
    readonly Image[] trace=new Image[34];
    readonly TMP_Text title,clock,score,contact,incoming,tag,answer,hint,badge,extra;
    readonly RectTransform response,choices,keyboard,waves,connect;
    readonly Button[] options=new Button[3];
    readonly TMP_Text[] captions=new TMP_Text[3];
    readonly Dictionary<char,Image> keys=new();
    readonly Dictionary<char,TMP_Text> glyphs=new();
    readonly DeskPortrait portrait;
    readonly Image picture;
    readonly Action<int> click;
    readonly Action<char> type;
    public readonly List<TMP_Text> labels=new();
    static RectTransform Box(Transform p,Color color,float x,float y,float w,float h)
        =>Panel(p,"",color,x,y,w,h).rectTransform;
    TMP_Text Text(Transform p,string s,int size,Color color,float x,float y,float w,float h,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
    {
        var t=Label(p,font,size,x,y,w,h,s);
        t.color=color;t.alignment=align;t.overflowMode=TextOverflowModes.Ellipsis;
        labels.Add(t);
        return t;
    }
    TMP_Text Center(Transform p,string s,int size,Color color,float x,float y,float w,float h)
        =>Text(p,s,size,color,x,y,w,h,TextAlignmentOptions.Center);
    static Button Press(Image panel,Action pressed)
    {
        panel.raycastTarget=true;
        var b=panel.gameObject.AddComponent<Button>();
        b.targetGraphic=panel;
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        var palette=b.colors;
        palette.highlightedColor=new Color(1.38f,1.35f,1.27f);
        palette.pressedColor=new Color(.84f,.88f,.89f);
        palette.fadeDuration=.06f;
        b.colors=palette;
        b.onClick.AddListener(()=>pressed());
        return b;
    }

    public ShiftDesk(TMP_FontAsset typeface,string name,Sprite avatar,Action<int> choose,Action<char> letter)
    {
        font=typeface;click=choose;type=letter;
        root=CanvasRoot("TGV • Máy trực",670);
        var shade=Panel(root,"Nền",new Color(.018f,.038f,.064f,.96f),0,0,1,1);
        shade.raycastTarget=true;
        var fit=Box(root,Color.clear,0,0,1,1);
        var ratio=fit.gameObject.AddComponent<AspectRatioFitter>();
        ratio.aspectMode=AspectRatioFitter.AspectMode.FitInParent;ratio.aspectRatio=16f/9;
        var rim=Box(fit,C(0x3d5661),.042f,.052f,.916f,.896f);
        face=Box(rim,Void,.002f,.004f,.996f,.992f);
        var top=Box(face,Mid,0,.89f,1,.11f);
        for(int i=0;i<3;i++)Box(top,i==0?Mint:i==1?GoldKey:Red,.023f+.012f*i,.39f,.008f,.17f);
        Text(top,V("MÁY 07","DESK 07","MESA 07"),26,Paper,.071f,.1f,.15f,.8f);
        int day=GameManager.instance?GameManager.instance.currentDay:1;
        Center(top,V("TỔNG ĐÀI","SWITCHBOARD","CENTRALITA")+"    /    "+V("NGÀY ","DAY ","DÍA ")+day.ToString("00"),23,Muted,.25f,.12f,.5f,.76f);
        badge=Text(top,"",22,Mint,.74f,.11f,.23f,.78f,TextAlignmentOptions.MidlineRight);

        var left=Box(face,Mid,.018f,.035f,.246f,.821f);
        Box(left,Mint,0,.989f,1,.011f);
        var photo=Box(left,C(0x355262),.237f,.642f,.526f,.29f);
        picture=Panel(photo,"Ảnh",Color.white,.026f,.026f,.948f,.948f);
        if(!avatar || avatar.name.StartsWith("avatartrang",StringComparison.OrdinalIgnoreCase))
        {
            portrait=new DeskPortrait(name);
            picture.sprite=portrait.Frame(false);
        }
        else picture.sprite=avatar;
        picture.preserveAspect=true;
        for(int i=0;i<4;i++)
        {
            bool right=i%2==1,up=i>=2;
            Box(photo,Mint,right?.83f:0,up?.978f:0,.17f,.022f);
            Box(photo,Mint,right?.978f:0,up?.83f:0,.022f,.17f);
        }
        contact=Center(left,name,31,Paper,.046f,.535f,.908f,.087f);
        score=Center(left,"",22,Muted,.047f,.468f,.906f,.06f);
        Box(left,C(0x334955),.08f,.437f,.84f,.0035f);
        clock=Center(left,"",59,GoldKey,.055f,.283f,.89f,.128f);
        var timer=Box(left,Void,.084f,.241f,.832f,.025f);
        time=Panel(timer,"Thời gian",Mint,0,0,1,1);
        extra=Center(left,"",23,Paper,.061f,.054f,.878f,.148f);

        var board=Box(face,Color.clear,.288f,.035f,.692f,.821f);
        title=Text(board,"",32,Paper,0,.908f,.72f,.092f);
        tag=Text(board,"",21,Mint,.7f,.905f,.3f,.092f,TextAlignmentOptions.MidlineRight);
        var bubble=Box(board,Mid,0,.681f,1,.193f);
        Box(bubble,GoldKey,0,0,.007f,1);
        incoming=Text(bubble,"",30,Paper,.033f,.075f,.938f,.85f);
        response=Box(board,Color.clear,0,.091f,1,.548f);
        answer=Text(response,"",37,Paper,.012f,.644f,.976f,.35f);
        progress=Panel(Box(response,Slate,0,.604f,1,.013f),"Tiến độ",Mint,0,0,1,1);
        keyboard=Box(response,Color.clear,0,0,1,.552f);
        KeyRow("1234567890",.01f,.811f);
        KeyRow("QWERTYUIOP",.01f,.611f);
        KeyRow("ASDFGHJKL",.059f,.411f);
        KeyRow("ZXCVBNM,.",.059f,.211f);
        Key('-',"-",.059f,.011f,.088f);
        Key('%',"%",.158f,.011f,.088f);
        Key(' ',V("KHOẢNG TRẮNG","SPACE","ESPACIO"),.257f,.011f,.428f);
        Key('\b',V("XÓA","BACKSPACE","BORRAR"),.696f,.011f,.243f);

        choices=Box(board,Color.clear,0,.105f,1,.535f);
        waves=Box(choices,Color.clear,0,.842f,1,.136f);
        for(int j=0;j<trace.Length;j++)
            trace[j]=Panel(waves,"Sóng",Mint,(j+.18f)/trace.Length,.25f,.58f/trace.Length,.5f);
        for(int i=0;i<3;i++)
        {
            int n=i;
            var panel=Panel(choices,"Chọn "+(i+1),Slate,0,.56f-.272f*i,1,.231f);
            options[i]=Press(panel,()=>click(n));
            var chip=Box(panel.transform,GoldKey,.014f,.119f,.066f,.762f);
            Center(chip,(i+1).ToString(),29,Void,0,0,1,1);
            captions[i]=Text(panel.transform,"",29,Paper,.106f,.06f,.876f,.88f);
        }
        connect=Box(board,Color.clear,0,.141f,1,.413f);
        var track=Box(connect,Slate,.045f,.429f,.91f,.237f);
        window=Panel(track,"Vùng bắt sóng",C(0x1a9777),.4f,0,.2f,1);
        Center(window.transform,"OK",22,Paper,0,0,1,1);
        cursor=Panel(track,"Kim",GoldKey,0,-.25f,.012f,1.5f);
        var tune=Panel(connect,"Bắt sóng",GoldKey,.278f,.027f,.444f,.231f);
        Press(tune,()=>click(0));
        Center(tune.transform,V("BẮT SÓNG","TUNE IN","CONECTAR")+"   [SPACE]",25,Void,0,0,1,1);
        hint=Center(board,"",22,Muted,.001f,.002f,.998f,.076f);
    }
    void KeyRow(string letters,float x,float y)
    {
        for(int i=0;i<letters.Length;i++)Key(letters[i],letters[i].ToString(),x+i*.099f,y,.088f);
    }
    void Key(char k,string s,float x,float y,float width)
    {
        var panel=Panel(keyboard,"Phím "+s,Slate,x,y,width,.174f);
        keys.Add(k,panel);
        glyphs[k]=Center(panel.transform,s,k==' '||k=='\b'?18:23,Paper,0,0,1,1);
        Press(panel,()=>type(k));
    }
    static void SetWidth(Image image,float x,float w)
    {
        var r=image.rectTransform;
        r.anchorMin=new Vector2(x,r.anchorMin.y);
        r.anchorMax=new Vector2(x+w,r.anchorMax.y);
    }
    public void Status(string heading,string info,string text,string footer,string detail)
    {
        title.text=heading; badge.text=info;incoming.text=text;hint.text=footer;hint.color=Muted;
        extra.text=detail;tag.text="";score.text=V("ĐÃ KẾT NỐI","CONNECTED","EN LÍNEA");
        response.gameObject.SetActive(false);connect.gameObject.SetActive(false);choices.gameObject.SetActive(false);
        SetWidth(time,0,1);time.color=Mint;clock.text="--";clock.color=GoldKey;
    }
    public void Menu(params string[] rows)
    {
        choices.gameObject.SetActive(true);
        waves.gameObject.SetActive(rows.Length>1);
        for(int i=0;i<3;i++)
        {
            bool show=i<rows.Length;
            options[i].gameObject.SetActive(show);
            if(!show)continue;
            var rect=(RectTransform)options[i].transform;
            float height=rows.Length==2?.32f:.231f,y=rows.Length==2?.46f-i*.386f:.56f-.272f*i;
            if(rows.Length==1)y=.285f;
            rect.anchorMin=new Vector2(0,y);rect.anchorMax=new Vector2(1,y+height);
            captions[i].text=rows[i];
        }
    }
    public void Rounds(int step,int count,int wins)
    {
        tag.text=V("LƯỢT ","ROUND ","TURNO ")+(step+1).ToString("00")+" / "+count.ToString("00");
        score.text=V("ĐẠT ","CLEARED ","ACIERTOS ")+wins+"  /  "+count;
    }
    public void Tick(float seconds,float max)
    {
        clock.text=Mathf.Max(0,seconds).ToString("00.0")+" s";
        clock.color=time.color=seconds<3?Red:Mint;
        SetWidth(time,0,Mathf.Clamp01(seconds/max));
    }
    public void Pulse()
    {
        if(portrait!=null)picture.sprite=portrait.Frame(choices.gameObject.activeSelf && options[2].gameObject.activeSelf);
        if(!choices.gameObject.activeInHierarchy || ReduceMotion)return;
        float t=Time.time*5.7f;
        for(int i=0;i<trace.Length;i++)
        {
            float h=.09f+.87f*Mathf.Abs(Mathf.Sin(i*2.4f+t)*Mathf.Cos(i*.31f-t*.4f));
            var r=trace[i].rectTransform;
            r.anchorMin=new Vector2(r.anchorMin.x,.5f-h*.5f);
            r.anchorMax=new Vector2(r.anchorMax.x,.5f+h*.5f);
        }
    }
    public void Totals(int wins,int count,bool success)
    {
        score.text=V("KẾT QUẢ","RESULT","RESULTADO");
        clock.text=wins+" / "+count;
        clock.color=time.color=success?Mint:Red;
        SetWidth(time,0,(float)wins/count);
    }
    public void Stats(int best,int hits,int presses,int seconds)
    {
        tag.text=V("CHUỖI ","STREAK ","RACHA ")+best;
        hint.text=V("Chính xác ","Accuracy ","Precisión ")+(presses==0?0:100*hits/presses)+"%   /   +"+seconds+" s   /   [Enter]";
        hint.color=Mint;
    }
    public void Tuning(float start,float width,float needle)
    {
        connect.gameObject.SetActive(true);
        SetWidth(window,start,width);SetWidth(cursor,needle*.988f,.012f);
    }
    public void Result(string heading,string body,Color ink)
    {
        response.gameObject.SetActive(true);
        keyboard.gameObject.SetActive(false);
        answer.text=body;answer.color=ink;clock.text=heading;clock.color=ink;
        SetWidth(progress,0,1);progress.color=ink;
    }
    public void Write(string target,int i,string mistakes,int streak,int hits,int presses,bool auto)
    {
        response.gameObject.SetActive(true);keyboard.gameObject.SetActive(true);
        int length=target.Length;
        bool error=mistakes.Length!=0;
        string next=i==length?"":target[i]==' '?"_":target.Substring(i,1);
        char expect=error?'\b':i==length?'\0':char.ToUpperInvariant(target[i]);
        string wrong=error?"<color=#FF786B><u>"+mistakes.Replace("<","‹").Replace(">","›").Replace(' ','_')+"</u></color>":"";
        answer.color=Paper;
        answer.text="<color=#6CE7BD>"+target.Substring(0,i)+"</color>"+wrong+
           "<color=#FFC363><u>"+next+"</u></color><color=#E3ECF1>"+target.Substring(Math.Min(length,i+1))+"</color>";
        SetWidth(progress,0,(float)i/length);progress.color=error?Red:Mint;
        foreach(var pair in keys)
        {
            bool on=expect==pair.Key;
            pair.Value.color=on?(error?Red:GoldKey):Slate;
            glyphs[pair.Key].color=on?Void:Paper;
        }
        hint.color=error?Red:Muted;
        hint.text=auto?V("Đang tự gõ","Auto typing","Escritura automática"):
            error?V("Sai phím. Nhấn Backspace để xóa","Wrong key. Press Backspace","Pulsa Retroceso para corregir"):
            V("Dấu _ là phím cách    /    20 phím đúng liên tiếp +1 giây (tối đa 3)","_ means Space    /    +1s every 20 correct keys (max 3)","_ es espacio    /    +1 s por 20 aciertos (máx. 3)");
        extra.text=V("CHUỖI ","STREAK ","RACHA ")+streak+"   /   "+(presses==0?100:100*hits/presses)+"%\n"+i+" / "+length+V(" ký tự"," keys"," teclas");
    }
    public void Dispose(){portrait?.Dispose();if(root){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}}
}
