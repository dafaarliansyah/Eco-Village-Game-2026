using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Request on press, not on Button.onClick (release), for WebGL user activation.
public sealed class BrowserFullscreen : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    Text label;
    bool? shown;
    float deadline;

    public void Bind(Text caption)
    {
        label = caption;
        Refresh();
    }

    void OnEnable() => Refresh();

    void Refresh()
    {
        if (!label) return;
        shown = Screen.fullScreen;
        label.text = Screen.fullScreen ? "Keluar layar penuh" : "Masuk layar penuh";
        deadline = 0;
    }

    void Update()
    {
        if (shown != Screen.fullScreen) Refresh();
        if (deadline <= 0 || Time.unscaledTime < deadline) return;
        deadline = 0;
        label.text = "Coba tombol layar penuh itch.io";
    }

    void Request()
    {
        if (!label || !GetComponent<Button>().IsInteractable()) return;
        GameSettings.SetFullscreen(!Screen.fullScreen);
        deadline = Time.unscaledTime + 1.5f;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Request();
    }

    public void OnSubmit(BaseEventData e) => Request();
}
