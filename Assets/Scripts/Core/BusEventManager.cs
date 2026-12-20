using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class BusEventManager : MonoBehaviour
{
    [Header("Nhân vật Thằng Bạn")]
    public Transform friendBody;
    public Transform seatTarget;
    public float walkSpeed = 1.5f;

    // ==========================================
    // ĐÃ THÊM: Kết nối với bộ điều khiển Hoạt ảnh
    // ==========================================
    public Animator friendAnimator;

    [Header("Vật phẩm & Màn hình")]
    public GameObject waterBottle;
    public Image blackScreenFade;
    public string nextSceneName = "CampuchiaScene";

    [Header("Góc nhìn (Đã chốt cứng tọa độ chuẩn)")]
    public Camera playerCamera;

    [Header("--- KỊCH BẢN HỘI THOẠI TRÊN XE ---")]
    public DialogueLine[] introLines;

    private bool hasReachedSeat = false;

    void Start()
    {
        StreetBlocks.SetUp(playerCamera.transform,true);
        // The imported walk rig is over two metres behind its controller. Align its hips to the aisle.
        var block=friendBody.GetComponent<CharacterController>();
        if(block)block.enabled=false;
        if(friendAnimator)friendAnimator.transform.localPosition=new Vector3(0,-.8f,0);
        playerCamera.nearClipPlane=.055f;
        if(seatTarget)seatTarget.position=new Vector3(.42f,3.98f,5.83f);
        waterBottle.SetActive(false);
        if (friendAnimator && friendAnimator.isHuman)
        {
            var costume=Instantiate(Resources.Load<GameObject>("TGV/Cast/Banh"),friendAnimator.transform,false);
            var anim=costume.GetComponent<Animator>();
            if(anim && anim.isHuman)
            {
                foreach(var skin in friendAnimator.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if(!skin.transform.IsChildOf(costume.transform))skin.enabled=false;
                anim.runtimeAnimatorController=friendAnimator.runtimeAnimatorController;
                anim.applyRootMotion=false;
                friendAnimator.enabled=false;
                // The seat is behind the player's starting view. Keep the seated pose current before the turn.
                anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                anim.enabled=true;
                friendAnimator=anim;
            }
            else Destroy(costume);
        }

        if (blackScreenFade != null)
        {
            blackScreenFade.gameObject.SetActive(true);
            blackScreenFade.color = new Color(0, 0, 0, 0);
        }

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player != null) player.canWalk = false;

        // Bật animation đi bộ ngay khi mới vào Scene
        if (friendAnimator != null) friendAnimator.SetBool("isWalking", true);
    }

    void Update()
    {
        if (!hasReachedSeat && !drinking)
        {
            Vector3 step=seatTarget.position-friendBody.position;
            float turn=Mathf.SmoothStep(0,1,1-step.magnitude/1.47f);
            Quaternion approach=Quaternion.LookRotation(new Vector3(.126f,0,1));
            friendBody.rotation=Quaternion.Slerp(approach,Quaternion.Euler(0,160,0),turn);
            friendBody.position=Vector3.MoveTowards(friendBody.position,seatTarget.position,walkSpeed*Time.deltaTime);
            if (step.magnitude<.045f)
            {
                hasReachedSeat=true;
                friendBody.position=seatTarget.position;
                if (friendAnimator != null)
                {
                    friendAnimator.SetBool("isWalking", false); // Tắt đi bộ
                    friendAnimator.SetTrigger("Sit"); // Kích hoạt hoạt ảnh ngồi
                }

                StartCoroutine(DialogueAndWaterSequence());
            }
        }
    }

    IEnumerator DialogueAndWaterSequence()
    {
        // Blend into the adjacent seat before handing over the bottle.
        var gaze=playerCamera.transform.rotation;
        var user=FindFirstObjectByType<PlayerMovement>();
        if(user)user.canLook=false;
        for(float t=0;t<1.18f;t+=Time.deltaTime)
        {
            playerCamera.transform.rotation=Quaternion.Slerp(gaze,Quaternion.LookRotation(new Vector3(-1,-.08f,-.55f)),Mathf.SmoothStep(0,1,t/1.18f));
            yield return null;
        }

        if (DialogueManager.instance != null)
        {
            if(user)user.AlignView();
            DialogueManager.instance.StartDialogue(StoryText.Ride(introLines), null);

            while (DialogueManager.instance.dialoguePanel.activeSelf)
            {
                yield return null;
            }
        }

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player != null) player.canWalk = false;

        if (playerCamera != null)
        {
            Rigidbody rb = waterBottle.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }

            waterBottle.transform.SetParent(playerCamera.transform, false);
            waterBottle.transform.localPosition = new Vector3(.64f, -.61f, 1.29f);
            waterBottle.transform.localRotation = Quaternion.Euler(-8.7f, -18.57f, 10f);
            waterBottle.transform.localScale = Vector3.one * .68f;
        }

        waterBottle.SetActive(true);
        drinkHint=SurvivalUI.CanvasRoot("Drink",850);
        var bar=SurvivalUI.Panel(drinkHint,"Prompt",SurvivalUI.Ink,.338f,.115f,.324f,.083f);
        if(DialogueManager.instance && DialogueManager.instance.dialogueText)
            filmFont=DialogueManager.instance.dialogueText.font;
        var hint=SurvivalUI.Label(bar.transform,filmFont,30,.04f,0,.92f,1,
            "[ E ]    "+GameLanguage.V("Uống nước","Drink water","Beber agua"));
        hint.alignment=TMPro.TextAlignmentOptions.Center;
        if(player){player.AlignView();player.canLook=true;}
    }

    RectTransform drinkHint;
    TMPro.TMP_FontAsset filmFont;
    bool drinking;
    public void StartBlackout()
    {
        if(drinking)return;
        drinking=true;
        if(drinkHint)Destroy(drinkHint.gameObject);
        var player=FindFirstObjectByType<PlayerMovement>();
        if(player)player.LockAllForDialogue();
        StartCoroutine(DrinkSequence());
    }

    Quaternion drinkGaze;
    Transform headBone,upper,elbow,wrist,phone;
    Material phoneMaterial;
    float takeCall;

    void PrepareCall()
    {
        if(!friendAnimator || !friendAnimator.isHuman)return;
        headBone=friendAnimator.GetBoneTransform(HumanBodyBones.Head);
        upper=friendAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        elbow=friendAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        wrist=friendAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
        if(!headBone || !upper || !elbow || !wrist)return;
        phoneMaterial=new Material(Resources.Load<Shader>("TGV/Film"));
        var b=new FilmMesh();
        b.Box(0x111929,Vector3.zero,new Vector3(.173f,.345f,.038f));
        b.Box(0x278782,new Vector3(0,0,-.021f),new Vector3(.15f,.312f,.01f));
        b.Oval(0x202433,new Vector3(-.051f,.13f,.023f),new Vector3(.018f,.018f,.01f));
        phone=b.Make("Cuộc gọi",transform,phoneMaterial).transform;
        phone.gameObject.layer=friendBody.gameObject.layer;
    }

    void LateUpdate()
    {
        if(!phone)return;
        var right=-headBone.right;
        var target=headBone.position+right*.266f+headBone.forward*.16f-Vector3.up*.023f;
        // Aim the elbow outwards, then bend the forearm up to the ear.
        Vector3 bend=upper.position+right*.38f+headBone.forward*.56f-Vector3.up*.48f;
        upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(elbow.position-upper.position,bend-upper.position),takeCall)*upper.rotation;
        elbow.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(wrist.position-elbow.position,target-elbow.position),takeCall)*elbow.rotation;
        phone.position=wrist.position+(Vector3.up*.253f-right*.177f)*takeCall;
        phone.rotation=Quaternion.LookRotation(-right+headBone.forward*.48f)*Quaternion.Euler(-8,0,-47+55*takeCall);
    }

    void OnDestroy()
    {
        if(phone)Destroy(phone.GetComponent<MeshFilter>().sharedMesh);
        if(phoneMaterial)Destroy(phoneMaterial);
    }
    public void SampleBlackout(float t)
    {
        takeCall=Mathf.SmoothStep(0,1,(t-5.4f)/1.66f);
        var cameraTransform=playerCamera.transform;
        float slump=Mathf.SmoothStep(0,1,(t-6.5f)/3.1f);
        float turn=Mathf.SmoothStep(0,1,(t-.1f)/1.8f);
        if(GameLanguage.ReduceMotion)
        {
            cameraTransform.rotation=drinkGaze;
            return;
        }
        cameraTransform.rotation=drinkGaze*Quaternion.Euler(4-4*turn+20*slump,Mathf.Sin(t)*1.3f,5-4*turn+slump*17);
    }

    IEnumerator DrinkSequence()
    {
        if(waterBottle && playerCamera)
        {
            var bottle=waterBottle.transform;
            Vector3 start=bottle.localPosition;
            Quaternion rotation=bottle.localRotation;
            Quaternion gaze=playerCamera.transform.localRotation;
            for(float t=0;t<2.6f;t+=Time.deltaTime)
            {
                float lift=Mathf.SmoothStep(0,1,t/1.18f);
                float fall=Mathf.SmoothStep(0,1,(t-1.68f)/.92f);
                bottle.localPosition=Vector3.Lerp(start,new Vector3(.083f,-.248f,.482f),lift)
                    +new Vector3(.21f,-.961f,.32f)*fall;
                bottle.localRotation=rotation*Quaternion.Euler(-63*lift+53*fall,0,23*lift);
                if(!GameLanguage.ReduceMotion)
                    playerCamera.transform.localRotation=gaze*Quaternion.Euler(-8*lift+24*fall,0,13*fall);
                if(blackScreenFade)blackScreenFade.color=new Color(0,0,0,fall);
                yield return null;
            }
            waterBottle.SetActive(false);
        }
        if(playerCamera)
        {
            PrepareCall();
            Vector3 focus=headBone?headBone.position+Vector3.up*.058f:friendBody.position+Vector3.up*1.45f;
            var view=playerCamera.transform;
            drinkGaze=Quaternion.LookRotation(focus-view.position,Vector3.up);
            if(blackScreenFade)blackScreenFade.color=Color.clear;
        }
        yield return FilmPlayer.Play(FilmId.Bus,filmFont);
        SceneManager.LoadScene(nextSceneName);
    }
}
