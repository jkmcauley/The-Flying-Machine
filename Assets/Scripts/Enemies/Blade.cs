using UnityEngine;

public class Blade : BaseEnemy, IDamager
{
    protected override void Awake()
    {
        base.Awake();
        _name = "Blade";

        if (_animator != null)
            _animator.Play("Blademove", 0, 0f);
    }
}
