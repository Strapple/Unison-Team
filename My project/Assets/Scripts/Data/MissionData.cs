using UnityEngine;

[CreateAssetMenu(fileName = "NewMission", menuName = "P3D/Mission Data")]
public class MissionData : ScriptableObject
{
    [Header("Informasi Misi")]
    public string missionTitle = "Bantuan Darurat";
    [TextArea] public string description = "Desa membutuhkan bantuan segera.";
    public Sprite missionImage;

    [Header("Detail Laporan")]
    public string missionType = "Danger";
    public string locationDesc = "Tanda Danger di Peta";

    [Header("Harga Satuan Barang")]
    public int hargaPangan = 10;
    public int hargaBangunan = 25;
    public int hargaKesehatan = 30; // <-- BARU
    public int hargaDarurat = 50;   // <-- BARU

    [Header("Reward")]
    public int rewardTrust = 20;
    public int profitUang = 50;

    [Header("Waktu")]
    public float timeLimitInSeconds = 60f;

    [Header("Kunci Jawaban (Puzzle)")]
    public string correctItemName = "Pangan"; // Bisa diisi: Pangan, Bangunan, Kesehatan, Darurat
    public int correctAmount = 3;
}