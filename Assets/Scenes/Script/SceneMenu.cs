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

    private void Awake()
    {
        float volume = PlayerPrefs.GetFloat("Volume", 1f);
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
        menuPanel.SetActive(shouldOpen);
        settingsPanel.SetActive(false);
        Time.timeScale = shouldOpen ? 0f : 1f;
        AudioListener.pause = shouldOpen;
        EventSystem.current.SetSelectedGameObject(shouldOpen ? closeMenuButton : menuButton);
    }

    public void OpenSettings()
    {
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
