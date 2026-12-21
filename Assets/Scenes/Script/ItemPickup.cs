using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [SerializeField] private string itemId = "Item";
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField] private bool destroyOnPickup = true;

    private void Awake()
    {
        // Use the visible item as the shared target for the prompt and pickup direction.
        if (!TryGetComponent<CircleCollider2D>(out var pickup)) return;
        var visual = GetComponentInChildren<SpriteRenderer>();
        if (!visual || !visual.sprite) return;
        pickup.offset = transform.InverseTransformPoint(visual.bounds.center);
        pickup.isTrigger = true;
    }

    public bool TryPickup(Inventory inventory)
    {
        Sprite sprite = GetComponentInChildren<SpriteRenderer>()?.sprite;
        if (inventory == null || !inventory.AddItem(itemId, amount, sprite))
        {
            return false;
        }

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }

        return true;
    }
}
