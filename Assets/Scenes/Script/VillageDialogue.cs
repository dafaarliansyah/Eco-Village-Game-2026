using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Inventory), typeof(TreeMission))]
public class VillageDialogue : MonoBehaviour
{
    public SpriteRenderer elder, shopkeeper;
    public Sprite sam;
    public GameObject panel;
    public Image portrait;
    public Text speaker, body, hint;
    [Range(5, 90)] public float charactersPerSecond = 38f;
    [Range(0, 1)] public float typingVolume = .24f;
    AudioSource typingAudio;
    [System.Serializable]
    public class Voice
    {
        public Sprite neutral, smile;
        public AudioClip click;
    }

    [Header("Ekspresi dan suara dialog")]
    public Voice samVoice = new Voice(), elderVoice = new Voice(),
        shopVoice = new Voice(), farmerVoice = new Voice();
    readonly System.Collections.Generic.List<AudioClip> generated = new();
    string fullLine;
    int visible;
    float typingStarted;

    [Header("Satu baris per giliran. Awali ucapan Sam dengan Sam:")]
    [TextArea(4, 12)] public string introduction = @"Selamat datang di Desa Rimbun, Nak! Siapa namamu?
Sam: Halo, Kek! Namaku Sam. Kenapa desa ini terlihat sangat kotor?
Dulu desa ini bersih dan asri. Sayangnya, sekarang banyak sampah berserakan karena warga kurang peduli terhadap lingkungan.
Sam: Apa ada yang bisa aku bantu, Kek?
Tentu! Bisakah kamu mengumpulkan 10 sampah yang tersebar di desa ini?
Sam: Baik, Kek! Aku akan membantu membersihkan desa ini.";
    [TextArea(2, 6)] public string reportWaste = @"Hebat, Sam! Desa ini mulai terlihat lebih bersih. Sekarang temuilah Ibu Warung untuk belajar memilah sampah.
Sam: Siap, Kek! Aku akan segera menemuinya.";
    [TextArea(4, 12)] public string sorting = @"Sam: Permisi, Bu! Apakah Ibu yang menjaga warung ini?
Iya, Nak. Sepertinya Ibu baru melihatmu di desa ini. Siapa namamu?
Sam: Namaku Sam, Bu. Kakek Petualang memintaku menemui Ibu setelah mengumpulkan sampah di desa.
Oh, begitu! Terima kasih sudah membantu membersihkan desa kami.
Sam: Lalu, apa yang harus kulakukan dengan sampah ini, Bu?
Kamu harus memilahnya berdasarkan lima kategori, yaitu organik, anorganik, B3, kertas, dan residu.
Ikuti jalan ke kiri, lalu belok ke atas. Ada lima tong sampah di sana.
Sam: Baik, Bu! Aku akan memilah semuanya dengan benar.";
    [TextArea(4, 12)] public string planting = @"Sam: Permisi, Pak! Apakah Bapak petani di desa ini?
Benar, Nak. Ada yang bisa Bapak bantu?
Sam: Perkenalkan, namaku Sam. Ada yang bisa aku bantu, Pak?
Oh, kebetulan sekali! Bapak sedang berusaha menghijaukan kembali desa ini. Sayangnya, masih banyak lahan yang gersang.
Sam: Apa yang bisa aku lakukan untuk membantu, Pak?
Bapak memiliki 3 bibit pohon. Bisakah kamu menanamnya di kebun berpagar di sebelah kiri?
Sam: Tentu, Pak! Aku akan membantu menanamnya.
Terima kasih, Sam! Semakin banyak pohon, semakin sejuk dan asri lingkungan desa kita.";
    [TextArea(4, 10)] public string reportTrees = @"Luar biasa, Sam! Semua bibit berhasil ditanam.
Sam: Aku tidak sabar melihat pohon-pohon ini tumbuh!
Dengan perawatan yang baik, pohon-pohon ini akan membuat desa kita semakin hijau.
Sam: Senang sekali bisa membantu memulihkan desa ini!
Sekarang, kembalilah menemui Kakek Petualang. Bapak yakin dia akan senang mendengar kabar ini.
Sam: Baik, Pak! Sampai jumpa!";
    [TextArea(4, 14)] public string farewell = @"Sam: Kek, aku kembali! Semua sampah sudah aku pilah, dan aku juga sudah membantu Pak Petani menanam pohon.
Wah, cepat sekali kamu! Coba lihat sekeliling, desa ini sudah jauh lebih bersih dari sebelumnya.
Sam: Iya, Kek! Rasanya menyenangkan melihat desa ini kembali bersih dan hijau.
Kakek jadi teringat suasana desa ini dulu. Terima kasih sudah mau membantu kami, Sam.
Sam: Sama-sama, Kek! Awalnya aku pikir membersihkan desa itu sulit. Ternyata banyak hal sederhana yang bisa kita lakukan.
Betul, Nak. Kalau semua orang mau melakukan hal kecil seperti yang kamu lakukan, lingkungan kita pasti akan lebih terjaga.
Sam: Mulai sekarang, aku juga akan lebih peduli dengan lingkungan di sekitarku!
Baguslah! Kalau ada waktu, mampirlah lagi ke Desa Rimbun. Kami akan senang menyambutmu.
Sam: Pasti, Kek! Sampai jumpa!
Sampai jumpa, Sam. Hati-hati di jalan!";

    Inventory bag;
    TreeMission trees;
    SpriteRenderer farmer, partner;
    bool started, reported, briefed, thanked, finished;
    string[] lines;
    int index;
    System.Action onFinish;
    public bool ShowingControls { get; private set; }
    public bool Talking => lines != null || ShowingControls;
    public bool CanCollectWaste => started && !trees.SortingCompleted && !trees.Completed;
    public bool CanSort => briefed && !trees.SortingCompleted;

    void Awake()
    {
        typingAudio = gameObject.AddComponent<AudioSource>();
        typingAudio.playOnAwake = false;
        typingAudio.spatialBlend = 0f;
        PrepareVoice(samVoice, "Sam", 780, 1.65f, 305, .13f);
        PrepareVoice(elderVoice, "Kakek", 310, 2.1f, 155, .12f);
        PrepareVoice(shopVoice, "Ibu Warung", 600, 1.5f, 190, .04f);
        PrepareVoice(farmerVoice, "Pak Petani", 430, 2.15f, 215, .16f);
        bag = GetComponent<Inventory>();
        trees = GetComponent<TreeMission>();
        farmer = trees.farmer.GetComponent<SpriteRenderer>();
        panel.SetActive(false);
    }

    void Start()
    {
        if (trees.ground)
            trees.ground.gameObject.AddComponent<VillageAmbience>().Setup(this, trees);
    }

    void PrepareVoice(Voice voice, string character, float frequency, float overtone, float decay, float texture)
    {
        if (voice.click) return;
        voice.click = MakeClick(character, frequency, overtone, decay, texture);
        generated.Add(voice.click);
    }

    internal static AudioClip MakeClick(string character, float frequency, float overtone, float decay, float texture)
    {
        // Short, damped key tap with a soft attack to avoid a digital pop.
        const int rate = 24000;
        var samples = new float[rate * 20 / 1000];
        var noise = new System.Random(17);
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float envelope = Mathf.Min(1f, t * 1000f) * Mathf.Exp(-decay * t)
                * Mathf.Min(1f, (samples.Length - 1 - i) / 48f);
            float phase = 2f * Mathf.PI * t * frequency;
            samples[i] = envelope * (.48f * Mathf.Sin(phase)
                + .26f * Mathf.Sin(phase * overtone) + texture * (float)(noise.NextDouble() * 2 - 1));
        }
        var clip = AudioClip.Create("Ketik - " + character, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void OnDisable()
    {
        if (typingAudio) typingAudio.Stop();
    }

    void OnDestroy()
    {
        if (typingAudio) Destroy(typingAudio);
        foreach (var clip in generated) Destroy(clip);
    }

    public enum Destination { None, Elder, Farmer, Field, Bins, Shop, Waste }
    public string Objective => Mission.label;
    public Destination Goal => Mission.goal;
    (string label, Destination goal) Mission
    {
        get
        {
            if (finished) return ("Desa Rimbun pulih!", Destination.None);
            if (thanked) return ("Kembali ke Kakek Petualang", Destination.Elder);
            if (trees.Completed) return ("Lapor ke Pak Petani", Destination.Farmer);
            if (trees.Received) return ("Tanam 3 bibit di kebun", Destination.Field);
            if (trees.SortingCompleted) return ("Temui Pak Petani", Destination.Farmer);
            if (briefed) return ("Pilah sampah di lima tong", Destination.Bins);
            if (reported) return ("Temui Ibu Warung", Destination.Shop);
            if (!started) return ("Temui Kakek Petualang", Destination.Elder);
            return bag.WasteCount >= Inventory.RequiredWaste ? ("Lapor ke Kakek Petualang", Destination.Elder) : ("Kumpulkan sampah", Destination.Waste);
        }
    }

    public enum MarkerKind { Available, Report, Help }

    public SpriteRenderer GetMarker(out MarkerKind kind)
    {
        kind = MarkerKind.Available;
        switch (Goal)
        {
            case Destination.Elder:
                if (started || thanked) kind = MarkerKind.Report;
                return elder;
            case Destination.Shop: return shopkeeper;
            case Destination.Farmer:
                if (trees.Completed) kind = MarkerKind.Report;
                return farmer;
            case Destination.Waste: kind = MarkerKind.Help; return elder;
            case Destination.Bins: kind = MarkerKind.Help; return shopkeeper;
            case Destination.Field: kind = MarkerKind.Help; return farmer;
            default: return null;
        }
    }

    public void RoundReturned(Destination previous)
    {
        if (previous == Destination.Bins && Goal == Destination.Farmer)
            MissionNotice?.Invoke("Misi 2 selesai!", Objective);
        if (previous == Destination.Field && Goal == Destination.Farmer)
            MissionNotice?.Invoke("Misi 3 selesai!", Objective);
    }

    public SpriteRenderer Nearby()
    {
        if (Vector2.Distance(transform.position, elder.transform.position) < 2.8f) return elder;
        if (Vector2.Distance(transform.position, shopkeeper.transform.position) < 2.8f) return shopkeeper;
        return trees.NearFarmer ? farmer : null;
    }

    public event System.Action<string, string> MissionNotice;

    public void BeginAdventure()
    {
        if (Talking || started) return;
        partner = null;
        Say("Sam: Perjalanan untuk memulihkan Desa Rimbun pun dimulai.",
            () => ShowingControls = true);
    }

    void StartMission(int number, System.Action accept)
    {
        accept();
        if (number == 1 && bag.WasteCount >= Inventory.RequiredWaste)
        {
            MissionNotice?.Invoke("Misi 1 selesai!", Objective);
            return;
        }
        string task = number == 1 && bag.WasteCount < Inventory.RequiredWaste
            ? $"Kumpulkan {Inventory.RequiredWaste} sampah di desa" : Objective;
        MissionNotice?.Invoke($"Misi {number} dimulai!", task);
    }

    public void Talk(SpriteRenderer npc)
    {
        if (Talking || !npc) return;
        partner = npc;
        if (finished && npc == elder) Say(farewell, ShowEnding);
        else if (finished) Say("Terima kasih, Sam! Mari kita jaga Desa Rimbun bersama.");
        else if (npc == elder)
        {
            if (thanked) Say(farewell, ShowEnding);
            else if (reported || trees.SortingCompleted) Say(Objective + ", Sam. Kakek menunggu kabar darimu.");
            else if (!started) Say(introduction, () => StartMission(1, () => started = true));
            else if (bag.WasteCount < Inventory.RequiredWaste)
                Say($"Kamu sudah mengumpulkan {bag.WasteCount} sampah. Cari {Inventory.RequiredWaste - bag.WasteCount} lagi, ya, Sam!");
            else Say(reportWaste, () => reported = true);
        }
        else if (npc == shopkeeper)
        {
            if (trees.SortingCompleted) Say("Terima kasih sudah memilah sampah, Sam! " + Objective + ".");
            else if (!reported) Say("Halo, Nak! " + Objective + " dulu, ya.");
            else if (!briefed) Say(sorting, () => StartMission(2, () => briefed = true));
            else Say("Lima tong ada di barat laut warung. Tekan E di dekat tong untuk memilah sampah.");
        }
        else if (!trees.SortingCompleted) Say("Sebelum menanam, bantu bersihkan desa dulu, ya. " + Objective + ".");
        else if (!trees.Received) Say(planting, () => StartMission(3, trees.GiveSeeds));
        else if (!trees.Completed) Say("Bawa tiga bibit itu ke kebun berpagar di sebelah kiri. Jangan lupa menyiramnya!");
        else if (!thanked) Say(reportTrees, () => thanked = true);
        else Say("Kakek Petualang menunggu kabar darimu di alun-alun.");
    }

    void ShowEnding()
    {
        finished = true;
        GetComponent<VillageEnding>().Begin();
    }

    void Say(string text, System.Action after = null)
    {
        onFinish = after;
        lines = text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        index = 0;
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
        ShowLine();
    }

    void ShowLine()
    {
        string line = lines[index].Trim();
        bool player = line.StartsWith("Sam:");
        speaker.text = player ? "Sam" : partner.name;
        fullLine = player ? line.Substring(4).Trim() : line;
        Voice voice = player ? samVoice : partner == elder ? elderVoice :
            partner == shopkeeper ? shopVoice : farmerVoice;
        typingAudio.Stop();
        typingAudio.clip = voice.click;
        string text = fullLine.ToLowerInvariant();
        bool happy = text.StartsWith("selamat datang") || text.StartsWith("halo") ||
            text.StartsWith("hebat") || text.StartsWith("baik,") || text.StartsWith("siap,") ||
            text.StartsWith("luar biasa") || text.StartsWith("sama-sama") ||
            text.Contains("terima kasih") || text.Contains("berhasil") ||
            text.StartsWith("iya, nak") || text.StartsWith("benar, nak");
        if (text.Contains("sayangnya") || text.Contains("kotor")) happy = false;
        portrait.sprite = happy && voice.smile ? voice.smile : voice.neutral;
        if (!portrait.sprite) portrait.sprite = player ? sam : partner.sprite;
        typingStarted = Time.unscaledTime;
        body.supportRichText = true;
        hint.text = "[Spasi]  Percepat";
        Reveal(1);
    }

    void Update()
    {
        if (lines == null || visible >= fullLine.Length) return;
        int count = 1 + Mathf.FloorToInt((Time.unscaledTime - typingStarted) * charactersPerSecond);
        if (count > visible) Reveal(count);
    }

    void Reveal(int count, bool skip = false)
    {
        int first = count == 1 ? 0 : visible;
        visible = Mathf.Min(count, fullLine.Length);
        if (skip) typingAudio.Stop();
        else if (typingVolume > 0f && GameSettings.TypingLevel > 0f)
        {
            // At low frame rates play only one tap for the newly visible letters.
            for (int i = first; i < visible; i++)
            {
                if (!char.IsLetterOrDigit(fullLine[i])) continue;
                typingAudio.volume = typingVolume * GameSettings.TypingLevel;
                typingAudio.pitch = .94f + (fullLine[i] % 7) * .02f;
                typingAudio.Play();
                break;
            }
        }
        if (visible == fullLine.Length)
        {
            body.text = fullLine;
            hint.text = index == lines.Length - 1 ? "[E]  Selesai" : "[E]  Lanjut";
            return;
        }
        // Keep the full line in the layout so wrapping and best-fit stay fixed.
        body.text = fullLine.Substring(0, visible) + "<color=#FFFFFF00>" +
                    fullLine.Substring(visible) + "</color>";
    }

    public void Capture(VillageSave.Data data)
    {
        data.started = started;
        data.reported = reported;
        data.briefed = briefed;
        data.thanked = thanked;
        data.finished = finished;
        data.partner = ShowingControls ? 5 : !Talking ? 0 : !partner ? 4 : partner == elder ? 1 : partner == shopkeeper ? 2 : 3;
        data.line = index;
    }

    public void Resume(VillageSave.Data data)
    {
        started = data.started;
        reported = data.reported;
        briefed = data.briefed;
        thanked = data.thanked;
        finished = data.finished;
        if (data.partner == 0) return;
        if (data.partner == 5) { ShowingControls = true; return; }
        if (data.partner == 4) { BeginAdventure(); return; }
        Talk(data.partner == 1 ? elder : data.partner == 2 ? shopkeeper : farmer);
        if (!Talking) return;
        index = Mathf.Clamp(data.line, 0, lines.Length - 1);
        ShowLine();
    }

    public void CloseControls()
    {
        if (!ShowingControls) return;
        ShowingControls = false;
        MissionNotice?.Invoke("Petualangan dimulai", Objective);
        GetComponent<VillageSave>()?.Save();
    }

    public void RevealLine()
    {
        if (lines != null && visible < fullLine.Length)
            Reveal(fullLine.Length, true);
    }

    public void Advance()
    {
        if (ShowingControls) { CloseControls(); return; }
        if (!Talking) return;
        if (visible < fullLine.Length)
        {
            Reveal(fullLine.Length, true);
            return;
        }
        if (++index < lines.Length) { ShowLine(); return; }
        lines = null;
        panel.SetActive(false);
        onFinish?.Invoke();
        onFinish = null;
    }
}
