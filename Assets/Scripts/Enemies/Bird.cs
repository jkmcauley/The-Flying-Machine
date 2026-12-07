using UnityEngine;

public enum BirdType
{
    BlackBird,
    GreenBird,
    BlueBird
}

public class Bird : BaseEnemy
{
    [SerializeField] private BirdType _birdType;

    public BirdType Type => _birdType;

    protected override void Awake()
    {
        base.Awake();
        _name = _birdType.ToString();

        if (_animator != null)
            _animator.Play(_birdType.ToString(), 0, 0f);
    }
}
