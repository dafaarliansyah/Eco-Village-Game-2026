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

    static readonly Color Ink = new Color32(39, 31, 25, 255);
    static readonly Color Pine = new Color32(28, 65, 55, 255);
    static readonly Color Gold = new Color32(255, 197, 91, 255);
    static readonly Color Cream = new Color32(255, 241, 199, 255);
    private Text volumeLabel;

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
        label.fontStyle = FontStyle.Bold;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static void StyleButton(Transform node, string title, float y, Color color, float width = 450)
    {
        Place(node, y, width, 84);
        node.GetComponent<Image>().color = color;
        var button = node.GetComponent<Button>();
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f);
        colors.pressedColor = new Color(.78f, .78f, .78f);
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;
        Caption(node.Find("Label"), title, 0, 34, Ink, width - 12);
        var shadow = node.gameObject.AddComponent<Shadow>();
        shadow.effectColor = Ink;
        shadow.effectDistance = new Vector2(0, -6);
    }

    private static void StylePanel(Transform overlay, Transform card)
    {
        var rect = (RectTransform)overlay;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var shade = overlay.GetComponent<Image>();
        shade.color = new Color32(10, 20, 18, 155);
        shade.raycastTarget = true;
        Place(card, 0, 600, 500);
        card.GetComponent<Image>().color = Ink;
        Layer(card, "Gold border", Gold, 586, 486).transform.SetAsFirstSibling();
        Layer(card, "Pine background", Pine, 574, 474).transform.SetSiblingIndex(1);
        var line = Layer(card, "Divider", Gold, 450, 4);
        line.rectTransform.anchoredPosition = new Vector2(0, 103);
    }

    private void StyleMenu()
    {
        StyleButton(menuButton.transform, "MENU", 0, Gold, 176);
        var trigger = (RectTransform)menuButton.transform;
        trigger.anchorMin = trigger.anchorMax = trigger.pivot = new Vector2(0, 1);
        trigger.anchoredPosition = new Vector2(28, -28);

        var overlay = menuPanel.transform;
        var card = Layer(overlay, "Pause Card", Ink, 600, 500).transform;
        while (overlay.childCount > 1)
            overlay.GetChild(0).SetParent(card, false);
        StylePanel(overlay, card);
        Caption(card.Find("Menu Title"), "JEDA", 164, 50, Cream, 530);
        StyleButton(closeMenuButton.transform, "Lanjutkan", 38, Gold);
        StyleButton(card.Find("Settings Button"), "Pengaturan", -68, Cream);
        StyleButton(card.Find("Exit Button"), "Ke Menu Utama", -174, Cream);

        var settings = settingsPanel.transform.Find("Settings Card");
        StylePanel(settingsPanel.transform, settings);
        Caption(settings.Find("Settings Title"), "PENGATURAN", 164, 44, Cream, 540);
        volumeLabel = Caption(settings.Find("Volume Label"), "", 42, 34, Cream, 480);
        Place(volumeSlider.transform, -34, 450, 56);
        volumeSlider.transform.Find("Background").GetComponent<Image>().color = Ink;
        volumeSlider.fillRect.GetComponent<Image>().color = Gold;
        volumeSlider.handleRect.GetComponent<Image>().color = Cream;
        StyleButton(closeSettingsButton.transform, "Kembali", -164, Gold);
    }

    private void ShowVolume(float value)
    {
        volumeLabel.text = "Volume   " + Mathf.RoundToInt(value * 100) + "%";
    }

    private void Awake()
    {
        StyleMenu();
        float volume = PlayerPrefs.GetFloat("Volume", 1f);
        ShowVolume(volume);
        volumeSlider.value = volume;
        AudioListener.volume = volume;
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
        settingsPanel.SetActive(false);
        menuPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(closeMenuButton);
    }

    public void SetVolume(float volume)
    {
        ShowVolume(volume);
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("Volume", volume);
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("Opening");
    }
}
