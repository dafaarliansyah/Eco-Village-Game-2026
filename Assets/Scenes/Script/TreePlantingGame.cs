using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TreePlantingGame : MonoBehaviour
{
#if UNITY_EDITOR
    [Tooltip("Izinkan uji langsung saat TanamPohon dibuka sendiri di Editor.")]
    public bool testInEditor = true;
#endif
    public Sprite[] stages;
    public RectTransform board;
    public SeedDrag[] seeds;
    public Image[] plants;
    public GameObject seedPanel, header, infoPanel, finishPanel;
    public Text status, continueLabel;
    public Button waterButton, continueButton;
    public RectTransform waterEffect;
    public Image dropTemplate;
    [Min(.05f)] public float stageDuration = .46f;

    TreeMission mission;
    VillageSave save;
    bool testing, complete, replay;
    bool[] watered;
    int wateredCount, matureCount;
    string instruction;
    int count;
    bool restoring;

    void Start()
    {
        mission = FindObjectOfType<TreeMission>(true);
#if UNITY_EDITOR
        testing = testInEditor && !mission && SceneManager.sceneCount == 1;
#endif
        if (!testing && (!mission || !mission.CanPlant))
        {
            if (SceneManager.sceneCount > 1) SceneManager.UnloadSceneAsync(gameObject.scene);
            else SceneManager.LoadScene("Scene1");
            return;
        }

        instruction = status.text;
        watered = new bool[plants.Length];
        waterButton.gameObject.AddComponent<WaterDrag>().Setup(this);
        foreach (var seed in seeds) seed.Setup(this, board);
        foreach (var plant in plants) plant.gameObject.SetActive(false);
        infoPanel.SetActive(false);
        finishPanel.SetActive(false);
        waterButton.interactable = false;
        waterEffect.gameObject.SetActive(false);
        seedPanel.SetActive(true);
        header.SetActive(true);
        if (!mission) return;
        save = mission.GetComponent<VillageSave>();
        if (!save || save.State == null) return;
        restoring = true;
        foreach (int i in save.State.holes)
        {
            if (i < 0 || i >= plants.Length) continue;
            var hole = (RectTransform)plants[i].transform.parent;
            if (Plant(board.InverseTransformPoint(hole.TransformPoint(hole.rect.center))))
                seeds[count - 1].gameObject.SetActive(false);
        }
        for (int i = 0; i < plants.Length; i++)
        {
            if (!plants[i].gameObject.activeSelf) continue;
            if (!save.State.watered && (save.State.wateredMask & (1 << i)) == 0) continue;
            watered[i] = true;
            wateredCount++;
            SetStage(plants[i], stages[stages.Length - 1]);
            Mature();
        }
        if (wateredCount > 0) UpdateWaterStatus();
        restoring = false;
    }

    public void OpenInfo() => infoPanel.SetActive(true);
    public void CloseInfo() => infoPanel.SetActive(false);

    public bool Plant(Vector2 point)
    {
        if (count >= plants.Length || infoPanel.activeSelf) return false;
        var world = board.TransformPoint(point);
        foreach (var plant in plants)
        {
            var hole = (RectTransform)plant.transform.parent;
            if (!hole.rect.Contains(hole.InverseTransformPoint(world))) continue;
            if (plant.gameObject.activeSelf)
            {
                status.text = "Lubang ini sudah terisi. Pilih lubang lain.";
                return false;
            }
            if (!testing && !replay && !mission.GetComponent<Inventory>().UseSeedling()) return false;
            plant.gameObject.SetActive(true);
            SetStage(plant, stages[0]);
            count++;
            if (!restoring) VillageAudio.Play(VillageAudio.Cue.Plant);
            if (!replay && save && save.State != null)
            {
                int i = System.Array.IndexOf(plants, plant);
                if (!save.State.holes.Contains(i))
                {
                    save.State.holes.Add(i);
                    save.Save();
                }
            }
            bool full = count == plants.Length;
            status.text = full ? "Seret ikon air ke setiap bibit!" : $"Bibit tertanam  |  {count}/{plants.Length}";
            seedPanel.SetActive(!full);
            waterButton.interactable = full;
            return true;
        }
        status.text = "Letakkan bibit di dalam lubang tanah.";
        return false;
    }

    static void SetStage(Image plant, Sprite sprite)
    {
        plant.sprite = sprite;
        // Keep the mature canopy inside the spacing between planting spots.
        plant.rectTransform.sizeDelta = sprite.rect.size * .73f;
    }

    public void WaterAt(Vector2 screen, Camera camera)
    {
        if (!waterButton.interactable || infoPanel.activeSelf || complete) return;
        for (int i = 0; i < plants.Length; i++)
        {
            var plant = plants[i];
            var hole = (RectTransform)plant.transform.parent;
            if (!plant.gameObject.activeSelf ||
                (!RectTransformUtility.RectangleContainsScreenPoint(hole, screen, camera) &&
                 !RectTransformUtility.RectangleContainsScreenPoint(plant.rectTransform, screen, camera))) continue;
            if (watered[i])
            {
                status.text = "Sudah disiram. Pilih bibit lain.";
                return;
            }
            watered[i] = true;
            wateredCount++;
            if (!replay && save && save.State != null)
            {
                save.State.wateredMask |= 1 << i;
                save.Save();
            }
            UpdateWaterStatus();
            VillageAudio.Play(VillageAudio.Cue.Water);
            StartCoroutine(Grow(plant));
            return;
        }
        status.text = "Lepaskan ikon air tepat di atas bibit.";
    }

    void UpdateWaterStatus()
    {
        bool all = wateredCount == plants.Length;
        waterButton.interactable = !all;
        waterButton.gameObject.SetActive(!all);
        status.text = all ? "Pohon sedang tumbuh..." : $"Seret air ke bibit lain  |  {wateredCount}/{plants.Length} disiram";
    }

    public void Replay()
    {
        if (!complete || VillageFade.Busy) return;
        replay = true;
        complete = false;
        System.Array.Clear(watered, 0, watered.Length);
        matureCount = wateredCount = 0;
        count = 0;
        finishPanel.SetActive(false);
        foreach (var plant in plants) plant.gameObject.SetActive(false);
        foreach (var seed in seeds) seed.ResetSeed();
        seedPanel.SetActive(true);
        header.SetActive(true);
        status.text = instruction;
        waterButton.interactable = false;
        waterButton.gameObject.SetActive(true);
    }

    public void Continue()
    {
        if (!complete) return;
        continueButton.interactable = false;
        if (testing) VillageFade.Load("Scene1");
        else VillageFade.Leave(gameObject.scene);
    }

    IEnumerator Grow(Image plant)
    {
        waterEffect.gameObject.SetActive(true);
        for (int wave = 0; wave < 6; wave++)
        {
            StartCoroutine(Drop(waterEffect.InverseTransformPoint(plant.transform.position)));
            yield return new WaitForSeconds(.1f);
        }
        yield return new WaitForSeconds(.35f);
        VillageAudio.Play(VillageAudio.Cue.Grow);
        for (int i = 1; i < stages.Length; i++)
        {
            SetStage(plant, stages[i]);
            for (float t = 0; t < stageDuration; t += Time.deltaTime)
            {
                float k = t / stageDuration;
                plant.transform.localScale = new Vector3(1, 1 - .21f * (1-k) * Mathf.Cos(k*5), 1);
                yield return null;
            }
            plant.transform.localScale = Vector3.one;
        }
        Mature();
    }

    void Mature()
    {
        if (++matureCount != plants.Length) return;
        waterEffect.gameObject.SetActive(false);
        if (mission && !replay) mission.Finish();
        complete = true;
        header.SetActive(false);
        finishPanel.SetActive(true);
        if (!restoring) VictoryLeaves.Celebrate(finishPanel);
    }

    IEnumerator Drop(Vector2 basePoint)
    {
        var drop = Instantiate(dropTemplate, waterEffect);
        drop.gameObject.SetActive(true);
        float x = basePoint.x + Random.Range(-64f, 64f);
        for (float t = 0; t < .36f; t += Time.deltaTime)
        {
            drop.rectTransform.localPosition = new Vector3(x, basePoint.y + 360 - 1940*t*t);
            yield return null;
        }
        Destroy(drop.gameObject);
    }
}
