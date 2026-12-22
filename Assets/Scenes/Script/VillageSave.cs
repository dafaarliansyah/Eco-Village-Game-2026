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
    const string WebKey = "EcoVillage.Web.Save.v1";
    public static bool HasFiles => GameSettings.IsBrowser
        ? PlayerPrefs.HasKey(WebKey) || PlayerPrefs.HasKey(WebKey + ".bak")
        : File.Exists(FileName) || File.Exists(FileName + ".bak");
    public static bool CanContinue => LoadProgress() != null;
    static Data LoadProgress()
    {
        var key = GameSettings.IsBrowser ? WebKey : FileName;
        return Read(key) ?? Read(key + ".bak");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRequest()
    {
        newGame = false;
        FileName = GameSettings.IsBrowser ? null : Path.Combine(Application.persistentDataPath,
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
        if (!string.IsNullOrEmpty(State.round)) SortingStation.Enter(gameObject.scene, State.round, true);
    }

    static Data Read(string path)
    {

        try
        {
            string json = GameSettings.IsBrowser ? PlayerPrefs.GetString(path, "") :
                File.Exists(path) ? File.ReadAllText(path) : null;
            if (string.IsNullOrEmpty(json)) return null;
            var d = JsonUtility.FromJson<Data>(json);
            if (d != null && d.version == 1 && d.items != null && d.pickups != null &&
                d.holes != null && d.sortedIds != null &&
                (string.IsNullOrEmpty(d.round) || d.round == "PilahSampah" || d.round == "TanamPohon"))
                return d;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); }
        return null;
    }

    void MigrateWaste(string oldId, string newId, WasteCategory category)
    {
        foreach (var item in State.items)
        {
            if (!item.waste || item.id != oldId) continue;
            item.id = newId;
            item.category = category;
        }
        if (State.held == oldId) State.held = newId;
        for (int i = 0; i < State.sortedIds.Count; i++)
            if (State.sortedIds[i] == oldId) State.sortedIds[i] = newId;
    }

    void Restore()
    {
        // Earlier versions respawned rubbish after sorting. Preserve seeds and story progress.
        if (State.sorted || State.completed)
        {
            State.items.RemoveAll(item => item.waste);
            if (!State.items.Exists(item => item.id == State.held)) State.held = null;
        }
        MigrateWaste("Sisa makanan", "Tisu bekas", WasteCategory.Residu);
        foreach (var pickup in State.pickups)
            if (pickup.key == "Sampah - Sisa makanan") pickup.key = "Sampah - Tisu bekas";
        // Replace retired types with missing active items in older inventories.
        foreach (string oldId in new[] { "Botol kaca", "Kantong plastik" })
        {
            if (!State.items.Exists(i => i.waste && i.id == oldId)) continue;
            foreach (var source in pickups)
            {
                if (!source.IsWaste || !source.gameObject.activeSelf ||
                    State.items.Exists(i => i.id == source.ItemId)) continue;
                MigrateWaste(oldId, source.ItemId, source.Category);
                break;
            }
        }
        // Older saves may place the player outside the new perimeter.
        var position = State.position;
        if (trees.ground)
        {
            var bounds = trees.ground.localBounds;
            var center = trees.ground.transform.TransformPoint(bounds.center);
            position.x = Mathf.Clamp(position.x, center.x - bounds.extents.x + 1, center.x + bounds.extents.x - 1);
            position.y = Mathf.Clamp(position.y, center.y - bounds.extents.y + 1.5f, center.y + bounds.extents.y - 1);
        }
        State.position = position;
        transform.position = position;
        GetComponent<Rigidbody2D>().position = State.position;
        foreach (var item in State.items)
        {
            var source = Array.Find(pickups, p => p.ItemId == item.id);
            var icon = item.id == TreeMission.Seed ? trees.seedIcon :
                source ? source.GetComponentInChildren<SpriteRenderer>(true).sprite : null;
            if (item.waste)
            {
                if (item.count > 0) bag.AddWaste(item.id, 1, icon, item.category);
            }
            else bag.AddItem(item.id, item.count, icon);
        }
        if (!string.IsNullOrEmpty(State.held)) bag.ToggleHeldItem(State.held);
        // Legacy saves can contain twelve pickups. Keep owned types, then fill
        // remaining slots with visible village items before using reserves.
        var available = new List<ItemPickup>();
        var fallback = new List<ItemPickup>();
        foreach (var p in pickups)
        {
            var record = State.pickups.Find(r => r.key == p.name);
            if (record != null) p.transform.position = record.position;
            if (!p.IsWaste)
            {
                if (record != null) p.gameObject.SetActive(record.visible);
                continue;
            }
            if (State.sorted || State.completed || bag.Waste.ContainsKey(p.ItemId))
            {
                p.gameObject.SetActive(false);
                continue;
            }
            if (!p.gameObject.activeSelf) continue;
            bool visible = record == null || record.visible;
            if (visible) available.Add(p);
            else fallback.Add(p);
        }
        available.AddRange(fallback);
        var ids = new HashSet<string>(bag.Waste.Keys);
        foreach (var p in available)
            p.gameObject.SetActive(ids.Count < Inventory.RequiredWaste && ids.Add(p.ItemId));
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
        try
        {
            if (GameSettings.IsBrowser)
            {
                // Keep the last readable snapshot when recovering from a bad primary.
                if (Read(WebKey) != null)
                    PlayerPrefs.SetString(WebKey + ".bak", PlayerPrefs.GetString(WebKey));
                PlayerPrefs.SetString(WebKey, json);
                PlayerPrefs.Save();
            }
            else
            {
                string path = FileName;
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(path + ".tmp", json);
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
            }
            lastJson = json;
            SaveIndicator.Show();
        }
        catch (Exception e)
        {
            SaveIndicator.Show(false);
            Debug.LogError("Gagal menyimpan desa: " + e.Message);
        }
    }
}
