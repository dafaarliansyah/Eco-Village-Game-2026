using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine.Events;

// =====================================================
// SCRIPT : WasteSceneBuilder
// FUNGSI : Membuat scene game Pilah Sampah secara otomatis
// =====================================================

public static class WasteSceneBuilder
{
    static Font font;


    // =====================================================
    // MEMBUAT OBJEK UI
    // =====================================================

    static RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
    {
        var g = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)g.transform;

        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);

        return r;
    }


    // =====================================================
    // MENAMBAHKAN GAMBAR
    // =====================================================

    static Image Img(RectTransform r, Color c)
    {
        var i = r.gameObject.AddComponent<Image>();
        i.color = c;

        return i;
    }


    // =====================================================
    // MEMBUAT TEKS
    // =====================================================

    static Text Label(Transform p, string name, string value, float x, float y, float w, float h, int size = 28)
    {
        var t = Node(name, p, x, y, w, h).gameObject.AddComponent<Text>();

        t.font = font;
        t.text = value;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(.12f, .22f, .15f);
        t.raycastTarget = false;

        return t;
    }


    // =====================================================
    // MEMBUAT TOMBOL
    // =====================================================

    static void Btn(Transform p, string name, string title, float x, float y, float w, float h, UnityAction action)
    {
        var r = Node(name, p, x, y, w, h);

        Img(r, new Color(.85f, .93f, .75f));

        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = r.GetComponent<Image>();

        UnityEventTools.AddPersistentListener(b.onClick, action);

        Label(r, "Label", title, 0, 0, w, h);
    }


    // =====================================================
    // MEMBUAT SCENE GAME
    // =====================================================

    [MenuItem("Tools/Pilah Sampah/Buat Scene")]

    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);


        // =====================================================
        // MENGATUR FONT
        // =====================================================

        #if UNITY_2022_2_OR_NEWER

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        #else

        font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        #endif


        // =====================================================
        // MEMBUAT CANVAS
        // =====================================================

        var cg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        var canvas = cg.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var sc = cg.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.matchWidthOrHeight = .5f;


        // =====================================================
        // MEMBUAT EVENT SYSTEM
        // =====================================================

        var es = new GameObject("EventSystem", typeof(EventSystem));

        #if ENABLE_INPUT_SYSTEM

        var inputType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");

        if (inputType != null)
            es.AddComponent(inputType);
        else
            es.AddComponent<StandaloneInputModule>();

        #else

        es.AddComponent<StandaloneInputModule>();

        #endif


        // =====================================================
        // MEMBUAT ROOT DAN BACKGROUND
        // =====================================================

        var root = Node("WasteGame", cg.transform, 0, 0, 1280, 720);

        var game = root.gameObject.AddComponent<WasteGame>();

        Img(Node("Background", root, 0, 0, 1280, 720), new Color(.91f, .95f, .86f)).raycastTarget = false;


        // =====================================================
        // MEMBUAT JUDUL DAN INFORMASI GAME
        // =====================================================

        Label(root, "Title", "Ayo Pilah Sampah!", 0, 310, 650, 50, 40);

        game.progress = Label(root, "Progress", "0/12", 460, 310, 340, 50, 24);

        game.feedback = Label(root, "Feedback", "Seret sampah ke tong yang sesuai.", 0, -315, 1160, 70, 26);

        Btn(root, "InfoButton", "!", -580, 310, 65, 65, game.OpenInfo);


        // =====================================================
        // MEMBUAT TEMPAT SAMPAH
        // =====================================================

        Color[] colors =
        {
            new Color(.4f, .75f, .4f),
            new Color(.95f, .78f, .3f),
            new Color(.9f, .4f, .4f),
            new Color(.4f, .7f, .95f),
            new Color(.65f, .65f, .65f)
        };

        for (int i = 0; i < 5; i++)
        {
            var cat = (WasteCategory)i;

            var r = Node("Tong_" + cat, root, -480 + i * 240, 145, 200, 200);

            Img(r, colors[i]);

            var bin = r.gameObject.AddComponent<WasteBin>();

            bin.category = cat;
            bin.game = game;

            Label(r, "Label", cat.ToString(), 0, -80, 200, 40, 25);
        }


        // =====================================================
        // MEMBUAT OBJEK SAMPAH
        // =====================================================

        string[] names =
        {
            "Kulit pisang",
            "Sisa makanan",
            "Daun kering",
            "Botol plastik",
            "Kaleng minuman",
            "Kantong plastik",
            "Botol kaca",
            "Baterai bekas",
            "Bohlam bekas",
            "Kertas bekas",
            "Kardus bekas",
            "Pecahan keramik"
        };

        int[] cats = { 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 3, 4 };

        for (int i = 0; i < names.Length; i++)
        {
            var r = Node(names[i], root, -500 + (i % 6) * 200, -65 - (i / 6) * 130, 170, 110);

            Img(r, Color.white);

            var d = r.gameObject.AddComponent<WasteDrag>();

            d.itemName = names[i];
            d.category = (WasteCategory)cats[i];

            Label(r, "Label", names[i], 0, -37, 170, 34, 18);
        }


        // =====================================================
        // MEMBUAT PANEL INFORMASI
        // =====================================================

        var info = Node("InfoPanel", root, 0, 0, 1280, 720);

        Img(info, new Color(.1f, .15f, .1f, .8f));

        var panel = Node("Window", info, 0, 0, 950, 590);

        Img(panel, Color.white);

        Label(panel, "Title", "Panduan Pemilahan Sampah", 0, 240, 900, 60, 36);

        Label(panel, "Content",
            "Organik: kulit pisang, sisa makanan, daun kering.\n\nAnorganik: botol plastik, kaleng, kantong plastik, botol kaca.\n\nB3: baterai dan bohlam yang mengandung bahan berbahaya.\n\nKertas: kertas bekas dan kardus bersih.\n\nResidu: pecahan keramik atau piring.",
            0, 10, 870, 370, 25);

        Btn(panel, "Close", "Tutup", 0, -235, 220, 60, game.CloseInfo);

        game.infoPanel = info.gameObject;

        info.gameObject.SetActive(false);


        // =====================================================
        // MEMBUAT PANEL PENYELESAIAN
        // =====================================================

        var finish = Node("FinishPanel", root, 0, 0, 1280, 720);

        Img(finish, new Color(.1f, .15f, .1f, .8f));

        var win = Node("Window", finish, 0, 0, 850, 400);

        Img(win, Color.white);

        Label(win, "Title", "Hebat! Kamu berhasil!", 0, 120, 800, 70, 42);

        Label(win, "Message",
            "Seluruh sampah berhasil dipilah dengan benar.\nTerus jaga kebersihan lingkungan!",
            0, 10, 780, 110, 28);

        Btn(win, "Next", "Lanjut", 0, -125, 250, 65, game.Next);

        game.finishPanel = finish.gameObject;

        finish.gameObject.SetActive(false);


        // =====================================================
        // MENYIMPAN SCENE
        // =====================================================

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        var path = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/PilahSampah.unity");

        EditorSceneManager.SaveScene(scene, path);

        Selection.activeGameObject = root.gameObject;

        Debug.Log("Scene dibuat: " + path);
    }
}
