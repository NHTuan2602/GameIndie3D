using UnityEngine;

public class DynamicCamera : MonoBehaviour
{
    [Header("Mục tiêu")]
    public Transform target; // Kéo PlayerBike vào đây

    [Header("Cài đặt Góc nhìn thứ nhất")]
    // Độ cao ghế ngồi để nhìn bao quát hơn (Y = 2.5)
    public Vector3 offset = new Vector3(0, 2.5f, 0.2f);

    [Header("Góc ngắm & Bù trừ bẻ cong")]
    public float lookDistance = 20f;

    // BIẾN BÙ TRỪ: Đặt SỐ DƯƠNG để mắt liếc sang PHẢI (Chữ C ngược).
    // Phù hợp khi CurveStrength đang là số dương (ví dụ: 0.0002)
    public float curveLookOffsetX = 1.5f;

    public float followSpeed = 15f;
    public float lookSpeed = 10f;

    EscapeBikeController bike;
    Camera view;
    float fov;
    RiderView hands;

    void Start()
    {
        bike=target?target.GetComponent<EscapeBikeController>():null;
        view=GetComponent<Camera>();
        if(!bike || !view)return;
        transform.localScale=Vector3.one;
        fov=view.fieldOfView;
        view.nearClipPlane=.055f;
        hands=gameObject.AddComponent<RiderView>();
        hands.Setup(view);
    }

    void LateUpdate()
    {
        if(!target || Time.deltaTime<=0)return;
        if(!bike || !view)
        {
            transform.position=Vector3.Lerp(transform.position,target.position+target.TransformDirection(offset),followSpeed*Time.deltaTime);
            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(target.position+target.forward*lookDistance+Vector3.right*curveLookOffsetX-transform.position),lookSpeed*Time.deltaTime);
            return;
        }
        var chase=PursuitManager.instance;
        float evade=chase?chase.Lean:0,shake=chase?chase.Hit:0;
        bool calm=GameLanguage.ReduceMotion;
        float roll=calm?0:-bike.Steering*3-evade*11;
        float boost=Mathf.InverseLerp(bike.baseSpeed,bike.maxRampSpeed,bike.forwardSpeed);
        float pitch=calm?0:bike.Pitch*.67f+3*bike.Landing+shake*Mathf.Sin(Time.time*42)*3;
        // Match the rider's coordinates even when the camera is reparented or time is slowed.
        Vector3 eye=offset+new Vector3(evade*(calm?.17f:.74f),-Mathf.Abs(evade)*.19f,0);
        transform.position=target.position+target.TransformDirection(eye);
        var gaze=target.TransformDirection(new Vector3(curveLookOffsetX*.44f,-offset.y,lookDistance-offset.z));
        transform.rotation=Quaternion.LookRotation(gaze,target.up)*Quaternion.Euler(pitch,0,roll);
        view.fieldOfView=Mathf.Lerp(view.fieldOfView,fov+(calm?0:boost*9f),1-Mathf.Exp(-7*Time.deltaTime));
        hands.Pose(bike.Steering,evade,bike.Landing,boost,calm,
            bike.forwardSpeed/Mathf.Max(1,bike.maxRampSpeed),chase?chase.ThrowPhase:0);
    }
}
