using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class FilmChecks
{
    const string Menu="Tools/Tam Giác Vàng/";
    const string Folder="Builds/Preview/";
    static readonly Vector2Int[] resolutions={ new(1024,768),new(1280,720),new(1366,768),new(1440,900),new(1920,1080),new(2560,1080) };
    [MenuItem(Menu+"Kiểm tra bản dựng")]
    public static void Verify()
    {
        SurvivalChecks.Verify();
        var rows=new List<string>();
        int count=0,issues=0;
        foreach(var item in EditorBuildSettings.scenes.Where(s=>s.enabled))
        {
            var scene=EditorSceneManager.OpenPreviewScene(item.path);
            try
            {
                foreach(var canvas in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)))
                {
                    if(!canvas.isRootCanvas || canvas.renderMode==RenderMode.WorldSpace)continue;
                    var scaler=canvas.GetComponent<CanvasScaler>();
                    if(!scaler || scaler.screenMatchMode!=CanvasScaler.ScreenMatchMode.Expand ||
                       scaler.uiScaleMode!=CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    {
                        rows.Add("SCALE "+scene.name+"/"+canvas.name); issues++;
                        continue;
                    }
                    count++;
                    var reference=scaler.referenceResolution;
                    scaler.enabled=false;
                    canvas.renderMode=RenderMode.WorldSpace;
                    RectTransform rect=(RectTransform)canvas.transform;
                    foreach(var res in resolutions)
                    {
                        rect.sizeDelta=(Vector2)res/Mathf.Min(res.x/reference.x,res.y/reference.y);
                        rect.ForceUpdateRectTransforms();
                        Canvas.ForceUpdateCanvases();
                        foreach(var txt in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                        {
                            if(string.IsNullOrWhiteSpace(txt.text) || txt.text.Trim()=="New Text" || txt.GetComponentInParent<TMP_InputField>(true))continue;
                            txt.ForceMeshUpdate(true);
                            var r=txt.rectTransform.rect;
                            if(r.width<=0 || r.height<=0 || txt.isTextTruncated || txt.isTextOverflowing)
                            {
                                rows.Add($"{scene.name}/{canvas.name}/{txt.name} {res} {r.size} {txt.text.Substring(0,Mathf.Min(30,txt.text.Length))}");
                                issues++;
                            }
                        }
                    }
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        File.WriteAllLines("Logs/tgv-layout.txt",rows);
        Debug.Log($"[TGV] Layout canvases={count} resolutions={resolutions.Length} issues={issues}");
        PreviewUI();
    }
    [MenuItem(Menu+"Chạy thử giao diện")]
    public static void PreviewUI()
    {
        Directory.CreateDirectory(Folder);
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TaiNguyenMang/Font/SVN-Determination Sans SDF.asset");
            var menu=SettingsMenu.Open(font,null);
            SceneManager.MoveGameObjectToScene(menu.gameObject,scene);
            var camera=new GameObject("UI camera",typeof(Camera)).GetComponent<Camera>();
            SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
            camera.scene=scene;
            camera.orthographic=true;
            camera.enabled=false;
            camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.black;
            var root=(RectTransform)menu.transform;
            root.GetComponent<CanvasScaler>().enabled=false;
            root.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            root.localPosition=Vector3.zero;
            root.localScale=Vector3.one;
            int n=0;
            foreach(var res in resolutions)
            {
                int w=res.x,h=res.y;
                var rt=RenderTexture.GetTemporary(w,h,24);
                camera.targetTexture=rt;
                root.sizeDelta=new Vector2(w,h)/Mathf.Min(w/1600f,h/900f);
                camera.orthographicSize=root.sizeDelta.y*.5f;
                camera.aspect=(float)w/h;
                if(n++<3)menu.GetComponentsInChildren<Button>()[1].onClick.Invoke();
                root.ForceUpdateRectTransforms();
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(root);
                foreach(var label in root.GetComponentsInChildren<TextMeshProUGUI>())label.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                FilmStudio.Write(rt,Folder+"Settings-"+w+"x"+h+".png");
                camera.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
            }
            Debug.Log("[TGV] Options captured");
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }

    [MenuItem(Menu+"Xuất Windows")]
    public static void Build()
    {
        string dir="Builds/TamGiacVang-Cinema";
        Directory.CreateDirectory(dir);
        var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray(),
            dir+"/TamGiacVang.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("[TGV] Build "+report.summary.result+" errors="+report.summary.totalErrors);
    }
}
