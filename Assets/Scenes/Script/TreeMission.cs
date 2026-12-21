using UnityEngine;

public class TreeMission : MonoBehaviour
{
    public const string Seed = "Bibit Pohon";
    public Transform farmer, field;
    public Sprite seedIcon;
    public GameObject grownTrees;
    public bool SortingCompleted { get; private set; }
    public void UnlockAfterSorting() => SortingCompleted = true;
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
        grownTrees.SetActive(completed);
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
        grownTrees.SetActive(true);
    }
}
