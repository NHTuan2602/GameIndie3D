using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FilmStudio : EditorWindow
{
    const string ToolsPath="Tools/Tam Giác Vàng/";
    FilmStage stage;
    Scene preview;
    FilmId id=FilmId.Boss;
    double clock;
    float time;
    bool playing=true;
    bool cycle=true;
    int location;
    Texture2D photo;
    static readonly string[] Places={"Phim 3D","Siêu thị","Khu bảo trì","Phòng hồ sơ","Kho dây"};
    static readonly string[] Files={"","Shop","Workshop","Files","Rack"};

    [MenuItem(ToolsPath+"Xem trước phim")]
    public static void Open()
    {
        var window=GetWindow<FilmStudio>(true,"Tam Giác Vàng  /  Phòng chiếu",true);
        window.minSize=new Vector2(590,415);
        window.position=new Rect(190,95,1000,650);
        window.Show();
        window.Focus();
    }
    void OnEnable(){EditorApplication.playModeStateChanged+=OnMode;}
    void OnMode(PlayModeStateChange change)
    {
        if(change==PlayModeStateChange.ExitingEditMode)Clear();
    }
    void OnDisable(){EditorApplication.playModeStateChanged-=OnMode;Clear();}
    void Clear()
    {
        stage?.Dispose();
        if(photo)DestroyImmediate(photo);
        photo=null;
        location=0;
        stage=null;
        if(preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
        preview=default;
    }
    void Switch(FilmId clip)
    {
        stage?.Dispose();
        if(!preview.IsValid())preview=EditorSceneManager.NewPreviewScene();
        id=clip;
        stage=new FilmStage(new Film(id),1152,preview);
        time=0;
        clock=EditorApplication.timeSinceStartup;
        playing=true;
    }
    void Update()
    {
        double now=EditorApplication.timeSinceStartup;
        if(location!=0||EditorApplication.isPlayingOrWillChangePlaymode||!playing||stage==null||now-clock<1.0/24)return;
        time+=Mathf.Min(.1f,(float)(now-clock));
        clock=now;
        if(time>stage.story.Length)Switch(cycle?(FilmId)(((int)id+1)%System.Enum.GetValues(typeof(FilmId)).Length):id);
        Repaint();
    }
    void OnGUI()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorGUILayout.HelpBox("Xem cảnh trực tiếp trong thẻ Game.",MessageType.Info);return;}
        if(!Resources.Load<GameObject>("TGV/Cast/Boss")){GUILayout.Label("Đang chuẩn bị trang phục...");return;}
        if(stage==null || !stage.texture || !stage.camera)Switch(id);
        GUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(14);
        int place=EditorGUILayout.Popup(location,Places,GUILayout.Width(125));
        if(place!=location)
        {
            location=place;
            if(photo)DestroyImmediate(photo);
            if(place!=0)
            {
                string path="Builds/Preview/"+Files[place]+".png";
                if(File.Exists(path)){photo=new Texture2D(2,2);photo.LoadImage(File.ReadAllBytes(path));}
            }
            clock=EditorApplication.timeSinceStartup;
        }
        if(location!=0)
        {
            GUILayout.Label("TAM GIÁC VÀNG    /    "+Places[location],EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();
            if(photo)GUI.DrawTexture(new Rect(0,35,position.width,position.height-40),photo,ScaleMode.ScaleToFit);
            else GUILayout.Label("Chạy công cụ bố trí kho và siêu thị để xuất ảnh.");
            return;
        }
        var selection=(FilmId)EditorGUILayout.EnumPopup(id);
        if(selection!=id){Switch(selection);cycle=false;}
        if(GUILayout.Button(playing?"Tạm dừng":"Phát",GUILayout.Width(92))) {playing=!playing;clock=EditorApplication.timeSinceStartup;}
        if(GUILayout.Button("Từ đầu",GUILayout.Width(70)))Switch(id);
        cycle=GUILayout.Toggle(cycle,"Liên tục",GUILayout.Width(82));
        EditorGUILayout.EndHorizontal();
        float w=Mathf.Min(position.width,(position.height-80)*16/9);
        var frame=new Rect((position.width-w)*.5f,39,w,w*9/16);
        if(Event.current.type==EventType.Repaint)
        {
            stage.Sample(time);
            stage.camera.Render();
            GUI.DrawTexture(frame,stage.texture);
            EditorGUI.DrawRect(frame,new Color(0,0,0,stage.Fade));
            var style=new GUIStyle(EditorStyles.boldLabel){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontSize=Mathf.RoundToInt(w*.022f)};
            var lower=new Rect(frame.x,frame.yMax-frame.height*.159f,w,.159f*frame.height);
            EditorGUI.DrawRect(lower,new Color(.02f,.048f,.072f,.89f));
            style.normal.textColor=Color.white;
            GUI.Label(lower,stage.story.lines[stage.Shot],style);
            style.normal.textColor=SurvivalUI.Gold;
            style.fontSize=Mathf.RoundToInt(w*.019f);
            var tag=new Rect(frame.x,frame.y+14,w*.36f,w*.048f);
            EditorGUI.DrawRect(tag,new Color(.022f,.055f,.08f,.93f));
            GUI.Label(tag,stage.story.title,style);
        }
        EditorGUI.BeginChangeCheck();
        float t=GUI.HorizontalSlider(new Rect(20,frame.yMax+12,position.width-137,20),time,0,stage.story.Length);
        if(EditorGUI.EndChangeCheck()){time=t;playing=false;Repaint();}
        GUI.Label(new Rect(position.width-106,frame.yMax+10,100,22),$"{time:0.0} / {stage.story.Length:0.0} s");
    }

    [MenuItem(ToolsPath+"Xuất khung hình")]
    static void Capture()
    {
        var scene=EditorSceneManager.NewPreviewScene();
        Directory.CreateDirectory("Builds/Preview");
        try
        {
            foreach(FilmId clip in System.Enum.GetValues(typeof(FilmId)))
            using(var film=new FilmStage(new Film(clip),960,scene))
            {
                film.Sample(clip==FilmId.Boss?5:clip==FilmId.Lunch?1.8f:8.1f);
                film.camera.Render();
                Write(film.texture,"Builds/Preview/"+clip+".png");
            }
            Debug.Log("[TGV] Captured film frames");
        }
        finally {EditorSceneManager.ClosePreviewScene(scene);}
    }
    public static void Write(RenderTexture rt,string path)
    {
        var prev=RenderTexture.active;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try
        {
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            tex.Apply();
            File.WriteAllBytes(path,tex.EncodeToPNG());
        }
        finally {RenderTexture.active=prev;DestroyImmediate(tex);}
    }
}
