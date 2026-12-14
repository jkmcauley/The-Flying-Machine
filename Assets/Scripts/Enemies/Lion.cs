using UnityEngine;

public class Lion : BaseEnemy
{
    protected override void Awake()
    {
        base.Awake();
        _name = "Lion";
        if (_animator != null)
            _animator.Play("LionBite", 0, 0f);
    }
   
}
