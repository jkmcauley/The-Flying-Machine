using UnityEngine;

/// <summary>
/// Extra empty air on the left of a hand-built chunk.
/// The spawner measures sprites and colliders, so this is what keeps a clear run-up.
/// </summary>
public class ChunkLayout : MonoBehaviour
{
    [SerializeField] private float _leadIn = 48f;

    public float LeadIn => _leadIn;
}
