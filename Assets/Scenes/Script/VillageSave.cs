using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Keep the village snapshot frozen during additive scenes. Successful moves
// are reapplied once to that snapshot on resume, including inventory costs.
public sealed class VillageSave : MonoBehaviour
{
    [Serializable] public class Stack
    {
        public string id;
        public int count;
        public bool waste;
        public WasteCategory category;
    }
    [Serializable] public class Pickup
    {
        public string key;
        public Vector3 position;
        public bool visible;
    }
    [Serializable] public class Data
    {
        public int version;
        public Vector3 position;
        public string held;
        public List<Stack> items = new();
        public List<Pickup> pickups = new();
        public bool sorted, received, completed;
        public bool started, reported, briefed, thanked, finished;
        public int partner, line;
        public string round;
        public List<string> sortedIds = new();
        public List<int> holes = new();
        public bool watered;
        public int wateredMask;
    }

    public Data State { get; private set; }
    Inventory bag;
    TreeMission trees;
    VillageDialogue dialogue;
    ItemPickup[] pickups;
    float nextSave;
    string lastJson;
    bool ready;
    static bool newGame;
    static string FileName;
    public static bool HasFiles => File.Exists(FileName) || File.Exists(FileName + ".bak");
    public static bool CanContinue => LoadProgress() != null;
    static Data LoadProgress() => Read(FileName) ?? Read(FileName + ".bak");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRequest()
    {
        newGame = false;
        FileName = Path.Combine(Application.persistentDataPath,
            Application.isEditor ? "village-editor.json" : "village.json");
    }

    public static void StartNewGame()
    {
        newGame = true;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Scene1");
    }

    void Start()
    {
#if UNITY_EDITOR
        if (trees == null && GetComponent<TreeMission>().SortingCompleted) return; // standalone sorting test
#endif
        bag = GetComponent<Inventory>();
        trees = GetComponent<TreeMission>();
        dialogue = GetComponent<VillageDialogue>();
        pickups = FindObjectsOfType<ItemPickup>(true);
        bool restart = newGame;
        newGame = false;
        State = restart ? null : LoadProgress();
        if (State == null)
        {
            if (!restart && HasFiles)
            {
                Debug.LogError("Save desa tidak dapat dibaca. File lama dipertahankan.");
                return;
            }
            State = new Data { version = 1 };
            dialogue.BeginAdventure();
        }
        else Restore();
        ready = true;
        if (restart) Save();
        if (!string.IsNullOrEmpty(State.round)) SortingStation.Enter(gameObject.scene, State.round);
    }

    static Data Read(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var d = JsonUtility.FromJson<Data>(File.ReadAllText(path));
            if (d != null && d.version == 1 && d.items != null && d.pickups != null &&
                d.holes != null && d.sortedIds != null &&
                (string.IsNullOrEmpty(d.round) || d.round == "PilahSampah" || d.round == "TanamPohon"))
                return d;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); }
        return null;
    }

    void Restore()
    {
        transform.position = State.position;
        GetComponent<Rigidbody2D>().position = State.position;
        foreach (var item in State.items)
        {
            var source = Array.Find(pickups, p => p.ItemId == item.id);
            var icon = item.id == TreeMission.Seed ? trees.seedIcon :
                source ? source.GetComponentInChildren<SpriteRenderer>(true).sprite : null;
            if (item.waste) bag.AddWaste(item.id, item.count, icon, item.category);
            else bag.AddItem(item.id, item.count, icon);
        }
        if (!string.IsNullOrEmpty(State.held)) bag.ToggleHeldItem(State.held);
        foreach (var p in pickups)
        {
            var record = State.pickups.Find(r => r.key == p.name);
            if (record == null) continue;
            p.transform.position = record.position;
            if (!record.visible) bag.HideCollectedWaste(p);
            else p.gameObject.SetActive(true);
        }
        // Apply the final cleanup after restoring individual pickup visibility, including older saves.
        trees.RestoreProgress(State.sorted, State.received, State.completed);
        dialogue.Resume(State);
    }

    void Capture()
    {
        State.position = transform.position;
        State.held = bag.HeldItem;
        State.sorted = trees.SortingCompleted;
        State.received = trees.Received;
        State.completed = trees.Completed;
        dialogue.Capture(State);
        State.items.Clear();
        foreach (var pair in bag.GetItems())
        {
            bool waste = bag.Waste.TryGetValue(pair.Key, out var category);
            State.items.Add(new Stack { id = pair.Key, count = pair.Value, waste = waste, category = category });
        }
        State.pickups.Clear();
        foreach (var p in pickups)
            if (p) State.pickups.Add(new Pickup { key = p.name, position = p.transform.position, visible = p.gameObject.activeSelf });
    }

    public void BeginRound(string scene)
    {
        if (!ready || !string.IsNullOrEmpty(State.round)) return;
        Capture();
        State.round = scene;
        Save();
    }

    public void EndRound()
    {
        if (!ready) return;
        State.round = "";
        State.sortedIds.Clear();
        State.holes.Clear();
        State.watered = false;
        State.wateredMask = 0;
        Save();
    }

    void Update()
    {
        if (Time.unscaledTime < nextSave) return;
        nextSave = Time.unscaledTime + 3;
        Save();
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationFocus(bool focused) { if (!focused) Save(); }
    void OnApplicationQuit() => Save();
    void OnDisable() => Save();

    public void Save()
    {
        if (!ready) return;
        if (string.IsNullOrEmpty(State.round)) Capture();
        string json = JsonUtility.ToJson(State);
        if (json == lastJson) return;
        string path = FileName;
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(path + ".tmp", json);
            if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
            else File.Move(path + ".tmp", path);
            lastJson = json;
        }
        catch (Exception e) { Debug.LogError("Gagal menyimpan desa: " + e.Message); }
    }
}
