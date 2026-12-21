using UnityEngine;

public sealed class TypingPreview : MonoBehaviour
{
    AudioSource source;
    AudioClip sample;
    float nextTap, until;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        sample = VillageDialogue.MakeClick("Preview", 780, 1.65f, 305, .13f);
        source.clip = sample;
    }

    public void Preview(float level)
    {
        if (!isActiveAndEnabled) return;
        if (level <= 0f)
        {
            StopPreview();
            return;
        }
        source.ignoreListenerPause = true;
        source.volume = .24f * level;
        until = Time.unscaledTime + .29f;
        Tick();
    }

    void Update()
    {
        if (Time.unscaledTime < until) Tick();
    }

    void Tick()
    {
        if (Time.unscaledTime < nextTap) return;
        source.Play();
        nextTap = Time.unscaledTime + .07f;
    }

    void StopPreview()
    {
        until = nextTap = 0;
        if (source) source.Stop();
    }

    void OnDisable() => StopPreview();
    void OnDestroy() { if (sample) Destroy(sample); }
}
