using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DefaultExecutionOrder(50)]
[RequireComponent(typeof(SpriteRenderer))]
[ExecuteAlways]
public class Background : MonoBehaviour
{
    [SerializeField] private Sprite _sprite;
    [SerializeField] private int _sortingOrder = -10;
    [SerializeField, Range(0f, 1f)] private float _movementMultiplier = 0.5f;
    [SerializeField] private Transform _gameCamera;

    [Header("How many copies to show in Scene view, including this one")]
    [SerializeField, Min(1)] private int _sceneCopies = 1;

    [Header("Enable when the camera stays at a fixed X")]
    [SerializeField] private bool _autoScroll;
    [SerializeField, Min(0f)] private float _worldScrollSpeed = 4f;

    [Header("Pull neighboring copies together to close a seam")]
    [SerializeField, Min(0f)] private float _xOverlap;

    private Vector3 _startingCameraPosition;
    private Vector3 _startingLayerPosition;
    private float _tileWidth;
    private float _scrollOffset;

    public static float SpeedMultiplier { get; set; } = 1f;
    public static float DifficultyMultiplier { get; set; } = 1f;
    public static bool RunFrozen { get; set; }

    public float WorldSpeed => RunFrozen || !_autoScroll ? 0f : _worldScrollSpeed * _movementMultiplier * SpeedMultiplier * DifficultyMultiplier;

    private void OnEnable()
    {
        if (Application.isPlaying)
            return;

#if UNITY_EDITOR
        EditorApplication.delayCall += BuildSceneCopies;
#endif
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (Application.isPlaying)
            return;

        EditorApplication.delayCall -= BuildSceneCopies;
        EditorApplication.delayCall += BuildSceneCopies;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EditorApplication.delayCall -= BuildSceneCopies;
#endif
        if (!Application.isPlaying)
            RemoveGeneratedTiles();
    }

    private void Awake()
    {
        if (!Application.isPlaying)
            return;

        RemoveGeneratedTiles();

        SpriteRenderer original = GetComponent<SpriteRenderer>();

        if (_sprite == null)
            _sprite = original.sprite;

        if (_gameCamera == null && Camera.main != null)
            _gameCamera = Camera.main.transform;

        if (_sprite == null || _gameCamera == null)
        {
            Debug.LogError("Assign a background sprite and the game camera.", this);
            enabled = false;
            return;
        }

        original.sprite = _sprite;
        original.sortingOrder = _sortingOrder;
        original.enabled = true;

        _startingCameraPosition = _gameCamera.position;
        _startingLayerPosition = transform.position;

        float localStep = LocalStep(original);
        if (localStep <= 0f)
        {
            Debug.LogError("The background needs a width greater than zero.", this);
            enabled = false;
            return;
        }

        _tileWidth = localStep * Mathf.Abs(transform.lossyScale.x);
        CreateTile(original, -localStep, "Tile -1");
        CreateTile(original, localStep, "Tile 1");
    }

#if UNITY_EDITOR
    private void BuildSceneCopies()
    {
        if (this == null || Application.isPlaying)
            return;

        SpriteRenderer original = GetComponent<SpriteRenderer>();
        Sprite sprite = _sprite != null ? _sprite : original.sprite;
        if (sprite == null)
            return;

        if (original.sprite != sprite)
            original.sprite = sprite;

        float localStep = LocalStep(original);
        if (localStep <= 0f)
            return;

        RemoveGeneratedTiles();

        int half = Mathf.Max(0, _sceneCopies / 2);
        for (int i = -half; i <= half; i++)
        {
            if (i == 0)
                continue;

            CreateTile(original, localStep * i, "Tile " + i);
        }
    }
#endif

    private void RemoveGeneratedTiles()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (!child.name.StartsWith("Tile "))
                continue;

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }

    private void CreateTile(SpriteRenderer original, float localX, string tileName)
    {
        GameObject tile = new GameObject(tileName);
        if (!Application.isPlaying)
            tile.hideFlags = HideFlags.DontSave;

        tile.transform.SetParent(transform, false);
        tile.transform.localPosition = new Vector3(localX, 0f, 0f);

        SpriteRenderer copy = tile.AddComponent<SpriteRenderer>();
        copy.sprite = original.sprite;
        copy.drawMode = original.drawMode;
        copy.size = original.size;
        copy.tileMode = original.tileMode;
        copy.sharedMaterial = original.sharedMaterial;
        copy.color = original.color;
        copy.flipX = original.flipX;
        copy.flipY = original.flipY;
        copy.sortingLayerID = original.sortingLayerID;
        copy.sortingOrder = original.sortingOrder;

        BoxCollider2D source = original.GetComponent<BoxCollider2D>();
        if (source == null)
            return;

        BoxCollider2D collider = tile.AddComponent<BoxCollider2D>();
        collider.offset = source.offset;
        collider.size = source.size;
        collider.isTrigger = source.isTrigger;
        collider.sharedMaterial = source.sharedMaterial;
    }

    private float LocalStep(SpriteRenderer original)
    {
        if (original.sprite == null)
            return 0f;

        return Mathf.Max(0.01f, original.sprite.bounds.size.x - _xOverlap);
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying || _gameCamera == null || RunFrozen)
            return;

        Vector3 cameraTravel = _gameCamera.position - _startingCameraPosition;

        if (_autoScroll)
            _scrollOffset += _worldScrollSpeed * _movementMultiplier * SpeedMultiplier * DifficultyMultiplier * Time.deltaTime;
        else
            _scrollOffset = cameraTravel.x * _movementMultiplier;

        float halfWidth = _tileWidth * 0.5f;
        _scrollOffset = Mathf.Repeat(_scrollOffset + halfWidth, _tileWidth) - halfWidth;

        Vector3 position = _startingLayerPosition;
        position.x += cameraTravel.x - _scrollOffset;
        transform.position = position;
    }
}
