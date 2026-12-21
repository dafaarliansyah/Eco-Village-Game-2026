using UnityEngine;
using UnityEngine.EventSystems;

// =====================================================
// SCRIPT : WasteDrag
// FUNGSI : Mengatur interaksi drag and drop objek sampah
// =====================================================

// Memastikan GameObject memiliki komponen CanvasGroup.
[RequireComponent(typeof(CanvasGroup))]

public class WasteDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // Menyimpan kategori sampah.
    public WasteCategory category;

    // Menyimpan nama objek sampah.
    public string itemName;

    // Menandakan apakah sampah sudah berhasil dipilah.
    public bool sorted { get; set; }


    // Variabel untuk menyimpan komponen dan posisi objek.
    RectTransform rect;       // Mengatur posisi dan ukuran UI.
    CanvasGroup group;        // Mengatur interaksi objek dengan UI.
    Canvas canvas;            // Menyimpan Canvas utama.
    Transform originalParent; // Menyimpan parent awal objek.
    int sibling;              // Menyimpan urutan objek dalam parent.
    Vector2 start;            // Menyimpan posisi awal objek.
    Vector2 offset;           // Menyimpan jarak antara kursor dan objek.


    // =====================================================
    // INISIALISASI KOMPONEN
    // =====================================================

    // Dijalankan ketika objek pertama kali diinisialisasi.
    void Awake()
    {
        rect = (RectTransform)transform; // Mengambil RectTransform objek.
        group = GetComponent<CanvasGroup>(); // Mengambil komponen CanvasGroup.
        canvas = GetComponentInParent<Canvas>().rootCanvas; // Mengambil Canvas utama.
    }


    // =====================================================
    // KETIKA DRAG DIMULAI
    // =====================================================

    // Dijalankan ketika pemain mulai menyeret objek.
    public void OnBeginDrag(PointerEventData e)
    {
        if (sorted) return; // Menghentikan drag jika sampah sudah dipilah.

        originalParent = transform.parent; // Menyimpan parent awal objek.
        sibling = transform.GetSiblingIndex(); // Menyimpan urutan objek.
        start = rect.anchoredPosition; // Menyimpan posisi awal objek.

        transform.SetParent(canvas.transform, true); // Memindahkan objek ke Canvas utama.
        transform.SetAsLastSibling(); // Menampilkan objek di atas UI lainnya.

        Vector2 p;

        // Mengubah posisi kursor menjadi posisi lokal pada Canvas.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)canvas.transform,
            e.position,
            e.pressEventCamera,
            out p
        );

        offset = (Vector2)rect.localPosition - p; // Menghitung jarak kursor dengan objek.

        group.blocksRaycasts = false; // Mengizinkan objek di bawahnya menerima deteksi raycast.
    }


    // =====================================================
    // KETIKA OBJEK SEDANG DISERET
    // =====================================================

    // Dijalankan selama pemain menggerakkan objek.
    public void OnDrag(PointerEventData e)
    {
        if (sorted) return; // Menghentikan pergerakan jika sudah dipilah.

        Vector2 p;

        // Mengubah posisi kursor menjadi posisi lokal pada Canvas.
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)canvas.transform,
            e.position,
            e.pressEventCamera,
            out p))
        {
            rect.localPosition = p + offset; // Menggerakkan objek mengikuti kursor.
        }
    }


    // =====================================================
    // KETIKA DRAG SELESAI
    // =====================================================

    // Dijalankan ketika pemain melepaskan objek.
    public void OnEndDrag(PointerEventData e) => RestorePosition();

    public void RestorePosition()
    {
        group.blocksRaycasts = true; // Mengaktifkan kembali deteksi raycast objek.

        if (originalParent != null)
        {
            transform.SetParent(originalParent, false); // Mengembalikan objek ke parent awal.
            transform.SetSiblingIndex(sibling); // Mengembalikan urutan objek sebelumnya.
            rect.anchoredPosition = start;
            originalParent = null; // Mengembalikan objek ke posisi awal.
        }
    }
}
