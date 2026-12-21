using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// =====================================================
// SCRIPT : WasteGame
// FUNGSI : Mengatur seluruh proses utama permainan Pilah Sampah
// =====================================================

public class WasteGame : MonoBehaviour
{
    // Menyimpan komponen teks untuk progres dan pesan permainan.
    public Text progress, feedback;

    // Menyimpan panel informasi dan panel penyelesaian.
    public GameObject infoPanel, finishPanel;

    // Menentukan nama scene tujuan ketika tombol lanjut ditekan.
    public string nextScene = "NextScene";

    // Menyimpan jumlah seluruh sampah dan sampah yang sudah dipilah.
    int total, done;


    // =====================================================
    // INISIALISASI PERMAINAN
    // =====================================================

    // Dijalankan ketika permainan dimulai.
    void Start()
    {
        total = GetComponentsInChildren<WasteDrag>(true).Length; // Menghitung seluruh objek sampah.

        UpdateProgress(); // Memperbarui tampilan progres awal.

        infoPanel.SetActive(false); // Menyembunyikan panel informasi.
        finishPanel.SetActive(false); // Menyembunyikan panel penyelesaian.
    }


    // =====================================================
    // MEMPERBARUI PROGRES PERMAINAN
    // =====================================================

    // Mengatur tampilan jumlah sampah yang berhasil dipilah.
    void UpdateProgress()
    {
        progress.text = $"Sampah terpilah: {done}/{total}"; // Menampilkan progres pemilahan.
    }


    // =====================================================
    // MEMERIKSA KATEGORI SAMPAH
    // =====================================================

    // Memeriksa apakah sampah sudah masuk ke tempat yang sesuai.
    public void Check(WasteDrag item, WasteBin bin)
    {
        // Memeriksa apakah kategori sampah sesuai dengan tempat sampah.
        if (item.category != bin.category)
        {
            feedback.text = $"Belum tepat! {item.itemName} bukan sampah {bin.category}. Coba lagi!"; // Menampilkan pesan kesalahan.

            return; // Menghentikan proses jika kategori tidak sesuai.
        }

        // Memastikan sampah belum pernah berhasil dipilah.
        if (item.sorted) return;

        item.sorted = true; // Menandai sampah sudah berhasil dipilah.

        item.gameObject.SetActive(false); // Menyembunyikan objek sampah yang sudah dipilah.

        done++; // Menambah jumlah sampah yang berhasil dipilah.

        UpdateProgress(); // Memperbarui progres permainan.

        feedback.text = $"Benar! {item.itemName} termasuk sampah {item.category}."; // Menampilkan pesan keberhasilan.

        // Memeriksa apakah seluruh sampah sudah berhasil dipilah.
        if (done == total)
            finishPanel.SetActive(true); // Menampilkan panel penyelesaian.
    }


    // =====================================================
    // MENGATUR PANEL INFORMASI
    // =====================================================

    // Menampilkan panel informasi.
    public void OpenInfo()
    {
        infoPanel.SetActive(true);
    }


    // Menyembunyikan panel informasi.
    public void CloseInfo()
    {
        infoPanel.SetActive(false);
    }


    // =====================================================
    // PINDAH KE SCENE BERIKUTNYA
    // =====================================================

    // Mengatur perpindahan ke scene berikutnya.
    public void Next()
    {
        // Memeriksa apakah scene tujuan tersedia.
        if (Application.CanStreamedLevelBeLoaded(nextScene))
        {
            SceneManager.LoadScene(nextScene); // Membuka scene berikutnya.
        }
        else
        {
            // Menampilkan pesan error jika scene belum terdaftar.
            Debug.LogError("Tambahkan scene tujuan ke Build Settings / Build Profiles: " + nextScene);
        }
    }
}
