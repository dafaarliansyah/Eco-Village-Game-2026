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

    private void Awake()
    {
        float volume = PlayerPrefs.GetFloat("Volume", 1f);
        volumeSlider.value = volume;
        AudioListener.volume = volume;
        settingsPanel.SetActive(false);
    }

    private void Update()
    {
        if (settingsPanel.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseSettings();
        }
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Scene1");
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(closeSettingsButton);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        EventSystem.current.SetSelectedGameObject(settingsButton);
    }

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("Volume", volume);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
