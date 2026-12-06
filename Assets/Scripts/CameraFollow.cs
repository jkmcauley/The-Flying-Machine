using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform _bird;
    [SerializeField] private float _smoothTime = 0.2f;
    [SerializeField] private float _shrinkOverHeight = 50f;
    [SerializeField] private float _highAltitudeScale = 0.75f;

    private float _birdStartY;
    private float _cameraStartY;
    private Vector3 _birdStartScale;

    private void Start()
    {
        if (_bird == null)
            return;

        _birdStartY = _bird.position.y;
        _cameraStartY = transform.position.y;
        _birdStartScale = _bird.localScale;
    }

    private void LateUpdate()
    {
        if (_bird == null)
            return;

        float climbed = _bird.position.y - _birdStartY;
        float targetY = _cameraStartY + climbed;
        float t = _smoothTime <= 0f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / _smoothTime);

        Vector3 position = transform.position;
        position.y = Mathf.Lerp(position.y, targetY, t);
        transform.position = position;

        float blend = _shrinkOverHeight <= 0f ? 1f : Mathf.Clamp01(climbed / _shrinkOverHeight);
        float scale = Mathf.Lerp(1f, _highAltitudeScale, blend);
        _bird.localScale = _birdStartScale * scale;
    }
}
