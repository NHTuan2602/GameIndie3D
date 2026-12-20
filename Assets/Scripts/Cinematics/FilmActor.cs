using UnityEngine;
using static FilmMesh;

public enum Cast { Boss, Nam, Banh, Player, Mother, Officer }

public sealed class FilmActor
{
    public readonly Transform root;
    readonly Transform head,spine,right,fore,hand,prop;
    readonly Quaternion headRest,armRest,foreRest,spineRest;
    readonly Cast role;
    readonly BaoThuLook look;
    static Transform Bone(Transform model,string id)
    {
        foreach(var t in model.GetComponentsInChildren<Transform>())
            if(t.name.EndsWith(":"+id))return t;
        throw new System.InvalidOperationException(id);
    }
    public static void Relax(Transform model)
    {
        // The original FBX is in T pose. Apply rotations in model space to preserve the bind pose.
        foreach(var side in new[]{"Left","Right"})
        {
            float direction=side=="Left"?1:-1;
            Transform arm=Bone(model,side+"Arm");
            arm.rotation=Quaternion.AngleAxis(72*direction,model.forward)*arm.rotation;
            var forearm=Bone(model,side+"ForeArm");
            forearm.rotation=Quaternion.AngleAxis(-14,model.right)*forearm.rotation;
        }
    }

    public FilmActor(Cast who,Transform set,Material material,bool bowlProp=false)
    {
        role=who;
        var prefab=Resources.Load<GameObject>("TGV/Cast/"+who);
        var model=Object.Instantiate(prefab,set,false);
        root=model.transform;
        root.localScale=Vector3.one*.245f;
        foreach(var t in model.GetComponentsInChildren<Transform>())t.gameObject.layer=30;
        look=model.GetComponent<BaoThuLook>();
        head=look.head;
        spine=Bone(root,"Spine2");
        right=Bone(root,"RightArm");
        fore=Bone(root,"RightForeArm");
        hand=Bone(root,"RightHand");
        headRest=head.localRotation;
        spineRest=spine.localRotation;
        armRest=right.localRotation;
        foreRest=fore.localRotation;
        if(bowlProp || who==Cast.Banh)
        {
            var b=new FilmMesh();
            if(bowlProp)
            {
                b.Rod(0xffedd4,Vector3.zero,V(0,.118f,0),.073f,.15f);
                b.Rod(0x1e608c,V(0,.085f,0),V(0,.102f,0),.133f,.145f);
                b.Oval(0xfff5da,V(0,.12f,0),V(.142f,.047f,.142f));
                for(int j=0;j<2;j++)b.Rod(0x894326,V(.021f,.114f,0),V(.14f+.035f*j,.326f,0),.007f);
            }
            else
            {
                b.Box(0x141724,V(0,.072f,0),V(.132f,.249f,.022f));
                b.Box(0x375567,V(0,.072f,-.013f),V(.118f,.222f,.009f));
                b.Oval(0x171926,V(-.039f,.15f,-.022f),V(.013f,.013f,.004f));
            }
            prop=b.Make("Hand prop",set,material).transform;
        }
    }
    public void Pose(Vector3 position,float yaw,float nod,float t,bool speaking,float gesture)
    {
        root.localPosition=position+Vector3.up*(.006f*Mathf.Sin(2.4f*t));
        root.localRotation=Quaternion.Euler(0,180+yaw,0);
        spine.localRotation=spineRest*Quaternion.Euler(Mathf.Sin(t*1.9f)*2,Mathf.Sin(t)*3,0);
        head.localRotation=headRest*Quaternion.Euler(-nod+(speaking?3*Mathf.Sin(9*t):0),6*Mathf.Sin(1.71f*t),role==Cast.Nam?5:0);
        right.localRotation=armRest;
        fore.localRotation=foreRest;
        float raise=prop || role==Cast.Boss ? 31:4;
        right.rotation=Quaternion.AngleAxis(-raise-gesture*.58f,root.right)*right.rotation;
        fore.rotation=Quaternion.AngleAxis(-(prop?52:28)-gesture*.66f-3*Mathf.Sin(3*t),root.right)*fore.rotation;
        if(prop)
        {
            prop.position=hand.position+root.forward*.071f+Vector3.up*(role==Cast.Nam?.032f:.009f);
            prop.rotation=Quaternion.Euler(0,yaw,role==Cast.Nam?0:-9);
        }
        look.Refresh();
    }
}
