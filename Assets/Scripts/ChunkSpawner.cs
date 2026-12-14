using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps a line of chunk prefabs moving left at the ground's scroll speed.
/// Each prefab is one hand-built encounter, the same job as an SKS file.
/// </summary>
[DefaultExecutionOrder(110)]
public class ChunkSpawner : MonoBehaviour
{
    [SerializeField] private Background _ground;
    [SerializeField] private GameObject[] _chunks;
    [SerializeField] private float _gap = 16f;
    [SerializeField] private float _ahead = 40f;
    [SerializeField] private GameObject _star;
    [SerializeField] private float _starInterval = 25f;
    [SerializeField] private GameObject _potion;
    [SerializeField] private float _potionInterval = 25f;
    [SerializeField] private float _firstPotionDelay = 20f;
    [SerializeField] private GameObject[] _bombs;
    [SerializeField] private float _bombInterval = 20f;
    [SerializeField] private GameObject _bombWarning;

    private readonly List<Chunk> _active = new List<Chunk>();
    private readonly List<GameObject> _stars = new List<GameObject>();
    private readonly List<GameObject> _potions = new List<GameObject>();
    private readonly List<Bombs> _flyingBombs = new List<Bombs>();
    private readonly List<GameObject> _effects = new List<GameObject>();
    private readonly Dictionary<GameObject, Span> _spans = new Dictionary<GameObject, Span>();
    private float _starTimer;
    private float _potionTimer;
    private float _bombTimer;
    private float _bombRunTime;
    private bool _bombWarningShown;
    private float _bombWarningLeft;
    const float BombWarningLead = 5f;
    const float BombWarningHold = 4f;
    private Camera _camera;
    private float _cursor;
    private int _lastIndex = -1;

    private struct Span
    {
        public float Min;
        public float Max;
    }

    private class Chunk
    {
        public GameObject Object;
        public float Max;
    }

    private void Start()
    {
        _camera = Camera.main;

        if (_ground == null)
        {
            GameObject ground = GameObject.Find("Ground");
            if (ground != null)
                _ground = ground.GetComponent<Background>();
        }

        if (_camera == null || _chunks == null || _chunks.Length == 0)
        {
            Debug.LogError("Chunk spawner needs the main camera and at least one chunk prefab.", this);
            enabled = false;
            return;
        }

        _cursor = _camera.transform.position.x + HalfWidth();
        _starTimer = _starInterval;
        _potionTimer = _firstPotionDelay;
        BeginBombSchedule();
        Fill();
    }

    public void ApplySpawnTiming(float starInterval, float potionInterval, float firstPotionDelay, bool resetTimers = true)
    {
        _starInterval = starInterval;
        _potionInterval = potionInterval;
        _firstPotionDelay = firstPotionDelay;
        if (!resetTimers)
            return;

        _starTimer = starInterval;
        _potionTimer = firstPotionDelay;
        BeginBombSchedule();
    }

    private void LateUpdate()
    {
        if (_ground == null)
            return;

        float worldSpeed = _ground.WorldSpeed;
        for (int i = _flyingBombs.Count - 1; i >= 0; i--)
        {
            Bombs bomb = _flyingBombs[i];
            if (bomb == null)
            {
                _flyingBombs.RemoveAt(i);
                continue;
            }

            bomb.MatchWorldSpeed(worldSpeed);
        }

        if (Background.RunFrozen)
            return;

        float step = worldSpeed * Time.deltaTime;
        for (int i = 0; i < _active.Count; i++)
        {
            Chunk chunk = _active[i];
            Vector3 position = chunk.Object.transform.position;
            position.x -= step;
            chunk.Object.transform.position = position;
        }

        for (int i = _stars.Count - 1; i >= 0; i--)
        {
            GameObject star = _stars[i];
            if (star == null)
            {
                _stars.RemoveAt(i);
                continue;
            }

            Vector3 starPosition = star.transform.position;
            starPosition.x -= step;
            star.transform.position = starPosition;
        }

        for (int i = _potions.Count - 1; i >= 0; i--)
        {
            GameObject potion = _potions[i];
            if (potion == null)
            {
                _potions.RemoveAt(i);
                continue;
            }

            Vector3 potionPosition = potion.transform.position;
            potionPosition.x -= step;
            potion.transform.position = potionPosition;
        }

        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            GameObject effect = _effects[i];
            if (effect == null)
            {
                _effects.RemoveAt(i);
                continue;
            }

            Vector3 effectPosition = effect.transform.position;
            effectPosition.x -= step;
            effect.transform.position = effectPosition;
        }

        Physics2D.SyncTransforms();

        _cursor -= step;

        float leftEdge = _camera.transform.position.x - HalfWidth();
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Chunk chunk = _active[i];
            float right = chunk.Object.transform.position.x + chunk.Max;
            if (right >= leftEdge)
                continue;

            Destroy(chunk.Object);
            _active.RemoveAt(i);
        }

        for (int i = _stars.Count - 1; i >= 0; i--)
        {
            GameObject star = _stars[i];
            if (star == null)
                continue;

            float right = star.transform.position.x;
            if (right >= leftEdge)
                continue;

            Destroy(star);
            _stars.RemoveAt(i);
        }

        for (int i = _potions.Count - 1; i >= 0; i--)
        {
            GameObject potion = _potions[i];
            if (potion == null)
                continue;

            float right = potion.transform.position.x;
            if (right >= leftEdge)
                continue;

            Destroy(potion);
            _potions.RemoveAt(i);
        }

        Fill();

        _starTimer -= Time.deltaTime;
        if (_starTimer <= 0f)
        {
            SpawnStar();
            _starTimer = _starInterval;
        }

        _potionTimer -= Time.deltaTime;
        if (_potionTimer <= 0f)
        {
            SpawnPotion();
            _potionTimer = _potionInterval;
        }

        _bombRunTime += Time.deltaTime;

        if (!_bombWarningShown && _bombTimer <= BombWarningLead && _bombTimer > 0f)
        {
            _bombWarningShown = true;
            _bombWarningLeft = BombWarningHold;
            if (_bombWarning != null)
                _bombWarning.SetActive(true);
        }

        if (_bombWarningLeft > 0f)
        {
            _bombWarningLeft -= Time.deltaTime;
            if (_bombWarningLeft <= 0f && _bombWarning != null)
                _bombWarning.SetActive(false);
        }

        _bombTimer -= Time.deltaTime;
        if (_bombTimer <= 0f && !BombInFlight())
        {
            SpawnBomb();
            _bombTimer = NextBombInterval();
        }
    }

    void BeginBombSchedule()
    {
        _bombRunTime = 0f;
        _bombTimer = HardRun() ? 30f : 45f;
        _bombWarningShown = false;
        _bombWarningLeft = 0f;
        if (_bombWarning != null)
            _bombWarning.SetActive(false);
    }

    bool HardRun()
    {
        return Project.Managers.GameManager.Instance != null
            && Project.Managers.GameManager.Instance.CurrentDifficulty == Project.Managers.Difficulty.Hard;
    }

    float NextBombInterval()
    {
        if (HardRun())
        {
            if (_bombRunTime < 60f)
                return 30f;

            float blend = Mathf.Clamp01((_bombRunTime - 60f) / 60f);
            return Mathf.Lerp(30f, BombIntervalFloor(), blend);
        }

        if (_bombRunTime < 120f)
            return 40f;

        float later = Mathf.Clamp01((_bombRunTime - 120f) / 120f);
        return Mathf.Lerp(40f, BombIntervalFloor(), later);
    }

    float BombIntervalFloor()
    {
        return _bombInterval > 0f ? _bombInterval : 20f;
    }

    bool BombInFlight()
    {
        for (int i = _flyingBombs.Count - 1; i >= 0; i--)
        {
            if (_flyingBombs[i] == null)
                _flyingBombs.RemoveAt(i);
        }

        return _flyingBombs.Count > 0;
    }

    bool ColorAllowed(FlyingBomb type)
    {
        if (HardRun())
        {
            if (_bombRunTime < 60f)
                return type == FlyingBomb.Red || type == FlyingBomb.Blue;
            return true;
        }

        if (_bombRunTime < 90f)
            return type == FlyingBomb.Red;
        if (_bombRunTime < 120f)
            return type == FlyingBomb.Red || type == FlyingBomb.Blue;
        return true;
    }

    public void ScrollWithGround(GameObject effect)
    {
        if (effect != null)
            _effects.Add(effect);
    }

    private void SpawnStar()
    {
        if (_star == null)
            return;

        GameObject star = Instantiate(_star, transform);
        float halfHeight = _camera.orthographicSize;
        Vector3 position = star.transform.position;
        position.x = _camera.transform.position.x + HalfWidth() + 8f;
        position.y = _camera.transform.position.y + Random.Range(-halfHeight * 0.75f, halfHeight * 0.75f);
        star.transform.position = position;
        _stars.Add(star);
    }

    private void SpawnPotion()
    {
        if (_potion == null)
            return;

        GameObject potion = Instantiate(_potion, transform);
        float halfHeight = _camera.orthographicSize;
        float cameraY = _camera.transform.position.y;
        float minY = cameraY - halfHeight * 0.2f;
        float maxY = cameraY + halfHeight * 0.55f;
        float aboveGround = GroundTop() + 8f;
        if (minY < aboveGround)
            minY = aboveGround;
        float belowTop = cameraY + halfHeight * 0.7f;
        if (maxY > belowTop)
            maxY = belowTop;
        if (maxY < minY)
            maxY = minY;

        Vector3 position = potion.transform.position;
        position.x = _camera.transform.position.x + HalfWidth() + 36f;
        position.y = Random.Range(minY, maxY);
        potion.transform.position = position;
        _potions.Add(potion);
    }

    private void SpawnBomb()
    {
        GameObject prefab = NextBomb();
        if (prefab == null)
            return;

        GameObject bombObject = Instantiate(prefab, transform);
        float halfHeight = _camera.orthographicSize;
        float minY = _camera.transform.position.y - halfHeight * 0.75f;
        float maxY = _camera.transform.position.y + halfHeight * 0.75f;
        float floor = GroundTop() + 4f;
        if (minY < floor)
            minY = floor;
        if (maxY < minY)
            maxY = minY;

        Vector3 position = bombObject.transform.position;
        position.x = _camera.transform.position.x + HalfWidth() + 52f;
        position.y = Random.Range(minY, maxY);
        bombObject.transform.position = position;

        Bombs bomb = bombObject.GetComponent<Bombs>();
        if (bomb == null)
            return;

        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        float destroyX = _camera.transform.position.x - HalfWidth() - 4f;
        bomb.Initialize(player != null ? player.transform : null, _ground.WorldSpeed, destroyX, minY, maxY);
        _flyingBombs.Add(bomb);
    }

    private GameObject NextBomb()
    {
        if (_bombs == null || _bombs.Length == 0)
            return null;

        int matches = 0;
        for (int i = 0; i < _bombs.Length; i++)
        {
            if (BombAllowed(_bombs[i]))
                matches++;
        }

        if (matches == 0)
            return null;

        int pick = Random.Range(0, matches);
        for (int i = 0; i < _bombs.Length; i++)
        {
            if (!BombAllowed(_bombs[i]))
                continue;
            if (pick == 0)
                return _bombs[i];
            pick--;
        }

        return null;
    }

    bool BombAllowed(GameObject prefab)
    {
        if (prefab == null)
            return false;

        Bombs bomb = prefab.GetComponent<Bombs>();
        return bomb != null && ColorAllowed(bomb.BombType);
    }

    private float GroundTop()
    {
        if (_ground == null)
            return float.NegativeInfinity;

        Collider2D ground = _ground.GetComponent<Collider2D>();
        if (ground != null)
            return ground.bounds.max.y;

        return _ground.transform.position.y;
    }

    private void Fill()
    {
        float limit = _camera.transform.position.x + HalfWidth() + _ahead;
        int guard = 0;
        while (_cursor < limit && guard < 8)
        {
            SpawnNext();
            guard++;
        }
    }

    private void SpawnNext()
    {
        int index = NextIndex();
        GameObject prefab = _chunks[index];
        if (prefab == null)
            return;

        GameObject instance = Instantiate(prefab, transform);
        Span span = SpanOf(prefab, instance);

        Vector3 position = instance.transform.position;
        position.x = _cursor - span.Min;
        instance.transform.position = position;

        _active.Add(new Chunk
        {
            Object = instance,
            Max = span.Max
        });

        _cursor = position.x + span.Max + _gap;
        _lastIndex = index;
    }

    private int NextIndex()
    {
        if (_chunks.Length == 1)
            return 0;

        int index = Random.Range(0, _chunks.Length);
        if (index == _lastIndex)
            index = (index + 1) % _chunks.Length;

        return index;
    }

    private Span SpanOf(GameObject prefab, GameObject instance)
    {
        if (_spans.TryGetValue(prefab, out Span cached))
            return cached;

        float min = 0f;
        float max = 0f;
        bool any = false;
        float origin = instance.transform.position.x;

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            min = any ? Mathf.Min(min, bounds.min.x - origin) : bounds.min.x - origin;
            max = any ? Mathf.Max(max, bounds.max.x - origin) : bounds.max.x - origin;
            any = true;
        }

        Collider2D[] colliders = instance.GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
        {
            Bounds bounds = colliders[i].bounds;
            min = any ? Mathf.Min(min, bounds.min.x - origin) : bounds.min.x - origin;
            max = any ? Mathf.Max(max, bounds.max.x - origin) : bounds.max.x - origin;
            any = true;
        }

        if (!any)
            max = 10f;

        ChunkLayout layout = instance.GetComponent<ChunkLayout>();
        if (layout != null)
            min -= layout.LeadIn;

        Span span = new Span { Min = min, Max = max };
        _spans.Add(prefab, span);
        return span;
    }

    private float HalfWidth()
    {
        return _camera.orthographicSize * _camera.aspect;
    }
}
