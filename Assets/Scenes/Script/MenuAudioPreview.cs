using UnityEngine;

public sealed class MenuAudioPreview : MonoBehaviour
{
    public bool music;
    AudioSource source;

    public void Play(float level)
    {
        if (!isActiveAndEnabled) return;
        if (!source)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = MakeSample();
        }
        source.ignoreListenerPause = true;
        source.volume = level;
        if (level <= 0) source.Stop();
        else if (!source.isPlaying) source.Play();
    }

    AudioClip MakeSample()
    {
        const int rate = 24000;
        var notes = music ? new[] { 392f, 494f, 587f, 784f } : new[] { 880f, 1175f };
        int step = music ? 3300 : 1250;
        var samples = new float[step * notes.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (i % step) / (float)step;
            float envelope = Mathf.Min(1, t * 24) * Mathf.Exp(-4 * t) * (1 - t);
            samples[i] = .15f * envelope * Mathf.Sin(2 * Mathf.PI * notes[i / step] * (i % step) / rate);
        }
        var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void OnDisable() { if (source) source.Stop(); }
    void OnDestroy() { if (source && source.clip) Destroy(source.clip); }
}
