using UnityEngine;

public class Bee : BaseEnemy
{
    protected override void Awake()
    {
        base.Awake();
        _name = "Bee";
        if (_animator != null)
            _animator.Play("BeeFly", 0, 0f);
    }
}
