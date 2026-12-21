using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class VillageFade : MonoBehaviour
{
    static VillageFade instance;
    Image veil;
    AsyncOperation followUp;

    public static void WaitForRestore(AsyncOperation operation)
    {
        if (Busy) instance.followUp = operation;
    }
    public static bool Busy => instance && instance.veil.enabled;

    public static void Travel(Func<AsyncOperation> change)
    {
        if (Busy) return;
        if (!instance)
        {
            var obj = new GameObject("Transisi Desa", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            DontDestroyOnLoad(obj);
            var canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            instance = obj.AddComponent<VillageFade>();
            var image = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(obj.transform, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            instance.veil = image;
        }
        instance.StartCoroutine(instance.Cross(change));
    }

    public static void Load(string scene) => Travel(() => SceneManager.LoadSceneAsync(scene));
    public static void Leave(Scene scene) => Travel(() => SceneManager.UnloadSceneAsync(scene));

    IEnumerator Cross(Func<AsyncOperation> change)
    {
        veil.enabled = true;
        veil.color = Color.clear;
        try
        {
            yield return Fade(0, 1);
            var operation = change();
            if (operation != null) yield return operation;
            yield return null;
            // Scene1.Start may resume an additive mission from a saved round.
            if (followUp != null)
            {
                yield return followUp;
                yield return null;
            }
            yield return Fade(1, 0);
        }
        finally
        {
            followUp = null;
            if (veil) veil.enabled = false;
        }
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .28f)
        {
            veil.color = new Color(.045f, .075f, .065f, Mathf.SmoothStep(from, to, t));
            yield return null;
        }
        veil.color = new Color(.045f, .075f, .065f, to);
    }
}
