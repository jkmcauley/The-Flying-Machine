using System;
using UnityEngine;

public class Star : MonoBehaviour, ICollectable
{
    [SerializeField] private GameObject _sparkle;
    private float _rotationSpeed = 120f;

    private bool _collected;

    private void Update()
    {
        transform.Rotate(0f, 0f, _rotationSpeed * Time.deltaTime, Space.World);
    }

    public void Collect()
    {
        FlappyMachineController player = FindAnyObjectByType<FlappyMachineController>();
        Vector3 at = player != null ? player.transform.position : transform.position;
        Collect(at);
    }
    

   
    

    private void OnTriggerEnter2D(Collider2D other)
    {
        FlappyMachineController player = other.GetComponentInParent<FlappyMachineController>();
        if (player == null)
            return;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead)
            return;

        Collect(player.transform.position);
    }

    private void Collect(Vector3 at)
    {
        if (_collected)
            return;

        PlayerHealth health = FindAnyObjectByType<PlayerHealth>();
        if (health != null && health.IsDead)
            return;

        _collected = true;

        if (_sparkle != null)
            Instantiate(_sparkle, at, Quaternion.identity);

        PlayerPower power = FindAnyObjectByType<PlayerPower>();
        if (power != null)
            power.Activate();

        Destroy(gameObject);
    }
}
