using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class VictoryLeaves : MonoBehaviour
{
    static readonly Color32[] Colors = {
        new Color32(255,204,62,255), new Color32(159,217,61,255),
        new Color32(255,240,159,255), new Color32(64,172,113,255)
    };

    public static void Celebrate(GameObject panel)
    {
        VillageAudio.Play(VillageAudio.Cue.Win);
        var host = new GameObject("Daun Kemenangan", typeof(RectTransform));
        var area = host.GetComponent<RectTransform>();
        area.SetParent(panel.transform, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.sizeDelta = Vector2.zero;
        var burst = host.AddComponent<VictoryLeaves>();
        burst.StartCoroutine(burst.Burst());
    }


    IEnumerator Burst()
    {
        var rng = new System.Random(48);
        var size = ((RectTransform)transform).rect.size;
        for (int i = 0; i < 42; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            var image = new GameObject("Daun", typeof(Image)).GetComponent<Image>();
            image.raycastTarget = false;
            image.color = Colors[rng.Next(Colors.Length)];
            var r = image.rectTransform;
            r.SetParent(transform, false);
            r.sizeDelta = new Vector2(9, 18) * rng.Next(8, 15) / 10f;
            StartCoroutine(Fall(image, size, side, rng));
            if (i % 4 == 3) yield return new WaitForSecondsRealtime(.04f);
        }
        yield return new WaitForSecondsRealtime(2);
        Destroy(gameObject);
    }

    IEnumerator Fall(Image image, Vector2 size, int side, System.Random rng)
    {
        float speed = rng.Next(75, 115) / 100f;
        float offset = rng.Next(24, 48) / 100f;
        float rotation = rng.Next(360);
        Color color = image.color;
        var r = image.rectTransform;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime * speed)
        {
            float x = side * (offset + .043f * Mathf.Sin(8*t + rotation));
            float y = .54f - 1.1f * t * t;
            r.anchoredPosition = new Vector2(x * size.x, y * size.y);
            r.localRotation = Quaternion.Euler(0, 0, rotation + side * 300 * t);
            r.localScale = new Vector3(Mathf.Cos(13*t + rotation), 1, 1);
            color.a = Mathf.Clamp01((1-t)*4);
            image.color = color;
            yield return null;
        }
        image.enabled = false;
    }

    void OnDisable() => Destroy(gameObject);
}
