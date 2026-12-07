using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps a line of chunk prefabs moving left at the ground's scroll speed.
/// Each prefab is one hand-built encounter, the same job as an SKS file.
/// </summary>
[DefaultExecutionOrder(110)]
public class ChunkSpawner : MonoBehaviour
{
    [SerializeField] private Background _ground;
    [SerializeField] private GameObject[] _chunks;
    [SerializeField] private float _gap = 16f;
    [SerializeField] private float _ahead = 40f;

    private readonly List<Chunk> _active = new List<Chunk>();
    private readonly Dictionary<GameObject, Span> _spans = new Dictionary<GameObject, Span>();
    private Camera _camera;
    private float _cursor;
    private int _lastIndex = -1;

    private struct Span
    {
        public float Min;
        public float Max;
    }

    private class Chunk
    {
        public GameObject Object;
        public float Max;
    }

    private void Start()
    {
        _camera = Camera.main;

        if (_ground == null)
        {
            GameObject ground = GameObject.Find("Ground");
            if (ground != null)
                _ground = ground.GetComponent<Background>();
        }

        if (_camera == null || _chunks == null || _chunks.Length == 0)
        {
            Debug.LogError("Chunk spawner needs the main camera and at least one chunk prefab.", this);
            enabled = false;
            return;
        }

        _cursor = _camera.transform.position.x + HalfWidth();
        Fill();
    }

    private void LateUpdate()
    {
        if (_ground == null)
            return;

        float step = _ground.WorldSpeed * Time.deltaTime;
        for (int i = 0; i < _active.Count; i++)
        {
            Chunk chunk = _active[i];
            Vector3 position = chunk.Object.transform.position;
            position.x -= step;
            chunk.Object.transform.position = position;
        }

        Physics2D.SyncTransforms();

        _cursor -= step;

        float leftEdge = _camera.transform.position.x - HalfWidth();
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Chunk chunk = _active[i];
            float right = chunk.Object.transform.position.x + chunk.Max;
            if (right >= leftEdge)
                continue;

            Destroy(chunk.Object);
            _active.RemoveAt(i);
        }

        Fill();
    }

    private void Fill()
    {
        float limit = _camera.transform.position.x + HalfWidth() + _ahead;
        int guard = 0;
        while (_cursor < limit && guard < 8)
        {
            SpawnNext();
            guard++;
        }
    }

    private void SpawnNext()
    {
        int index = NextIndex();
        GameObject prefab = _chunks[index];
        if (prefab == null)
            return;

        GameObject instance = Instantiate(prefab, transform);
        Span span = SpanOf(prefab, instance);

        Vector3 position = instance.transform.position;
        position.x = _cursor - span.Min;
        instance.transform.position = position;

        _active.Add(new Chunk
        {
            Object = instance,
            Max = span.Max
        });

        _cursor = position.x + span.Max + _gap;
        _lastIndex = index;
    }

    private int NextIndex()
    {
        if (_chunks.Length == 1)
            return 0;

        int index = Random.Range(0, _chunks.Length);
        if (index == _lastIndex)
            index = (index + 1) % _chunks.Length;

        return index;
    }

    private Span SpanOf(GameObject prefab, GameObject instance)
    {
        if (_spans.TryGetValue(prefab, out Span cached))
            return cached;

        float min = 0f;
        float max = 0f;
        bool any = false;
        float origin = instance.transform.position.x;

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            min = any ? Mathf.Min(min, bounds.min.x - origin) : bounds.min.x - origin;
            max = any ? Mathf.Max(max, bounds.max.x - origin) : bounds.max.x - origin;
            any = true;
        }

        Collider2D[] colliders = instance.GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
        {
            Bounds bounds = colliders[i].bounds;
            min = any ? Mathf.Min(min, bounds.min.x - origin) : bounds.min.x - origin;
            max = any ? Mathf.Max(max, bounds.max.x - origin) : bounds.max.x - origin;
            any = true;
        }

        if (!any)
            max = 10f;

        Span span = new Span { Min = min, Max = max };
        _spans.Add(prefab, span);
        return span;
    }

    private float HalfWidth()
    {
        return _camera.orthographicSize * _camera.aspect;
    }
}
