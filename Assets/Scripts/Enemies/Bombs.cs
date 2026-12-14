using UnityEngine;

public enum FlyingBomb

{

    Red,

    Blue,

    Green,

    Pink

}

[RequireComponent(typeof(Rigidbody2D))]

public class Bombs : MonoBehaviour

{

    [Header("Bomb Type")]

    [SerializeField] private FlyingBomb _bombType;

    [Header("Blue Bomb - Wave Movement")]

    [SerializeField] private float _amplitude = 10f;

    [SerializeField] private float _frequency = 2.5f;

    [Header("Green Bomb - Tracking")]

    [SerializeField] private float _trackingSpeed = 18f;

    [SerializeField] private float _stopTrackingDistance = 32f;

    [Header("Pink Bomb - Charging")]

    [SerializeField] private float _chargeDistance = 45f;

    [SerializeField] private float _speedMultiplier = 1.75f;

    [SerializeField] private GameObject _explosion;

    private Rigidbody2D _body;

    private CircleCollider2D _circle;

    private Transform _player;

    private float _moveSpeed;

    private float _destroyPositionX;

    private float _startingY;

    private float _elapsedTime;

    private float _minY;

    private float _maxY;

    private bool _trackingFinished;

    private bool _isCharging;

    private bool _hasHitPlayer;

    private bool _initialized;

    public FlyingBomb BombType => _bombType;

    public float VerticalExcursion =>

        _bombType == FlyingBomb.Blue ? _amplitude : 0f;

    private void Awake()

    {

        _body = GetComponent<Rigidbody2D>();

        _circle = GetComponent<CircleCollider2D>();

        _body.bodyType = RigidbodyType2D.Kinematic;

        _body.gravityScale = 0f;

        _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

    }

    public void Initialize(

        Transform player,

        float moveSpeed,

        float destroyPositionX,

        float minY,

        float maxY)

    {

        _player = player;

        _moveSpeed = moveSpeed;

        _destroyPositionX = destroyPositionX;

        _minY = minY;

        _maxY = maxY;

        _startingY = _body.position.y;

        _initialized = true;

    }

    public void MatchWorldSpeed(float worldSpeed)

    {

        _moveSpeed = worldSpeed;

    }

    private void FixedUpdate()

    {

        if (!_initialized || _hasHitPlayer)

            return;

        if (_player == null ||

            _body.position.x <= _destroyPositionX)

        {

            Destroy(gameObject);

            return;

        }

        _elapsedTime += Time.fixedDeltaTime;

        Vector2 from = _body.position;

        switch (_bombType)

        {

            case FlyingBomb.Red:

                MoveStraight();

                break;

            case FlyingBomb.Blue:

                MoveWave();

                break;

            case FlyingBomb.Green:

                MoveTracking();

                break;

            case FlyingBomb.Pink:

                MoveCharging();

                break;

        }

        SweepHit(from, _body.position);

    }

    // RED BOMB

    private void MoveStraight()

    {

        Vector2 position = _body.position;

        position.x -= _moveSpeed * Time.fixedDeltaTime;

        _body.MovePosition(position);

    }

    // BLUE BOMB

    private void MoveWave()

    {

        Vector2 position = _body.position;

        position.x -= _moveSpeed * Time.fixedDeltaTime;

        position.y = _startingY +

            Mathf.Sin(_elapsedTime * _frequency) * _amplitude;

        position.y = Mathf.Clamp(position.y, _minY, _maxY);

        _body.MovePosition(position);

    }

    // GREEN BOMB

    private void MoveTracking()

    {

        Vector2 position = _body.position;

        Vector2 body = BombBodyCenter(position);

        Vector2 target = PlayerBodyCenter();

        float distanceX = body.x - target.x;

        if (!_trackingFinished && distanceX <= CommitLead())

            _trackingFinished = true;

        if (!_trackingFinished)

        {

            float steer = _trackingSpeed;

            if (steer > 16f)

                steer = 16f;

            float nextBodyY = Mathf.MoveTowards(body.y, target.y, steer * Time.fixedDeltaTime);

            position.y += nextBodyY - body.y;

        }

        position.x -= _moveSpeed * Time.fixedDeltaTime;

        position.y = Mathf.Clamp(position.y, _minY, _maxY);

        _body.MovePosition(position);

    }

    float CommitLead()

    {

        const float normalSpeed = 36f;

        const float normalLead = 18f;

        float speed = _moveSpeed > 0.01f ? _moveSpeed : normalSpeed;

        float seconds = speed > normalSpeed + 0.01f ? 0.85f : 0.5f;

        float lead = speed * seconds;

        if (lead < normalLead)

            lead = normalLead;

        return lead;

    }

    float ChargeLead()

    {

        const float normalSpeed = 36f;

        float speed = _moveSpeed > 0.01f ? _moveSpeed : normalSpeed;

        return _chargeDistance * (speed / normalSpeed);

    }

    // YELLOW BOMB

    private void MoveCharging()

    {

        Vector2 position = _body.position;

        float distanceX = position.x - _player.position.x;

        if (distanceX <= ChargeLead())

        {

            _isCharging = true;

        }

        float speed = _isCharging

            ? _moveSpeed * _speedMultiplier

            : _moveSpeed;

        position.x -= speed * Time.fixedDeltaTime;

        _body.MovePosition(position);

    }

    private void OnTriggerEnter2D(Collider2D other)

    {

        if (_hasHitPlayer || !_initialized)

            return;

        PlayerHealth playerHealth =

            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null || playerHealth.IsDead)

            return;

        HitPlayer(playerHealth, BombBodyCenter(_body.position));

    }

    void SweepHit(Vector2 from, Vector2 to)

    {

        if (_hasHitPlayer || _circle == null)

            return;

        Vector2 origin = BombBodyCenter(from);

        Vector2 dest = BombBodyCenter(to);

        Vector2 delta = dest - origin;

        float distance = delta.magnitude;

        if (distance < 0.001f)

            return;

        ContactFilter2D filter = new ContactFilter2D();

        filter.NoFilter();

        RaycastHit2D[] hits = new RaycastHit2D[8];

        Vector2 direction = delta / distance;

        int count = Physics2D.CircleCast(origin, _circle.radius, direction, filter, hits, distance);

        for (int i = 0; i < count; i++)

        {

            Collider2D hit = hits[i].collider;

            if (hit == null || hit == _circle)

                continue;

            PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null || playerHealth.IsDead)

                continue;

            HitPlayer(playerHealth, origin + direction * hits[i].distance);

            return;

        }

    }

    void HitPlayer(PlayerHealth playerHealth, Vector2 bodyCenter)

    {

        if (_hasHitPlayer || playerHealth == null || playerHealth.IsDead)

            return;

        playerHealth.TakeDamage(playerHealth.MaxHealth);

        if (!playerHealth.IsDead)

            return;

        _hasHitPlayer = true;

        SpawnExplosion(bodyCenter);

        Destroy(gameObject);

    }

    Vector2 BombBodyCenter(Vector2 rigidbodyPosition)

    {

        if (_circle == null)

            return rigidbodyPosition;

        return rigidbodyPosition + (Vector2)transform.TransformVector(_circle.offset);

    }

    Vector2 PlayerBodyCenter()

    {

        if (_player == null)

            return _body.position;

        Collider2D playerCollider = _player.GetComponent<Collider2D>();

        if (playerCollider != null)

            return playerCollider.bounds.center;

        return _player.position;

    }

    void SpawnExplosion(Vector2 worldPosition)

    {

        if (_explosion == null)

            return;

        if (AudioManager.Instance != null)

            AudioManager.Instance.PlayAxKillExplosion();

        GameObject burst = Instantiate(_explosion, worldPosition, Quaternion.identity);

        float life = FlyingBombBurstLifetime(burst);

        ChunkSpawner spawner = GetComponentInParent<ChunkSpawner>();

        if (spawner == null)

            spawner = FindAnyObjectByType<ChunkSpawner>();

        if (spawner != null)

            spawner.ScrollWithGround(burst);

        Destroy(burst, life);

    }

    float FlyingBombBurstLifetime(GameObject burst)

    {

        const float Cap = 5f;

        float life = 0f;

        ParticleSystem[] systems = burst.GetComponentsInChildren<ParticleSystem>(true);

        for (int i = 0; i < systems.Length; i++)

        {

            ParticleSystem system = systems[i];

            ParticleSystem.MainModule main = system.main;

            float delay = main.startDelay.constantMax;

            float lifetime = Mathf.Max(0f, main.startLifetime.constantMax);

            ParticleSystem.EmissionModule emission = system.emission;

            bool continuous = emission.rateOverTime.constantMax > 0.01f

                || emission.rateOverDistance.constantMax > 0.01f;

            float end = delay + lifetime;

            if (main.loop && (continuous || emission.burstCount > 0))

                end = delay + main.duration + lifetime;

            else if (continuous)

                end = delay + main.duration + lifetime;

            else if (emission.burstCount > 0)

            {

                ParticleSystem.Burst[] bursts = new ParticleSystem.Burst[emission.burstCount];

                emission.GetBursts(bursts);

                float burstTime = 0f;

                for (int b = 0; b < bursts.Length; b++)

                    burstTime = Mathf.Max(burstTime, bursts[b].time);

                end = delay + burstTime + lifetime;

            }

            life = Mathf.Max(life, end);

            main.loop = false;

            main.simulationSpace = ParticleSystemSimulationSpace.Local;

        }

        if (life < 0.5f)

            life = 3f;

        life = Mathf.Min(life, Cap);

        ParticleSystem root = burst.GetComponent<ParticleSystem>();

        if (root != null)

        {

            root.Clear(true);

            root.Play(true);

        }

        return life;

    }

}
