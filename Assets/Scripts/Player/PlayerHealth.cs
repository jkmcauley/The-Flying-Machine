using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int _maxHealth = 3;

    private int _health;
    private Animator _animator;
    private bool _dead;

    public int Health => _health;
    public bool IsDead => _dead;

    private void Awake()
    {
        _health = _maxHealth;
        _animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(int amount)
    {
        if (_dead || amount <= 0)
            return;

        _health -= amount;
        if (_health > 0)
            return;

        _health = 0;
        _dead = true;

        if (_animator != null)
            _animator.SetBool("IsDead", true);

        FlappyMachineController flight = GetComponent<FlappyMachineController>();
        if (flight != null)
            flight.enabled = false;

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
            body.linearVelocity = Vector2.zero;
    }
}
