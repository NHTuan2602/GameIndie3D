using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using static FilmMesh;

public static class RoomDressing
{
    const string Folder="Assets/Items/RoomProps";
    const string Group="TGV • Đạo cụ";
    const int Steel=0x38525b, Wood=0xa36a40, Rim=0x242e35, Paper=0xf5ddb0, Gold=0xe5a547;
    static readonly int[] Tints={0xb53329,0x1e9087,0xf59724,0x649642,0xf1cf62,0xc35328,0x286082,0xb53f55};
    static Material surface;
    static void Save(FilmMesh b,string id,Transform parent,Vector3 where)
    {
        var go=b.Make(id,parent,surface);
        go.layer=0;
        go.transform.position=where;
        var mesh=go.GetComponent<MeshFilter>();
        string file=Folder+"/"+id+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(existing)
        {
            var temp=mesh.sharedMesh;
            EditorUtility.CopySerialized(temp,existing);
            mesh.sharedMesh=existing;
            Object.DestroyImmediate(temp);
            EditorUtility.SetDirty(existing);
        }
        else AssetDatabase.CreateAsset(mesh.sharedMesh,file);
    }
    static void ShippingBox(FilmMesh b,Vector3 basePos,float w,float h,float depth)
    {
        b.Box(0xa77a50,basePos+V(0,h/2,0),V(w,h,depth));
        b.Box(0xdbc28a,basePos+V(0,h/2,0),V(w*.23f,h+.006f,depth+.006f));
        for(int s=-1;s<=1;s+=2)
        {
            b.Box(Paper,basePos+V(w*s*.506f,h*.57f,0),V(.008f,h*.48f,depth*.59f));
            for(int i=0;i<5;i++)
                b.Box(Rim,basePos+V(w*s*.522f,h*.61f,depth*(i-2)*.067f),V(.009f,h*.212f,.009f));
        }
    }
    static void FileStack(FilmMesh b,Vector3 p,int count)
    {
        for(int k=0;k<count;k++)
        {
            float y=.052f*k;
            var spin=V(0,k*9-10,0);
            b.Box(Paper,p+V(0,y+.024f,0),V(.304f,.047f,.222f),spin);
            b.Box(Tints[(k+1)%8],p+V(0,y+.049f,0),V(.323f,.007f,.246f),spin);
            b.Box(Paper,p+V(0,y+.055f,0),V(.125f,.006f,.042f),spin);
        }
    }
    static void Rack(Transform root,bool rope)
    {
        // Keep the centre of the rack open for the original item and its raycast.
        var b=new FilmMesh();
        float top=rope?-.48f:-.492f;
        float floor=rope?-1.37f:-1.02f;
        b.Box(Wood,V(-.176f,top-.036f,0),V(.58f,.072f,2.54f));
        b.Box(Rim,V(-.45f,top-.035f,0),V(.039f,.086f,2.54f));
        b.Box(0x273941,V(.107f,.11f,0),V(.048f,1.21f,2.492f));
        for(int s=-1;s<=1;s+=2)
        {
            b.Box(Steel,V(-.173f,top-.035f,1.207f*s),V(.55f,.115f,.068f));
            b.Box(Steel,V(-.361f,(top+floor)/2,1.207f*s),V(.091f,top-floor,.085f));
            b.Box(Steel,V(.061f,(.83f+floor)/2,1.207f*s),V(.082f,.83f-floor,.082f));
            b.Box(Steel,V(.017f,.096f,s*.787f),V(.077f,1.146f,.032f));
        }
        b.Box(Steel,V(-.105f,.831f,0),V(.453f,.104f,2.513f));
        b.Box(0xf2be65,V(-.136f,.768f,0),V(.082f,.025f,1.427f),default,0);
        for(int i=-8;i<=8;i++)
            b.Box(i%2==0 ? Rim : Gold,V(-.474f,top-.041f,.139f*i),V(.008f,.066f,.091f),V(24,0,0));
        ShippingBox(b,V(-.176f,top,-.96f),.364f,.326f,.364f);
        ShippingBox(b,V(-.173f,floor+.036f,.58f),.452f,.37f,.56f);
        ShippingBox(b,V(-.173f,floor+.036f,-.264f),.447f,.414f,.701f);
        for(int i=0;i<3;i++)
        {
            float z=.604f+.209f*i;
            b.Rod(Tints[1+i],V(-.222f,top,z),V(-.222f,top+.293f,z),.079f);
            b.Rod(Paper,V(-.222f,top+.112f,z),V(-.222f,top+.168f,z),.081f);
            b.Rod(Rim,V(-.222f,top+.291f,z),V(-.222f,top+.321f,z),.064f);
        }
        for(int i=0;i<3;i++)
        {
            float z=-.629f-i*.19f;
            b.Rod(0x8b9da1,V(.019f,.043f,z),V(.019f,.461f,z),.019f);
            b.Rod(0xc65926,V(.019f,.012f,z),V(.019f,.197f,z),.037f);
            b.Box(Steel,V(.019f,.438f,z),V(.057f,.073f,.092f));
        }
        b.Rod(Gold,V(.094f,.421f,0),V(-.05f,.421f,0),.032f);
        Save(b,rope?"RiggingShelf":"MaintenanceBench",root,rope?V(65.96f,24.54f,26.63f):V(53.41f,15.20f,28.55f));
    }
    static void Night(Transform root)
    {
        Rack(root,false);
        Rack(root,true);
        var b=new FilmMesh();
        // A knocked-over records carton beside the notebook.
        ShippingBox(b,V(.162f,.01f,.751f),.41f,.274f,.506f);
        ShippingBox(b,V(.153f,.29f,.768f),.352f,.306f,.462f);
        FileStack(b,V(.095f,.01f,-.568f),5);
        for(int i=0;i<6;i++)
            b.Box(Paper,V(-.218f+.034f*i,.018f+i*.004f,.398f+i*.14f),V(.215f,.004f,.298f),V(0,i*23,0));
        Save(b,"Records",root,V(34.70f,14.182f,6.27f));
        b=new FilmMesh();
        FileStack(b,V(.98f,0,-.001f),6);
        b.Rod(0x73777c,V(.645f,0,-.292f),V(.645f,.167f,-.292f),.064f);
        for(int k=-1;k<2;k++)
            b.Rod(Tints[2+k],V(.645f,.07f,-.292f),V(.645f+.061f*k,.246f,-.292f),.009f);
        b.Box(Rim,V(.616f,.012f,.107f),V(.528f,.023f,.182f));
        for(int x=0;x<11;x++)for(int y=0;y<3;y++)
            b.Box(Steel,V(.39f+.045f*x,.03f,.061f+.046f*y),V(.04f,.014f,.039f));
        Save(b,"Evidence",root,V(43.94f,15.052f,27.12f));
    }
    static void Stock(Transform root,Scene scene)
    {
        var b=new FilmMesh();
        var shelves=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>())
            .Where(m=>m.name=="shop shelf" && m.bounds.size.x>.8f && m.bounds.size.y>1).OrderBy(r=>r.bounds.center.x).ToArray();
        int stock=0;
        foreach(var shelf in shelves)
        {
            var c=shelf.bounds.center;
            // Leave both sorting bays and their neighbours available to the snap targets.
            if(c.z>138.8f && c.z<139.5f && c.x>-137.94f && c.x<-133.94f)continue;
            if(c.z<132f || c.z>140.3f)continue;
            int seed=Mathf.Abs(Mathf.RoundToInt(c.x*18+c.z*9));
            for(int tier=0;tier<3;tier++)
            {
                int color=Tints[(seed+2*tier)%Tints.Length];
                float y=c.y-.498f+.367f*tier;
                bool tins=(tier+seed)%3==0;
                for(int pack=-2;pack<=2;pack++)
                {
                    if((seed+pack+tier)%9==0)continue;
                    var q=V(c.x+pack*.164f,y,c.z);
                    if(tins)
                    {
                        b.Rod(color,q,q+V(0,.19f,0),.071f,-1,8);
                        b.Rod(Paper,q+V(0,.074f,0),q+V(0,.111f,0),.073f,-1,8);
                        b.Rod(0xa0abb1,q+V(0,.189f,0),q+V(0,.206f,0),.072f,-1,8);
                    }
                    else
                    {
                        b.Box(color,q+V(0,.13f,0),V(.144f,.26f,.138f));
                        b.Box(Paper,q+V(0,.176f,0),V(.113f,.054f,.141f));
                        b.Box(0x3a4643,q+V(0,.177f,0),V(.079f,.017f,.143f));
                        b.Box(Tints[(seed+3)%8],q+V(0,.036f,0),V(.144f,.048f,.14f));
                    }
                    stock++;
                }
            }
        }
        Debug.Log("[TGV] Stock "+stock);
        Save(b,"Pantry",root,Vector3.zero);
    }

    [MenuItem("Tools/Tam Giác Vàng/Bố trí kho và siêu thị")]
    public static void Bake()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Items","RoomProps");
        string path=Folder+"/Props.mat";
        surface=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!surface)
        {
            surface=new Material(Shader.Find("TamGiacVang/Film"));
            surface.SetVector("_Light",new Vector4(.81f,.83f,.85f,1));
            AssetDatabase.CreateAsset(surface,path);
        }
        Directory.CreateDirectory("Builds/Preview");
        foreach(string id in new[]{"SupermarketScene","NightStealthScene"})
        {
            string file="Assets/Scenes/"+id+".unity";
            if(SceneManager.GetSceneByPath(file).isLoaded){Debug.LogWarning("[TGV] Close "+id+" before staging");continue;}
            var scene=EditorSceneManager.OpenScene(file,OpenSceneMode.Additive);
            try
            {
                var old=scene.GetRootGameObjects().FirstOrDefault(go=>go.name==Group);
                if(old)Object.DestroyImmediate(old);
                var group=new GameObject(Group);
                SceneManager.MoveGameObjectToScene(group,scene);
                if(id=="SupermarketScene")
                {
                    Stock(group.transform,scene);
                    Photo(scene,"Shop",V(-136.2f,27.51f,137.08f),V(-136.15f,27.061f,139.2f));
                }
                else
                {
                    Night(group.transform);
                    Photo(scene,"Workshop",V(51.26f,15.54f,29.32f),V(53.41f,15.2f,28.55f));
                    Photo(scene,"Files",V(34.27f,15.59f,5.95f),V(34.7f,14.17f,6.34f));
                    Photo(scene,"Rack",V(63.99f,24.88f,26.08f),V(65.91f,24.46f,26.63f));
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException(file);
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        Debug.Log("[TGV] Rooms ready");
    }
    static void Photo(Scene scene,string name,Vector3 pos,Vector3 point)
    {
        var camera=new GameObject("Preview camera",typeof(Camera)).GetComponent<Camera>();
        SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
        camera.scene=scene;
        camera.enabled=false;
        camera.transform.position=pos;
        camera.transform.LookAt(point);
        camera.fieldOfView=64;
        camera.nearClipPlane=.025f;
        camera.aspect=16f/9;
        var rt=RenderTexture.GetTemporary(1024,576,24);
        try
        {
            camera.targetTexture=rt;
            camera.Render();
            FilmStudio.Write(rt,"Builds/Preview/"+name+".png");
        }
        finally
        {
            camera.targetTexture=null;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
