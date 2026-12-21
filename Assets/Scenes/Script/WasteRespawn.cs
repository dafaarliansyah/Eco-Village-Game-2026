using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class WasteRespawn
{
    const string VillageRoad = "tile ground 2_18";
    static readonly Vector3Int[] Steps =
        { Vector3Int.left, Vector3Int.right, Vector3Int.up, Vector3Int.down };

    public static void Place(List<ItemPickup> collected, BoxCollider2D player)
    {
        var ground = GameObject.Find("Ground")?.GetComponent<Tilemap>();
        if (!ground || !player)
        {
            Debug.LogWarning("Ground atau collider pemain tidak ditemukan. Respawn ditunda.");
            return;
        }

        Physics2D.SyncTransforms();
        var blocked = new List<Bounds>();
        foreach (var map in Object.FindObjectsOfType<Tilemap>())
        {
            if (map == ground) continue;
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var sprite = map.GetSprite(cell);
                if (!sprite) continue;
                var transform = map.transform.localToWorldMatrix *
                    Matrix4x4.Translate(map.GetCellCenterLocal(cell)) * map.GetTransformMatrix(cell);
                var bounds = sprite.bounds;
                var x = transform.MultiplyVector(Vector3.right * bounds.size.x);
                var y = transform.MultiplyVector(Vector3.up * bounds.size.y);
                blocked.Add(new Bounds(transform.MultiplyPoint3x4(bounds.center),
                    new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x), Mathf.Abs(x.y) + Mathf.Abs(y.y), 10)));
            }
        }
        foreach (var renderer in Object.FindObjectsOfType<SpriteRenderer>())
            if (!renderer.transform.IsChildOf(player.transform)) blocked.Add(renderer.bounds);

        var points = ReachableRoads(ground, player, blocked);
        var occupied = new List<Vector2> { player.transform.position };
        foreach (var existing in Object.FindObjectsOfType<ItemPickup>())
            occupied.Add(existing.transform.position);

        foreach (var pickup in collected)
        {
            if (!pickup) continue;
            for (int i = 0; i < points.Count; i++)
            {
                int index = Random.Range(i, points.Count);
                (points[i], points[index]) = (points[index], points[i]);
                var point = points[i];
                if (Vector2.Distance(point, pickup.transform.position) >= 2f &&
                    !occupied.Exists(pos => Vector2.Distance(point, pos) < 3f))
                {
                    pickup.transform.position = new Vector3(point.x, point.y, pickup.transform.position.z);
                    occupied.Add(point);
                    pickup.gameObject.SetActive(true);
                    break;
                }
            }
            if (!pickup.gameObject.activeSelf)
                Debug.LogWarning("Tidak ada titik respawn aman untuk " + pickup.name);
        }
    }

    static List<Vector2> ReachableRoads(Tilemap ground, BoxCollider2D player, List<Bounds> blocked)
    {
        var points = new List<Vector2>();
        var start = ground.WorldToCell(player.transform.position);
        var offset = player.transform.position - ground.GetCellCenterWorld(start);
        var visited = new HashSet<Vector3Int> { start };
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(start);
        var filter = new ContactFilter2D { useTriggers = false };
        var hits = new List<Collider2D>();
        Vector2 feet = player.bounds.center - player.transform.position;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            Vector3 from = ground.GetCellCenterWorld(cell) + offset;
            if (ground.GetSprite(cell)?.name == VillageRoad)
            {
                var area = new Bounds(from, new Vector3(1.4f, 1.4f, 10));
                if (!blocked.Exists(b => b.Intersects(area))) points.Add(from);
            }
            foreach (var step in Steps)
            {
                var next = cell + step;
                if (visited.Contains(next)) continue;
                var tile = ground.GetSprite(next);
                if (!tile || tile.texture.name != "tile ground 2") continue;
                Vector2 to = ground.GetCellCenterWorld(next) + offset;
                Vector2 delta = to - (Vector2)from;
                // Sweep the full player footprint along each axis-aligned step.
                // Allow the first step away from a bin when physics leaves a tiny contact overlap.
                if (cell == start) delta *= .95f;
                Vector2 size = (Vector2)player.bounds.size + new Vector2(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
                Physics2D.OverlapBox(to + feet - delta * .5f, size, 0, filter, hits);
                if (hits.Count > 1 || (hits.Count == 1 && hits[0] != player)) continue;
                visited.Add(next);
                queue.Enqueue(next);
            }
        }
        return points;
    }
}
