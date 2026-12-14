#if UNITY_EDITOR
using System;
using System.Text;
using Project.Managers;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
static class WirePlacedHealthBar
{
    static WirePlacedHealthBar()
    {
        EditorApplication.delayCall += Apply;
    }

    static void Apply()
    {
        bool changed = false;
        changed |= WireScore();
        changed |= WireSlider();
        if (!changed)
            return;
    }

    static bool WireScore()
    {
        TMP_Text score = FindScore();
        if (score == null)
        {
            Debug.Log("WirePlacedHealthBar: no score text in the open scene.");
            return false;
        }

        UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
        bool added = false;
        if (ui == null)
        {
            Canvas canvas = score.GetComponentInParent<Canvas>();
            GameObject host = canvas != null ? canvas.gameObject : score.gameObject;
            ui = host.AddComponent<UIManager>();
            added = true;
        }

        SerializedObject serialized = new SerializedObject(ui);
        SerializedProperty label = serialized.FindProperty("_scoreLabel");
        bool assigned = false;
        if (label != null && label.objectReferenceValue != score)
        {
            label.objectReferenceValue = score;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            assigned = true;
        }

        if (added || assigned)
            Debug.Log("WirePlacedHealthBar: score text " + PathOf(score.transform));

        return added || assigned;
    }

    static bool WireSlider()
    {
        Slider[] sliders = UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (sliders == null || sliders.Length == 0)
        {
            Debug.Log("WirePlacedHealthBar: no Slider in the open scene.");
            return false;
        }

        Slider slider = UpperLeft(sliders);
        HealthBar bar = slider.GetComponent<HealthBar>();
        bool added = false;
        if (bar == null)
        {
            bar = slider.gameObject.AddComponent<HealthBar>();
            added = true;
        }

        bar.ApplyBarLook();
        EditorUtility.SetDirty(slider);
        Debug.Log("WirePlacedHealthBar: slider " + PathOf(slider.transform));
        return added;
    }

    static TMP_Text FindScore()
    {
        TMP_Text[] labels = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        TMP_Text byContents = null;
        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];
            if (label == null)
                continue;

            if (IsGameOverScore(label))
                continue;

            if (label.gameObject.name == "scoreText")
                return label;

            if (label.gameObject.name.IndexOf("Score", StringComparison.OrdinalIgnoreCase) >= 0)
                return label;

            if (byContents == null && label.text != null &&
                label.text.IndexOf("Score", StringComparison.OrdinalIgnoreCase) >= 0)
                byContents = label;
        }

        return byContents;
    }

    static bool IsGameOverScore(TMP_Text label)
    {
        string objectName = label.gameObject.name;
        if (objectName.IndexOf("high", StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
        if (objectName.IndexOf("your", StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        Transform parent = label.transform.parent;
        return parent != null && parent.name == "Gameover";
    }

    static Slider UpperLeft(Slider[] sliders)
    {
        if (sliders.Length == 1)
            return sliders[0];

        Slider best = sliders[0];
        float bestScore = Score(best);
        for (int i = 1; i < sliders.Length; i++)
        {
            float score = Score(sliders[i]);
            if (score > bestScore)
            {
                best = sliders[i];
                bestScore = score;
            }
        }

        return best;
    }

    static float Score(Slider slider)
    {
        RectTransform rect = slider.GetComponent<RectTransform>();
        if (rect == null)
            return 0f;

        return rect.anchorMin.y * 1000f + rect.anchorMax.y * 1000f - rect.anchorMin.x * 100f - rect.anchoredPosition.x;
    }

    static string PathOf(Transform transform)
    {
        StringBuilder path = new StringBuilder(transform.name);
        while (transform.parent != null)
        {
            transform = transform.parent;
            path.Insert(0, transform.name + "/");
        }

        return path.ToString();
    }
}

static class SceneAssetSetup
{
    public static void SaveOpenScenes()
    {
        EditorSceneManager.SaveOpenScenes();
    }
}
#endif
