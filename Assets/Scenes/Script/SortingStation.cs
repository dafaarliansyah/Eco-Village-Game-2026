using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// The five bins are tiles, not individual scene objects.
public sealed class SortingStation
{
    readonly List<Bounds> bins = new();

    public SortingStation(Tilemap map)
    {
        if (!map) return;
        foreach (var cell in map.cellBounds.allPositionsWithin)
        {
            var sprite = map.GetSprite(cell);
            if (!sprite || !sprite.name.StartsWith("tempat sampah_")) continue;
            var center = map.GetCellCenterWorld(cell) + sprite.bounds.center;
            bins.Add(new Bounds(center, sprite.bounds.size));
        }
    }

    public Vector3? Center => bins.Count == 0 ? (Vector3?)null : bins[bins.Count / 2].center;

    public bool InRange(Vector2 position, float radius)
    {
        foreach (var bin in bins)
        {
            var point = new Vector3(position.x, position.y, bin.center.z);
            if (bin.SqrDistance(point) <= radius * radius) return true;
        }
        return false;
    }

    public static void Enter(Scene village, string miniGame = "PilahSampah", bool restoring = false)
    {
        if (!Application.CanStreamedLevelBeLoaded(miniGame))
        {
            Debug.LogError(miniGame + " belum terdaftar di Build Settings.");
            return;
        }
        if (restoring) VillageFade.WaitForRestore(Open(village, miniGame));
        else VillageFade.Travel(() => Open(village, miniGame));
    }

    static AsyncOperation Open(Scene village, string miniGame)
    {
        var roots = new List<GameObject>();
        foreach (var root in village.GetRootGameObjects())
            if (root.activeSelf) roots.Add(root);

        var loading = SceneManager.LoadSceneAsync(miniGame, LoadSceneMode.Additive);
        if (loading == null) return null;
        var save = Object.FindObjectOfType<VillageSave>();
        var story = Object.FindObjectOfType<VillageDialogue>();
        var previous = story ? story.Goal : VillageDialogue.Destination.None;
        if (save) save.BeginRound(miniGame);
        foreach (var root in roots) root.SetActive(false);
        loading.completed += _ =>
        {
            var game = SceneManager.GetSceneByName(miniGame);
            SceneManager.SetActiveScene(game);
            SceneManager.sceneUnloaded += Restore;
            void Restore(Scene unloaded)
            {
                if (unloaded != game && unloaded != village) return;
                SceneManager.sceneUnloaded -= Restore;
                if (unloaded != game || !village.isLoaded) return;
                SceneManager.SetActiveScene(village);
                foreach (var root in roots)
                    if (root) root.SetActive(true);
                if (miniGame == "PilahSampah")
                    foreach (var root in roots)
                        if (root && root.TryGetComponent<Inventory>(out var inventory))
                            inventory.RespawnSortedWaste();
                if (save) save.EndRound();
                if (story) story.RoundReturned(previous);
            }
        };
        return loading;
    }
}
