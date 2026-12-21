using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OpeningMenu : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private GameObject settingsButton;
    [SerializeField] private GameObject closeSettingsButton;
    [SerializeField] private Font menuFont;
    [SerializeField] private Button newButton, continueButton, confirmButton, cancelButton;
    [SerializeField] private GameObject confirmation;
    [SerializeField] private Text confirmMessage;
    [SerializeField] private CanvasGroup choices;

    [Header("Opening Story")]
    [SerializeField] private Texture2D desaDulu;
    [SerializeField] private Texture2D desaSekarang;
    [SerializeField] private Texture2D dialogNpc;
    [UnityEngine.Serialization.FormerlySerializedAs("ekspresiRaka")]
    [SerializeField] private Texture2D ekspresiSam;
    private bool playingStory;
    private Texture2D transparentFrame;

    private void Awake()
    {
        if (GameSettings.IsBrowser)
        {
            var exit = newButton.transform.parent.Find("Exit Button");
            if (exit) exit.gameObject.SetActive(false);
        }
        SceneMenu.SetupSettings(settingsPanel, volumeSlider, closeSettingsButton);
        if (menuFont)
            foreach (var label in GetComponentsInChildren<Text>(true)) label.font = menuFont;
        settingsPanel.SetActive(false);
        confirmation.SetActive(false);
        continueButton.interactable = VillageSave.CanContinue;
        continueButton.onClick.AddListener(ContinueGame);
        confirmButton.onClick.AddListener(BeginStory);
        cancelButton.onClick.AddListener(CancelNew);
    }

    void Start() => (continueButton.interactable ? continueButton : newButton).Select();

    void ContinueGame()
    {
        if (playingStory || !choices.interactable) return;
        if (!VillageSave.CanContinue)
        {
            continueButton.interactable = false;
            newButton.Select();
            return;
        }
        playingStory = true;
        VillageFade.Load("Scene1");
    }

    void CancelNew()
    {
        confirmation.SetActive(false);
        choices.interactable = true;
        newButton.Select();
    }

    private void Update()
    {
        if (playingStory || (GameSettings.IsBrowser && Screen.fullScreen)) return;
        if (confirmation.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelNew();
            return;
        }
        if (settingsPanel.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseSettings();
        }
    }

    public void PlayGame()
    {
        if (playingStory || !choices.interactable) return;
        if (!VillageSave.HasFiles) { BeginStory(); return; }
        choices.interactable = false;
        confirmMessage.text = VillageSave.CanContinue
            ? "Progres yang tersimpan akan diganti. Mulai permainan baru?"
            : "Data lama tidak bisa dibaca. Ganti dengan permainan baru?";
        confirmation.SetActive(true);
        cancelButton.Select();
    }

    private void BeginStory()
    {
        if (playingStory) return;
        confirmation.SetActive(false);
        choices.interactable = false;
        playingStory = true;
        StartCoroutine(PlayStory());
    }

    private IEnumerator PlayStory()
    {
        var events = EventSystem.current;
        events.SetSelectedGameObject(null);
        events.enabled = false;
        var canvas = new GameObject("Opening Story", typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var village = Layer<RawImage>("Desa", canvas.transform, 0, 0, 1, 1);
        village.texture = desaDulu;
        var cover = village.gameObject.AddComponent<AspectRatioFitter>();
        cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        cover.aspectRatio = (float)desaDulu.width / desaDulu.height;

        var frame = Layer<RawImage>("Dialog", canvas.transform, .5f, 0, .5f, 0);
        frame.rectTransform.pivot = new Vector2(.5f, 0);
        frame.rectTransform.sizeDelta = new Vector2(1383, 455);
        frame.rectTransform.anchoredPosition = Vector2.up * 22;
        frame.texture = FrameTexture();
        var face = Layer<RawImage>("Potret", frame.transform, .077f, .166f, .244f, .66f);
        var speaker = Label("Nama", frame.transform, .09f, .80f, .44f, .918f);
        speaker.alignment = TextAnchor.MiddleCenter;
        speaker.fontStyle = FontStyle.Bold;
        var body = Label("Teks", frame.transform, .296f, .247f, .925f, .684f);
        var narration = Layer<Image>("Narasi", canvas.transform, .5f, 0, .5f, 0);
        narration.sprite = settingsPanel.transform.Find("Settings Card").GetComponent<Image>().sprite;
        narration.rectTransform.sizeDelta = new Vector2(1380, 282);
        narration.rectTransform.anchoredPosition = Vector2.up * 188;
        var prose = Label("Teks narasi", narration.transform, .06f, .21f, .94f, .88f);
        prose.color = new Color32(255, 244, 213, 255);
        prose.alignment = TextAnchor.MiddleCenter;
        var hint = Label("Lanjut", narration.transform, .55f, .06f, .94f, .23f);
        hint.alignment = TextAnchor.MiddleRight;
        hint.resizeTextMaxSize = 28;
        hint.color = new Color32(255, 216, 125, 255);
        hint.text = "[E]  Lanjut";
        speaker.text = "Sam";
        face.texture = ekspresiSam;
        face.uvRect = new Rect(.09f, .17f, .373f, .66f);
        var black = Layer<Image>("Fade", canvas.transform, 0, 0, 1, 1);
        black.color = Color.clear;

        IEnumerator Line(string message, bool sam = false)
        {
            frame.gameObject.SetActive(sam);
            narration.gameObject.SetActive(!sam);
            if (sam) body.text = message;
            else prose.text = message;
            yield return null;
            while (!AdvancePressed()) yield return null;
        }

        yield return Line("Dahulu, Desa Rimbun dikenal sebagai desa yang indah dan asri. Pepohonan tumbuh dengan subur, sungai mengalir jernih, dan lingkungan selalu terjaga.");
        yield return Line("Setiap pagi, warga menjalani aktivitas mereka dengan nyaman. Mereka hidup berdampingan dengan alam dan menjaga kebersihan desa.");
        yield return Line("Namun, waktu terus berlalu. Kebiasaan baik itu perlahan mulai ditinggalkan.");
        yield return Fade(black, 0, 1);
        village.texture = desaSekarang;
        cover.aspectRatio = (float)desaSekarang.width / desaSekarang.height;
        narration.gameObject.SetActive(false);
        yield return Fade(black, 1, 0);
        yield return Line("Tanpa disadari, sampah mulai menumpuk. Sungai yang dahulu jernih kini tercemar, sementara lingkungan desa semakin kehilangan keasriannya.");
        yield return Line("Apakah ini benar-benar Desa Rimbun yang dulu kukenal?", true);
        yield return Line("Aku tidak bisa membiarkan desa ini terus seperti ini. Aku harus melakukan sesuatu!", true);
        yield return Fade(black, 0, 1);
        events.enabled = true;
        VillageSave.StartNewGame();
    }

    private static bool AdvancePressed()
    {
        var keys = Keyboard.current;
        return Pointer.current?.press.wasPressedThisFrame == true ||
               Gamepad.current?.buttonSouth.wasPressedThisFrame == true ||
               (keys != null && (keys.eKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame));
    }

    private static IEnumerator Fade(Image overlay, float from, float to)
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .7f)
        {
            overlay.color = new Color(0, 0, 0, Mathf.SmoothStep(from, to, t));
            yield return null;
        }
        overlay.color = new Color(0, 0, 0, to);
    }

    private static T Layer<T>(string title, Transform parent, float left, float bottom, float right, float top) where T : Graphic
    {
        var graphic = new GameObject(title, typeof(RectTransform)).AddComponent<T>();
        var rect = graphic.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return graphic;
    }

    private static Text Label(string title, Transform parent, float left, float bottom, float right, float top)
    {
        var label = Layer<Text>(title, parent, left, bottom, right, top);
        label.font = Resources.Load<Font>("Fonts/PixelifySans/PixelifySans");
        label.color = new Color32(67, 39, 23, 255);
        label.alignment = TextAnchor.MiddleLeft;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 24;
        label.resizeTextMaxSize = 38;
        return label;
    }

    private Texture2D FrameTexture()
    {
        // The PDF flattened the transparent border onto light gray.
        if (!dialogNpc.isReadable) return dialogNpc;
        var pixels = dialogNpc.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            if (p.r == 227 && p.g == 227 && p.b == 227) pixels[i].a = 0;
        }
        transparentFrame = new Texture2D(dialogNpc.width, dialogNpc.height, TextureFormat.RGBA32, false);
        transparentFrame.SetPixels32(pixels);
        transparentFrame.Apply(false, true);
        return transparentFrame;
    }

    private void OnDestroy()
    {
        if (transparentFrame) Destroy(transparentFrame);
    }

    public void OpenSettings()
    {
        choices.interactable = false;
        settingsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(closeSettingsButton);
    }

    public void CloseSettings()
    {
        PlayerPrefs.Save();
        choices.interactable = true;
        settingsPanel.SetActive(false);
        EventSystem.current.SetSelectedGameObject(settingsButton);
    }

    public void SetVolume(float volume) => GameSettings.SetVolume(volume);

    public void ExitGame()
    {
        if (GameSettings.IsBrowser) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
