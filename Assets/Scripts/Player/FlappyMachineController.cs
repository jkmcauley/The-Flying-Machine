using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class FlappyMachineController : MonoBehaviour
{
    [SerializeField] private InputActionReference _flapAction;

    [SerializeField] private float _climbAcceleration = 240f;
    [SerializeField] private float _flapSpeed = 34f;
    [SerializeField] private float _maxFallSpeed = 40f;

    private Rigidbody2D _body;
    private Animator _animator;
    private PlayerHealth _health;
    private Transform _sprite;
    private float _angle;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _health = GetComponent<PlayerHealth>();
        _animator = GetComponentInChildren<Animator>();
        if (_animator != null && _animator.transform != transform)
            _sprite = _animator.transform;
    }

    private void OnEnable()
    {
        if (_flapAction != null)
            _flapAction.action.Enable();
    }

    private void OnDisable()
    {
        if (_flapAction != null)
            _flapAction.action.Disable();
    }

    private void Update()
    {
        if (_health != null && _health.IsDead)
            return;

        bool flying = Holding();
        if (_animator != null)
            _animator.SetBool("IsFlying", flying);

        float target = flying ? 14f : -26f;
        float degreesPerSecond = flying ? 160f : 200f;
        _angle = Mathf.MoveTowards(_angle, target, degreesPerSecond * Time.deltaTime);
        if (_sprite != null)
            _sprite.localRotation = Quaternion.Euler(0f, 0f, _angle);
    }

    private void FixedUpdate()
    {
        if (_health != null && _health.IsDead)
            return;

        float target = Holding() ? _flapSpeed : -_maxFallSpeed;
        Vector2 velocity = _body.linearVelocity;
        velocity.y = Mathf.MoveTowards(velocity.y, target, _climbAcceleration * Time.fixedDeltaTime);
        velocity.x = 0f;
        _body.linearVelocity = velocity;
    }

    private bool Holding()
    {
        return _flapAction != null && _flapAction.action.IsPressed();
    }
}
