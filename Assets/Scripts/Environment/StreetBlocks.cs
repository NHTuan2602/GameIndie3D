using UnityEngine;
using static FilmMesh;

// Reuse six pairs of city blocks, in bus metres or the chase scene's larger road scale.
public sealed class StreetBlocks : MonoBehaviour
{
    readonly Transform[] blocks=new Transform[6];
    Transform rider;
    Material paint;
    float size,offset,pace;
    public static void SetUp(Transform target,bool bus)
    {
        var city=new GameObject("Phố đêm").AddComponent<StreetBlocks>();
        city.rider=bus?null:target;
        city.size=bus?1:4;
        city.pace=bus?10:0;
        if(bus)
        {
            var lights=FindFirstObjectByType<PassingLights>();
            if(lights)city.pace=lights.speed;
        }
        city.transform.position=V(bus?0:-6,bus?2.25f:.38f,0);
        city.transform.localScale=Vector3.one*city.size;
        city.paint=new Material(Resources.Load<Shader>("TGV/Film"));
        for(int i=0;i<city.blocks.Length;i++)
            city.blocks[i]=city.Build(i,bus?8.4f:12.45f);
        city.Update();
    }
    Transform Build(int seed,float edge)
    {
        var rand=new System.Random(1521+seed);
        var b=new FilmMesh();
        int[] walls={0x32405a,0x314949,0x4a3646,0x384562,0x594043};
        int[] light={0xfab05b,0xf06065,0x58dbcf,0xffce68,0x60a9ed};
        for(int s=-1;s<=1;s+=2)
        {
            b.Box(0x36475a,V(s*(edge+1),.01f,0),V(6,.07f,30));
            for(int j=-1;j<=1;j++)
            {
                float z=j*10,x=s*(edge+5);
                int floors=rand.Next(3,8);
                float h=floors*2.71f;
                int col=rand.Next(light.Length),accent=light[col];
                b.Box(walls[col],V(x,h/2,z),V(9,h,9.82f));
                b.Box(0x162734,V(x,h,z),V(9.3f,.28f,9.97f));
                b.Box(0x20374a,V(x,h+.59f,z+2),V(4,1.1f,4));
                for(int k=0;k<3;k++)
                {
                    float window=z+k*2.69f-2.7f;
                    b.Box(0x0f212d,V(s*(edge+.36f),1.23f,window),V(.39f,2.36f,2.43f));
                    for(int level=1;level<floors;level++)
                    {
                        int glow=rand.Next(6);
                        int pane=glow<3?0x142431:glow==3?0x5a929f:0xe59f64;
                        float y=level*2.71f+1.32f;
                        b.Box(pane,V(s*(edge+.46f),y,window),V(.12f,1.18f,1.57f),default,0);
                        if(k<2)b.Box(pane,V(x+(k-.5f)*2.52f,y,z-4.933f),V(1.53f,1.21f,.1f),default,0);
                    }
                }
                b.Box(accent,V(s*(edge+.04f),2.61f,z),V(.9f,.42f,8.96f),default,0);
                for(int k=0;k<10;k++)
                    b.Box(k%2==0?accent:0xf6ddb6,V(s*(edge-.39f),2.31f,z-3.96f+k*.88f),V(.87f,.14f,.88f),V(0,0,s*13));
                b.Box(0x142331,V(s*(edge-.29f),4.04f,z-4),V(1.45f,2.48f,.23f));
                for(int k=0;k<3;k++) b.Box(accent,V(s*(edge-.31f),3.35f+k*.68f,z-4.15f),V(1-k*.19f,.32f,.1f),default,0);
                float backH=rand.Next(17,38);
                b.Box(0x162638,V(s*(edge+17),backH*.5f,z),V(9,backH,9.7f));
                for(int n=0;n<18;n++)
                    b.Box(n%3==0?0xcd8452:0x477a90,V(s*(edge+12.4f),rand.Next(3,(int)backH),z+rand.Next(-4,5)),V(.19f,.58f,1.05f),default,0);
            }
            if(rider && (seed==1 || seed==4))Market(b,s,edge,seed);
            float pole=s*(edge-1.58f);
            b.Rod(0x223448,V(pole,0,2),V(pole,6,2),.105f);
            b.Rod(0x223448,V(pole,6,2),V(pole-s*1.89f,6.44f,2),.072f);
            b.Box(0xffdc90,V(pole-s*2.18f,6.44f,2),V(1.23f,.21f,.39f),default,0);
        }
        return b.Make("Dãy phố "+seed,transform,paint).transform;
    }
    static void Market(FilmMesh b,int side,float edge,int seed)
    {
        // Parked stalls stop at the pavement. The EX warning lanes stay clear.
        int[] cloth={0xc85241,0x21a990,0xea9632};
        float x=side*(edge-2.94f);
        for(int j=-1;j<=1;j++)
        {
            float z=j*9;
            var red=cloth[(j+seed)%3];
            b.Box(0x392436,V(x,.52f,z),V(1.94f,1.04f,5.8f));
            b.Box(red,V(x-side*.99f,.63f,z),V(.11f,.54f,5.9f));
            b.Box(0xdeb984,V(x,1.05f,z),V(2.1f,.14f,6.05f));
            for(int a=-1;a<=1;a+=2)
            {
                b.Box(0x4b3131,V(x,1.85f,z+2.82f*a),V(.13f,3.5f,.13f));
                b.Box(0xff7544,V(x-side*.85f,2.42f,z+2.58f*a),V(.58f,.64f,.56f),default,0);
                b.Box(0xffce6c,V(x-side*.85f,2.05f,z+2.58f*a),V(.3f,.14f,.3f),default,0);
            }
            for(int i=0;i<10;i++)
            {
                float at=z-3.01f+i*.67f;
                int stripe=i%2==0?red:0xf3daa5;
                b.Box(stripe,V(x,3.32f,at),V(3.5f,.17f,.67f),V(0,0,side*13));
                b.Box(stripe,V(x-side*1.67f,2.86f,at),V(.19f,.32f,.67f));
                if(i>0 && i<9)b.Box(i%3==0?0x7daa35:i%3==1?0xffad35:0xd85631,
                    V(x-side*.25f,1.27f,at),V(1.09f,.31f,.62f));
            }
        }
        for(int i=0;i<19;i++)
        {
            float u=i/18f;
            float y=8.72f-1.89f*Mathf.Sin(Mathf.PI*u);
            b.Box(0x1a2a38,V(side*u*(edge-1),y,3),V(.74f,.072f,.09f));
            if(i%3!=1 || i==0)continue;
            b.Box(i%2==0?0xffcb4e:0xef5b39,V(side*u*(edge-1),y-.42f,3),V(.52f,.81f,.55f),default,0);
        }
    }
    void Update()
    {
        offset=Mathf.Repeat(offset+pace*Time.deltaTime,180);
        float focus=rider?rider.position.z/size:0;
        for(int i=0;i<blocks.Length;i++)
        {
            float behind=rider?50:136;
            float z=focus+Mathf.Repeat(i*30+offset-focus+behind,180)-behind;
            blocks[i].localPosition=V(0,0,z);
        }
    }
    void OnDestroy()
    {
        foreach(var root in blocks)if(root)Destroy(root.GetComponent<MeshFilter>().sharedMesh);
        if(paint)Destroy(paint);
    }
}
