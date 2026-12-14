using UnityEngine;

public class HealthPotion : MonoBehaviour, ICollectable
{
    bool _collected;
    private float _rotationSpeed = 90f;

    private void Update()
    {
        transform.Rotate(Vector3.forward * Time.deltaTime * _rotationSpeed);
    }

    public void Collect()
    {
        FlappyMachineController player = FindAnyObjectByType<FlappyMachineController>();
        PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
        CollectFrom(health);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        FlappyMachineController player = other.GetComponentInParent<FlappyMachineController>();
        if (player == null)
            return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead)
            return;

        CollectFrom(health);
    }

    void CollectFrom(PlayerHealth health)
    {
        if (_collected)
            return;

        if (health != null && health.IsDead)
            return;

        _collected = true;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayHealthPotion();
        if (health != null)
            health.FillHealth();

        Destroy(gameObject);
    }
}
