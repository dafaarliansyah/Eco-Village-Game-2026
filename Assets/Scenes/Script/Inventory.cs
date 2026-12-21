using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    private readonly Dictionary<string, int> items = new();
    private readonly Dictionary<string, Sprite> itemSprites = new();
    private readonly Dictionary<string, WasteCategory> waste = new();
    public const int RequiredWaste = 10;
    public int SortingMinimum => TryGetComponent<TreeMission>(out var mission) && mission.Completed ? 1 : RequiredWaste;
    private readonly List<ItemPickup> collectedWaste = new();

    public void HideCollectedWaste(ItemPickup pickup)
    {
        if (!collectedWaste.Contains(pickup)) collectedWaste.Add(pickup);
        pickup.gameObject.SetActive(false);
    }

    public void RespawnSortedWaste()
    {
        if (WasteCount != 0 || collectedWaste.Count == 0) return;
        var mission = GetComponent<TreeMission>();
        if (mission && mission.Completed) return;
        int remaining = 0;
        if (mission && mission.villageWaste != null)
            foreach (var pickup in mission.villageWaste)
                if (pickup && pickup.gameObject.activeSelf) remaining++;
        int count = Mathf.Clamp(RequiredWaste - remaining, 0, collectedWaste.Count);
        if (count > 0) WasteRespawn.Place(collectedWaste.GetRange(0, count), GetComponent<BoxCollider2D>());
        collectedWaste.RemoveAll(pickup => !pickup || pickup.gameObject.activeSelf);
    }
    public int WasteCount { get; private set; }
    public IReadOnlyDictionary<string, WasteCategory> Waste => waste;

    public bool AddWaste(string id, int amount, Sprite sprite, WasteCategory category)
    {
        if (!sprite || string.IsNullOrWhiteSpace(id)) return false;
        if (amount != 1 || WasteCount >= RequiredWaste || items.ContainsKey(id)) return false;
        if (!AddStack(id, amount, sprite)) return false;
        waste[id] = category;
        WasteCount += amount;
        return true;
    }

    public bool SortOne(string id, WasteCategory category)
    {
        if (!waste.TryGetValue(id, out var expected) || expected != category) return false;
        if (--items[id] == 0)
        {
            items.Remove(id);
            itemSprites.Remove(id);
            waste.Remove(id);
            if (HeldItem == id) HeldItem = null;
        }
        WasteCount--;
        Version++;
        return true;
    }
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
        return !string.IsNullOrWhiteSpace(itemId) && !waste.ContainsKey(itemId)
            && AddStack(itemId, amount, sprite);
    }

    private bool AddStack(string itemId, int amount, Sprite sprite)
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

    public bool UseSeedling()
    {
        const string id = TreeMission.Seed;
        if (GetItemCount(id) < 1) return false;
        if (--items[id] == 0)
        {
            items.Remove(id);
            itemSprites.Remove(id);
            if (HeldItem == id) HeldItem = null;
        }
        Version++;
        return true;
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
