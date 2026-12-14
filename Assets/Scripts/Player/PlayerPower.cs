using System.Collections.Generic;
using Project.Architecture;
using UnityEngine;

[DefaultExecutionOrder(200)]
public class PlayerPower : MonoBehaviour
{
    [SerializeField] private float _duration = 8f;
    [SerializeField] private float _speedMultiplier = 2.5f;
    [SerializeField] private GameObject _explosion;
    [SerializeField] private GameObject _flame;
    [SerializeField] private GameObject _explosionAXKill;

    private float _poweredUntil;
    private PlayerHealth _health;
    private SpriteRenderer _sprite;
    private Color _colorBeforePower;
    private bool _green;
    private CapsuleCollider2D _capsule;
    private Rigidbody2D _body;
    private readonly HashSet<int> _burst = new HashSet<int>();
    private readonly Collider2D[] _hits = new Collider2D[8];
    private ParticleSystem _speedLines;

    public bool IsPowered => Time.time < _poweredUntil;

    public void SetDuration(float seconds)
    {
        _duration = seconds;
    }

    private void Awake()
    {
        _health = GetComponent<PlayerHealth>();
        if (_flame == null)
        {
            Transform found = transform.Find("FireBurst");
            if (found != null)
                _flame = found.gameObject;
        }

        Transform spriteTransform = transform.Find("sprite");
        if (spriteTransform != null)
            _sprite = spriteTransform.GetComponent<SpriteRenderer>();
        if (_sprite == null)
            _sprite = GetComponentInChildren<SpriteRenderer>();
        if (_sprite != null)
            _colorBeforePower = _sprite.color;

        _capsule = GetComponent<CapsuleCollider2D>();
        _body = GetComponent<Rigidbody2D>();
        SetFlame(false);
        EnsureSpeedLines();
    }

    private void LateUpdate()
    {
        if (!IsPowered)
            return;

        Unstick();
        SetGreen(true);
    }

    private void Unstick()
    {
        if (_capsule == null || _body == null)
            return;

        Physics2D.SyncTransforms();

        ContactFilter2D filter = new ContactFilter2D();
        filter.NoFilter();
        filter.useTriggers = false;

        for (int pass = 0; pass < 4; pass++)
        {
            int count = _capsule.Overlap(filter, _hits);
            bool moved = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D other = _hits[i];
                if (other == null || other == _capsule || other.attachedRigidbody == _body)
                    continue;

                ColliderDistance2D gap = Physics2D.Distance(_capsule, other);
                if (!gap.isOverlapped)
                    continue;

                _body.position += gap.normal * gap.distance;
                moved = true;
            }

            if (!moved)
                break;

            Physics2D.SyncTransforms();
        }
    }

    private void Update()
    {
        if (_health != null && _health.IsDead)
        {
            if (IsPowered || _green)
                Stop();
            return;
        }

        Background.SpeedMultiplier = IsPowered ? _speedMultiplier : 1f;

        if (!IsPowered)
        {
            SetFlame(false);
            SetGreen(false);
            if (_health != null)
                _health.SetInvincible(false);
            if (AudioManager.Instance != null)
                AudioManager.Instance.StopPowerWhoosh();
            SetSpeedLines(false);
        }
    }

    private void OnDisable()
    {
        Background.SpeedMultiplier = 1f;
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopPowerWhoosh();
        SetSpeedLines(false);
    }

    public void Activate()
    {
        if (_health != null && _health.IsDead)
            return;

        _poweredUntil = Time.time + _duration;
        SetFlame(true);
        SetGreen(true);
        if (_health != null)
            _health.SetInvincible(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.StartPowerWhoosh();
        SetSpeedLines(true);
    }

    public void Stop()
    {
        _poweredUntil = 0f;
        SetFlame(false);
        SetGreen(false);
        if (_health != null)
            _health.SetInvincible(false);
        Background.SpeedMultiplier = 1f;
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopPowerWhoosh();
        SetSpeedLines(false);
    }

    private void SetGreen(bool on)
    {
        if (_sprite == null)
            return;

        if (on)
        {
            _green = true;
            _sprite.color = new Color(0.15f, 1f, 0.15f, _colorBeforePower.a);
            return;
        }

        if (!_green)
            return;

        _green = false;
        _sprite.color = _colorBeforePower;
    }

    private void SetFlame(bool on)
    {
        if (_flame != null && _flame.activeSelf != on)
            _flame.SetActive(on);
    }

    private void EnsureSpeedLines()
    {
        if (_speedLines != null)
            return;

        GameObject lines = new GameObject("SpeedLines");
        lines.transform.SetParent(transform, false);
        lines.transform.localPosition = new Vector3(-1.4f, -0.2f, 0f);
        lines.transform.localRotation = Quaternion.identity;
        lines.transform.localScale = Vector3.one;

        _speedLines = lines.AddComponent<ParticleSystem>();
        var main = _speedLines.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = 0.22f;
        main.startSpeed = 0f;
        main.startSize = 0.02f;
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 16;
        main.gravityModifier = 0f;

        var emission = _speedLines.emission;
        emission.rateOverTime = 10f;

        var shape = _speedLines.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.04f, 0.9f, 0.01f);

        var velocity = _speedLines.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-6f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f);

        ParticleSystemRenderer renderer = _speedLines.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 8f;
        renderer.velocityScale = 0.25f;
        renderer.cameraVelocityScale = 0f;
        renderer.sortingOrder = -1;
        renderer.enableGPUInstancing = false;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
        if (shader != null)
        {
            Material material = new Material(shader);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetColor("_BaseColor", Color.white);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            renderer.material = material;
        }

        _speedLines.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void SetSpeedLines(bool on)
    {
        EnsureSpeedLines();
        if (on)
        {
            if (!_speedLines.isPlaying)
                _speedLines.Play();
            return;
        }

        if (_speedLines.isPlaying || _speedLines.particleCount > 0)
            _speedLines.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPowered || (_health != null && _health.IsDead))
            return;

        AxKill axe = other.GetComponent<AxKill>();
        if (axe == null)
            axe = other.GetComponentInParent<AxKill>();
        if (axe != null)
        {
            ExplodeAx(axe);
            return;
        }

        Blade blade = other.GetComponent<Blade>();
        if (blade == null)
            blade = other.GetComponentInParent<Blade>();
        if (blade != null)
        {
            ExplodeBlade(blade);
            return;
        }

        Copter copter = other.GetComponent<Copter>();
        if (copter == null)
            copter = other.GetComponentInParent<Copter>();
        if (copter != null)
            ExplodeCopter(copter);
    }

    void ExplodeAx(AxKill axe)
    {
        Transform hazard = axe.transform;
        while (hazard.parent != null && hazard.parent.GetComponent<ChunkLayout>() == null)
            hazard = hazard.parent;

        if (!_burst.Add(hazard.GetInstanceID()))
            return;

        GameEvents.TriggerPlayerScoreChanged(50);

        if (_explosionAXKill != null)
        {
            Transform chunk = axe.transform.parent;
            if (chunk != null)
                Instantiate(_explosionAXKill, hazard.position, Quaternion.identity, chunk);
            else
                Instantiate(_explosionAXKill, hazard.position, Quaternion.identity);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayAxKillExplosion();
        Destroy(hazard.gameObject);
    }

    void ExplodeBlade(Blade blade)
    {
        if (!_burst.Add(blade.GetInstanceID()))
            return;

        GameEvents.TriggerPlayerScoreChanged(25);

        if (_explosion != null)
        {
            Transform chunk = blade.transform.parent;
            if (chunk != null && chunk.GetComponent<ChunkSpawner>() != null)
                chunk = null;

            if (chunk != null)
                Instantiate(_explosion, blade.transform.position, Quaternion.identity, chunk);
            else
                Instantiate(_explosion, blade.transform.position, Quaternion.identity);
        }

        Destroy(blade.gameObject);
    }

    void ExplodeCopter(Copter copter)
    {
        if (!_burst.Add(copter.GetInstanceID()))
            return;

        GameEvents.TriggerPlayerScoreChanged(100);

        if (_explosion != null)
        {
            Transform chunk = copter.transform.parent;
            if (chunk != null && chunk.GetComponent<ChunkSpawner>() != null)
                chunk = null;

            if (chunk != null)
                Instantiate(_explosion, copter.transform.position, Quaternion.identity, chunk);
            else
                Instantiate(_explosion, copter.transform.position, Quaternion.identity);
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayAxKillExplosion();

        Destroy(copter.gameObject);
    }
}
