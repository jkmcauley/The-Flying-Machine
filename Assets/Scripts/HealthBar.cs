using Project.Architecture;
using Project.Managers;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public class HealthBar : MonoBehaviour
{
    Slider _slider;
    bool _listening;

    void Awake()
    {
        ApplyBarLook();
    }

    void OnEnable()
    {
        if (_slider == null)
            _slider = GetComponent<Slider>();

        ApplyBarLook();
        GameEvents.OnPlayerHealthChanged += ShowHealth;
        _listening = true;
        ApplyStoredHealth();
    }

    void OnDisable()
    {
        if (!_listening)
            return;

        GameEvents.OnPlayerHealthChanged -= ShowHealth;
        _listening = false;
    }

    public void ApplyBarLook()
    {
        _slider = GetComponent<Slider>();
        if (_slider == null)
            return;

        _slider.interactable = false;
        _slider.minValue = 0f;

        Navigation navigation = _slider.navigation;
        navigation.mode = Navigation.Mode.None;
        _slider.navigation = navigation;

        Transform background = _slider.transform.Find("Background");
        Image backgroundImage = null;
        if (background != null)
        {
            Stretch(background as RectTransform);
            backgroundImage = background.GetComponent<Image>();
            if (backgroundImage != null)
            {
                backgroundImage.type = Image.Type.Sliced;
                backgroundImage.color = Color.red;
            }

            Mask mask = background.GetComponent<Mask>();
            if (mask == null)
                mask = background.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
        }

        RectTransform fill = _slider.fillRect;
        if (fill == null)
        {
            Transform fillTransform = _slider.transform.Find("Background/Fill Area/Fill");
            if (fillTransform == null)
                fillTransform = _slider.transform.Find("Fill Area/Fill");
            if (fillTransform == null)
                fillTransform = _slider.transform.Find("Fill");
            if (fillTransform != null)
                fill = fillTransform.GetComponent<RectTransform>();
        }

        RectTransform fillArea = FindOrCreateFillArea(_slider);
        if (background != null && fillArea.parent != background)
            fillArea.SetParent(background, false);
        Stretch(fillArea);

        if (fill == null)
            fill = CreateFill(fillArea);
        else if (fill.parent != fillArea)
            fill.SetParent(fillArea, false);

        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        Image fillImage = fill.GetComponent<Image>();
        if (fillImage != null)
        {
            if (backgroundImage != null && backgroundImage.sprite != null)
                fillImage.sprite = backgroundImage.sprite;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = Color.green;
            fillImage.raycastTarget = false;
        }

        if (_slider.fillRect != fill)
            _slider.fillRect = fill;

        Transform handleArea = _slider.transform.Find("Handle Slide Area");
        if (handleArea != null)
            handleArea.gameObject.SetActive(false);

        if (_slider.handleRect != null)
            _slider.handleRect.gameObject.SetActive(false);

        _slider.handleRect = null;
    }

    void ApplyStoredHealth()
    {
        if (GameManager.Instance != null && GameManager.Instance.MaxHealth > 0)
            ShowHealth(GameManager.Instance.Health, GameManager.Instance.MaxHealth);
    }

    static RectTransform FindOrCreateFillArea(Slider slider)
    {
        Transform existing = slider.transform.Find("Background/Fill Area");
        if (existing == null)
            existing = slider.transform.Find("Fill Area");
        if (existing != null)
            return existing as RectTransform;

        GameObject areaObject = new GameObject("Fill Area", typeof(RectTransform));
        Transform background = slider.transform.Find("Background");
        areaObject.transform.SetParent(background != null ? background : slider.transform, false);
        return areaObject.GetComponent<RectTransform>();
    }

    static RectTransform CreateFill(RectTransform fillArea)
    {
        GameObject fillObject = new GameObject("Fill", typeof(RectTransform));
        fillObject.transform.SetParent(fillArea, false);
        fillObject.AddComponent<CanvasRenderer>();
        Image fillImage = fillObject.AddComponent<Image>();
        fillImage.raycastTarget = false;
        fillImage.color = Color.green;
        fillImage.type = Image.Type.Sliced;
        RectTransform fill = fillObject.GetComponent<RectTransform>();
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        return fill;
    }

    static void Stretch(RectTransform rect)
    {
        if (rect == null)
            return;

        rect.localScale = Vector3.one;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    void ShowHealth(int currentHealth, int maxHealth)
    {
        if (_slider == null)
            return;

        int max = Mathf.Max(1, maxHealth);
        _slider.minValue = 0f;
        _slider.maxValue = max;
        _slider.value = Mathf.Clamp(currentHealth, 0, max);
    }
}
