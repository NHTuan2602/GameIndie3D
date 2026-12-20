using UnityEngine;
using static FilmMesh;

// Camera-space coordinates in metres. Keep the road clear above the rider's wrists.
public class RiderView : MonoBehaviour
{
    Camera view;
    Material material;
    Transform rig,throwArm;
    float cadence;
    public Transform Grip=>throwArm;
    public void Setup(Camera camera)
    {
        view=camera;
        material=new Material(Resources.Load<Shader>("TGV/Film"));
        rig=Create(transform,material);
        throwArm=rig.Find("Tay phải");
    }
    public static Transform Create(Transform parent,Material mat)
    {
        var b=new FilmMesh();
        const int grip=0x20252d,black=0x101924,metal=0x8d9ca1,skin=0xd38b59,light=0xe9a66e,blue=0x244372;
        // Red BMX stem, narrow crossbar, exposed brake cable and thumb bell.
        const int paint=0xb92f24,chrome=0xe3b04d;
        b.Rod(paint,V(0,-.21f,.165f),V(0,-.047f,.094f),.027f);
        b.Rod(metal,V(0,-.06f,.094f),V(0,-.02f,.008f),.023f);
        b.Rod(grip,V(-.054f,-.018f,.01f),V(.054f,-.018f,.01f),.027f);
        b.Rod(paint,V(-.179f,-.018f,.011f),V(.179f,-.018f,.011f),.015f);
        b.Rod(chrome,V(-.187f,.04f,.023f),V(.187f,.04f,.023f),.007f);
        b.Rod(black,V(-.079f,.04f,.023f),V(.079f,.04f,.023f),.014f);
        for(int j=-1;j<=1;j++)b.Box(j==0?0xf5edc7:paint,V(.017f*j,.04f,.008f),V(.011f,.018f,.006f),V(0,0,-18));
        b.Rod(grip,V(-.232f,.011f,.016f),V(-.232f,.061f,.016f),.012f);
        b.Oval(0xf5b54f,V(-.232f,.065f,.016f),V(.035f,.026f,.034f),0,10);
        b.Rod(black,V(-.233f,.069f,.016f),V(-.233f,.094f,.016f),.007f);
        b.Rod(metal,V(-.233f,.05f,.016f),V(-.282f,.049f,-.011f),.005f);
        var arm=new FilmMesh();
        for(int s=-1;s<=1;s+=2)
        {
            // Riser, brake cables, lever, grip and switch housing.
            b.Rod(paint,V(s*.166f,-.018f,.011f),V(s*.194f,.04f,.023f),.015f);
            b.Rod(paint,V(s*.194f,.04f,.023f),V(s*.258f,.021f,.018f),.015f);
            b.Rod(grip,V(s*.223f,.028f,.021f),V(s*.425f,.022f,-.012f),.021f);
            b.Rod(chrome,V(s*.241f,.028f,.018f),V(s*.252f,.027f,.016f),.024f);
            Vector3 prev=V(s*.26f,.034f,.07f);
            for(int j=1;j<=12;j++)
            {
                float r=j/12f;
                Vector3 point=V(s*(.26f-.33f*r),.034f+.081f*Mathf.Sin(Mathf.PI*r)-.16f*r*r,.07f+.14f*r);
                b.Rod(black,prev,point,.004f,-1,5);
                prev=point;
            }
            b.Rod(metal,V(s*.245f,.035f,.032f),V(s*.284f,.044f,.085f),.007f);
            b.Rod(metal,V(s*.284f,.044f,.085f),V(s*.429f,.036f,.056f),.008f);
            var limb=s>0?arm:b;
            limb.Rod(blue,V(s*.493f,-.192f,-.144f),V(s*.388f,-.043f,-.072f),.082f,.064f,10);
            limb.Rod(0xd57936,V(s*.402f,-.062f,-.082f),V(s*.388f,-.043f,-.072f),.067f,.066f,10);
            limb.Rod(0xf2dfbf,V(s*.388f,-.043f,-.072f),V(s*.38f,-.034f,-.069f),.066f,.058f,10);
            limb.Rod(skin,V(s*.383f,-.043f,-.071f),V(s*.343f,.016f,-.029f),.048f,.055f,9);
            limb.Oval(skin,V(s*.343f,.033f,-.017f),V(.066f,.047f,.05f),s*9,10);
            for(int j=0;j<4;j++)
            {
                float x=s*(.305f+.026f*j);
                float h=.064f-j*.004f;
                limb.Rod(light,V(x,h,-.026f),V(x,h+.003f,.031f-j*.005f),.014f,-1,7);
                limb.Rod(skin,V(x,h+.003f,.031f-j*.005f),V(x,.019f,.039f-j*.005f),.014f,.012f,7);
            }
            limb.Rod(light,V(s*.331f,.031f,-.043f),V(s*.288f,.001f,-.021f),.021f,.017f,8);
            limb.Rod(skin,V(s*.288f,.001f,-.021f),V(s*.289f,-.006f,.017f),.017f,.012f,8);
        }
        var mount=b.Make("Tay lái / POV",parent,mat).transform;
        arm.Make("Tay phải",mount,mat);
        return mount;
    }
    public static void Place(Transform rig,Camera cam,float steer,float evade,float bump,float boost,bool calm)
    {
        float a=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        float z=.62f;
        float scale=Mathf.Min(1,cam.aspect/1.45f)*a/.57735f;
        rig.localScale=Vector3.one*scale;
        rig.localPosition=V(-.02f*steer,(-.80f+(calm?0:.05f*bump-.035f*boost))*z*a,z);
        rig.localRotation=Quaternion.Euler(0,steer*6,calm?0:steer*-4+evade*6);
    }
    public void Pose(float steer,float evade,float bump,float boost,bool calm,float speedFraction,float toss)
    {
        Place(rig,view,steer,evade,bump,boost,calm);
        cadence+=Time.deltaTime*speedFraction*11;
        if(!calm)rig.localPosition+=V(.006f*Mathf.Sin(cadence),.004f*Mathf.Sin(2*cadence),0);
        // Pivot around the rider's elbow while the other hand stays on its grip.
        float lift=Mathf.SmoothStep(0,1,toss/.39f)-Mathf.SmoothStep(0,1,(toss-.42f)/.58f);
        float flick=Mathf.SmoothStep(0,1,(toss-.39f)/.21f)-Mathf.SmoothStep(0,1,(toss-.6f)/.4f);
        var pivot=V(.49f,-.193f,-.144f);
        var q=Quaternion.Euler(-11*lift,-8*lift,9*lift-39*flick);
        throwArm.localRotation=q;
        throwArm.localPosition=pivot-q*pivot+V(-.046f*lift+.109f*flick,.117f*lift,.043f*lift);
    }

    void OnDestroy()
    {
        if(rig)foreach(var mesh in rig.GetComponentsInChildren<MeshFilter>(true))Destroy(mesh.sharedMesh);
        if(material)Destroy(material);
    }
}
