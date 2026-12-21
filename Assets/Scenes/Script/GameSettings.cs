using UnityEngine;
using UnityEngine.UI;

public static class GameSettings
{
    private static Image shade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedSettings()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Volume", 1f));
        ApplyBrightness(PlayerPrefs.GetFloat("Brightness", 1f));
    }

    private static void ApplyBrightness(float value)
    {
        if (!shade)
        {
            var canvas = new GameObject("Game Brightness", typeof(Canvas)).GetComponent<Canvas>();
            Object.DontDestroyOnLoad(canvas.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            shade = new GameObject("Shade", typeof(Image)).GetComponent<Image>();
            shade.transform.SetParent(canvas.transform, false);
            shade.raycastTarget = false;
            var rect = shade.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // Keep the controls readable even at the lowest setting.
        shade.color = new Color(0, 0, 0, 1f - Mathf.Clamp(value, .35f, 1f));
        shade.enabled = value < 1f;
    }

    public static void Bind(Slider volume, Text volumeLabel)
    {
        var brightness = Object.Instantiate(volume, volume.transform.parent, false);
        brightness.name = "Brightness Slider";
        // The prefab copy inherits the scene's persistent SetVolume listener.
        brightness.onValueChanged = new Slider.SliderEvent();
        brightness.minValue = .35f;
        brightness.SetValueWithoutNotify(Mathf.Clamp(PlayerPrefs.GetFloat("Brightness", 1f), .35f, 1f));
        var brightnessLabel = Object.Instantiate(volumeLabel, volumeLabel.transform.parent, false);
        brightnessLabel.name = "Brightness Label";
        ((RectTransform)brightness.transform).anchoredPosition -= Vector2.up * 140;
        brightnessLabel.rectTransform.anchoredPosition -= Vector2.up * 140;
        volume.SetValueWithoutNotify(AudioListener.volume);

        void UpdateVolume(float value) => volumeLabel.text = $"Suara Game    {Mathf.RoundToInt(value * 100)}%";
        void UpdateBrightness(float value) => brightnessLabel.text = $"Kecerahan    {Mathf.RoundToInt(value * 100)}%";
        UpdateVolume(volume.value);
        UpdateBrightness(brightness.value);
        volume.onValueChanged.AddListener(UpdateVolume);
        brightness.onValueChanged.AddListener(value =>
        {
            ApplyBrightness(value);
            PlayerPrefs.SetFloat("Brightness", value);
            UpdateBrightness(value);
        });
    }

    public static void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("Volume", value);
    }
}
