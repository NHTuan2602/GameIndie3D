using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class RecklessBiker : MonoBehaviour
{
    [Header("Cài đặt Di chuyển")]
    public float forwardSpeed = 90f;
    public float weaveFrequency = 4f;

    [Header("Mô hình 3D (ĐỂ BỐC ĐẦU)")]
    public Transform bikeModel;
    public GameObject npcModel;

    [Header("Cài đặt Bốc Đầu")]
    public float wheelieAngle = -25f;
    public float wheelieSpeed = 5f;

    [Header("Hệ thống Cảnh báo")]
    public Image warningIcon;
    public AudioSource sirenSource;
    public AudioClip warningBeep;

    [Header("Hiệu ứng Tai nạn")]
    public AudioClip screamCrashSound;

    Transform pole,hand;
    bool resolved,hook;
    float elapsed,side,exitTime,sign;
    PursuitManager chase;
    Vector3 exitStart;
    Quaternion exitRotation;
    bool won;
    public bool InRange=>!resolved && elapsed>=.88f;
    public void StartPass(PursuitManager race,bool useHook,float direction)
    {
        chase=race;
        hook=useHook;
        side=direction;
        foreach(var col in GetComponentsInChildren<Collider>())col.enabled=false;
        foreach(var rb in GetComponentsInChildren<Rigidbody>())rb.isKinematic=true;
        if(sirenSource && warningBeep)
        {
            sirenSource.clip=warningBeep;
            sirenSource.volume=.23f;
            sirenSource.Play();
        }
        var skin=npcModel?npcModel.GetComponentInChildren<SkinnedMeshRenderer>():null;
        if(skin && skin.sharedMaterials.Length==5)
        {
            var donor=Resources.Load<GameObject>(race.Boss?"TGV/Cast/Boss":useHook?"TGV/Cast/Officer":"TGV/Cast/Banh");
            var look=npcModel.AddComponent<BaoThuLook>();
            look.body=skin;
            foreach(var t in npcModel.GetComponentsInChildren<Transform>())if(t.name.EndsWith(":Head"))look.head=t;
            if(look.head)
            {
                skin.sharedMaterials=donor.GetComponent<BaoThuLook>().body.sharedMaterials;
                look.Refresh();
            }
        }
        if(hook)
        {
            pole=RideArt.Pole(race.Paint,transform);
            string name=side>0 ? ":LeftHand":":RightHand";
            foreach(var bone in GetComponentsInChildren<Transform>())if(bone.name.EndsWith(name)){hand=bone;break;}
        }
        MoveTo(-race.Gap,5.4f);
    }
    void MoveTo(float z,float x)
    {
        var player=chase.player;
        transform.position=new Vector3(player.transform.position.x+side*x,player.RoadY+1,player.transform.position.z+z);
    }
    public void Resolve(bool success)
    {
        if(resolved)return;
        won=success;
        resolved=true;
        exitRotation=transform.rotation;
        exitStart=transform.position-chase.player.transform.position;
        if(sirenSource)sirenSource.Stop();
        if(hook)sign=1-chase.WindowLeft;
    }
    void LateUpdate()
    {
        if(!chase || !chase.player || chase.Finished){Destroy(gameObject);return;}
        float dt=Time.deltaTime;
        if(!resolved)
        {
            elapsed+=dt;
            float approach=Mathf.SmoothStep(0,1,elapsed/1.6f);
            float cut=chase.Dodging ? 1-chase.WindowLeft:0;
            float forward=hook?9.4f:14.8f;
            MoveTo(Mathf.Lerp(-13,forward,approach)-cut*(hook?1.1f:3.5f),
                Mathf.Lerp(5.65f,hook?4.75f:4.1f,approach)-cut*(hook?.57f:2.32f));
            transform.rotation=Quaternion.Euler(0,-side*(hook?5:14)*Mathf.Max(0,approach-.2f),side*cut*9);
            if(elapsed>=1.6f && !chase.Dodging)chase.Ask(this,hook,side);
        }
        else
        {
            exitTime+=dt;
            float f=Mathf.Clamp01(exitTime/1.25f);
            var end=won?V3(side*8,0,-12):V3(-side*9,0,45);
            transform.position=chase.player.transform.position+Vector3.Lerp(exitStart,end,f*f);
            transform.rotation=Quaternion.Slerp(exitRotation,Quaternion.Euler(won?-f*31:0,side*(won?f*69:-18),side*(won?f*54:8)),Mathf.SmoothStep(0,1,f*3));
            if(f>=1)Destroy(gameObject);
        }
        if(pole)
        {
            float swing=resolved?Mathf.Lerp(sign,0,exitTime*3):chase.Dodging?1-chase.WindowLeft:0;
            var handPos=hand ? hand.position:transform.position+V3(-side,2.15f,1);
            var target=chase.player.transform.position+V3(side*(1-swing)*3.4f,3.6f,2.8f+3*(1-swing));
            pole.position=handPos;
            pole.rotation=Quaternion.LookRotation(target-handPos);
            pole.localScale=V3(1,1,1.12f+swing*.54f);
        }
    }
    static Vector3 V3(float x,float y,float z)=>new Vector3(x,y,z);
    void OnDestroy()
    {
        if(pole)RideArt.Remove(pole);
    }
}
