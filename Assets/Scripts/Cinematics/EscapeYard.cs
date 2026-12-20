using UnityEngine;
using static FilmMesh;

// World-space set dressing. Leave the run from the compound to the BMX clear.
public static class EscapeYard
{
    public const float Ground=.05f;

    // The imported wall and mesh originally reach 13 m and 24 m respectively.
    // Compress just the perimeter at the start of the locked shot, around the yard floor.
    public static void FitFence(Transform wallMarker)
    {
        var perimeter=wallMarker.parent.parent;
        foreach(Transform part in perimeter)
        {
            bool wall=part.name.StartsWith("Wall");
            if(!wall && !part.name.StartsWith("rao trong") && !part.name.StartsWith("chainlink_"))continue;
            float ratio=part.name.StartsWith("chainlink_single")?.19f:.137f;
            Vector3 pos=part.position,scale=part.localScale;
            pos.y=Ground+(pos.y-Ground)*ratio;
            // The concrete pieces were exported with their local Z axis pointing up.
            if(wall)scale.z*=ratio;
            else scale.y*=ratio;
            part.position=pos;
            part.localScale=scale;
        }
    }

    public static Transform Create(Material material,Vector3 cycle)
    {
        var b=new FilmMesh();
        const int steel=0x465365, ink=0x151e2b, amber=0xf8af50, jade=0x49b9b8;
        for(int j=0;j<4;j++)
        for(int i=0;i<10;i++)
        {
            int key=17*i+11*j, floors=3+key%7;
            float h=3.4f*floors;
            var p=j==0?V(35+i*11,0,22):j==1?V(35+i*11,0,98):V(j==2?24:136,0,12+i*10);
            b.Box(key%2==0?0x2d4054:0x493745,p+Vector3.up*h*.5f,V(10.76f,h,9.7f));
            b.Box(ink,p+Vector3.up*h,V(11.05f,.31f,9.98f));
            b.Box(steel,p+V(2,h+1,0),V(2,2,3));
            for(int level=0;level<floors;level++)
            for(int col=0;col<4;col++)
            {
                float x=(col-1.5f)*2.5f,y=1.78f+level*3.4f;
                int window=(col*7+level*11+key)%8;
                int c=window<3?0x162131:window<5?0x34516a:window<7?0xd69248:0x74bcc1;
                b.Box(c,p+(j<2?V(x,y,j==0?4.86f:-4.86f):V(j==2?5.4f:-5.4f,y,x)),
                    j<2?V(1.57f,1.61f,.05f):V(.05f,1.61f,1.57f),default,0);
            }
        }
        for(int i=0;i<5;i++)
        {
            float x=93+7.6f*i;
            b.Box(i%2==0?0x36495d:0x665140,V(x,2.54f,35.6f),V(7.55f,5,6));
            b.Box(ink,V(x,1.9f,38.7f),V(6.5f,3.75f,.1f));
            for(int n=0;n<17;n++)b.Box(steel,V(x,.16f+.198f*n,38.81f),V(6.09f,.163f,.088f));
            b.Box(ink,V(x,4.19f,38.95f),V(7.55f,.27f,2.42f));
            b.Box(i%2==0?jade:amber,V(x,4.17f,40.17f),V(7.45f,.111f,.07f),default,0);
            b.Box(0xffdea1,V(x,3.86f,39.33f),V(2.38f,.07f,.08f),default,0);
        }
        for(int i=0;i<10;i++)
        {
            float x=92+3.17f*i;
            b.Box(0xe4b955,V(x,.078f,46),V(.106f,.02f,5.5f));
            b.Box(0xe4b955,V(x+1.55f,.078f,43.25f),V(3.14f,.02f,.086f));
            if(i==4)continue;
            b.Rod(steel,V(x+.61f,.06f,45),V(x+.61f,1.11f,45),.066f);
            b.Rod(steel,V(x+2.43f,.06f,45),V(x+2.43f,1.11f,45),.066f);
            b.Rod(steel,V(x+.61f,1.11f,45),V(x+2.43f,1.11f,45),.067f);
        }
        b.Oval(0x39292a,V(cycle.x,.061f,cycle.z),V(.81f,.009f,.17f),0,16,0);
        var rack=V(cycle.x+.52f,Ground,cycle.z-.16f);
        for(int sign=-1;sign<=1;sign+=2)
        {
            var post=rack+V(.21f*sign,0,0);
            b.Rod(steel,post,post+Vector3.up*.59f,.024f);
            b.Rod(ink,post,post+Vector3.up*.076f,.048f);
        }
        b.Rod(steel,rack+V(-.21f,.59f,0),rack+V(.21f,.59f,0),.025f);
        for(int i=0;i<14;i++)
        {
            var pt=i<9?V(29+9*i,0,73):V(38+(i-9)*10,0,53-(i-9)*3);
            b.Box(steel,pt+Vector3.up*.45f,V(4,.9f,2.7f));
            b.Rod(0x563826,pt,pt+Vector3.up*4,.33f,.22f,7);
            b.Oval(0x18473d,pt+Vector3.up*5,V(2.55f,2.81f,2.32f),0,8);
            b.Oval(0x325447,pt+V(1,4,0),V(2,1.8f,2.15f),0,7);
        }
        foreach(var p in new[]{V(111,0,46),V(92,0,56),V(78,0,69),V(48,0,40),V(61,0,56),V(104,0,71)})
        {
            b.Rod(steel,p,p+V(0,7,0),.15f,.085f,8);
            b.Rod(steel,p+V(0,7,0),p+V(1.8f,7.5f,0),.072f);
            b.Box(ink,p+V(2,7.5f,0),V(1.45f,.28f,.57f));
            b.Box(0xffcc7f,p+V(2,7.34f,0),V(1.28f,.11f,.49f),default,0);
            for(int n=0;n<5;n++)b.Rod(n%2==0?amber:ink,p+V(0,.36f*n,0),p+V(0,.36f*(n+1),0),.236f,-1,8);
        }
        return b.Make("Ngoài cổng • Dãy phố và nhà xe",null,material).transform;
    }
    public static Transform Grip(Material material,int side)
    {
        var b=new FilmMesh();
        b.Rod(0x235158,V(side*.57f,-.42f,-.37f),V(side*.28f,-.19f,-.19f),.109f,.091f,8);
        b.Rod(0xb97145,V(side*.28f,-.19f,-.19f),V(side*.064f,-.028f,-.061f),.078f,.052f,8);
        b.Oval(0xd8915c,V(side*.062f,0,-.041f),V(.064f,.096f,.064f),0,8);
        for(int n=0;n<4;n++)
        {
            float y=.055f-.038f*n;
            b.Rod(0xe19b60,V(side*.077f,y,-.024f),V(side*.043f,y,.063f),.02f,.018f,7);
            b.Rod(0xe19b60,V(side*.043f,y,.063f),V(-side*.045f,y,.053f),.019f,.016f,7);
        }
        b.Rod(0xf6ab69,V(side*.062f,.02f,-.068f),V(-side*.04f,.069f,-.055f),.032f,.024f,8);
        return b.Make("Tay bám dây",null,material).transform;
    }
}
