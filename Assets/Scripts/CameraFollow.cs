using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform _bird;
    [SerializeField] private SpriteRenderer _ground;
    [SerializeField] private SpriteRenderer _sky;
    [SerializeField] private float _smoothTime = 0.2f;
    [SerializeField] private float _shrinkOverHeight = 50f;
    [SerializeField] private float _highAltitudeScale = 0.75f;

    private Camera _camera;
    private float _birdStartY;
    private float _cameraStartY;
    private Vector3 _birdStartScale;
    private PlayerPower _power;

    private void Start()
    {
        _camera = GetComponent<Camera>();

        if (_bird == null)
            return;

        _birdStartY = _bird.position.y;
        _cameraStartY = transform.position.y;
        _birdStartScale = _bird.localScale;
        _power = _bird.GetComponent<PlayerPower>();
    }

    private void LateUpdate()
    {
        if (_bird == null || Background.RunFrozen)
            return;

        float climbed = _bird.position.y - _birdStartY;
        float targetY = _cameraStartY + climbed;
        float t = _smoothTime <= 0f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / _smoothTime);

        float low = LowestCameraY();
        float high = Mathf.Max(low, HighestCameraY());

        Vector3 position = transform.position;
        position.y = Mathf.Clamp(Mathf.Lerp(position.y, targetY, t), low, high);
        transform.position = position;

        float blend = _shrinkOverHeight <= 0f ? 1f : Mathf.Clamp01(Mathf.Max(0f, climbed) / _shrinkOverHeight);
        float scale = Mathf.Lerp(1f, _highAltitudeScale, blend);
        if (_power != null && _power.IsPowered)
            scale *= 1.2f;
        _bird.localScale = _birdStartScale * scale;
    }

    private float LowestCameraY()
    {
        if (_ground == null || _camera == null || !_camera.orthographic)
            return float.NegativeInfinity;

        return _ground.transform.position.y - HalfHeight(_ground) + _camera.orthographicSize;
    }

    private float HighestCameraY()
    {
        if (_sky == null || _camera == null || !_camera.orthographic)
            return float.PositiveInfinity;

        return _sky.transform.position.y + HalfHeight(_sky) - _camera.orthographicSize;
    }

    private static float HalfHeight(SpriteRenderer sprite)
    {
        if (sprite.sprite == null)
            return 0f;

        return sprite.sprite.bounds.extents.y * Mathf.Abs(sprite.transform.lossyScale.y);
    }
}
