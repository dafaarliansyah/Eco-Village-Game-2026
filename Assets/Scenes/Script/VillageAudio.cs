using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class VillageAudio : MonoBehaviour
{
    static VillageAudio instance;
    AudioSource music, effects;
    VillageDialogue dialogue;
    string track;
    float quietUntil;
    public enum Cue { Step, Pick, Right, Wrong, Plant, Water, Grow, Win }
    readonly AudioClip[] clips = new AudioClip[8];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        instance = new GameObject("Eco Village Audio").AddComponent<VillageAudio>();
        DontDestroyOnLoad(instance.gameObject);
        instance.music = instance.AddSource();
        instance.music.loop = true;
        instance.music.ignoreListenerPause = true;
        instance.effects = instance.AddSource();
        foreach (Cue cue in System.Enum.GetValues(typeof(Cue)))
            instance.clips[(int)cue] = Resources.Load<AudioClip>("EcoAudio/" + cue);
        SceneManager.activeSceneChanged += instance.OnScene;
    }

    AudioSource AddSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        return source;
    }

    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnScene;
        if (instance == this) instance = null;
    }

    void Start() => OnScene(default, SceneManager.GetActiveScene());

    void OnScene(Scene oldScene, Scene scene)
    {
        effects.Stop();
        quietUntil = 0;
        dialogue = scene.name == "Scene1" ? FindObjectOfType<VillageDialogue>(true) : null;
        SetTrack(scene.name);
    }

    public static void Ending()
    {
        if (instance) instance.SetTrack("Ending");
    }

    void SetTrack(string name)
    {
        track = name;
        if (!music.clip) Switch();
    }

    void Switch()
    {
        music.Stop();
        music.volume = 0;
        music.clip = Resources.Load<AudioClip>("EcoAudio/" + track);
        if (music.clip) music.Play();
    }

    void Update()
    {
        effects.volume = GameSettings.EffectsLevel;
        if (!music.clip) return;
        float dt = Time.unscaledDeltaTime;
        if (music.clip.name != track)
        {
            music.volume = Mathf.MoveTowards(music.volume, 0, dt * 1.4f);
            if (music.volume == 0) Switch();
            return;
        }
        bool quiet = (dialogue && dialogue.Talking) || Time.unscaledTime < quietUntil;
        float target = GameSettings.MusicLevel * (quiet ? .09f : AudioListener.pause ? .18f : .32f);
        music.volume = target == 0 ? 0 : Mathf.MoveTowards(music.volume, target, dt * .65f);
    }

    public static void Play(Cue cue)
    {
        if (!instance) return;
        var clip = instance.clips[(int)cue];
        if (cue == Cue.Win) instance.quietUntil = Time.unscaledTime + 2;
        if (!clip || GameSettings.EffectsLevel <= 0) return;
        instance.effects.volume = GameSettings.EffectsLevel;
        float gain = cue == Cue.Step ? .17f : cue == Cue.Water || cue == Cue.Grow ? .29f : .48f;
        instance.effects.PlayOneShot(clip, gain);
    }
}
