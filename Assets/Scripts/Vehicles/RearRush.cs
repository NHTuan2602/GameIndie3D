using UnityEngine;
using UnityEngine.UI;
using static GameLanguage;
using static SurvivalUI;

// An EX commits to a line at the start of the warning. Steering away beats the charge.
public sealed class RearRush : MonoBehaviour
{
    public const float Reaction=1.8f;
    PursuitManager race;
    RecklessBiker rig;
    Transform hero;
    RectTransform card;
    Image icon;
    TMPro.TMP_Text advice;
    Camera mirror;
    RenderTexture glass;
    float lane,time,side;
    bool passed,broken;
    float wreckTime;
    Vector3 start;
    public bool Danger=>!passed && !broken;
    public float Line=>lane;
    public float Remaining=>Reaction-time;

    public void Begin(PursuitManager manager,RecklessBiker driver)
    {
        race=manager;
        rig=driver;
        rig.enabled=false;
        hero=race.player.transform;
        foreach(var col in GetComponentsInChildren<Collider>())col.enabled=false;
        foreach(var rb in GetComponentsInChildren<Rigidbody>())rb.isKinematic=true;
        lane=hero.position.x;
        side=lane<-6?1:-1;
        if(rig.sirenSource && rig.warningBeep)
        {
            rig.sirenSource.clip=rig.warningBeep;
            rig.sirenSource.spatialBlend=0;
            rig.sirenSource.volume=.49f;
            rig.sirenSource.Play();
        }
        var old=GameObject.FindGameObjectWithTag("WarningIcon");
        var sprite=old?old.GetComponent<Image>():null;
        card=CanvasRoot("EX • Nhìn sau",465);
        var frame=Panel(card,"Gương",new Color32(9,21,29,255),.027f,.354f,.219f,.24f).transform;
        var surface=new GameObject("Gương chiếu hậu",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
        surface.transform.SetParent(frame,false);
        surface.rectTransform.anchorMin=new Vector2(.019f,.244f);
        surface.rectTransform.anchorMax=new Vector2(.981f,.975f);
        surface.rectTransform.offsetMin=surface.rectTransform.offsetMax=Vector2.zero;
        surface.raycastTarget=false;
        glass=new RenderTexture(512,240,16){filterMode=FilterMode.Point};
        surface.texture=glass;
        surface.uvRect=new Rect(1,0,-1,1);
        mirror=new GameObject("EX mirror",typeof(Camera)).GetComponent<Camera>();
        mirror.transform.SetParent(transform,false);
        mirror.allowHDR=mirror.allowMSAA=false;
        mirror.clearFlags=CameraClearFlags.SolidColor;
        mirror.backgroundColor=new Color32(23,30,48,255);
        mirror.nearClipPlane=.1f;
        mirror.farClipPlane=165;
        mirror.targetTexture=glass;
        mirror.depth=-5;
        var font=race.statusUI?race.statusUI.font:null;
        advice=Label(frame,font,21,.03f,0,.94f,.24f,"");
        advice.alignment=TMPro.TextAlignmentOptions.Center;
        advice.color=new Color32(255,199,65,255);
        icon=Panel(card,"Cảnh báo EX",Color.white,.426f,.218f,.148f,.139f);
        if(sprite && sprite.sprite){icon.sprite=sprite.sprite;icon.preserveAspect=true;sprite.enabled=false;}
        else icon.color=new Color(1,.15f,.06f,.55f);
        rig.warningIcon=icon;
        SetPose();
    }

    void SetPose()
    {
        float z=(time-Reaction)*Mathf.Max(28,rig.forwardSpeed-race.player.baseSpeed);
        float ahead=Mathf.Max(0,time-Reaction);
        float weave= Mathf.SmoothStep(0,1,(ahead-.36f)/.98f);
        float x=lane+weave*side*(4.7f+3.3f*Mathf.Sin(ahead*rig.weaveFrequency));
        float tilt=Mathf.SmoothStep(0,1,(time-.55f)/.75f)*(1-Mathf.SmoothStep(0,1,(ahead-1.28f)/.84f));
        transform.position=new Vector3(x,race.player.RoadY+1+tilt*.72f,hero.position.z+z);
        transform.rotation=Quaternion.Euler(0,weave*side*Mathf.Cos(ahead*rig.weaveFrequency)*16,0);
        rig.bikeModel.localRotation=Quaternion.Euler(rig.wheelieAngle*tilt,0,-weave*side*Mathf.Sin(ahead*rig.weaveFrequency)*9);
        if(time<Reaction)
        {
            bool clear=Mathf.Abs(lane-hero.position.x)>3.65f;
            icon.enabled=!clear;
            float blink=.48f+.52f*Mathf.Abs(Mathf.Cos(time*10.47f));
            var tint=icon.sprite?Color.white:new Color(1,.15f,.06f);
            tint.a=blink;
            icon.color=tint;
            advice.text=clear?V("EX   /   ĐÃ TRÁNH","EX   /   CLEAR","EX   /   A SALVO"):
                V("EX SAU LƯNG  •  ĐỔI LÀN","EX BEHIND  •  MOVE","EX DETRÁS  •  CAMBIA");
            // Keep the bike inside the mirror during the close pass.
            var eye=hero.position+new Vector3((lane-hero.position.x)*.38f,4.1f,6.4f);
            mirror.transform.position=eye;
            mirror.transform.LookAt(transform.position+Vector3.up*2.1f);
            mirror.fieldOfView=Mathf.Clamp(2*Mathf.Atan(4.35f/Vector3.Distance(eye,transform.position))*Mathf.Rad2Deg,14,78);
        }
    }
    void Silence()
    {
        if(rig.sirenSource)rig.sirenSource.Stop();
        if(card)card.gameObject.SetActive(false);
        if(mirror)mirror.enabled=false;
    }
    public void Wreck()
    {
        if(broken)return;
        broken=true;
        start=transform.position;
        Silence();
        if(rig.screamCrashSound && race.uiAudioSource)race.uiAudioSource.PlayOneShot(rig.screamCrashSound,.45f);
    }
    void LateUpdate()
    {
        if(!race || race.Finished){Silence();Destroy(gameObject);return;}
        if(Time.timeScale==0){card.gameObject.SetActive(false);mirror.enabled=false;return;}
        if(broken)
        {
            wreckTime+=Time.deltaTime;
            transform.position=start+new Vector3(7*side* wreckTime,10*wreckTime-13*wreckTime*wreckTime,13*wreckTime);
            transform.Rotate(190*Time.deltaTime,76*Time.deltaTime,250*Time.deltaTime);
            if(wreckTime>.94f)Destroy(gameObject);
            return;
        }
        if(!passed){card.gameObject.SetActive(true);mirror.enabled=true;}
        time+=Time.deltaTime;
        SetPose();
        if(!passed && time>=Reaction)
        {
            Silence();
            passed=true;
            if(Mathf.Abs(hero.position.x-lane)<=3.65f && race.player.Height<2.5f)
            {
                race.GameOver(V("BỊ EX TÔNG TỪ SAU","REAR-ENDED","CHOQUE TRASERO"));
                return;
            }
            race.EvadedRear();
        }
        if(passed && Physics.CheckBox(transform.position+Vector3.up*1.4f,new Vector3(1.3f,1.4f,2.5f),transform.rotation))
        {
            foreach(var col in Physics.OverlapBox(transform.position+Vector3.up*1.4f,new Vector3(1.3f,1.4f,2.5f),transform.rotation))
                if(col.CompareTag("Obstacle")){Wreck();return;}
        }
        if(time>Reaction+3.3f)Destroy(gameObject);
    }
    void OnDestroy()
    {
        if(card)Destroy(card.gameObject);
        if(mirror)mirror.targetTexture=null;
        if(glass){glass.Release();Destroy(glass);}
    }
}
