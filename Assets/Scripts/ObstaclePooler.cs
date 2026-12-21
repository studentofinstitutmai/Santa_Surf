using System.Collections.Generic;
using UnityEngine;

public class ObstaclePooler : MonoBehaviour
{
    public static ObstaclePooler Instance;

    [Header("Префабы")]
    public Obstacle obstaclePrefab;
    public GameObject presentPrefab;

    [Header("Координаты спавна и появления")]
    public float spawnZ = 45f;
    public float fadeInDuration = 0.35f;
    public float despawnZ = -10f;
    public float laneDistance = 2.2f;

    [Header("Поворот спрайтов навстречу камере")]
    public float billboardTiltX = 20f;

    [Header("Интервалы")]
    public float baseSpawnInterval = 2.0f;
    public float minSpawnInterval = 0.85f;
    private float spawnTimer;

    [Header("Настройки спавна Present")]
    [Range(0f, 1f)] public float presentLineChance = 0.65f;
    public int minPresentsInLine = 3;
    public int maxPresentsInLine = 5;
    public float presentSpacingZ = 2.2f;
    public float presentY = 0.55f;

    private List<Obstacle> obstaclePool = new List<Obstacle>();
    private List<GameObject> presentPool = new List<GameObject>();

    private Dictionary<GameObject, float> spawnFadeTimers = new Dictionary<GameObject, float>();
    private Dictionary<GameObject, List<SpriteRenderer>> cachedRenderers = new Dictionary<GameObject, List<SpriteRenderer>>();

    private class PresentAnimData
    {
        public float baseX;
        public float baseY;
        public float phaseOffset;
        public SpriteRenderer mainSprite;
    }
    private Dictionary<GameObject, PresentAnimData> presentAnims = new Dictionary<GameObject, PresentAnimData>();

    private int lastBlockedLane = -1;
    private int consecutiveSameLaneCount = 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Quaternion tiltRotation = Quaternion.Euler(billboardTiltX, 0f, 0f);

        for (int i = 0; i < 5; i++)
        {
            Obstacle obs = Instantiate(obstaclePrefab, transform);
            obs.transform.rotation = tiltRotation;
            obs.gameObject.SetActive(false);
            obstaclePool.Add(obs);
            CacheRenderers(obs.gameObject);
        }

        if (presentPrefab != null)
        {
            for (int i = 0; i < 20; i++)
            {
                GameObject p = Instantiate(presentPrefab, transform);
                p.transform.rotation = tiltRotation;
                p.SetActive(false);
                presentPool.Add(p);
                CacheRenderers(p);

                PresentAnimData anim = new PresentAnimData
                {
                    baseY = presentY,
                    phaseOffset = i * 0.6f,
                    mainSprite = p.GetComponentInChildren<SpriteRenderer>()
                };
                presentAnims[p] = anim;
            }
        }
    }

    void CacheRenderers(GameObject obj)
    {
        List<SpriteRenderer> list = new List<SpriteRenderer>(obj.GetComponentsInChildren<SpriteRenderer>(true));
        cachedRenderers[obj] = list;
    }

    void StartFadeIn(GameObject obj)
    {
        spawnFadeTimers[obj] = 0f;
        SetObjectAlpha(obj, 0f);
    }

    void SetObjectAlpha(GameObject obj, float alpha)
    {
        if (!cachedRenderers.TryGetValue(obj, out var list)) return;

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            Color c = list[i].color;
            c.a = alpha;
            list[i].color = c;
        }
    }

    void Update()
    {
        if (!GameManager.Instance.IsRunning) return;

        float currentSpeed = GameManager.Instance.CurrentSpeed;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnPattern();
            float speedFactor = GameManager.Instance.startSpeed / Mathf.Max(0.1f, currentSpeed);
            spawnTimer = Mathf.Clamp(baseSpawnInterval * speedFactor, minSpawnInterval, baseSpawnInterval);
        }

        MovePoolObjects(currentSpeed);
    }

    void SpawnPattern()
    {
        int blockedLane = ChooseSafeRandomLane();
        float obsX = (blockedLane - 1) * laneDistance;

        Obstacle obs = GetPooledObstacle();
        if (obs != null)
        {
            Obstacle.ObstacleType randomType = (Obstacle.ObstacleType)Random.Range(0, 3);
            obs.Setup(randomType);

            obs.transform.position = new Vector3(obsX, 0f, spawnZ);
            obs.gameObject.SetActive(true);
            StartFadeIn(obs.gameObject);
        }

        if (presentPrefab != null && Random.value <= presentLineChance)
        {
            int presentLane = (blockedLane + Random.Range(1, 3)) % 3;
            float presentX = (presentLane - 1) * laneDistance;
            int count = Random.Range(minPresentsInLine, maxPresentsInLine + 1);

            for (int i = 0; i < count; i++)
            {
                GameObject p = GetPooledPresent();
                if (p == null) break;

                float zPos = spawnZ + 3.5f + (i * presentSpacingZ);
                p.transform.position = new Vector3(presentX, presentY, zPos);
                p.SetActive(true);
                StartFadeIn(p);

                if (presentAnims.TryGetValue(p, out var anim))
                {
                    anim.baseX = presentX;
                    anim.baseY = presentY;
                    anim.phaseOffset = Time.time * 4f + i * 0.55f;
                }
            }
        }
    }

    int ChooseSafeRandomLane()
    {
        int lane = Random.Range(0, 3);
        if (lane == lastBlockedLane)
        {
            consecutiveSameLaneCount++;
            if (consecutiveSameLaneCount >= 2)
            {
                lane = (lane + Random.Range(1, 3)) % 3;
                consecutiveSameLaneCount = 0;
            }
        }
        else
        {
            consecutiveSameLaneCount = 0;
        }
        lastBlockedLane = lane;
        return lane;
    }

    void MovePoolObjects(float speed)
    {
        float moveStep = speed * 2.2f * Time.deltaTime;
        float time = Time.time;

        for (int i = 0; i < obstaclePool.Count; i++)
        {
            var obs = obstaclePool[i];
            if (!obs.gameObject.activeInHierarchy) continue;

            obs.transform.position -= new Vector3(0, 0, moveStep);
            UpdateFadeIn(obs.gameObject);

            if (obs.transform.position.z < despawnZ)
                obs.gameObject.SetActive(false);
        }

        for (int i = 0; i < presentPool.Count; i++)
        {
            var p = presentPool[i];
            if (!p.activeInHierarchy) continue;

            Vector3 pos = p.transform.position;
            pos.z -= moveStep;

            float fadeAlpha = UpdateFadeIn(p);

            if (presentAnims.TryGetValue(p, out var anim))
            {
                float wave = time * 4.5f + anim.phaseOffset;

                pos.y = anim.baseY + Mathf.Sin(wave) * 0.14f;
                pos.x = anim.baseX + Mathf.Cos(wave * 0.8f) * 0.06f;

                float tiltZ = Mathf.Sin(wave) * 12f;
                p.transform.rotation = Quaternion.Euler(billboardTiltX, 0f, tiltZ);

                if (anim.mainSprite != null && fadeAlpha >= 1f)
                {
                    float shine = 0.82f + Mathf.Sin(wave * 2f) * 0.18f;
                    Color c = anim.mainSprite.color;
                    c.r = 1f;
                    c.g = 0.9f + shine * 0.1f;
                    c.b = 0.4f + shine * 0.6f;
                    c.a = 1f;
                    anim.mainSprite.color = c;
                }
            }

            p.transform.position = pos;

            if (pos.z < despawnZ)
                p.SetActive(false);
        }
    }

    float UpdateFadeIn(GameObject obj)
    {
        if (!spawnFadeTimers.TryGetValue(obj, out float timer))
            return 1f;

        if (timer >= fadeInDuration)
        {
            spawnFadeTimers.Remove(obj);
            SetObjectAlpha(obj, 1f);
            return 1f;
        }

        timer += Time.deltaTime;
        spawnFadeTimers[obj] = timer;
        float alpha = Mathf.Clamp01(timer / fadeInDuration);
        SetObjectAlpha(obj, alpha);
        return alpha;
    }

    Obstacle GetPooledObstacle()
    {
        for (int i = 0; i < obstaclePool.Count; i++)
            if (!obstaclePool[i].gameObject.activeInHierarchy) return obstaclePool[i];
        return null;
    }

    GameObject GetPooledPresent()
    {
        for (int i = 0; i < presentPool.Count; i++)
            if (!presentPool[i].activeInHierarchy) return presentPool[i];
        return null;
    }
}
