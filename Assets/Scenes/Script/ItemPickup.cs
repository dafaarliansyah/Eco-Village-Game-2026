using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [SerializeField] private string itemId = "Item";
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField] private bool destroyOnPickup = true;

    public bool TryPickup(Inventory inventory)
    {
        if (inventory == null || !inventory.AddItem(itemId, amount))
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
