using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class EnemyPatrol : MonoBehaviour
{
    public static bool isPlayerHidden = false;

    private static readonly List<EnemyPatrol> guards = new List<EnemyPatrol>();
    private Transform playerEyes;
    private Vector3 lastSeen;
    private float ignoreStepsUntil;
    private float nextNoise;
    private static float catchCooldown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetGuards()
    {
        guards.Clear();
        isPlayerHidden = false;
        totalChasingEnemies = 0;
        catchCooldown = 0;
    }

    static float Suspicion => GameManager.instance == null ? 0f : GameManager.instance.survival.suspicion / 100f;
    public static float HearingRadius(bool crouching, bool sprinting, float suspicion)
        => (crouching ? 1.1f : sprinting ? 9f : 3.5f) * (1f + Mathf.Clamp01(suspicion) * .45f);

    public static float NearestDistance(Vector3 point)
    {
        float nearest = 30f;
        foreach (var guard in guards)
            if (guard.Ready && Mathf.Abs(guard.transform.position.y - point.y) < 2.3f)
                nearest = Mathf.Min(nearest, Vector3.Distance(guard.transform.position, point));
        return nearest;
    }

    public static void HearStep(Vector3 position, bool crouching, bool sprinting)
    {
        float radius = HearingRadius(crouching, sprinting, Suspicion);
        foreach (var guard in guards)
        {
            if (!guard.Ready || guard.isChasing || Time.time < guard.ignoreStepsUntil ||
                Time.time < guard.nextNoise || Mathf.Abs(guard.transform.position.y - position.y) > 2.3f) continue;
            float distance = Vector3.Distance(position, guard.transform.position);
            if (distance > radius) continue;
            if (Physics.Linecast(guard.Eyes, position, guard.obstacleMask, QueryTriggerInteraction.Ignore) &&
                distance > radius * .45f) continue;
            guard.nextNoise = Time.time + 1.35f;
            guard.InvestigateNoise(position);
        }
    }

    public static bool SignalNam(Vector3 origin, int trust)
    {
        EnemyPatrol chosen = null;
        Transform destination = null;
        float nearest = 18f;
        foreach (var guard in guards)
        {
            if (!guard.Ready || guard.isChasing || guard.isSlowed ||
                Mathf.Abs(guard.transform.position.y - origin.y) > 2.3f) continue;
            float distance = Vector3.Distance(guard.transform.position, origin);
            if (distance >= nearest) continue;
            float farthest = Mathf.Max(5f, distance);
            foreach (var point in guard.waypoints)
            {
                if (point == null) continue;
                float away = Vector3.Distance(point.position, origin);
                if (away <= farthest) continue;
                farthest = away;
                nearest = distance;
                chosen = guard;
                destination = point;
            }
        }
        if (chosen == null) return false;
        chosen.ignoreStepsUntil = Time.time + 4f + 2f * trust;
        chosen.InvestigateNoise(destination.position);
        return true;
    }

    public static int totalChasingEnemies = 0;

    [Header("UI Cảnh báo (KÉO UI VÀO ĐÂY)")]
    public GameObject chaseVignetteUI; // Viền đỏ rượt đuổi
    public GameObject blurVisionUI;    // Hiệu ứng mờ khi bị thương lần 2

    [Header("Cài đặt Tuần tra")]
    public Transform[] waypoints;
    public float waitTime = 2f;

    [Header("Cài đặt Tốc độ & Hụt Hơi")]
    public float patrolSpeed = 3.5f;
    public float chaseSpeed = 7f;
    public float slowSpeed = 1.5f;
    public float chaseSpeedDecay = 0.5f;
    public float minChaseSpeed = 3.5f;

    [Header("Cài đặt Tầm nhìn")]
    public float viewRadius = 10f;
    [Range(0, 360)] public float viewAngle = 90f;
    public Transform playerTarget;
    public LayerMask obstacleMask = (1 << 0) | (1 << 8);
    public Light enemyFlashlight;

    [Header("Truy tìm tại vị trí cuối cùng")]
    public float pathUpdateDelay = 0.2f;
    private float pathUpdateTimer = 0f;
    public float headHeightOffset = 1.6f;
    public float pursuitMemory = 3f;
    private bool Ready => isActiveAndEnabled && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && playerTarget != null && playerEyes != null;
    private Vector3 Eyes => transform.position + Vector3.up * headHeightOffset;
    private float currentChaseTimer = 0f;

    [Header("Âm thanh")]
    public AudioSource footstepSource;
    public AudioSource sfxSource;
    public AudioClip catchWarningSound;
    public AudioClip catchFatalSound;

    public float patrolStepInterval = 0.6f;
    public float chaseStepInterval = 0.3f;
    public float slowStepInterval = 0.9f;
    private float stepTimer = 0f;

    private NavMeshAgent agent;
    private Animator anim;
    float motion,lingering;
    private int currentWaypointIndex = 0;

    private bool isWaiting = false;
    private float waitTimer = 0f;
    private bool isChasing = false;
    private bool isSlowed = false;
    private bool isInvestigating = false;
    private Coroutine investigateRoutine;

    void Start()
    {
        if (playerTarget != null)
        {
            var player = playerTarget.GetComponentInParent<PlayerController>();
            playerEyes = player != null && player.playerCamera != null ? player.playerCamera : playerTarget;
        }
        if (chaseVignetteUI != null) chaseVignetteUI.SetActive(false);
        if (blurVisionUI != null) blurVisionUI.SetActive(false);

        agent = GetComponentInParent<NavMeshAgent>();
        if (agent == null) agent = GetComponentInChildren<NavMeshAgent>();

        // The active NavMeshSurface registers in OnEnable. Bind patrols in Start, after it is ready.
        if (agent && playerTarget && !agent.enabled)
        {
            var start=agent.transform.position;
            if (NavMesh.SamplePosition(start,out var hit,1.95f,agent.areaMask))
            {
                agent.enabled=true;
                if(!agent.isOnNavMesh)agent.Warp(hit.position);
            }
            else Debug.LogWarning($"[Patrol] Không tìm thấy đường đi gần {name} tại {start}");
        }

        anim = GetComponentInChildren<Animator>();
        if (anim == null) anim = GetComponentInParent<Animator>();

        if (Ready)
        {
            patrolSpeed *= 1 + .22f * Suspicion;
            waitTime *= 1 - .45f * Suspicion;
            agent.speed = patrolSpeed;
            agent.acceleration=Mathf.Max(agent.acceleration,patrolSpeed*3);
            agent.angularSpeed=260;
            agent.updateRotation=false;
            if(anim){anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
            if (waypoints.Length > 0) agent.SetDestination(waypoints[0].position);
        }

        if (enemyFlashlight != null)
        {
            enemyFlashlight.color = Color.white;
            enemyFlashlight.spotAngle = viewAngle;
            enemyFlashlight.range = viewRadius;
        }

        if (footstepSource == null) footstepSource = GetComponent<AudioSource>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        if (guards.Count == 0) { catchCooldown = 0f; isPlayerHidden = false; }
        guards.Add(this);
    }

    void OnDisable()
    {
        guards.Remove(this);
        if(agent && agent.enabled)agent.updateRotation=true;
        StopAllCoroutines();
        investigateRoutine = null;
        isInvestigating = isSlowed = false;
        if (isChasing)
        {
            isChasing = false;
            totalChasingEnemies = Mathf.Max(0, totalChasingEnemies - 1);
            UpdateChaseUI();
        }
    }

    void Update()
    {
        if (!Ready || Time.timeScale == 0 || (GameManager.instance != null && GameManager.instance.NightOver)) return;
        Vector3 drift=agent.velocity;
        drift.y=0;
        motion=Mathf.Lerp(motion,drift.magnitude,1-Mathf.Exp(-13*Time.deltaTime));
        lingering=motion>.19f?.13f:Mathf.Max(0,lingering-Time.deltaTime);
        bool moving=lingering>0;
        if(drift.sqrMagnitude>.046f)
            agent.transform.rotation=Quaternion.RotateTowards(agent.transform.rotation,Quaternion.LookRotation(drift),260*Time.deltaTime);
        if (anim != null)
        {
            bool running=moving && isChasing && !isSlowed;
            anim.SetBool("isWalking",moving && !running);
            anim.SetBool("isRunning",running);
            float pace=motion/Mathf.Max(.2f,running?chaseSpeed:patrolSpeed);
            anim.speed=Mathf.Lerp(anim.speed,moving?Mathf.Clamp(.68f+.39f*pace,.65f,1.25f):1,1-Mathf.Exp(-9*Time.deltaTime));
        }

        bool sawPlayer = !isPlayerHidden && HasLineOfSight(playerEyes.position);
        if (sawPlayer) TrackPlayer();
        HandleFootsteps(moving);

        if (!isChasing)
        {
            if (!isInvestigating) PatrolRoutine();
            return;
        }

        if (!isSlowed) agent.speed = Mathf.Max(minChaseSpeed, agent.speed - chaseSpeedDecay * Time.deltaTime);
        currentChaseTimer -= Time.deltaTime;
        pathUpdateTimer -= Time.deltaTime;
        if (!sawPlayer && (currentChaseTimer <= 0 || (transform.position - lastSeen).sqrMagnitude < 1.2f))
        {
            GiveUpChase();
            InvestigateNoise(lastSeen);
        }
        else if (pathUpdateTimer <= 0)
        {
            agent.SetDestination(lastSeen);
            pathUpdateTimer = pathUpdateDelay;
        }
    }

    void HandleFootsteps(bool isMoving)
    {
        if (isMoving)
        {
            stepTimer += Time.deltaTime;
            float currentInterval = patrolStepInterval;
            if (isChasing) currentInterval = chaseStepInterval;
            else if (isSlowed) currentInterval = slowStepInterval;

            if (stepTimer >= currentInterval)
            {
                if (AudioManager.instance != null && footstepSource != null)
                {
                    AudioManager.instance.PlayFootstep(footstepSource);
                }
                stepTimer = 0f;
            }
        }
        else stepTimer = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Ready && Time.timeScale > 0 && other.CompareTag("Player") && !isPlayerHidden &&
            Time.time >= catchCooldown && (GameManager.instance == null || !GameManager.instance.NightOver) &&
            !Physics.Linecast(Eyes, playerEyes.position, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            if (!isSlowed) HandleCatchingPlayer();
        }
    }

    void HandleCatchingPlayer()
    {
        if (GameManager.instance != null)
        {
            catchCooldown = Time.time + 2f;
            bool isOutForTonight = GameManager.instance.OnPlayerCaught();

            // ==========================================
            // KHÓA DI CHUYỂN MÀN THÁM THÍNH (CHỈ CÓ BẢN NÀY MỚI CÓ)
            // ==========================================
            if (isOutForTonight)
            {
                PlayerController playerMove = FindFirstObjectByType<PlayerController>();
                if (playerMove != null) playerMove.enabled = false;

                MouseLook mouseLook = FindFirstObjectByType<MouseLook>();
                if (mouseLook != null) mouseLook.enabled = false;
            }

            if (!isOutForTonight && GameManager.instance.catchCount == 2)
            {
                if (blurVisionUI != null) blurVisionUI.SetActive(true);
            }

            if (sfxSource != null)
            {
                if (!isOutForTonight && catchWarningSound != null)
                    sfxSource.PlayOneShot(catchWarningSound);
                else if (isOutForTonight && catchFatalSound != null)
                    sfxSource.PlayOneShot(catchFatalSound);
            }

            if (!isOutForTonight) StartCoroutine(ApplySlowPenalty(5f));
        }
        else StartCoroutine(ApplySlowPenalty(5f));
    }

    IEnumerator ApplySlowPenalty(float duration)
    {
        isSlowed = true;
        if (agent != null) agent.speed = slowSpeed;
        if (enemyFlashlight != null) enemyFlashlight.color = Color.yellow;

        yield return new WaitForSeconds(duration);

        isSlowed = false;
        if (agent != null) agent.speed = isChasing ? chaseSpeed : patrolSpeed;
        if (enemyFlashlight != null) enemyFlashlight.color = isChasing ? Color.red : Color.white;
    }

    public bool HasLineOfSight(Vector3 point)
    {
        Vector3 delta = point - Eyes;
        float range = viewRadius * (1f + .28f * Suspicion);
        if (delta.sqrMagnitude > range * range || Vector3.Angle(transform.forward, delta) >= viewAngle * .5f)
            return false;
        return !Physics.Linecast(Eyes, point, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    void TrackPlayer()
    {
        lastSeen = playerTarget.position;
        currentChaseTimer = pursuitMemory + 2f * Suspicion;
        if (isChasing) return;
        if (investigateRoutine != null) StopCoroutine(investigateRoutine);
        investigateRoutine = null;
        isInvestigating = isWaiting = false;
        pathUpdateTimer = 0;
        isChasing = true;
        totalChasingEnemies++;
        UpdateChaseUI();
        if (!isSlowed) agent.speed = chaseSpeed;
        if (enemyFlashlight != null && !isSlowed) enemyFlashlight.color = Color.red;
        if (AudioManager.instance != null) AudioManager.instance.PlayAlarm(transform.position);
        if (GameManager.instance != null) GameManager.instance.survival.Adjust(5, 4);

        // Chỉ báo tọa độ lúc phát hiện. Đồng đội phải tự nhìn thấy mục tiêu để truy đuổi.
        foreach (var ally in guards)
        {
            if (ally == this || !ally.Ready || ally.isChasing || Time.time < ally.ignoreStepsUntil) continue;
            if (Mathf.Abs(transform.position.y - ally.transform.position.y) < 2.3f &&
                Vector3.Distance(transform.position, ally.transform.position) < 8f + 7f * Suspicion)
                ally.InvestigateNoise(lastSeen);
        }
    }

    void GiveUpChase()
    {
        if (isChasing)
        {
            isChasing = false;
            totalChasingEnemies--;
            UpdateChaseUI();
        }

        if (!isSlowed)
        {
            agent.speed = patrolSpeed;
            if (enemyFlashlight != null) enemyFlashlight.color = Color.white;
        }
        if (Ready && waypoints.Length > 0) agent.SetDestination(waypoints[currentWaypointIndex].position);
    }

    void UpdateChaseUI()
    {
        if (chaseVignetteUI != null)
        {
            chaseVignetteUI.SetActive(totalChasingEnemies > 0);
        }
    }

    void PatrolRoutine()
    {
        if (waypoints.Length == 0) return;
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            if (!isWaiting)
            {
                isWaiting = true;
                waitTimer = 0f;
            }
            else
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= waitTime)
                {
                    isWaiting = false;
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                    agent.SetDestination(waypoints[currentWaypointIndex].position);
                }
            }
        }
    }

    public void InvestigateNoise(Vector3 noisePosition)
    {
        if (!Ready || isChasing || isSlowed) return;
        if (!NavMesh.SamplePosition(noisePosition, out var hit, 2f, agent.areaMask)) return;
        noisePosition = hit.position;
        isInvestigating = true;
        isWaiting = false;
        if (enemyFlashlight != null) enemyFlashlight.color = new Color(1f, 0.5f, 0f);
        if (investigateRoutine != null) StopCoroutine(investigateRoutine);
        investigateRoutine = StartCoroutine(InvestigateRoutine(noisePosition));
    }

    IEnumerator InvestigateRoutine(Vector3 targetPos)
    {
        agent.SetDestination(targetPos);
        float deadline = Time.time + 7f;
        yield return null;
        while (Ready && Time.time < deadline && (agent.pathPending || agent.remainingDistance > 1.5f))
            yield return null;
        if (!Ready) { isInvestigating = false; yield break; }
        yield return new WaitForSeconds(2.5f + Suspicion * 2f);
        investigateRoutine = null;
        isInvestigating = false;
        if (enemyFlashlight != null) enemyFlashlight.color = Color.white;
        if (Ready && waypoints.Length > 0) agent.SetDestination(waypoints[currentWaypointIndex].position);
    }
}