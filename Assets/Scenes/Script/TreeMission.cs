using UnityEngine;
using UnityEngine.Tilemaps;

public class TreeMission : MonoBehaviour
{
    public const string Seed = "Bibit Pohon";
    public Transform farmer, field;
    public Sprite seedIcon;
    public GameObject grownTrees;
    public bool SortingCompleted { get; private set; }
    [Header("Pemulihan Desa Rimbun")]
    public Tilemap ground, trees, shrubs, meadow;
    public GameObject riverWaste, bloom;
    public ItemPickup[] villageWaste;

    bool visualsPending = true;

    public void UnlockAfterSorting()
    {
        SortingCompleted = true;
        ApplyEnvironment();
    }

    void ApplyEnvironment()
    {
        visualsPending = true;
        if ((SortingCompleted || Completed) && villageWaste != null)
            foreach (var pickup in villageWaste)
                if (pickup) pickup.gameObject.SetActive(false);
    }

    // Apply the restored state once before rendering, after all Start callbacks.
    void LateUpdate()
    {
        if (!visualsPending) return;
        visualsPending = false;
        if (grownTrees) grownTrees.SetActive(Completed);
        if (riverWaste) riverWaste.SetActive(!SortingCompleted);
        if (bloom) bloom.SetActive(Completed);
        if (meadow) meadow.gameObject.SetActive(SortingCompleted);
        var tint = Completed ? new Color32(255, 255, 255, 255) : SortingCompleted
            ? new Color32(255, 232, 193, 255) : new Color32(234, 189, 155, 255);
        if (ground) ground.color = tint;
        if (trees) trees.color = tint;
        if (shrubs) shrubs.color = tint;
    }

    public bool Received { get; private set; }
    public bool Completed { get; private set; }
    public bool NearFarmer => Vector2.Distance(transform.position, farmer.position) < 2.8f;
    public bool NearField => Vector2.Distance(transform.position, field.position) < 3.5f;
    public bool CanPlant => SortingCompleted && Received && !Completed && GetComponent<Inventory>().GetItemCount(Seed) >= 3;

    public string Prompt()
    {
        if (!SortingCompleted && NearField)
            return "Selesaikan misi Pilah Sampah terlebih dahulu.";
        if (!NearField || Completed) return null;
        return CanPlant ? "[E]  Tanam pohon" : "Ambil 3 bibit dari Pak Petani di sebelah kanan.";
    }

    public void RestoreProgress(bool sorted, bool received, bool completed)
    {
        SortingCompleted = sorted;
        Received = received;
        Completed = completed;
        ApplyEnvironment();
    }

    public void GiveSeeds()
    {
        if (SortingCompleted && !Received)
            Received = GetComponent<Inventory>().AddItem(Seed, 3, seedIcon);
    }

    public void Interact()
    {
        if (NearField && CanPlant)
            SortingStation.Enter(gameObject.scene, "TanamPohon");
    }

    public void Finish()
    {
        Completed = true;
        ApplyEnvironment();
    }
}
