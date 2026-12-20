using UnityEngine;
using System.Collections;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Tọa độ 4 Làn (BẮT BUỘC NHẬP: -23.65, -11.99, -0.6, 11.2)")]
    public float[] laneCenters = new float[4];

    [Header("Kho Xe Ngược Chiều")]
    public GameObject[] leftVehicles;
    public float startSpawnLeftAfter = 10f;
    public float leftSpawnInterval = 2f;
    [Range(0f, 100f)] public float leftSpawnChance = 70f;

    [Header("Kho Xe Cùng Chiều")]
    public GameObject[] rightVehicles;
    public float rightSpawnInterval = 2f;
    [Range(0f, 100f)] public float rightSpawnChance = 60f;

    [Header("Kho Vật Phẩm Đặc Biệt")]
    public GameObject[] specialItems;
    public float specialSpawnInterval = 5f;

    [Header("Kho Quái Xế Lạng Lách")]
    public GameObject recklessBikerPrefab;

    [Header("Cài đặt Cổng Biển Báo (V.I.P)")]
    public GameObject trafficSignGatePrefab;
    public float gateInterval = 30f;
    public float gapDuration = 3f;
    public float gateLifeTime = 15f;

    [Header("Cài đặt Cốt lõi")]
    public Transform player;

    public float spawnDistanceAhead = 150f;

    public int maxSpawnAttempts = 3;
    public Vector3 clearanceBoxSize = new Vector3(1.5f, 1f, 20f);

    private float globalTimer = 0f;
    private float gateTimer;
    private float gateActiveTimer;
    private float safeZoneTimer = 0f;
    private float leftTimer;
    private float rightTimer;
    private float specialTimer;
    int itemTurn;
    GameObject brick,pothole;
    TrafficFleet fleet;
    int oncoming=4,same=1;

    void Awake()
    {
        fleet=Resources.Load<TrafficFleet>("TGV/TrafficFleet");
        if(fleet && fleet.cars.Length>0)
        {
            startSpawnLeftAfter=Mathf.Min(4,startSpawnLeftAfter);
            rightSpawnChance=Mathf.Max(61,rightSpawnChance);
            leftSpawnInterval=Mathf.Min(1.84f,leftSpawnInterval);
        }
        foreach(var prefab in specialItems)
        {
            if(!prefab || !prefab.TryGetComponent<Obstacle>(out var item))continue;
            if(item.type==ObstacleType.ItemPickup)brick=prefab;
            if(item.type==ObstacleType.Pothole)pothole=prefab;
        }
    }
    void DropItem()
    {
        if(!brick){SpawnVehicle(specialItems,0,4);return;}
        bool hazard=pothole && itemTurn%3==2;
        var prefab=hazard?pothole:brick;
        int first=isReversed?0:2;
        int lane=Random.Range(0,2);
        for(int i=0;i<2;i++)
        {
            float x=laneCenters[first+(lane+i)%2];
            float z=player.position.z+Mathf.Min(155,spawnDistanceAhead);
            if(!IsPathClear(new Vector3(x,1,z)))continue;
            var item=Instantiate(prefab,new Vector3(x,prefab.transform.position.y,z),prefab.transform.rotation);
            Destroy(item,15f);
            itemTurn++;
            specialTimer=0;
            return;
        }
        specialTimer=specialSpawnInterval-.4f;
    }
    public bool OpenRoad => gateInterval-gateTimer>5 && gateActiveTimer<=0 && transitionPauseTimer<=0;
    public bool RoomForRamp => gateInterval-gateTimer>8 && gateActiveTimer<=0 && transitionPauseTimer<=0;
    readonly Collider[] nearby=new Collider[64];

    // No forced dodge into a truck already in the player's path. Check again while closing in.
    public bool CanPass(float speed)
    {
        var halfway=Mathf.Max(speed*1.14f,36);
        var center=player.position+new Vector3(0,1.4f,halfway);
        int count=Physics.OverlapBoxNonAlloc(center,new Vector3(5.2f,1.2f,halfway),nearby,Quaternion.identity,~0,QueryTriggerInteraction.Collide);
        for(int i=0;i<count;i++)
        {
            var hit=nearby[i];
            if(hit.CompareTag("Obstacle") || hit.CompareTag("Ramp") || hit.CompareTag("Buff"))return false;
            var obstacle=hit.GetComponentInParent<Obstacle>();
            if(obstacle && obstacle.type!=ObstacleType.ItemPickup)return false;
        }
        return true;
    }
    bool giveWay => PursuitManager.instance && PursuitManager.instance.ReserveRoad;

    public bool isReversed = false;
    private float transitionPauseTimer = 0f;

    void Update()
    {
        // ----------------------------------------------------------------------
        // TẤT CẢ BỘ ĐẾM THỜI GIAN PHẢI ĐẶT Ở ĐÂY ĐỂ KHÔNG BỊ BLOCK BỞI LỆNH RETURN EARLY
        // ----------------------------------------------------------------------
        globalTimer += Time.deltaTime;
        gateTimer += Time.deltaTime;

        if (transitionPauseTimer > 0) transitionPauseTimer -= Time.deltaTime;
        if (gateActiveTimer > 0) gateActiveTimer -= Time.deltaTime;
        if (safeZoneTimer > 0) safeZoneTimer -= Time.deltaTime;

        // Kiểm tra xem có đang trong thời gian chuẩn bị đẻ Cổng không
        bool isGapTime = (gateInterval - gateTimer) <= gapDuration;

        if (gateTimer >= gateInterval)
        {
            SpawnGate();
            gateTimer = 0f;
            gateActiveTimer = gateLifeTime;
        }

        // Các lệnh return chặn đường bây giờ chỉ có tác dụng với xe lưu thông thông thường
        specialTimer += Time.deltaTime;
        if (isGapTime || transitionPauseTimer > 0) return;
        bool afterGate=gateActiveTimer<=0 || gateActiveTimer<gateLifeTime-9;
        bool rampAhead=PursuitManager.instance && PursuitManager.instance.HasRamp;
        if ((!PursuitManager.instance || !PursuitManager.instance.Boss) && specialTimer>=specialSpawnInterval && gateInterval-gateTimer>5 && afterGate && !rampAhead)
            DropItem();
        if(giveWay)return;

        int oncomingMinLane = isReversed ? 2 : 0;
        int oncomingMaxLane = isReversed ? 4 : 2;
        int samedirMinLane = isReversed ? 0 : 2;
        int samedirMaxLane = isReversed ? 2 : 4;

        // ĐẺ XE NGƯỢC CHIỀU
        if (globalTimer >= startSpawnLeftAfter && gateActiveTimer <= 0 && safeZoneTimer <= 0)
        {
            leftTimer += Time.deltaTime;
            if (leftTimer >= leftSpawnInterval)
            {
                if (Random.Range(0f, 100f) <= leftSpawnChance)
                {
                    SpawnVehicle(leftVehicles, oncomingMinLane, oncomingMaxLane);
                }
                leftTimer = 0f;
            }
        }

        // ĐẺ XE CÙNG CHIỀU
        rightTimer += Time.deltaTime;
        if (rightTimer >= rightSpawnInterval)
        {
            if (Random.Range(0f, 100f) <= rightSpawnChance)
            {
                SpawnVehicle(rightVehicles, samedirMinLane, samedirMaxLane);
            }
            rightTimer = 0f;
        }

    }

    void SpawnVehicle(GameObject[] prefabArray, int minLane, int maxLane)
    {
        if (prefabArray == null || prefabArray.Length == 0) return;
        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            GameObject prefabToSpawn = prefabArray[Random.Range(0, prefabArray.Length)];
            float randomLaneX = laneCenters[Random.Range(minLane, maxLane)];
            Vector3 checkPos = new Vector3(randomLaneX, 1f, player.position.z + spawnDistanceAhead);

            if (prefabToSpawn && IsPathClear(checkPos))
            {
                if(fleet && fleet.cars.Length>0 && prefabArray!=specialItems)
                {
                    bool approaching=prefabArray==leftVehicles;
                    int idx=approaching?oncoming++:same++;
                    if(idx%4!=3 && fleet.Spawn(idx-idx/4,randomLaneX,checkPos.z,approaching))break;
                }
                float spawnY = prefabToSpawn.transform.position.y;
                Vector3 spawnPos = new Vector3(randomLaneX, spawnY, player.position.z + spawnDistanceAhead);
                GameObject obj = Instantiate(prefabToSpawn, spawnPos, prefabToSpawn.transform.rotation);
                Destroy(obj, 60f);
                break;
            }
        }
    }

    void SpawnGate()
    {
        if (trafficSignGatePrefab == null) return;
        bool allClear = true;
        foreach (float xCenter in laneCenters)
        {
            Vector3 checkPos = new Vector3(xCenter, 1f, player.position.z + spawnDistanceAhead);
            if (!IsPathClear(checkPos)) { allClear = false; break; }
        }

        if (allClear)
        {
            Vector3 spawnPos = new Vector3(0f, trafficSignGatePrefab.transform.position.y, player.position.z + spawnDistanceAhead);
            GameObject gateObj = Instantiate(trafficSignGatePrefab, spawnPos, trafficSignGatePrefab.transform.rotation);
            SignGateController gateScript = gateObj.GetComponent<SignGateController>();

            if (gateScript != null)
            {
                gateScript.SetLanePositions(laneCenters);

                // CHÌA KHÓA Ở ĐÂY: Báo cho Cổng biết trạng thái tiếp theo để nó bật Mũi Tên
                bool upcomingReverseState = !isReversed;
                gateScript.SetupGateFor4Lanes(upcomingReverseState);

                safeZoneTimer = 4f;
            }
            Destroy(gateObj, 40f);
            StartCoroutine(SwapTrafficRoutine(5f));
        }
    }

    IEnumerator SwapTrafficRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        isReversed = !isReversed;
        Debug.Log("<color=red>CẢNH BÁO: ĐÃ ĐẢO CHIỀU GIAO THÔNG!</color>");

        ClearOldTraffic();
        transitionPauseTimer = 4f;
    }

    void ClearOldTraffic()
    {
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        foreach (GameObject obs in obstacles)
        {
            if (obs.transform.position.z > player.position.z + 100f)
            {
                Destroy(obs);
            }
        }
    }

    bool IsPathClear(Vector3 spawnPos)
    {
        Collider[] hits = Physics.OverlapBox(spawnPos, clearanceBoxSize, Quaternion.identity);
        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Obstacle") || hit.CompareTag("Ramp") || hit.CompareTag("Buff") || hit.CompareTag("Brick")) return false;
        }
        return true;
    }

}
