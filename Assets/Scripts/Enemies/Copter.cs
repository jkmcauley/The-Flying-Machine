using UnityEngine;

public class Copter : BaseEnemy
{
    protected override void Awake()
    {
        base.Awake();
        _name = "Copter";
        if (_animator != null)
            _animator.Play("Copter", 0, 0f);
    }
}
