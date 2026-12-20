using UnityEngine;

// Share the guards' humanoid locomotion with the annex and the escape scene.
public sealed class StreetActor : MonoBehaviour
{
    Animator rig;
    Transform arm,fore,head;
    float signal,speed;
    public static StreetActor Spawn(Cast role,Transform parent,RuntimeAnimatorController controller,Vector3 feet,float scale=.245f)
    {
        var model=Instantiate(Resources.Load<GameObject>("TGV/Cast/"+role),feet,Quaternion.identity,parent);
        model.transform.localScale=Vector3.one*scale;
        var person=model.AddComponent<StreetActor>();
        person.rig=model.GetComponent<Animator>();
        if(controller)
        {
            person.rig.runtimeAnimatorController=controller;
            person.rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            person.rig.applyRootMotion=false;
            person.rig.enabled=true;
        }
        else FilmActor.Relax(model.transform);
        if(person.rig.isHuman)
        {
            person.arm=person.rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            person.fore=person.rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            person.head=person.rig.GetBoneTransform(HumanBodyBones.Head);
        }
        return person;
    }
    public void Move(Vector3 position,Vector3 direction,float pace,float point=0)
    {
        direction.y=0;
        transform.position=position;
        if(direction.sqrMagnitude>.001f)
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*325);
        speed=Mathf.MoveTowards(speed,pace,Time.deltaTime*6);
        signal=Mathf.MoveTowards(signal,point,Time.deltaTime*3.8f);
        if(!rig.runtimeAnimatorController)return;
        rig.SetBool("isWalking",speed>.1f && speed<1.5f);
        rig.SetBool("isRunning",speed>=1.5f);
        rig.speed=Mathf.Lerp(.94f,1.21f,speed*.45f);
    }
    void LateUpdate()
    {
        if(!head || signal<.001f || !fore || !arm)return;
        Vector3 aim=transform.forward+transform.right*.24f+Vector3.up*(.56f-.34f*signal);
        arm.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(fore.position-arm.position,aim),signal)*arm.rotation;
        var palm=rig.GetBoneTransform(HumanBodyBones.RightHand);
        if(palm)fore.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(palm.position-fore.position,aim-Vector3.up*.34f),signal)*fore.rotation;
        head.rotation=Quaternion.AngleAxis(9*signal,Vector3.up)*head.rotation;
    }
}
