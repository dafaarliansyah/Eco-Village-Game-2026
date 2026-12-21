using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneMenu : MonoBehaviour
{
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private GameObject menuButton;
    [SerializeField] private GameObject closeMenuButton;
    [SerializeField] private GameObject closeSettingsButton;
    [SerializeField] private Font menuFont;

    static readonly Color Ink = new Color32(39, 31, 25, 255);
    static readonly Color Gold = new Color32(255, 197, 91, 255);
    static readonly Color Cream = new Color32(255, 241, 199, 255);

    private static void Place(Transform node, float y, float width, float height)
    {
        var rect = (RectTransform)node;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.localScale = Vector3.one;
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0, y);
    }

    private static Image Layer(Transform parent, string name, Color color, float w, float h)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        Place(image.transform, 0, w, h);
        return image;
    }

    private static Text Caption(Transform node, string value, float y, int size, Color color, float width)
    {
        Place(node, y, width, size + 22);
        var label = node.GetComponent<Text>();
        label.text = value;
        label.fontStyle = node.name == "Label" ? FontStyle.Bold : FontStyle.Normal;
        label.resizeTextForBestFit = true;
        label.resizeTextMaxSize = size;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static void StyleButton(Transform node, string title, float y, float width = 450)
    {
        Place(node, y, width, 84);
        node.GetComponent<Image>().color = Color.white;
        var button = node.GetComponent<Button>();
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f);
        colors.pressedColor = new Color(.78f, .78f, .78f);
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;
        Caption(node.Find("Label"), title, 0, 34, Cream, width - 12);
        var shadow = node.gameObject.AddComponent<Shadow>();
        shadow.effectColor = Ink;
        shadow.effectDistance = new Vector2(0, -6);
    }

    private static void StylePanel(Transform overlay, Transform card, float height = 560)
    {
        var rect = (RectTransform)overlay;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var shade = overlay.GetComponent<Image>();
        shade.sprite = null;
        shade.color = new Color32(10, 20, 18, 155);
        shade.raycastTarget = true;
        Place(card, 0, 600, height);
        card.GetComponent<Image>().color = Color.white;
        var line = Layer(card, "Divider", Gold, 450, 4);
        line.rectTransform.anchoredPosition = new Vector2(0, height / 2 - 147);
    }

    private void StyleMenu()
    {
        StyleButton(menuButton.transform, "MENU", 0, 176);
        var trigger = (RectTransform)menuButton.transform;
        trigger.anchorMin = trigger.anchorMax = trigger.pivot = new Vector2(0, 1);
        trigger.anchoredPosition = new Vector2(28, -28);

        var overlay = menuPanel.transform;
        var card = Layer(overlay, "Pause Card", Ink, 600, 500).transform;
        card.GetComponent<Image>().sprite = settingsPanel.transform.Find("Settings Card").GetComponent<Image>().sprite;
        while (overlay.childCount > 1)
            overlay.GetChild(0).SetParent(card, false);
        StylePanel(overlay, card);
        Caption(card.Find("Menu Title"), "JEDA", 190, 40, Cream, 530);
        StyleButton(closeMenuButton.transform, "Lanjutkan", 56);
        StyleButton(card.Find("Settings Button"), "Pengaturan", -54);
        StyleButton(card.Find("Exit Button"), "Ke Menu Utama", -164);

        SetupSettings(settingsPanel, volumeSlider, closeSettingsButton);
    }

    public static void SetupSettings(GameObject panel, Slider volume, GameObject back)
    {
        var card = panel.transform.Find("Settings Card");
        StylePanel(panel.transform, card, 960);
        Caption(card.Find("Settings Title"), "PENGATURAN", 390, 32, Cream, 510);
        var label = Caption(card.Find("Volume Label"), "", 290, 40, Cream, 510);
        Place(volume.transform, 236, 450, 48);
        volume.transform.Find("Background").GetComponent<Image>().color = Ink;
        volume.fillRect.GetComponent<Image>().color = Gold;
        volume.handleRect.GetComponent<Image>().color = Cream;
        StyleButton(back.transform, "Kembali", -374);
        var screen = Object.Instantiate(back, card, false);
        screen.name = "Fullscreen Button";
        Place(screen.transform, -270, 450, 84);
        var toggle = screen.GetComponent<Button>();
        toggle.onClick = new Button.ButtonClickedEvent();
        void RefreshDisplay()
        {
            string state = GameSettings.Fullscreen ? "Aktif" : "Nonaktif";
            Caption(screen.transform.Find("Label"), "Layar penuh   " + state, 0, 34, Cream, 420);
        }
        RefreshDisplay();
        if (GameSettings.IsBrowser)
            screen.AddComponent<BrowserFullscreen>().Bind(screen.transform.Find("Label").GetComponent<Text>());
        else
            toggle.onClick.AddListener(() =>
            {
                GameSettings.SetFullscreen(!GameSettings.Fullscreen);
                RefreshDisplay();
            });
        GameSettings.Bind(volume, label);
    }

    private void Awake()
    {
        StyleMenu();
        if (menuFont)
            foreach (var group in new[] { menuPanel, settingsPanel, menuButton })
                foreach (var label in group.GetComponentsInChildren<Text>(true)) label.font = menuFont;
        menuPanel.SetActive(false);
        settingsPanel.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (GameSettings.IsBrowser && Screen.fullScreen) return;
        if (settingsPanel.activeSelf)
        {
            CloseSettings();
        }
        else
        {
            ToggleMenu();
        }
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    public void ToggleMenu()
    {
        if (VillageFade.Busy) return;
        if (FindObjectOfType<VillageDialogue>()?.Talking == true) return;
        bool shouldOpen = !menuPanel.activeSelf;
        menuButton.SetActive(!shouldOpen);
        if (shouldOpen) menuPanel.transform.SetAsLastSibling();
        menuPanel.SetActive(shouldOpen);
        settingsPanel.SetActive(false);
        Time.timeScale = shouldOpen ? 0f : 1f;
        AudioListener.pause = shouldOpen;
        EventSystem.current.SetSelectedGameObject(shouldOpen ? closeMenuButton : menuButton);
    }

    public void OpenSettings()
    {
        settingsPanel.transform.SetAsLastSibling();
        menuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(closeSettingsButton);
    }

    public void CloseSettings()
    {
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
        menuPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(closeMenuButton);
    }

    public void SetVolume(float volume) => GameSettings.SetVolume(volume);

    public void ExitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        VillageFade.Load("Opening");
    }
}
