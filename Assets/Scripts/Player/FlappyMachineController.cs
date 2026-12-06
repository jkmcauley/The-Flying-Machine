using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class FlappyMachineController : MonoBehaviour
{
    [SerializeField] private InputActionReference _flapAction;

    [SerializeField] private float _climbAcceleration = 32f;
    [SerializeField] private float _flapSpeed = 5f;
    [SerializeField] private float _maxFallSpeed = 3.5f;

    private Rigidbody2D _body;
    private Animator _animator;
    private Transform _sprite;
    private float _angle;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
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
        bool flying = Holding();
        if (_animator != null)
            _animator.SetBool("IsFlying", flying);

        float target = flying ? 0f : -6f;
        float degreesPerSecond = flying ? 12.6f : 7.5f;
        _angle = Mathf.MoveTowards(_angle, target, degreesPerSecond * Time.deltaTime);
        if (_sprite != null)
            _sprite.localRotation = Quaternion.Euler(0f, 0f, _angle);
    }

    private void FixedUpdate()
    {
        Vector2 velocity = _body.linearVelocity;

        if (velocity.y > _flapSpeed)
            velocity.y = _flapSpeed;
        if (velocity.y < -_maxFallSpeed)
            velocity.y = -_maxFallSpeed;

        _body.linearVelocity = velocity;

        if (Holding())
            _body.AddForce(Vector2.up * _climbAcceleration);
    }

    private bool Holding()
    {
        return _flapAction != null && _flapAction.action.IsPressed();
    }
}
