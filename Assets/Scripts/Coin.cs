using Project.Architecture;
using UnityEngine;

public class Coin : MonoBehaviour, ICollectable
{
    [SerializeField] private int _points = 10;

    private bool _collected;

    private void Awake()
    {
        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>();
        if (sprites.Length <= 1)
            return;

        Collider2D rootCollider = GetComponent<Collider2D>();
        if (rootCollider != null)
            rootCollider.enabled = false;

        for (int i = 0; i < sprites.Length; i++)
        {
            GameObject coin = sprites[i].gameObject;
            if (coin == gameObject || coin.GetComponent<Coin>() != null)
                continue;

            CircleCollider2D circle = coin.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.3f;
            coin.AddComponent<Coin>();
        }
    }

    public void Collect()
    {
        if (_collected)
            return;

        _collected = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCoinBonus();

        GameEvents.TriggerPlayerScoreChanged(_points);

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
            Collect();
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (IsPlayer(other.collider))
            Collect();
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.GetComponentInParent<FlappyMachineController>() != null;
    }
}
