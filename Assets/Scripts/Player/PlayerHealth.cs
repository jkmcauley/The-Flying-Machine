using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int _maxHealth = 100;
    [SerializeField] private float _hurtDelay = 1f;

    private int _health;
    private Animator _animator;
    private Rigidbody2D _body;
    private bool _dead;
    private float _hurtUntil;
    private int _hurtFrame = -1;

    public int Health => _health;
    public bool IsDead => _dead;

    private void Awake()
    {
        _health = _maxHealth;
        _animator = GetComponentInChildren<Animator>();
        _body = GetComponent<Rigidbody2D>();
    }

    public void TakeDamage(int amount)
    {
        if (_dead || amount <= 0)
            return;

        if (Time.frameCount == _hurtFrame || Time.time < _hurtUntil)
            return;

        _hurtFrame = Time.frameCount;
        _hurtUntil = Time.time + _hurtDelay;
        _health -= amount;
        if (_health > 0)
            return;

        _health = 0;
        _dead = true;

        if (_animator != null)
        {
            _animator.SetBool("IsFlying", false);
            _animator.SetBool("IsDead", true);
            _animator.Play("PlayerDie", 0, 0f);
            _animator.Update(0f);
        }

        FlappyMachineController flight = GetComponent<FlappyMachineController>();
        if (flight != null)
            flight.enabled = false;

        if (_body != null)
        {
            Vector2 velocity = _body.linearVelocity;
            velocity.x = 0f;
            if (velocity.y > 0f)
                velocity.y = 0f;
            _body.linearVelocity = velocity;
            _body.angularVelocity = 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IDamager damager = other.GetComponentInParent<IDamager>();
        if (damager == null)
            damager = other.GetComponentInChildren<IDamager>();

        if (damager != null)
            TakeDamage(damager.Damage);
    }
}
