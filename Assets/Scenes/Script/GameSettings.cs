using UnityEngine;
using UnityEngine.UI;

public static class GameSettings
{
    private static Image shade;
    const string ScreenKey = "EcoFullscreen";
    public static bool IsBrowser { get; private set; } = Application.platform == RuntimePlatform.WebGLPlayer;
    static bool desktopFullscreen;
    public static bool Fullscreen => IsBrowser ? Screen.fullScreen : desktopFullscreen;

    public static void SetFullscreen(bool value)
    {
        if (IsBrowser)
        {
            // The browser grants fullscreen only in response to user input.
            Screen.fullScreen = value;
            return;
        }
        desktopFullscreen = value;
        PlayerPrefs.SetInt(ScreenKey, value ? 1 : 0);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    static void ApplyDisplay()
    {
#if UNITY_STANDALONE && !UNITY_EDITOR
        Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#endif
    }
    private const string TypingKey = "DialogueTypingVolume";
    public static float TypingLevel { get; private set; } = 1f;
    public static float MusicLevel { get; private set; }
    public static float EffectsLevel { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedSettings()
    {
        if (!IsBrowser)
        {
            desktopFullscreen = PlayerPrefs.GetInt(ScreenKey, Screen.fullScreen ? 1 : 0) != 0;
            if (PlayerPrefs.HasKey(ScreenKey)) ApplyDisplay();
        }
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Volume", 1f));
        TypingLevel = Mathf.Clamp01(PlayerPrefs.GetFloat(TypingKey, 1f));
        MusicLevel = Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", .6f));
        EffectsLevel = Mathf.Clamp01(PlayerPrefs.GetFloat("EffectsVolume", .8f));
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
        ((RectTransform)brightness.transform).anchoredPosition -= Vector2.up * 432;
        brightnessLabel.rectTransform.anchoredPosition -= Vector2.up * 432;
        var typing = Object.Instantiate(volume, volume.transform.parent, false);
        typing.name = "Typing Slider";
        typing.onValueChanged = new Slider.SliderEvent();
        typing.minValue = 0f;
        typing.maxValue = 1f;
        typing.SetValueWithoutNotify(TypingLevel);
        var preview = typing.gameObject.AddComponent<TypingPreview>();
        var typingLabel = Object.Instantiate(volumeLabel, volumeLabel.transform.parent, false);
        typingLabel.name = "Typing Label";
        ((RectTransform)typing.transform).anchoredPosition -= Vector2.up * 324;
        typingLabel.rectTransform.anchoredPosition -= Vector2.up * 324;
        void Channel(string key, string caption, int row, float initial, System.Action<float> apply)
        {
            var control = Object.Instantiate(volume, volume.transform.parent, false);
            control.name = key;
            control.onValueChanged = new Slider.SliderEvent();
            control.SetValueWithoutNotify(initial);
            var label = Object.Instantiate(volumeLabel, volumeLabel.transform.parent, false);
            label.name = key + " Label";
            ((RectTransform)control.transform).anchoredPosition -= Vector2.up * (108 * row);
            label.rectTransform.anchoredPosition -= Vector2.up * (108 * row);
            var sound = row == 2 ? control.gameObject.AddComponent<MenuAudioPreview>() : null;
            void Show(float value) => label.text = $"{caption}    {Mathf.RoundToInt(value * 100)}%";
            Show(initial);
            control.onValueChanged.AddListener(value =>
            {
                apply(value);
                PlayerPrefs.SetFloat(key, value);
                Show(value);
                if (sound) sound.Play(value);
            });
        }
        Channel("MusicVolume", "Musik", 1, MusicLevel, v => MusicLevel = v);
        Channel("EffectsVolume", "Efek Suara", 2, EffectsLevel, v => EffectsLevel = v);
        void UpdateTyping(float value) => typingLabel.text = $"Suara Ketik Dialog    {Mathf.RoundToInt(value * 100)}%";
        UpdateTyping(TypingLevel);
        typing.onValueChanged.AddListener(value =>
        {
            TypingLevel = value;
            PlayerPrefs.SetFloat(TypingKey, value);
            UpdateTyping(value);
            preview.Preview(value);
        });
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
