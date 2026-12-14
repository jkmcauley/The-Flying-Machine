using UnityEngine;

public abstract class BaseEnemy : MonoBehaviour, IDamager
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _soundRange = 50f;

    protected string _name;
    protected Animator _animator;
    protected Collider2D _col;

    Transform _player;
    bool _playerWasInRange;

    public int Damage { get; protected set; }

    protected virtual void Awake()
    {
        Damage = _damage;
        _animator = GetComponentInChildren<Animator>();
        _col = GetComponent<Collider2D>();
        if (_col == null)
            _col = GetComponentInParent<Collider2D>();

        if (_col == null)
            return;

        _col.isTrigger = true;

        Rigidbody2D body = _col.GetComponent<Rigidbody2D>();
        if (body == null)
            body = _col.gameObject.AddComponent<Rigidbody2D>();

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    void OnEnable()
    {
        _playerWasInRange = false;
        if (_player != null)
            return;

        FlappyMachineController player = FindAnyObjectByType<FlappyMachineController>();
        if (player != null)
            _player = player.transform;
    }

    protected virtual void Update()
    {
        CheckPlayerSoundRange();
    }

    void CheckPlayerSoundRange()
    {
        if (_player == null)
        {
            FlappyMachineController player = FindAnyObjectByType<FlappyMachineController>();
            if (player != null)
                _player = player.transform;
        }

        if (_player == null)
        {
            _playerWasInRange = false;
            return;
        }

        float distance = Vector2.Distance(transform.position, _player.position);
        bool playerIsInRange = distance < _soundRange;
        if (!playerIsInRange)
        {
            _playerWasInRange = false;
            return;
        }

        if (_playerWasInRange)
            return;

        if (AudioManager.Instance != null && AudioManager.Instance.PlayEnemy(this))
            _playerWasInRange = true;
    }
}
