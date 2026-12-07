using UnityEngine;

public class Bat : BaseEnemy, IDamager
{
    protected override void Awake()
    {
        base.Awake();
        _name = "Bat";

        if (_animator != null)
            _animator.Play("Batfly", 0, 0f);
    }
}
