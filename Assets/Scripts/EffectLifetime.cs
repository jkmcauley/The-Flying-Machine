using UnityEngine;

public class EffectLifetime : MonoBehaviour
{
    [SerializeField] private float _seconds = 1.2f;

    private void Start()
    {
        Destroy(gameObject, _seconds);
    }
}
