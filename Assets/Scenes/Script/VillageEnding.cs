using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class VillageEnding : MonoBehaviour
{
    public Canvas endingCanvas;
    public CanvasGroup card;
    public Image fade;
    public Text heading, message, replayLabel, menuLabel;
    public Button replay, menu;
    public Transform garden, plaza;
    public Camera villageCamera;
    public GameObject hud;
    bool playing, confirming, leaving;
    string originalTitle, originalMessage;

    void Awake()
    {
        endingCanvas.gameObject.SetActive(false);
        originalTitle = heading.text;
        originalMessage = message.text;
        replay.onClick.AddListener(Replay);
        menu.onClick.AddListener(Return);
    }

    public void Begin()
    {
        if (playing) return;
        playing = true;
        GetComponent<VillageSave>().Save();
        if (TryGetComponent<UnityEngine.InputSystem.PlayerInput>(out var input)) input.enabled = false;
        hud.SetActive(false);
        Time.timeScale = 0;
        endingCanvas.gameObject.SetActive(true);
        card.gameObject.SetActive(false);
        villageCamera.GetComponent<CameraFollow>().enabled = false;
        StartCoroutine(Show());
    }

    IEnumerator Show()
    {
        yield return Fade(0, 1, .7f);
        VillageAudio.Ending();
        Frame(garden, 6f);
        yield return Fade(1, 0, .65f);
        yield return new WaitForSecondsRealtime(1.6f);
        yield return Fade(0, 1, .45f);
        Frame(plaza, 10f);
        yield return Fade(1, 0, .7f);
        yield return new WaitForSecondsRealtime(.65f);
        card.alpha = 0;
        card.interactable = false;
        card.gameObject.SetActive(true);
        for (float t = 0; t < .45f; t += Time.unscaledDeltaTime)
        {
            card.alpha = Mathf.SmoothStep(0, 1, t / .45f);
            yield return null;
        }
        card.alpha = 1;
        VictoryLeaves.Celebrate(endingCanvas.gameObject);
        card.interactable = true;
        menu.Select();
    }

    void Frame(Transform point, float size)
    {
        float aspect = villageCamera.aspect;
        size = Mathf.Min(size, 44f / aspect);
        villageCamera.orthographicSize = size;
        villageCamera.transform.position = new Vector3(
            Mathf.Clamp(point.position.x, -46 + size * aspect, 48 - size * aspect),
            point.position.y, villageCamera.transform.position.z);
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            fade.color = new Color(0, 0, 0, Mathf.SmoothStep(from, to, t / duration));
            yield return null;
        }
        fade.color = new Color(0, 0, 0, to);
    }

    void Confirm(bool value)
    {
        confirming = value;
        heading.text = value ? "Mulai lagi?" : originalTitle;
        message.text = value ? "Progres desa saat ini akan diganti dengan permainan baru. Mulai dari awal?" : originalMessage;
        replayLabel.text = value ? "Ya, mulai lagi" : "Main Lagi";
        menuLabel.text = value ? "Batal" : "Menu Utama";
        menu.Select();
    }

    void Replay()
    {
        if (leaving || !card.interactable) return;
        if (!confirming) Confirm(true);
        else StartCoroutine(Leave(true));
    }

    void Return()
    {
        if (leaving || !card.interactable) return;
        if (confirming) Confirm(false);
        else StartCoroutine(Leave(false));
    }

    IEnumerator Leave(bool restart)
    {
        leaving = true;
        card.interactable = false;
        fade.transform.SetAsLastSibling();
        yield return Fade(0, 1, .45f);
        Time.timeScale = 1;
        if (restart) VillageSave.StartNewGame();
        else SceneManager.LoadScene("Opening");
    }

    void OnDisable()
    {
        if (playing) Time.timeScale = 1;
    }
}
