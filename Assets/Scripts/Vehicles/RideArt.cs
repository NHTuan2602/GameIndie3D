using UnityEngine;
using static FilmMesh;

// All props are visual meshes. Pickup colliders belong exclusively to the objects on the road.
public static class RideArt
{
    public static Transform Ramp(Material mat,Transform parent)
    {
        var b=new FilmMesh();
        const int wood=0xa75c30,steel=0x273440,paint=0xffbd31;
        for(int i=0;i<15;i++)
        {
            float z=i+.5f, y=z*.177f;
            b.Box(i%2==1?wood:0x8e492a,V(0,y-.098f,z),V(8,.221f,1.04f),V(-10,0,0));
            for(int s=-1;s<=1;s+=2)
            {
                b.Box(i%2==1?steel:paint,V(s*3.73f,y*.5f,z),V(.52f,y+.119f,1.01f));
                if(i%3==1)b.Box(steel,V(3.44f*s,y*.5f,z),V(.291f,y,1));
            }
        }
        for(int j=0;j<3;j++)
        for(int s=-1;s<=1;s+=2)
        {
            float z=1+j*4.6f;
            Vector3 P(float x,float d)=>V(x*s,.067f+.177f*(z+d),z+d);
            b.Patch(0x5df9d1,P(0,2.2f),P(2.84f,0),P(2.84f,1.27f),P(0,3.47f));
        }
        for(int s=-1;s<=1;s+=2)
        {
            b.Rod(steel,V(s*3.86f,0,14),V(s*3.86f,4.62f,14),.09f);
            b.Box(0xffb332,V(s*3.86f,4.51f,14),V(.51f,.51f,.51f),V(0,0,45),0);
        }
        return b.Make("Dốc / Gỗ ghép",parent,mat).transform;
    }
    public static Transform Pole(Material mat,Transform parent)
    {
        var b=new FilmMesh();
        b.Rod(0x9b5124,V(0,0,-.9f),V(0,0,3.3f),.068f,.05f);
        for(int i=0;i<5;i++)b.Rod(0x352633,V(0,0,.12f*i),V(0,0,.12f*i+.07f),.076f);
        b.Rod(0xc6cccc,V(0,0,3.23f),V(0,0,3.66f),.114f,.097f);
        b.Rod(0xe9ebd3,V(0,0,3.61f),V(0,.22f,4.42f),.16f,.018f,5);
        b.Rod(0xe9ebd3,V(0,0,3.86f),V(0,-.24f,3.52f),.13f,.018f,5);
        b.Box(0xdc3d28,V(0,-.19f,3.16f),V(.088f,.491f,.163f),V(-27,0,0));
        return b.Make("Đạo cụ / Móc",parent,mat).transform;
    }

    public static Transform Brick(Material mat,Transform parent)
    {
        var b=new FilmMesh();
        b.Box(0xca512b,Vector3.zero,V(.58f,.25f,.294f));
        for(int i=-1;i<=1;i++)b.Box(0x52251e,V(i*.158f,0,0),V(.092f,.102f,.308f));
        return b.Make("Gạch đang bay",parent,mat).transform;
    }

    public static void Remove(Transform item)
    {
        if(!item)return;
        var filter=item.GetComponent<MeshFilter>();
        if(filter)Object.Destroy(filter.sharedMesh);
        Object.Destroy(item.gameObject);
    }
}
