using UnityEngine;
using UnityEngine.EventSystems;

// =====================================================
// SCRIPT : WasteBin
// FUNGSI : Mengatur interaksi objek sampah dengan tempat sampah
// =====================================================

public class WasteBin : MonoBehaviour, IDropHandler
{
    // Menyimpan kategori tempat sampah.
    public WasteCategory category;

    // Menghubungkan tempat sampah dengan script utama game.
    public WasteGame game;


    // =====================================================
    // MENDETEKSI OBJEK YANG DIJATUHKAN
    // =====================================================

    // Fungsi yang dijalankan ketika objek dijatuhkan ke tempat sampah.
    public void OnDrop(PointerEventData e)
    {
        // Memeriksa apakah ada objek yang sedang dijatuhkan.
        if (e.pointerDrag == null) return;

        // Mengambil komponen WasteDrag dari objek yang dijatuhkan.
        var item = e.pointerDrag.GetComponent<WasteDrag>();

        // Memastikan objek memiliki komponen WasteDrag.
        if (item != null)
            game.Check(item, this); // Memeriksa kecocokan kategori sampah.
    }
}
