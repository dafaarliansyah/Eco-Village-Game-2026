using UnityEngine;
using UnityEngine.UI;
using Goal = VillageDialogue.Destination;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class MissionArrow : MaskableGraphic
{
    PlayerMovement player;
    Camera view;
    ItemPickup[] waste;
    SpriteRenderer bridge;
    RectTransform board;

    public void Setup(PlayerMovement owner, Camera camera)
    {
        player = owner;
        view = camera;
        board = (RectTransform)transform.parent;
        raycastTarget = false;
        rectTransform.sizeDelta = new Vector2(72, 72);
        waste = FindObjectsOfType<ItemPickup>(true);
        bridge = GameObject.Find("jembatan_0")?.GetComponent<SpriteRenderer>();
        gameObject.SetActive(false);
    }

    Vector3? Destination(Collider2D pickup)
    {
        var story = player.Dialogue;
        var trees = player.Trees;
        if (!story || !trees) return null;
        switch (story.Goal)
        {
            case Goal.Elder:
                if (!story.elder || story.Nearby() == story.elder) return null;
                return story.elder.transform.position;
            case Goal.Shop:
                if (!story.shopkeeper || story.Nearby() == story.shopkeeper) return null;
                return story.shopkeeper.transform.position;
            case Goal.Farmer:
                if (!trees.farmer || trees.NearFarmer) return null;
                return trees.farmer.position;
            case Goal.Field:
                if (!trees.field || trees.NearField) return null;
                return trees.field.position;
            case Goal.Bins:
                return player.NearSortingStation ? null : player.BinTarget;
            case Goal.Waste:
                if (pickup && pickup.GetComponentInParent<ItemPickup>().IsWaste) return null;
                float best = float.PositiveInfinity;
                Vector3? nearest = null;
                foreach (var item in waste)
                {
                    if (!item || !item.isActiveAndEnabled || !item.IsWaste) continue;
                    var point = item.transform.position;
                    float distance = (point - player.transform.position).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    nearest = point;
                }
                return nearest;
            default: return null;
        }
    }

    public void Guide(Collider2D pickup, bool inventoryOpen)
    {
        Vector3? goal = !inventoryOpen && player.CanInteract && view && view.enabled
            ? Destination(pickup) : null;
        if (gameObject.activeSelf != goal.HasValue) gameObject.SetActive(goal.HasValue);
        if (!goal.HasValue) return;

        var from = player.transform.position;
        var to = goal.Value;
        if (bridge)
        {
            var span = bridge.bounds;
            // Approach the near bank first, then point through the crossing.
            float sign = Mathf.Sign(to.x - span.center.x);
            if ((to.x - span.center.x) * sign > span.extents.x &&
                (from.x - span.center.x) * sign < span.extents.x)
            {
                to = span.center;
                bool aligned = Mathf.Abs(from.y - to.y) < 1f;
                float bank = span.extents.x + 1f;
                to.x += sign * (aligned ? bank : -bank);
                if (!aligned && Mathf.Abs(from.x - span.center.x) < span.extents.x)
                    to.x = from.x;
            }
        }
        var origin = (Vector2)view.WorldToScreenPoint(from);
        var dir = ((Vector2)view.WorldToScreenPoint(to) - origin).normalized;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(board, origin, uiCamera, out var center);
        float radius = 184f + 7f * Mathf.Sin(Time.time * 4f);
        var pos = center + dir * radius;
        var area = board.rect;
        pos.x = Mathf.Clamp(pos.x, area.xMin + 40, area.xMax - 40);
        pos.y = Mathf.Clamp(pos.y, area.yMin + 40, area.yMax - 40);
        rectTransform.localPosition = pos;
        rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Chevron(vh, 32, -25, -10, 30, new Color32(63, 32, 18, 255), new Color32(63, 32, 18, 255));
        Chevron(vh, 22, -13, -3, 19, new Color32(255, 244, 151, 255), new Color32(255, 177, 30, 255));
    }

    static void Chevron(VertexHelper vh, float tip, float back, float notch, float h, Color32 top, Color32 bottom)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            int i = vh.currentVertCount;
            var tint = side > 0 ? top : bottom;
            vh.AddVert(new Vector3(tip, 0), tint, Vector2.zero);
            vh.AddVert(new Vector3(back, side * h), tint, Vector2.zero);
            vh.AddVert(new Vector3(notch, 0), tint, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
        }
    }
}
