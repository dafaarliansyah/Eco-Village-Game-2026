using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed class SaveIndicator : MonoBehaviour
{
    static SaveIndicator instance;
    CanvasGroup group;
    RectTransform badge;
    float elapsed;
    Text label;
    bool failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var root = new GameObject("Status Simpan", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        instance = root.AddComponent<SaveIndicator>();
        instance.Build();
    }

    void Build()
    {
        var bg = new GameObject("Tersimpan", typeof(Image)).GetComponent<Image>();
        bg.transform.SetParent(transform, false);
        bg.raycastTarget = false;
        bg.color = new Color32(21, 53, 40, 224);
        badge = bg.rectTransform;
        badge.anchorMin = badge.anchorMax = badge.pivot = Vector2.zero;
        badge.sizeDelta = new Vector2(226, 58);
        label = new GameObject("Label", typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(badge, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(34, 0);
        label.rectTransform.offsetMax = Vector2.zero;
        label.font = Resources.Load<Font>("Fonts/VT323/VT323");
        label.text = "Tersimpan";
        label.fontSize = 36;
        label.color = new Color32(255, 242, 198, 255);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        for (int i = 0; i < 2; i++)
        {
            var tick = new GameObject("Centang", typeof(Image)).GetComponent<Image>();
            tick.transform.SetParent(badge, false);
            tick.raycastTarget = false;
            tick.color = new Color32(153, 234, 119, 255);
            tick.rectTransform.sizeDelta = new Vector2(i==0 ? 13 : 23, 5);
            tick.rectTransform.anchoredPosition = new Vector2(i==0 ? -90 : -79, i==0 ? -2 : 1);
            tick.rectTransform.localRotation = Quaternion.Euler(0, 0, i==0 ? -45 : 45);
        }
        group = bg.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0;
        enabled = false;
    }

    public static void Show(bool success = true)
    {
        if (!instance || !Application.isPlaying) return;
        instance.failed = !success;
        instance.label.text = success ? "Tersimpan" : "Gagal menyimpan";
        instance.badge.sizeDelta = new Vector2(success ? 226 : 312, 58);
        instance.badge.GetComponent<Image>().color = success
            ? new Color32(21, 53, 40, 224) : new Color32(112, 32, 16, 242);
        instance.label.rectTransform.offsetMin = new Vector2(success ? 34 : 0, 0);
        for (int i = 1; i < instance.badge.childCount; i++)
            instance.badge.GetChild(i).gameObject.SetActive(success);
        instance.elapsed = 0;
        instance.enabled = true;
    }

    void Update()
    {
        if (!failed && SceneManager.GetActiveScene().name == "Opening") elapsed = 2;
        elapsed += Time.unscaledDeltaTime;
        float a = Mathf.SmoothStep(0, 1, Mathf.Min(elapsed / .12f, ((failed ? 3f : 1.55f) - elapsed) / .3f));
        group.alpha = a;
        badge.anchoredPosition = new Vector2(28, 14 + a * 14);
        if (elapsed >= (failed ? 3f : 1.55f)) enabled = false;
    }
}
