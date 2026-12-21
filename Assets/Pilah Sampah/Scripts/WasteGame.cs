using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// =====================================================
// SCRIPT : WasteGame
// FUNGSI : Mengatur seluruh proses utama permainan Pilah Sampah
// =====================================================

public class WasteGame : MonoBehaviour
{
#if UNITY_EDITOR
    [Tooltip("Gunakan sampah bawaan saat PilahSampah dijalankan sendiri di Editor.")]
    public bool testInEditor = true;
    bool testing;
#endif
    // Menyimpan komponen teks untuk progres dan pesan permainan.
    public Text progress, feedback;

    // Menyimpan panel informasi dan panel penyelesaian.
    public GameObject infoPanel, finishPanel;

    // Menentukan nama scene tujuan ketika tombol lanjut ditekan.
    public string nextScene = "Scene1";

    // Menyimpan jumlah seluruh sampah dan sampah yang sudah dipilah.
    int total, done;
    Inventory inventory;
    VillageSave save;
    WasteDrag[] slots;
    readonly System.Collections.Generic.List<(string id, WasteCategory category, Sprite sprite)> round = new();
    int cursor;
    bool replay;
    string instruction;


    // =====================================================
    // INISIALISASI PERMAINAN
    // =====================================================

    // Dijalankan ketika permainan dimulai.
    void Start()
    {
        inventory = FindObjectOfType<Inventory>(true);
        slots = GetComponentsInChildren<WasteDrag>(true);
#if UNITY_EDITOR
        testing = testInEditor && !inventory && SceneManager.sceneCount == 1;
        if (testing)
        {
            inventory = gameObject.AddComponent<Inventory>();
            foreach (var slot in slots)
                inventory.AddWaste(slot.itemName, 1, slot.GetComponent<Image>().sprite, slot.category);

        }
#endif
        if (!inventory || inventory.WasteCount < inventory.SortingMinimum)
        {
            ReturnToVillage();
            return;
        }
        foreach (var entry in inventory.Waste)
            for (int i = 0; i < inventory.GetItemCount(entry.Key); i++)
                round.Add((entry.Key, entry.Value, inventory.GetItemSprite(entry.Key)));
        total = round.Count;
        save = inventory.GetComponent<VillageSave>();
        if (save && save.State != null)
        {
            foreach (var id in save.State.sortedIds)
            {
                int i = round.FindIndex(done, entry => entry.id == id);
                if (i < 0 || !inventory.SortOne(id, round[i].category)) continue;
                var item = round[i];
                round.RemoveAt(i);
                round.Insert(done++, item);
            }
            cursor = done;
        }
        instruction = feedback.text;
        progress.color = Color.white;
        var outline = progress.GetComponent<Outline>() ?? progress.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.15f, 0.1f, 1f);
        outline.effectDistance = new Vector2(2, -2);
        FillTable();

        UpdateProgress(); // Memperbarui tampilan progres awal.

        infoPanel.SetActive(false); // Menyembunyikan panel informasi.
        finishPanel.SetActive(done == total);
    }


    // =====================================================
    // MEMPERBARUI PROGRES PERMAINAN
    // =====================================================

    // Mengatur tampilan jumlah sampah yang berhasil dipilah.
    void FillTable()
    {
        foreach (var slot in slots)
        {
            slot.gameObject.SetActive(cursor < total);
            if (!slot.gameObject.activeSelf) continue;
            slot.sorted = false;
            var data = round[cursor++];
            slot.itemName = data.id;
            slot.category = data.category;
            var icon = slot.GetComponent<Image>();
            icon.sprite = data.sprite;
            icon.preserveAspect = true;
        }
    }

    void UpdateProgress()
    {
        progress.text = $"Sampah terpilah: {done}/{total}"; // Menampilkan progres pemilahan.
    }


    // =====================================================
    // MEMERIKSA KATEGORI SAMPAH
    // =====================================================

    // Memeriksa apakah sampah sudah masuk ke tempat yang sesuai.
    public void Check(WasteDrag item, WasteBin bin)
    {
        if (!inventory || !item || !bin || VillageFade.Busy) return;
        // Memeriksa apakah kategori sampah sesuai dengan tempat sampah.
        if (item.category != bin.category)
        {
            VillageAudio.Play(VillageAudio.Cue.Wrong);
            feedback.text = $"Belum tepat! {item.itemName} bukan sampah {bin.category}. Coba lagi!"; // Menampilkan pesan kesalahan.

            return; // Menghentikan proses jika kategori tidak sesuai.
        }

        // Memastikan sampah belum pernah berhasil dipilah.
        if (item.sorted || !item.gameObject.activeInHierarchy || (!replay && !inventory.SortOne(item.itemName, bin.category))) return;
        item.RestorePosition();

        item.sorted = true; // Menandai sampah sudah berhasil dipilah.
        if (!replay && save && save.State != null)
        {
            save.State.sortedIds.Add(item.itemName);
            save.Save();
        }

        item.gameObject.SetActive(false); // Menyembunyikan objek sampah yang sudah dipilah.

        done++; // Menambah jumlah sampah yang berhasil dipilah.

        UpdateProgress(); // Memperbarui progres permainan.

        feedback.text = $"Benar! {item.itemName} termasuk sampah {item.category}."; // Menampilkan pesan keberhasilan.

        // Memeriksa apakah seluruh sampah sudah berhasil dipilah.
        if (cursor < total && done == cursor)
            Invoke(nameof(FillTable), 0.1f);
        if (done == total)
        {
            finishPanel.SetActive(true);
            VictoryLeaves.Celebrate(finishPanel);
        }
        else VillageAudio.Play(VillageAudio.Cue.Right);
    }


    // =====================================================
    // MENGATUR PANEL INFORMASI
    // =====================================================

    // Menampilkan panel informasi.
    public void OpenInfo()
    {
        infoPanel.SetActive(true);
    }


    // Menyembunyikan panel informasi.
    public void CloseInfo()
    {
        infoPanel.SetActive(false);
    }


    // =====================================================
    // PINDAH KE SCENE BERIKUTNYA
    // =====================================================

    // Mengatur perpindahan ke scene berikutnya.
    public void Replay()
    {
        if (total == 0 || done != total) return;
        replay = true;
        cursor = done = 0;
        finishPanel.SetActive(false);
        feedback.text = instruction;
        FillTable();
        UpdateProgress();
    }

    public void Next()
    {
        if (VillageFade.Busy) return;
        if (total == 0 || done != total) return;
#if UNITY_EDITOR
        if (testing)
        {
            SceneManager.sceneLoaded += ContinueTest;
            VillageFade.Load(nextScene);
            return;
        }
#endif
        if (inventory.TryGetComponent<TreeMission>(out var trees))
            trees.UnlockAfterSorting();
        VillageFade.Leave(gameObject.scene);
    }

#if UNITY_EDITOR
    static void ContinueTest(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= ContinueTest;
        var mission = FindObjectOfType<TreeMission>();
        if (mission) mission.UnlockAfterSorting();
    }
#endif
    void ReturnToVillage()
    {
        if (SceneManager.GetSceneByName(nextScene).isLoaded)
        {
            finishPanel.SetActive(false);
            SceneManager.UnloadSceneAsync(gameObject.scene);
            return;
        }
        // Memeriksa apakah scene tujuan tersedia.
        if (Application.CanStreamedLevelBeLoaded(nextScene))
        {
            SceneManager.LoadScene(nextScene); // Membuka scene berikutnya.
        }
        else
        {
            // Menampilkan pesan error jika scene belum terdaftar.
            Debug.LogError("Tambahkan scene tujuan ke Build Settings / Build Profiles: " + nextScene);
        }
    }
}
