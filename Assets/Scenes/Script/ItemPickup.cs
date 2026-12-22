using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public bool IsWaste => isWaste;
    public WasteCategory Category => category;
    public string ItemId => itemId;
    [SerializeField] private string itemId = "Item";
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField] private bool destroyOnPickup = true;
    [SerializeField] private bool isWaste;
    [SerializeField] private WasteCategory category;

    private void Awake()
    {
        // Use the visible item as the shared target for the prompt and pickup direction.
        if (!TryGetComponent<CircleCollider2D>(out var pickup)) return;
        var visual = GetComponentInChildren<SpriteRenderer>();
        if (!visual || !visual.sprite) return;
        pickup.offset = transform.InverseTransformPoint(visual.bounds.center);
        pickup.isTrigger = true;
    }

    public bool CanPickUp(Inventory inventory)
    {
        if (!isActiveAndEnabled || !inventory) return false;
        if (!isWaste) return true;
        return inventory.TryGetComponent<VillageDialogue>(out var story) && story.CanCollectWaste;
    }

    public bool TryPickup(Inventory inventory)
    {
        if (!CanPickUp(inventory)) return false;
        Sprite sprite = GetComponentInChildren<SpriteRenderer>()?.sprite;
        bool added = isWaste ? inventory.AddWaste(itemId, amount, sprite, category)
                             : inventory.AddItem(itemId, amount, sprite);
        if (!added)
        {
            return false;
        }

        VillageAudio.Play(VillageAudio.Cue.Pick);
        if (isWaste)
        {
            if (VillageAmbience.Current)
                VillageAmbience.Current.Collect(GetComponentInChildren<SpriteRenderer>().bounds.center);
            gameObject.SetActive(false);
        }
        else if (destroyOnPickup)
        {
            Destroy(gameObject);
        }

        return true;
    }
}
