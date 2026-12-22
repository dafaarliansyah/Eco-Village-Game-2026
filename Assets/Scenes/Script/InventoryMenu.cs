using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryMenu : MonoBehaviour
{
    public Sprite woodButton, woodPanel, woodBar;
    static readonly Color Ink = new Color32(39, 31, 25, 255);
    static readonly Color Pine = new Color32(28, 65, 55, 255);
    static readonly Color Gold = new Color32(255, 197, 91, 255);
    static readonly Color Cream = new Color32(255, 241, 199, 255);
    const int Capacity = 5;
    readonly List<string> ids = new();
    readonly Image[] slots = new Image[Capacity];
    Inventory inventory;
    PlayerMovement player;
    VillageDialogue narrator;
    CanvasGroup notice;
    Coroutine noticeAnimation;
    Camera worldCamera;
    RectTransform panel, prompt, root;
    RectTransform sortingPrompt;
    Text wasteCounter, sortingLabel;
    Text plantingLabel;
    RectTransform plantingPrompt;
    GameObject sortingKeyObject;
    int shownCount = -1;
    string shownObjective;
    Text caption, toggleLabel;
    Button previous, next;
    Font font;
    int page, version = -1;

    MissionArrow arrow;
    void Awake()
    {
        root = (RectTransform)transform;
        font = Resources.Load<Font>("Fonts/VT323/VT323");
        player = FindObjectOfType<PlayerMovement>();
        if (player && player.TryGetComponent(out narrator))
            narrator.MissionNotice += ShowMission;
        inventory = player ? player.GetComponent<Inventory>() : FindObjectOfType<Inventory>();
        worldCamera = Camera.main;
        if (player && worldCamera)
        {
            arrow = new GameObject("Panah Misi", typeof(RectTransform), typeof(MissionArrow)).GetComponent<MissionArrow>();
            arrow.transform.SetParent(root, false);
            arrow.Setup(player, worldCamera);
        }

        var toggle = Box(root, "INVENTORY", 0, 56, 268, 76, Ink);
        toggleLabel = Label(toggle.transform, "INVENTORY", 0, 0, 238, 52, 32, Cream);
        Click(toggle, TogglePanel);

        panel = Box(root, "Inventory Panel", 0, 209, 756, 206, Ink).rectTransform;
        caption = Label(panel, "", 0, 58, 680, 48, 32, Cream);
        previous = Arrow(-323, "<", -1);
        next = Arrow(323, ">", 1);
        for (int i = 0; i < Capacity; i++)
        {
            int index = i;
            slots[i] = Box(panel, "Slot " + (i + 1), (i - 2) * 116, -25, 106, 106, Cream);
            Click(slots[i], () =>
            {
                int slot = page * Capacity + index;
                if (slot >= ids.Count) return;
                inventory.ToggleHeldItem(ids[slot]);
                RefreshContents();
            });
        }
        panel.gameObject.SetActive(false);

        prompt = Box(root, "Interact", 0, 0, 212, 76, Ink).rectTransform;
        prompt.anchorMin = prompt.anchorMax = root.pivot;
        var key = Box(prompt, "Key", -66, 0, 54, 52, Gold);
        Label(key.transform, "E", 0, 0, 54, 52, 34, Ink);
        Label(prompt, "Ambil", 31, 0, 130, 60, 34, Cream);
        prompt.gameObject.SetActive(false);
        sortingPrompt = Box(root, "Sorting Prompt", 0, 0, 336, 76, Ink).rectTransform;
        sortingPrompt.anchorMin = sortingPrompt.anchorMax = root.pivot;
        var sortingKey = Box(sortingPrompt, "Key", -128, 0, 54, 52, Gold);
        Label(sortingKey.transform, "E", 0, 0, 54, 52, 34, Ink);
        sortingKeyObject = sortingKey.gameObject;
        sortingLabel = Label(sortingPrompt, "Pilah Sampah", 32, 0, 254, 60, 32, Cream);
        var counter = Box(root, "Waste Counter", 0, 0, 320, 70, Pine);
        counter.rectTransform.anchorMin = counter.rectTransform.anchorMax = counter.rectTransform.pivot = Vector2.one;
        counter.rectTransform.anchoredPosition = new Vector2(-28, -28);
        wasteCounter = Label(counter.transform, "", 0, 0, 300, 56, 32, Cream);
        sortingPrompt.gameObject.SetActive(false);
        plantingPrompt = Box(root, "Planting Prompt", 0, 0, 650, 82, Ink).rectTransform;
        plantingPrompt.anchorMin = plantingPrompt.anchorMax = new Vector2(.5f, 1);
        plantingPrompt.anchoredPosition = new Vector2(0, -152);
        plantingLabel = Label(plantingPrompt, "", 0, 0, 620, 66, 32, Cream);
        plantingPrompt.gameObject.SetActive(false);
        counterGroup = counter.GetComponent<CanvasGroup>();
        if (!counterGroup) counterGroup = counter.gameObject.AddComponent<CanvasGroup>();
        var holder = Place(root, "Penanda NPC", 0, 0, 96, 96);
        holder.anchorMin = holder.anchorMax = root.pivot;
        holder.SetAsFirstSibling();
        marker = Label(holder, "!", 0, 0, 96, 96, 46, Ink);
        marker.font = Resources.Load<Font>("Fonts/PressStart2P/PressStart2P") ?? font;
        var border = marker.GetComponent<Outline>();
        if (!border) border = marker.gameObject.AddComponent<Outline>();
        border.effectColor = new Color32(53, 29, 18, 255);
        border.effectDistance = new Vector2(5, -5);
        marker.enabled = false;
    }

    GameObject controls;
    void ShowControls()
    {
        var dim = Box(root, "Panduan Kontrol", 0, 0, 0, 0, Ink);
        controls = dim.gameObject;
        dim.sprite = null;
        dim.color = new Color32(12, 23, 19, 160);
        dim.raycastTarget = true;
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
        dim.transform.SetAsLastSibling();
        var card = Box(dim.transform, "Panduan Sam", 0, 0, 920, 800, Ink);
        card.sprite = woodPanel;
        var title = Label(card.transform, "Cara Bermain", 0, 306, 780, 68, 32, Gold);
        title.font = Resources.Load<Font>("Fonts/PressStart2P/PressStart2P") ?? font;
        void Row(string key, string action, float y)
        {
            var badge = Box(card.transform, key, -238, y, 268, 76, Ink);
            badge.sprite = woodButton;
            badge.color = new Color32(181, 163, 142, 255);
            Label(badge.transform, key, 0, 0, 236, 58, 34, Cream);
            var entry = Place(card.transform, action, 150, y, 448, 80);
            Label(entry, action, 0, 0, 448, 74, 33, Cream).alignment = TextAnchor.MiddleLeft;
        }
        Row("WASD / Panah", "Berjalan", 205);
        Row("E", "Ambil, bicara, lanjut dialog", 110);
        Row("Spasi", "Percepat teks dialog", 15);
        Row("Inventory", "Klik item untuk memegangnya", -80);
        Row("Esc", "Buka menu jeda", -175);
        var start = Box(card.transform, "Mulai", 0, -295, 448, 92, Ink);
        start.sprite = woodButton;
        Label(start.transform, "[E]  Mulai menjelajah", 0, 0, 410, 66, 34, Cream);
        Click(start, narrator.CloseControls);
    }

    Text marker;
    CanvasGroup counterGroup;
    float transition = 1f;
    VillageDialogue.Destination previousGoal;

    void AnimateObjective()
    {
        if (transition >= 1f) return;
        transition = Mathf.Min(1f, transition + Time.deltaTime / .38f);
        float ease = 1f - Mathf.Pow(1f - transition, 3);
        counterGroup.alpha = .25f + .75f * ease;
        ((RectTransform)counterGroup.transform).anchoredPosition = new Vector2(-28, -28 + 26 * (1 - ease));
    }

    void UpdateMarker(Camera uiCamera)
    {
        if (!marker) return;
        if (!narrator || !worldCamera || !player.CanInteract || panel.gameObject.activeSelf)
        {
            marker.enabled = false;
            return;
        }
        var npc = narrator.GetMarker(out var kind);
        if (!npc || !npc.enabled || !npc.gameObject.activeInHierarchy)
        {
            marker.enabled = false;
            return;
        }
        var head = npc.bounds.center + Vector3.up * npc.bounds.extents.y;
        var point = CanvasPoint(head, uiCamera);
        point.y += 56 + 8 * Mathf.Sin(Time.time * 3.6f);
        var rect = root.rect;
        bool visible = Mathf.Abs(point.x - rect.center.x) < rect.width / 2 - 42 &&
            point.y < rect.yMax - 42 && point.y > rect.yMin + 42;
        if (visible && point.y > rect.yMax - 140 && (point.x > rect.xMax - 680 || point.x < rect.xMin + 220))
            visible = false;
        if (visible && plantingPrompt.gameObject.activeSelf && Mathf.Abs(point.x) < 370 &&
            Mathf.Abs(point.y - (rect.yMax - 152)) < 85) visible = false;
        if (visible && notice && notice.gameObject.activeSelf && Mathf.Abs(point.x) < 380 &&
            Mathf.Abs(point.y - (rect.yMax + ((RectTransform)notice.transform).anchoredPosition.y)) < 112)
            visible = false;
        marker.enabled = visible;
        if (!visible) return;
        ((RectTransform)marker.transform.parent).anchoredPosition = point;
        marker.text = kind == VillageDialogue.MarkerKind.Help ? "?" : "!";
        marker.color = kind == VillageDialogue.MarkerKind.Help ? new Color32(103, 212, 255, 255) :
            kind == VillageDialogue.MarkerKind.Report ? new Color32(107, 255, 127, 255) :
            new Color32(255, 222, 57, 255);
    }

    void ShowMission(string title, string task)
    {
        if (noticeAnimation != null) StopCoroutine(noticeAnimation);
        var card = Box(root, "Mission Notice", 0, 0, 680, 140, Ink);
        card.gameObject.SetActive(true);
        card.sprite = woodPanel;
        card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(.5f, 1);
        if (!notice) notice = card.gameObject.AddComponent<CanvasGroup>();
        notice.blocksRaycasts = false;
        var heading = Label(card.transform, title, 0, 25, 620, 52, 32, Gold);
        heading.font = Resources.Load<Font>("Fonts/PressStart2P/PressStart2P");
        heading.resizeTextMaxSize = 26;
        var detail = Place(card.transform, "Objective", 0, -25, 620, 56);
        Label(detail, task, 0, 0, 612, 54, 34, Cream);
        noticeAnimation = StartCoroutine(AnimateNotice(notice));
    }

    System.Collections.IEnumerator AnimateNotice(CanvasGroup group)
    {
        for (float t = 0; group && t < 3.4f && !player.Talking; t += Time.deltaTime)
        {
            float fade = Mathf.SmoothStep(0, 1, Mathf.Min(t / .28f, (3.4f - t) / .35f));
            group.alpha = fade;
            ((RectTransform)group.transform).anchoredPosition = new Vector2(0, -222 - 58 * fade);
            yield return null;
        }
        if (group) group.gameObject.SetActive(false);
        noticeAnimation = null;
    }

    RawImage outline;
    Material outlineMaterial;
    SpriteRenderer highlighted;

    void UpdateHighlight(Collider2D target, Camera uiCamera)
    {
        var item = target ? target.GetComponentInParent<ItemPickup>() : null;
        highlighted = item ? item.GetComponentInChildren<SpriteRenderer>() : null;
        if (!highlighted || !highlighted.enabled || !highlighted.sprite)
        {
            if (outline) outline.enabled = false;
            return;
        }

        if (!outline)
        {
            outlineMaterial = new Material(Resources.Load<Shader>("PickupOutline"));
            outline = new GameObject("Pickup Highlight", typeof(RawImage)).GetComponent<RawImage>();
            outline.transform.SetParent(root, false);
            outline.transform.SetAsFirstSibling();
            outline.rectTransform.anchorMin = outline.rectTransform.anchorMax = root.pivot;
            outline.raycastTarget = false;
            outline.material = outlineMaterial;
            outline.color = new Color32(255, 251, 20, 255);
        }

        var bounds = highlighted.bounds;
        Vector2 min, max;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, worldCamera.WorldToScreenPoint(bounds.min), uiCamera, out min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, worldCamera.WorldToScreenPoint(bounds.max), uiCamera, out max);
        Vector2 size = max - min;
        if (size.x <= 0 || size.y <= 0) { outline.enabled = false; return; }
        float border = Mathf.Max(9f, 4f / outline.canvas.scaleFactor);
        var sprite = highlighted.sprite;
        var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
        if (highlighted.flipX) (uv.x, uv.z) = (uv.z, uv.x);
        if (highlighted.flipY) (uv.y, uv.w) = (uv.w, uv.y);
        outline.texture = sprite.texture;
        outlineMaterial.SetVector("_SpriteUV", uv);
        outlineMaterial.SetVector("_Padding", new Vector4(border / size.x, border / size.y, 0, 0));
        outline.rectTransform.anchoredPosition = (min + max) * .5f;
        outline.rectTransform.sizeDelta = size + Vector2.one * (2 * border);
        outline.enabled = true;
    }

    void OnDestroy()
    {
        if (narrator) narrator.MissionNotice -= ShowMission;
        if (outlineMaterial) Destroy(outlineMaterial);
    }

    Vector2 CanvasPoint(Vector3 world, Camera uiCamera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
            worldCamera.WorldToScreenPoint(world), uiCamera, out var point);
        return point;
    }

    Vector2 PromptPosition(Collider2D target, Camera uiCamera)
    {
        var body = player.GetComponent<SpriteRenderer>().bounds;
        var visual = target.GetComponentInParent<ItemPickup>().GetComponentInChildren<SpriteRenderer>();
        var item = visual ? visual.bounds : target.bounds;
        var half = prompt.rect.size * .5f;
        var gap = half + Vector2.one * 20f;
        var bodyMin = CanvasPoint(body.min, uiCamera) - gap;
        var bodyMax = CanvasPoint(body.max, uiCamera) + gap;
        var center = CanvasPoint(item.center, uiCamera);
        var direction = (center - CanvasPoint(body.center, uiCamera)).normalized;
        var itemMin = CanvasPoint(item.min, uiCamera) - gap;
        var itemMax = CanvasPoint(item.max, uiCamera) + gap;
        var area = root.rect;
        var min = area.min + half + Vector2.one * 10f;
        var max = area.max - half - Vector2.one * 10f;
        var hud = panel.gameObject.activeSelf ? panel : (RectTransform)root.Find("INVENTORY");
        var best = center;
        float bestScore = float.PositiveInfinity;
        // Prefer the closest free side of the item, outside the player and HUD.
        foreach (var side in promptSides)
        {
            var point = center;
            if (side.x < 0) point.x = Mathf.Min(itemMin.x, bodyMin.x);
            if (side.x > 0) point.x = Mathf.Max(itemMax.x, bodyMax.x);
            if (side.y < 0) point.y = Mathf.Min(itemMin.y, bodyMin.y);
            if (side.y > 0) point.y = Mathf.Max(itemMax.y, bodyMax.y);
            point.x = Mathf.Clamp(point.x, min.x, max.x);
            point.y = Mathf.Clamp(point.y, min.y, max.y);
            float score = (point - center).sqrMagnitude - Vector2.Dot(direction, side) * gap.sqrMagnitude;
            if (point.x > bodyMin.x && point.x < bodyMax.x &&
                point.y > bodyMin.y && point.y < bodyMax.y) score += 1e9f;
            if (point.x > itemMin.x && point.x < itemMax.x &&
                point.y > itemMin.y && point.y < itemMax.y) score += 1e7f;
            if (Mathf.Abs(point.x) < hud.rect.width * .5f + gap.x &&
                point.y < area.yMin + hud.anchoredPosition.y + hud.rect.height * .5f + gap.y)
                score += 1e8f;
            if (score >= bestScore) continue;
            bestScore = score;
            best = point;
        }
        return best;
    }

    static readonly Vector2[] promptSides = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    void LateUpdate()
    {
        var dialogue = player ? player.Dialogue : null;
        if (dialogue && dialogue.ShowingControls && !controls) ShowControls();
        if (controls && controls.activeSelf && (!dialogue || !dialogue.ShowingControls)) controls.SetActive(false);
        var objective = dialogue ? dialogue.Objective : "";
        if (inventory && (shownCount != inventory.WasteCount || shownObjective != objective))
        {
            if (shownObjective != null && shownObjective != objective)
            {
                transition = 0;
                if (previousGoal == VillageDialogue.Destination.Waste &&
                    dialogue && dialogue.Goal == VillageDialogue.Destination.Elder)
                    ShowMission("Misi 1 selesai!", objective);
            }
            if (dialogue) previousGoal = dialogue.Goal;
            shownObjective = objective;
            shownCount = inventory.WasteCount;
            bool allowed = !dialogue || dialogue.CanSort;
            bool ready = shownCount >= inventory.SortingMinimum && allowed;
            ((RectTransform)wasteCounter.transform.parent).sizeDelta = new Vector2(610, 76);
            wasteCounter.rectTransform.sizeDelta = new Vector2(590, 64);
            wasteCounter.text = !dialogue || dialogue.Goal != VillageDialogue.Destination.Waste
                ? objective
                : $"{objective}   |   {Mathf.Min(shownCount, Inventory.RequiredWaste)}/{Inventory.RequiredWaste}";
            wasteCounter.color = ready ? Gold : Cream;
            sortingKeyObject.SetActive(ready);
            sortingLabel.text = !allowed ? objective : ready ? "Pilah Sampah" :
                player && player.Trees && player.Trees.Completed ? "Desa sudah bersih" : $"Kurang {Inventory.RequiredWaste - shownCount} sampah";
            sortingLabel.rectTransform.anchoredPosition = new Vector2(ready ? 32 : 0, 0);
            sortingLabel.rectTransform.sizeDelta = new Vector2(ready ? 254 : 316, 60);
        }
        if (panel.gameObject.activeSelf && inventory && version != inventory.Version)
            RefreshContents();

        var target = player ? player.FindPickup() : null;
        if (arrow) arrow.Guide(target, panel.gameObject.activeSelf);
        var npc = dialogue && player.CanInteract && !target ? dialogue.Nearby() : null;
        var message = !target && player && player.CanInteract && player.Trees ? player.Trees.Prompt() : null;
        if (npc) message = "[E]  Bicara dengan " + npc.name;
        if (player && player.Talking && panel.gameObject.activeSelf) TogglePanel();
        if (message != null) plantingLabel.text = message;
        if (plantingPrompt.gameObject.activeSelf != (message != null))
            plantingPrompt.gameObject.SetActive(message != null);
        bool visible = target && worldCamera && Time.timeScale > 0;
        var canvas = GetComponent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (visible)
        {
            var screen = worldCamera.WorldToScreenPoint(target.bounds.center);
            visible = screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width &&
                      screen.y >= 0 && screen.y <= Screen.height;
            prompt.anchoredPosition = PromptPosition(target, camera);
        }
        if (prompt.gameObject.activeSelf != visible) prompt.gameObject.SetActive(visible);
        var activeTarget = visible ? target : null;
        UpdateHighlight(activeTarget, camera);
        bool sorting = !target && !npc && player && !player.Talking && worldCamera && player.NearSortingStation;
        if (sorting)
        {
            var bounds = player.GetComponent<SpriteRenderer>().bounds;
            var point = CanvasPoint(bounds.center + Vector3.up * bounds.extents.y, camera);
            point.x = Mathf.Clamp(point.x, root.rect.xMin + 178, root.rect.xMax - 178);
            point.y = Mathf.Min(point.y + 64, root.rect.yMax - 48);
            sortingPrompt.anchoredPosition = point;
        }
        if (sortingPrompt.gameObject.activeSelf != sorting) sortingPrompt.gameObject.SetActive(sorting);
        AnimateObjective();
        UpdateMarker(camera);
        if (player) player.SetPickupPrompt(activeTarget, sorting && sortingKeyObject.activeSelf);
    }

    void OnDisable()
    {
        if (marker) marker.enabled = false;
        if (counterGroup)
        {
            transition = 1;
            counterGroup.alpha = 1;
            ((RectTransform)counterGroup.transform).anchoredPosition = new Vector2(-28, -28);
        }
        if (notice) notice.gameObject.SetActive(false);
        noticeAnimation = null;
        if (outline) outline.enabled = false;
        if (player) player.SetPickupPrompt(null);
        if (prompt) prompt.gameObject.SetActive(false);
        if (sortingPrompt) sortingPrompt.gameObject.SetActive(false);
    }

    void TogglePanel()
    {
        bool open = !panel.gameObject.activeSelf;
        panel.gameObject.SetActive(open);
        toggleLabel.text = open ? "TUTUP" : "INVENTORY";
        if (open) RefreshContents();
    }

    void RefreshContents()
    {
        ids.Clear();
        if (inventory)
        {
            version = inventory.Version;
            ids.AddRange(inventory.GetItems().Keys);
        }
        page = Mathf.Min(page, Mathf.Max(0, (ids.Count - 1) / Capacity));
        previous.gameObject.SetActive(page > 0);
        next.gameObject.SetActive((page + 1) * Capacity < ids.Count);
        string selected = inventory ? inventory.HeldItem : null;
        caption.text = ids.Count == 0 ? "Inventory kosong" : selected == null ?
            "Pilih item untuk dipegang" : "Dipegang: " + selected + "  x" + inventory.GetItemCount(selected);
        for (int i = 0; i < Capacity; i++)
        {
            var slot = slots[i];
            int index = page * Capacity + i;
            bool filled = index < ids.Count;
            slot.GetComponent<Button>().interactable = filled;
            string id = filled ? ids[index] : null;
            slot.color = !filled ? new Color32(145, 124, 111, 255) : id == selected ? Gold : Color.white;
            var icon = Box(slot.transform, "Icon", 0, 5, 78, 78, Color.white);
            icon.sprite = filled ? inventory.GetItemSprite(id) : null;
            icon.preserveAspect = true;
            icon.enabled = icon.sprite != null;
            Label(slot.transform, filled && !icon.enabled ? id : "", 0, 8, 96, 48, 26, Ink);
            var badge = Box(slot.transform, "Count", 21, -33, 58, 34, Ink);
            badge.gameObject.SetActive(filled);
            if (filled) Label(badge.transform, inventory.GetItemCount(id).ToString(), 0, 0, 56, 34, 26, Cream);
        }
    }

    Button Arrow(float x, string symbol, int delta)
    {
        var arrow = Box(panel, symbol, x, -25, 56, 96, Ink);
        Label(arrow.transform, symbol, 0, 0, 56, 90, 42, Gold);
        return Click(arrow, () => { page += delta; RefreshContents(); });
    }

    static Button Click(Image image, UnityEngine.Events.UnityAction callback)
    {
        image.raycastTarget = true;
        var button = image.GetComponent<Button>() ?? image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        return button;
    }

    RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = parent.Find(name) as RectTransform;
        if (!rect)
        {
            rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
        }
        rect.localScale = Vector3.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchorMin = rect.anchorMax = parent == root ? new Vector2(.5f, 0) : rect.pivot;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var rect = Place(parent, name, x, y, w, h);
        var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (name != "Icon")
        {
            image.sprite = name == "Inventory Panel" ? woodPanel :
                name == "INVENTORY" || name == "Key" || name.StartsWith("Slot ") ? woodButton : woodBar;
            if (image.sprite) image.color = Color.white;
        }
        image.raycastTarget = false;
        return image;
    }

    Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color)
    {
        var rect = Place(parent, "Label", x, y, w, h);
        var label = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontStyle = FontStyle.Normal;
        size = Mathf.RoundToInt(size * 1.25f);
        label.fontSize = size;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        if (color != Ink)
        {
            var shadow = label.GetComponent<Shadow>() ?? label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(48, 20, 8, 230);
            shadow.effectDistance = new Vector2(0, -2);
        }
        label.text = value;
        label.raycastTarget = false;
        return label;
    }
}
