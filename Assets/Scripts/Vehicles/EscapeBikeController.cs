using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class EscapeBikeController : MonoBehaviour
{
    [Header("Cài đặt Di chuyển")]
    public float baseSpeed = 40f;
    public float maxRampSpeed = 65f;  // Tốc độ vọt lên tối đa khi bay dốc
    public float deceleration = 2f;   // Độ gắt của phanh khi giảm từ 65 về 60
    public float steerSpeed = 30f;
    public float gravity = -15f;

    [Header("Radar Định vị Làn đường")]
    public float leftLaneBoundary = -5f;
    public float rightLaneBoundary = 5f;

    [Header("Giao diện UI (KÉO PANEL GAME OVER VÀO ĐÂY)")]
    public GameObject gameOverPanel;

    public int currentDetectedLane = 2;
    public float forwardSpeed = 60f;
    public bool Airborne {get; private set;}
    public float Steering {get; private set;}
    public float Pitch {get; private set;}
    public float Landing {get; private set;}
    public bool Falling => isFalling;
    public float GroundY {get; private set;}
    public float Height => Mathf.Max(0,transform.position.y-GroundY);
    public float RoadY => GroundY+controller.center.y-Mathf.Max(controller.radius,controller.height*.5f);
    CharacterController controller;
    bool isFalling;
    float climb,hold,vertical,slowTimer;
    ObstacleSpawner traffic;

    void Awake()
    {
        controller=GetComponent<CharacterController>();
        traffic=FindFirstObjectByType<ObstacleSpawner>();
        forwardSpeed=baseSpeed;
        GroundY=transform.position.y;
    }

    public void Launch(float rise=2.65f)
    {
        if(Airborne||isFalling)return;
        Airborne=true;
        climb=rise;
        vertical=10.8f;
        forwardSpeed=Mathf.Min(maxRampSpeed,Mathf.Max(forwardSpeed+17,baseSpeed+16));
        hold=.7f;
        slowTimer=0;
        BikeAudioManager.instance?.PlayJump();
        PursuitManager.instance?.OnJump();
    }

    public void Slow(float penalty)
    {
        hold=0;
        forwardSpeed=Mathf.Max(0,Mathf.Min(baseSpeed,forwardSpeed)-penalty);
        slowTimer=3;
    }

    void Update()
    {
        float dt=Time.deltaTime;
        if(isFalling||dt<=0)return;
        var chase=PursuitManager.instance;
        if(chase && chase.Finished && !chase.Coasting)return;
        hold-=dt;
        slowTimer-=dt;
        if(forwardSpeed>baseSpeed && hold<=0)
            forwardSpeed=Mathf.MoveTowards(forwardSpeed,baseSpeed,Mathf.Max(deceleration,5)*dt);
        if(forwardSpeed<baseSpeed && slowTimer<=0 && !(chase && chase.Coasting))
            forwardSpeed=Mathf.MoveTowards(forwardSpeed,baseSpeed,4.5f*dt);

        if(chase && chase.Coasting)forwardSpeed=Mathf.MoveTowards(forwardSpeed,0,23*dt);
        bool prompt=chase && (chase.Dodging || chase.Coasting || chase.ScriptedControls);
        var input=prompt?0:CityTour.Active?CityTour.Steering:Input.GetAxisRaw("Horizontal");
        Steering=Mathf.MoveTowards(Steering,input,7.5f*dt);
        float swerve=chase?chase.Lean*8:0;
        float next=transform.position.x+(Steering*steerSpeed*(Airborne?.61f:1)+swerve)*dt;
        if(traffic && traffic.laneCenters.Length==4)
        {
            var lanes=traffic.laneCenters;
            next=Mathf.Clamp(next,lanes[0]-3.8f,lanes[3]+3.8f);
            currentDetectedLane=1;
            for(int i=1;i<4;i++)if(next>(lanes[i-1]+lanes[i])*.5f)currentDetectedLane=i+1;
        }
        float dy;
        if(Airborne && climb>0)
        {
            dy=Mathf.Min(climb,forwardSpeed*.177f*dt);
            climb-=dy;
        }
        else
        {
            if(controller.isGrounded && !Airborne)vertical=-3;
            float a=Airborne ? Mathf.Min(-20,gravity):gravity;
            dy=vertical*dt+.5f*a*dt*dt;
            vertical+=a*dt;
        }
        var collision=controller.Move(new Vector3(next-transform.position.x,dy,forwardSpeed*dt));
        Landing=Mathf.MoveTowards(Landing,0,dt*3);
        if((collision & CollisionFlags.Below)!=0 && dy<=0)
        {
            // The original ramp truck has a drivable roof. It must not raise the road for later spawns.
            GroundY=Mathf.Min(GroundY,transform.position.y);
            if(Airborne)Landing=1;
            Airborne=false;
            vertical=-3;
        }
        float target=Airborne?Mathf.Clamp(-vertical*.77f,-9,8):0;
        Pitch=Mathf.MoveTowards(Pitch,target,52*dt);
    }

    public void TriggerFallDeath()
    {
        if (isFalling || (PursuitManager.instance && PursuitManager.instance.Finished)) return;
        StartCoroutine(FallAndDieRoutine());
    }

    IEnumerator FallAndDieRoutine()
    {
        isFalling = true;
        Debug.Log("<color=red>SAI ĐƯỜNG RỒI! XE ĐANG VĂNG XUỐNG VỰC...</color>");

        if (controller != null) controller.enabled = false;

        float timer = 0f;
        Vector3 fallVelocity = Vector3.zero;

        // Cho xe lộn nhào rơi tự do trong 2.5 giây
        while (timer < 2.5f)
        {
            timer += Time.deltaTime;
            fallVelocity.y += -30f * Time.deltaTime;
            fallVelocity.z = baseSpeed * 0.5f;
            transform.position += fallVelocity * Time.deltaTime;
            transform.Rotate(new Vector3(150, 50, 0) * Time.deltaTime);
            yield return null;
        }

        Debug.Log("HIỆN MÀN HÌNH GAME OVER");

        // BẬT PANEL GAME OVER THAY VÌ LOAD LẠI SCENE
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("Bạn quên kéo Panel Game Over vào script EscapeBikeController rồi!");
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Vector3 pos = transform.position;
        Gizmos.DrawLine(new Vector3(leftLaneBoundary, pos.y, pos.z - 10), new Vector3(leftLaneBoundary, pos.y, pos.z + 50));
        Gizmos.DrawLine(new Vector3(rightLaneBoundary, pos.y, pos.z - 10), new Vector3(rightLaneBoundary, pos.y, pos.z + 50));
    }
}