using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class BaoThuWardrobe
{
    const string Source="Assets/TaiNguyenMang/ScreenThamThinh/BaoThu/";
    const string Folder="Assets/Resources/TGV/Cast";
    static readonly int[] Shirts={0x292736,0x078273,0xba2533,0x304f86,0x873665,0x2c503a};
    static readonly int[] Pants={0x1c202b,0x2b4254,0x4d7aa2,0x282f37,0x403241,0x264736};
    static readonly int[] Hair={0x2e2525,0x221b18,0xac5825,0x171315,0x483939,0x181818};

    [MenuItem("Tools/Tam Giác Vàng/Tạo nhân vật Báo Thủ")]
    public static void Bake()
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources/TGV","Cast");
        var original=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"BaoVe (1).fbx");
        var faces=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/TGV/Portraits.png");
        var shader=Shader.Find("TamGiacVang/BaoThu");
        if(!shader || !original || !faces)throw new FileNotFoundException("BaoThu source assets");
        foreach(Cast role in System.Enum.GetValues(typeof(Cast)))
        {
            var go=Object.Instantiate(original);
            try
            {
                go.name="BaoThu_"+role;
                var look=go.AddComponent<BaoThuLook>();
                look.role=role;
                var skin=look.body=go.GetComponentInChildren<SkinnedMeshRenderer>();
                var bones=go.GetComponentsInChildren<Transform>();
                look.head=bones.First(t=>t.name.EndsWith(":Head"));
                look.head.localScale=Vector3.one*(role==Cast.Boss?1.36f:1.23f);
                skin.updateWhenOffscreen=true;
                var animator=go.GetComponent<Animator>();
                if(animator)animator.enabled=false;
                int n=(int)role;
                int[] colors={0xc68660,Shirts[n],Pants[n],0xffffff,Hair[n]};
                var mats=skin.sharedMaterials;
                for(int i=0;i<5;i++)
                {
                    string path=$"{Folder}/{role}-{i}.mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
                    int rgb=colors[i];
                    mat.SetColor("_Tint",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
                    mat.SetFloat("_Kind",i);
                    mat.SetFloat("_Style",n);
                    if(i==3)
                    {
                        mat.mainTexture=role switch
                        {
                            Cast.Nam=>AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"matvu.png"),
                            Cast.Player=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TaiNguyenMang/NhanVat/Player/mattuan.png"),
                            _=>faces
                        };
                        mat.SetVector("_Cut",role switch
                        {
                            Cast.Boss=>new Vector4(0,.5f,.5f,.5f),
                            Cast.Banh=>new Vector4(.5f,.5f,.5f,.5f),
                            Cast.Officer=>new Vector4(0,0,.5f,.5f),
                            Cast.Mother=>new Vector4(.5f,0,.5f,.5f),
                            _=>new Vector4(0,0,1,1)
                        });
                    }
                    if(i==2 && role==Cast.Banh)mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"quanevisu.png");
                    EditorUtility.SetDirty(mat);
                    mats[i]=mat;
                }
                skin.sharedMaterials=mats;
                FilmActor.Relax(go.transform);
                PrefabUtility.SaveAsPrefabAsset(go,Folder+"/"+role+".prefab");
            }
            finally{Object.DestroyImmediate(go);}
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[TGV] Wardrobe ready");
    }
}
