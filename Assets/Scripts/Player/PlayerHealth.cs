using Project.Architecture;
using Project.Managers;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int _maxHealth = 100;
    [SerializeField] private float _hurtDelay = 1f;
    [SerializeField] private SpriteRenderer _playerSprite;

    [SerializeField, Min(0f)] private float _hurtFlashDuration = 0.15f;

    private Color _colorBeforeHurt;

    private float _flashUntil;

    private bool _isFlashing;

    private int _health;
    private Animator _animator;
    private Rigidbody2D _body;
    private bool _dead;
    private bool _invincible;
    private float _hurtUntil;
    private int _hurtFrame = -1;

    public int Health => _health;
    public bool IsDead => _dead;
    public int MaxHealth => _maxHealth;

    public void SetInvincible(bool invincible)
    {
        _invincible = invincible;
    }

    public void FillHealth()
    {
        if (_dead)
            return;

        _health = _maxHealth;
        AnnounceHealth();
    }

    public void SetMaxHealth(int maxHealth, bool fill = true)
    {
        _maxHealth = Mathf.Max(1, maxHealth);
        if (!_dead)
        {
            if (fill)
                _health = _maxHealth;
            else if (_health > _maxHealth)
                _health = _maxHealth;
        }
        AnnounceHealth();
    }

    private void Awake()
    {
        _health = _maxHealth;
        _animator = GetComponentInChildren<Animator>();
        _body = GetComponent<Rigidbody2D>();
        if (_playerSprite == null)
            _playerSprite = GetComponentInChildren<SpriteRenderer>();

        AnnounceHealth();
    }

    public void TakeDamage(int amount)
    {
        if (_dead || amount <= 0)
            return;

        bool lethal = amount >= _health;
        if (!lethal && (_invincible || Time.frameCount == _hurtFrame || Time.time < _hurtUntil))
            return;

        _hurtFrame = Time.frameCount;
        _hurtUntil = Time.time + _hurtDelay;
        _health -= amount;
        if (_health < 0)
            _health = 0;

        AnnounceHealth();
        if (_health > 0)

        {

            FlashRed();

            return;

        }

        RestoreColor();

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
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _body.gravityScale = 1f;
        }

        PlayerPower power = GetComponent<PlayerPower>();
        if (power != null)
            power.Stop();

        Background.RunFrozen = true;

        int livesLeft = GameManager.Instance != null ? GameManager.Instance.Lives - 1 : 0;
        GameEvents.TriggerPlayerDeath(Mathf.Max(0, livesLeft));
    }
    private void FlashRed()

    {

        if (_playerSprite == null || _hurtFlashDuration <= 0f)

            return;

        // Remember the original tint even if a second hit extends the flash.

        if (!_isFlashing)

            _colorBeforeHurt = _playerSprite.color;

        _playerSprite.color = new Color(1f, 0f, 0f, _colorBeforeHurt.a);

        _flashUntil = Time.time + _hurtFlashDuration;

        _isFlashing = true;

    }

    private void Update()

    {

        if (_isFlashing && Time.time >= _flashUntil)

            RestoreColor();

    }

    private void OnDisable()

    {

        RestoreColor();

    }

    private void RestoreColor()

    {

        if (!_isFlashing)

            return;

        if (_playerSprite != null)

            _playerSprite.color = _colorBeforeHurt;

        _isFlashing = false;

    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IDamager damager = other.GetComponentInParent<IDamager>();
        if (damager == null)
            damager = other.GetComponentInChildren<IDamager>();

        if (damager != null)
            TakeDamage(damager.Damage);
    }

    void AnnounceHealth()
    {
        GameEvents.TriggerPlayerHealthChanged(_health, _maxHealth);
    }
}
