using UnityEngine;
using UnityEngine.SceneManagement;
using static FilmMesh;

public sealed class FilmStage : System.IDisposable
{
    public readonly Film story;
    public readonly RenderTexture texture;
    public readonly Camera camera;
    readonly Transform set, moving, gate, token, handlebars, droppingHand;
    readonly FilmActor actor, other;
    readonly Material material;
    readonly bool calm;
    public int Shot {get;private set;}
    public float Fade {get;private set;}
    static readonly int LightId=Shader.PropertyToID("_Light");

    public FilmStage(Film film, int width, Scene scene=default)
    {
        story=film;
        calm=GameLanguage.ReduceMotion;
        set=new GameObject("TGV • "+film.title).transform;
        if(scene.IsValid())SceneManager.MoveGameObjectToScene(set.gameObject,scene);
        set.position=V(3200,3200,3200);
        material=new Material(Resources.Load<Shader>("TGV/Film"));
        camera=new GameObject("Film camera",typeof(Camera)).GetComponent<Camera>();
        camera.transform.SetParent(set,false);
        if(scene.IsValid())camera.scene=scene;
        camera.enabled=Application.isPlaying && !scene.IsValid();
        camera.allowMSAA=false;
        camera.cullingMask=1<<30;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color32(12,23,36,255);
        camera.nearClipPlane=.025f;
        camera.farClipPlane=40;
        camera.allowHDR=false;
        camera.useOcclusionCulling=false;
        texture=new RenderTexture(width,width*9/16,24,RenderTextureFormat.ARGB32){ filterMode=FilterMode.Point };
        camera.targetTexture=texture;
        camera.aspect=16f/9f;
        camera.fieldOfView=60;
        if(!film.Ending)actor=new FilmActor(film.lead,set,material,film.id==FilmId.Lunch);
        if(film.id==FilmId.TrueEscape || film.id==FilmId.Savior)
            handlebars=RiderView.Create(camera.transform,material);
        if(film.partner.HasValue)other=new FilmActor(film.partner.Value,set,material);
        var b=new FilmMesh();
        bool bus=film.id==FilmId.Bus, food=film.id==FilmId.Lunch || film.id==FilmId.Traitor || film.id==FilmId.Refuse;
        const int steel=0x223449, shadow=0x132537, linen=0xc4caaf, brass=0xc39351;
        const int lamp=0xffbf71, mint=0x75eac8;
        b.Box(0x263538,V(0,-.051f,0),V(22,.1f,22));
        b.Box(film.Gate?0xad634a:0x254053,V(0,3,10),V(40,11,.1f));
        if(film.Gate)
        {
            b.Rod(0xffc87a,V(.01f,2.25f,8.8f),V(.01f,2.25f,8.84f),.86f,-1,48,0);
            for(int i=-1;i<=1;i+=2)
            {
                b.Box(steel,V(2.67f*i,1.5f,.15f),V(3,3.2f,.45f));
                b.Box(shadow,V(1.28f*i,1.5f,-.1f),V(.27f,3.2f,.34f));
                for(int j=0;j<8;j++)
                    b.Box(j%2==0?brass:shadow,V(1.28f*i,.15f+j*.28f,-.274f),V(.25f,.13f,.018f),V(0,0,i*23));
                b.Box(lamp,V(1.28f*i,2.46f,-.291f),V(.17f,.09f,.08f),default,0);
                b.Box(0x90593b,V(i*1.42f,1.82f,-.082f),V(.065f,3.63f,.065f));
            }
            b.Box(shadow,V(0,2.99f,0),V(6,.38f,.39f));
            for(int i=-1;i<=1;i+=2)
            {
                b.Box(0x82bab8,V(i*.965f,.005f,-.46f),V(.038f,.01f,12));
                for(int j=0;j<4;j++)
                    b.Box(brass,V(i*.15f,.006f,-5+j*.95f),V(.307f,.01f,.049f),V(0,-i*28,0));
            }
        }
        else
        {
            b.Box(steel,V(0,2.91f,0),V(16,.14f,9));
            b.Box(shadow,V(0,.45f,1.74f),V(14,1.32f,.16f));
            b.Box(shadow,V(0,2.64f,1.74f),V(14,.54f,.24f));
            for(int i=-5;i<=5;i++)
            {
                b.Box(0x2a4149,V(i*1.48f+.78f,1.72f,1.73f),V(.098f,1.7f,.15f));
                b.Box(bus ? mint : lamp,V(i*1.48f,2.395f,1.59f),V(1.24f,.036f,.043f),default,0);
            }
            if(bus)
            {
                for(int i=-2;i<=2;i++)
                {
                    b.Box(steel,V(.85f*i,1.03f,.516f),V(.68f,1.58f,.18f),V(-8,0,0));
                    b.Box(0x0a5662,V(.85f*i,1.68f,.436f),V(.684f,.395f,.205f),V(-8,0,0));
                    b.Box(linen,V(.85f*i,1.777f,.315f),V(.394f,.196f,.045f),V(-8,0,0));
                }
                b.Rod(brass,V(-.51f,0,-.02f),V(-.51f,3,-.02f),.032f);
            }
            else
            {
                if(!food) for(int i=0;i<14;i++)
                    b.Box(0x182d3b,V(0,1.109f+i*.092f,1.58f),V(12,.046f,.059f),V(-29,0,0));
                b.Box(0x6d3e30,V(0,.963f,-.8f),V(4,.09f,.78f));
                b.Box(brass,V(0,.969f,-1.19f),V(4,.016f,.009f));
                if(food)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        b.Box(0x589391,V(.445f*i,1.024f,-.733f),V(.59f,.041f,.42f));
                        b.Rod(linen,V(.445f*i,1.042f,-.71f),V(.445f*i,1.171f,-.71f),.082f,.15f);
                        b.Rod(0x18948d,V(.445f*i,1.13f,-.71f),V(.445f*i,1.146f,-.71f),.134f,.144f);
                    }
                    b.Box(steel,V(.791f,1.122f,.163f),V(.472f,.624f,.132f));
                    for(int i=-2;i<=2;i++)
                    {
                        b.Rod(InkColor,V(i*1.34f,2.39f,1),V(i*1.34f,3,1),.018f);
                        b.Rod(0x09796f,V(i*1.34f,2.24f,1),V(i*1.34f,2.47f,1),.273f,.105f);
                        b.Oval(lamp,V(i*1.34f,2.237f,1),V(.152f,.073f,.152f),0,16,0);
                    }
                }
                else
                {
                    b.Box(steel,V(.52f,1.071f,-.854f),V(.45f,.122f,.349f),V(0,19,0));
                    b.Box(linen,V(.52f,1.088f,-.854f),V(.452f,.059f,.355f),V(0,19,0));
                    b.Box(brass,V(.52f,1.14f,-.854f),V(.18f,.014f,.08f),V(0,19,0));
                    b.Rod(steel,V(-.712f,1.01f,-.764f),V(-.712f,1.07f,-.764f),.15f);
                    b.Rod(brass,V(-.712f,1.04f,-.764f),V(-.82f,1.382f,-.764f),.014f);
                    b.Rod(brass,V(-.82f,1.382f,-.764f),V(-.61f,1.606f,-.764f),.014f);
                    b.Rod(0x14594d,V(-.58f,1.494f,-.764f),V(-.61f,1.606f,-.764f),.153f,.063f);
                    b.Oval(lamp,V(-.58f,1.489f,-.764f),V(.125f,.048f,.125f),0,20,0);
                }
            }
        }
        b.Make("Set",set,material);
        b=new FilmMesh();
        var rand=new System.Random(125);
        for(int i=-27;i<=27;i++)
        {
            float h=1.3f+(float)rand.NextDouble()*(film.Gate ? .72f:2.5f), x=i*.85f;
            b.Box(i%3==0 ? shadow:steel,V(x,h*.5f,5.5f),V(.834f,h,1));
            for(int j=0;j<3;j++)
            for(float y=.6f;y<h-.12f;y+=.25f)
                if(rand.Next(3)!=1)b.Box(rand.Next(2)==0 ? 0x257082 : 0xce8449,V(x-.225f+j*.229f,y,4.97f),V(.092f,.094f,.01f),default,0);
        }
        moving=b.Make("Skyline",set,material).transform;
        if(film.Gate)
        {
            b=new FilmMesh();
            for(int i=-6;i<=6;i++)b.Rod(steel,V(.181f*i,0,0),V(.181f*i,2.94f,0),.034f);
            for(int j=0;j<3;j++)b.Box(steel,V(0,.24f+1.07f*j,-.03f),V(2.4f,.111f,.075f));
            b.Box(brass,V(0,1.235f,-.095f),V(.195f,.217f,.058f));
            b.Rod(shadow,V(0,1.244f,-.13f),V(0,1.244f,-.14f),.034f);
            gate=b.Make("Checkpoint",set,material).transform;
        }
        b=new FilmMesh();
        if(film.id==FilmId.Trapped)
        {
            b.Box(linen,Vector3.zero,V(.181f,.113f,.012f));
            b.Box(0xb14331,V(0,.041f,-.009f),V(.174f,.024f,.008f));
            b.Box(steel,V(-.044f,-.014f,-.009f),V(.05f,.056f,.007f));
            b.Box(steel,V(.026f,-.003f,-.009f),V(.053f,.009f,.007f));
            b.Box(steel,V(.019f,-.025f,-.009f),V(.039f,.009f,.007f));
        }
        else if(film.id==FilmId.LastPromise)
        {
            b.Box(0xd3332a,V(0,0,0),V(.15f,.41f,.035f),V(0,0,8));
            b.Box(0xee4732,V(.061f,.107f,0),V(.143f,.2f,.067f),V(0,0,-29));
        }
        else
        {
            b.Box(InkColor,Vector3.zero,V(.143f,.249f,.024f));
            b.Box(0x277271,V(0,0,-.014f),V(.127f,.218f,.01f),default,0);
            b.Oval(mint,V(0,.027f,-.024f),V(.033f,.033f,.008f),0,16,0);
            b.Box(linen,V(0,-.047f,-.024f),V(.081f,.008f,.007f),default,0);
        }
        token=b.Make("Keepsake",set,material).transform;
        bool drop=film.id==FilmId.Death || film.id==FilmId.RiotLoss;
        if(drop || film.id==FilmId.LastPromise || film.id==FilmId.Trapped || film.id==FilmId.Refuse)
        {
            b=new FilmMesh();
            b.Rod(0x244372,V(.32f,-.405f,-.12f),V(.132f,-.122f,.013f),.081f,.053f,9);
            b.Rod(0xf2dfbf,V(.144f,-.141f,.011f),V(.131f,-.12f,.016f),.055f,.054f,9);
            b.Rod(0xd38b59,V(.133f,-.12f,.015f),V(.078f,-.044f,.03f),.044f,.061f,9);
            b.Rod(0xe9a66e,V(.109f,-.062f,-.026f),V(.052f,-.017f,-.03f),.019f,.015f,7);
            var grip=b.Make("Bàn tay",drop?set:token,material).transform;
            if(drop)droppingHand=grip;
        }
        Sample(0);
    }
    const int InkColor=0x131a2b;

    public static float Blackout(float t)
    {
        float blink=Mathf.Pow(Mathf.Max(0,Mathf.Cos(t*2.43f)),12)*.94f;
        return Mathf.Max(blink,Mathf.Max(Mathf.SmoothStep(0,1,(t-8.31f)/1.31f),1-Mathf.SmoothStep(0,1,t/.32f)));
    }

    public void Sample(float t)
    {
        t=Mathf.Clamp(t,0,story.Length);
        Shot=Mathf.Min(2,(int)(t/Film.Beat));
        float flow=calm?.5f:Mathf.SmoothStep(0,1,t/story.Length);
        float breathe=calm?0:.008f*Mathf.Sin(t*2.34f);
        float glance=Mathf.SmoothStep(0,1,(t-2.84f)/1.51f)-Mathf.SmoothStep(0,1,(t-5.1f)/1.42f);
        float last=Mathf.SmoothStep(0,1,(t-6.25f)/1.41f);
        FilmId id=story.id;
        bool bus=id==FilmId.Bus, lunch=id==FilmId.Lunch, boss=id==FilmId.Boss;
        bool down=id==FilmId.Death || id==FilmId.RiotLoss;
        bool police=id==FilmId.Arrested;
        float pass=Mathf.SmoothStep(0,1,(t-2.35f)/4.8f);
        moving.localPosition=V(bus ? (t-5)*1.77f : 0,0,0);
        // Keep the horizon and vertical field of view close to the playable cameras.
        var eye=V(.04f-.08f*flow,1.585f+breathe,-1.48f+.14f*flow);
        var look=V(0,1.49f,0);
        float roll=0;
        float dim=0;
        var tint=Vector4.one;
        if (!story.Ending)
        {
            token.gameObject.SetActive(false);
            float hand=bus ? Mathf.SmoothStep(-25,32,(t-5.8f)/1.78f) :
                lunch ? 10+11*Mathf.Sin(2*t):Mathf.SmoothStep(-8,44,(t-3.14f)/.58f);
            float nod=lunch ? -1+10*glance : bus ? 6-18*pass : -5;
            actor.Pose(V(0,0,0),bus ? 5-32*pass : (lunch?-9:3),nod,t,lunch ? Shot!=1 : (!bus||Shot>0),hand);
            if(!calm && !bus)
            {
                float glanceDown=lunch?.137f:.081f;
                look=Vector3.Lerp(look,V(lunch?-.215f:.056f,1.49f-glanceDown,-.261f),glance);
                eye.z+=boss?.095f*last:0;
            }
            if(bus)
            {
                roll=calm?0:4*Mathf.Sin(t*1.7f)+t*.98f;
                dim=Blackout(t);
                tint=new Vector4(.77f,.941f,1.09f,.78f);
            }
        }
        else
        {
            float open=story.Free || id==FilmId.LastPromise ? pass : 1-pass;
            if(gate!=null)gate.localPosition=V(-open*2.39f,0,-.251f);
            bool promise=id==FilmId.LastPromise;
            bool report=id==FilmId.Truth || id==FilmId.BadCredit;
            bool caught=id==FilmId.Trapped || police;
            bool rescue=id==FilmId.Savior;
            float drop=down?Mathf.SmoothStep(0,1,(t-3.82f)/2.71f):0;
            float walk=Mathf.SmoothStep(0,1,(t-2.78f)/5.04f);
            if(other!=null)
            {
                bool mother=story.partner==Cast.Mother;
                other.root.gameObject.SetActive(!mother || t>=6.96f);
                Vector3 spot=rescue ? V(.79f,0,-.69f+.83f*walk) :
                    caught ? V(1.51f-1.42f*pass,0,-.74f-.43f*pass) :
                    story.Free ? V(.169f,0,1.84f) : V(.161f,0,0);
                other.Pose(spot,rescue?36:caught?35-31*pass:9,2,t+.31f,Shot>0,
                    rescue?54:caught?33*pass:report?glance*23:-14);
            }

            token.gameObject.SetActive(down||report||promise||id==FilmId.Trapped||id==FilmId.Refuse);
            if(story.Free)
            {
                float finish=rescue?-.98f:.5f;
                float travel=calm?Mathf.SmoothStep(0,1,(t-2.3f)/6.63f):walk;
                eye=V(-.18f,1.59f+breathe,Mathf.Lerp(-4.42f,finish,travel));
                look=V(rescue?.45f:.01f,1.43f,2.76f);
                if(rescue)look=Vector3.Lerp(look,V(.79f,1.56f,.14f),last);
                if(handlebars)
                {
                    RiderView.Place(handlebars,camera,calm?0:.35f*Mathf.Sin(t*1.7f),0,0,1-walk,calm);
                    handlebars.localPosition+=Vector3.down*(.42f*last);
                }
            }
            else if(caught)
            {
                eye=V(-.06f,1.58f+breathe,-2.69f+.1f*flow);
                look=V(.142f*pass,1.435f-.236f*last,0);
                if(!police)
                {
                    token.localPosition=eye+V(.051f,-.74f+.549f*last,.47f);
                    token.localRotation=Quaternion.Euler(-15,12,4);
                }
            }
            else if(down)
            {
                float fall=calm?(Shot==0?0:Shot==2?1:drop):drop;
                eye=V(.04f,Mathf.Lerp(1.56f,.285f,fall),-1.385f);
                look=V(0,Mathf.Lerp(1.207f,.065f,fall),-.67f);
                roll=calm?0:fall*24;
                token.localPosition=V(-.042f,Mathf.Lerp(1.19f,.036f,drop),-.705f);
                token.localRotation=Quaternion.Euler(21+69*drop,19,0);
                droppingHand.localRotation=Quaternion.Euler(21,19,0);
                droppingHand.localPosition=V(-.042f+.49f*drop,1.19f-1.88f*drop,-.705f-.391f*drop);
            }
            else if(promise)
            {
                eye=V(-.08f,1.564f+breathe,-1.95f+.397f*last);
                look=V(.02f,1.43f-.22f*glance,-.291f);
                token.localPosition=eye+V(.062f,-.756f+.519f*glance+.449f*last,.612f);
                token.localRotation=Quaternion.Euler(0,0,-7);
            }
            else if(report)
            {
                eye.z-=.126f;
                float read=calm?.42f:1-Mathf.SmoothStep(0,1,(t-1.58f)/2.24f)+.32f*last;
                look=Vector3.Lerp(V(.131f,1.478f,0),V(.092f,1.08f,-.845f),read);
                token.localPosition=V(.103f,1.037f,-.857f+.151f*pass);
                token.localRotation=Quaternion.Euler(90,19,0);
            }
            else
            {
                // The two bowls, or the rejected offer on the phone.
                bool refuse=id==FilmId.Refuse;
                eye.z-=.199f;
                look=refuse?V(.085f,1.315f+.146f*last,-.29f):
                    V(Mathf.Lerp(-.376f,.323f,pass),1.16f+.11f*glance,-.642f);
                token.localPosition=eye+V(.114f,-.118f-.526f*last,.409f);
                token.localRotation=Quaternion.Euler(16,13,-5);
            }
            if(story.partner==Cast.Mother)
                dim=1-Mathf.SmoothStep(0,1,Mathf.Abs(t-6.96f)/.43f);
            if(police || down || id==FilmId.RiotSurvivor)
            {
                float siren=calm?.5f:.5f+.5f*Mathf.Sin(t*4.3f);
                tint=new Vector4(.73f+.41f*siren,.722f,.69f+.53f*(1-siren),1);
            }
            else if(story.Free)tint=Vector4.Lerp(new Vector4(.55f,.82f,1,.6f),new Vector4(1.17f,1.13f,.927f,1),pass);
        }
        material.SetVector(LightId,tint);
        camera.transform.localPosition=eye;
        camera.transform.localRotation=Quaternion.LookRotation(look-eye,Vector3.up)*Quaternion.Euler(0,0,roll);
        Fade=Mathf.Max(dim,1-Mathf.SmoothStep(0,1,t/.32f));
    }

    static void Release(Object obj)
    {
        if(!obj)return;
        if(Application.isPlaying)Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }
    public void Dispose()
    {
        if(!set)return;
        camera.enabled=false;
        camera.targetTexture=null;
        if(texture){texture.Release(); Release(texture);}
        foreach(var filter in set.GetComponentsInChildren<MeshFilter>(true))Release(filter.sharedMesh);
        Release(material);
        Release(set.gameObject);
    }
}
