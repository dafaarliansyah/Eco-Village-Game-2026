using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    private readonly Dictionary<string, int> items = new();
    private readonly Dictionary<string, Sprite> itemSprites = new();
    public int Version { get; private set; }
    public string HeldItem { get; private set; }

    public void ToggleHeldItem(string id)
    {
        if (GetItemCount(id) <= 0 || !GetItemSprite(id)) return;
        HeldItem = HeldItem == id ? null : id;
    }

    public bool AddItem(string itemId, int amount = 1)
    {
        return AddItem(itemId, amount, null);
    }

    public bool AddItem(string itemId, int amount, Sprite sprite)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
        {
            return false;
        }

        items[itemId] = GetItemCount(itemId) + amount;
        if (sprite != null)
        {
            itemSprites[itemId] = sprite;
        }
        Version++;
        return true;
    }

    public int GetItemCount(string itemId)
    {
        return items.TryGetValue(itemId, out int amount) ? amount : 0;
    }

    public IReadOnlyDictionary<string, int> GetItems()
    {
        return items;
    }

    public Sprite GetItemSprite(string itemId)
    {
        return itemSprites.TryGetValue(itemId, out Sprite sprite) ? sprite : null;
    }
}
