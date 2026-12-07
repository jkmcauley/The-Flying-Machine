using UnityEngine;

public abstract class BaseEnemy : MonoBehaviour, IDamager
{
    [SerializeField] private int _damage = 1;

    protected string _name;
    protected Animator _animator;
    protected Collider2D _col;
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
}
