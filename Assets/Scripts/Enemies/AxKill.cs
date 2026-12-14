using UnityEngine;

public class AxKill : BaseEnemy
{
    protected override void Awake()
    {
        base.Awake();
        _name = "AxKill";
        if (_animator != null)
            _animator.Play("AxKill", 0, 0f);
    }
}
