using UnityEngine;

public abstract class BaseEnemy : MonoBehaviour, IDamage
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
        if (_col != null)
            _col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
            damageable.TakeDamage(Damage);
    }
}
