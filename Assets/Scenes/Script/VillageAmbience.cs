using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

// Lives on the village Grid so additive missions suspend all village effects.
public sealed class VillageAmbience : MonoBehaviour
{
    readonly List<Sprite> sprites = new();
    readonly List<Vector3> water = new();
    readonly SpriteRenderer[] ripples = new SpriteRenderer[92];
    readonly SpriteRenderer[] leaves = new SpriteRenderer[10];
    readonly SpriteRenderer[] sparks = new SpriteRenderer[16];
    readonly Vector3[] starts = new Vector3[10];
    readonly int[] cycles = new int[10];
    readonly System.Random random = new System.Random(713);
    readonly SpriteRenderer[] originals = new SpriteRenderer[3];
    readonly Transform[] actors = new Transform[3];
    readonly Vector3[] home = new Vector3[3], scale = new Vector3[3];
    readonly float[] feet = new float[3];
    Camera view;
    int burstIndex;
    readonly Vector3[] origins = new Vector3[2];
    readonly float[] times = { -10f, -10f };

    public static VillageAmbience Current { get; private set; }

    public void Setup(VillageDialogue story, TreeMission mission)
    {
        Current = this;
        view = Camera.main;
        var people = new[] { story.elder, story.shopkeeper, mission.farmer.GetComponent<SpriteRenderer>() };
        for (int i = 0; i < people.Length; i++)
        {
            var person = people[i];
            if (!person) continue;
            // Animate a child only. Dialogue and physics retain their original anchors.
            var visual = new GameObject("Idle " + person.name).AddComponent<SpriteRenderer>();
            visual.transform.SetParent(person.transform, false);
            visual.sprite = person.sprite;
            visual.sharedMaterial = person.sharedMaterial;
            visual.sortingLayerID = person.sortingLayerID;
            visual.sortingOrder = person.sortingOrder;
            visual.color = person.color;
            visual.flipX = person.flipX;
            originals[i] = person;
            person.forceRenderingOff = true;
            actors[i] = visual.transform;
            home[i] = actors[i].localPosition;
            scale[i] = actors[i].localScale;
            feet[i] = person.sprite.bounds.min.y * scale[i].y;
        }

        var map = GameObject.Find("WalkInFront")?.GetComponent<Tilemap>();
        if (map)
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                var tile = map.GetSprite(cell);
                if (tile && tile.name == "sungai 1_1") water.Add(map.GetCellCenterWorld(cell));
            }

        var wave = Pixel("Riak", 18, ".....111...", ".1111...11.", "...........", "....11.....");
        var leaf = Pixel("Daun", 27, "....1111", "..112231", ".122331.", "123321..", "13311...", "11......");
        var star = Pixel("Kilau", 22, "...2...", "...2...", "..232..", "2233322", "..232..", "...2...", "...2...");
        for (int i = 0; i < ripples.Length && water.Count > 0; i++)
            ripples[i] = Make(wave, "WalkInFront", 2);
        for (int i = 0; i < leaves.Length; i++)
        {
            cycles[i] = -1;
            leaves[i] = Make(leaf, "Decor", 2);
            leaves[i].color = i % 3 == 0 ? new Color32(255, 194, 70, 255) : new Color32(179, 225, 61, 255);
        }
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = Make(star, "Decor", 3);
            sparks[i].enabled = false;
        }
    }

    Sprite Pixel(string title, int ppu, params string[] rows)
    {
        var tex = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                tex.SetPixel(x, rows.Length - 1 - y, c == '.' ? Color.clear :
                    c == '1' && title == "Daun" ? new Color(.38f,.42f,.21f) :
                    c == '2' ? new Color(1f,.87f,.49f) : Color.white);
            }
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
        sprite.name = title;
        sprites.Add(sprite);
        return sprite;
    }

    SpriteRenderer Make(Sprite sprite, string layer, int order)
    {
        var part = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        part.transform.SetParent(transform, false);
        part.sprite = sprite;
        part.sortingLayerName = layer;
        part.sortingOrder = order;
        return part;
    }

    public void Collect(Vector3 point)
    {
        burstIndex = 1 - burstIndex;
        origins[burstIndex] = point;
        times[burstIndex] = Time.time;
    }

    void LateUpdate()
    {
        if (!view || Time.deltaTime <= 0) return;
        float time = Time.time;
        for (int i = 0; i < actors.Length; i++)
        {
            if (!actors[i]) continue;
            float breath = .009f * Mathf.Sin(time * (2.3f + .25f*i) + 2*i);
            actors[i].localScale = Vector3.Scale(scale[i], new Vector3(1 - breath*.4f, 1 + breath, 1));
            actors[i].localPosition = home[i] - Vector3.up * (feet[i] * breath);
        }

        for (int i = 0; i < ripples.Length && water.Count > 0; i++)
        {
            float phase = time * .61f + i * .618f;
            float t = Mathf.Repeat(phase, 1);
            var center = water[(i * 97 + Mathf.FloorToInt(phase) * 13) % water.Count];
            var wave = ripples[i];
            wave.transform.position = center + new Vector3(.17f * Mathf.Sin(i + t*3), .45f - .9f*t);
            float glow = Mathf.Sin(t * Mathf.PI);
            wave.color = new Color(.69f, .98f, 1f, glow * .85f);
            wave.transform.localScale = new Vector3(.35f + glow, 1, 1);
        }

        for (int i = 0; i < leaves.Length; i++)
        {
            float phase = time / (5f + i % 3) + i * .1f;
            float t = Mathf.Repeat(phase, 1);
            if (cycles[i] != (int)phase)
            {
                cycles[i] = (int)phase;
                var cam = view.transform.position;
                starts[i] = new Vector3(cam.x + ((float)random.NextDouble()*2-1)*view.orthographicSize*view.aspect - 1,
                    cam.y + 1 + (float)random.NextDouble()*4, 0);
            }
            var leaf = leaves[i].transform;
            float swing = t*10 + i;
            leaf.position = starts[i] + new Vector3(t*2 + .52f*Mathf.Sin(swing), -6*t + .12f*Mathf.Sin(2*swing));
            leaf.localRotation = Quaternion.Euler(0,0,50*Mathf.Cos(swing)-20);
            leaf.localScale = Mathf.Clamp01(Mathf.Min(t, 1-t)*8) * new Vector3(.7f+.3f*Mathf.Cos(2*swing),1,1);
        }

        for (int i = 0; i < sparks.Length; i++)
        {
            int group = i / 8;
            float t = (time - times[group]) / .55f;
            var part = sparks[i];
            if (t >= 1) { if (part.enabled) part.enabled = false; continue; }
            part.enabled = true;
            float angle = i * Mathf.PI * .25f;
            float radius = .2f + (1 - (1-t)*(1-t)) * (.68f + .22f*(i%2));
            part.transform.position = origins[group] + new Vector3(radius*Mathf.Cos(angle), radius*Mathf.Sin(angle) + t*.8f);
            part.transform.localScale = Vector3.one * (1.1f - t) * (i%2==0 ? 1 : .65f);
        }
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        for (int i = 0; i < actors.Length; i++)
        {
            if (originals[i]) originals[i].forceRenderingOff = false;
            if (actors[i]) Destroy(actors[i].gameObject);
        }
        foreach (var sprite in sprites) { Destroy(sprite.texture); Destroy(sprite); }
    }
}
