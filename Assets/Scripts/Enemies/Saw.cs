using UnityEngine;

public class Saw : BaseEnemy, IDamager
{
    protected override void Awake()
    {
        base.Awake();
        _name = "Saw";

        if (_animator != null)
            _animator.Play("sawrotate", 0, 0f);
    }
}
