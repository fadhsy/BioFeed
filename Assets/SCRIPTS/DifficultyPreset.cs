using UnityEngine;

[CreateAssetMenu(fileName = "DifficultyPreset", menuName = "BioFeed/Difficulty Preset")]
public class DifficultyPreset : ScriptableObject
{
    public string difficultyName = "Easy";

    [Header("Target & Durasi Ronde")]
    public float roundDuration = 120f;
    public float targetEnergy = 100f;
    public int maxHealth = 3;

    [Header("Syarat Bintang Layar Akhir")]
    public int minScoreForBonusStar = 1500;

    [Header("Kecepatan Sabuk Konveyor")]
    public float baseBeltSpeed = 2.0f;
    public float maxBeltSpeed = 2.7f; // Kecepatan puncak saat energi mendekati 100%

    [Header("Ritme & Peluang Spawn")]
    public float minSpawnDelay = 1.8f;
    public float maxSpawnDelay = 2.8f;
    [Range(0f, 1f)] public float contaminantChance = 0.30f;

    [Header("Variasi Item yang Muncul")]
    public GameObject[] organicPrefabs;
    public GameObject[] contaminantPrefabs;

    [Header("Visual, Audio & Tong Aktif per Stage")]
    public Sprite stageBackgroundSprite;
    public AudioClip stageBgm;
    public bool enableAnorganikBin = true; // Tong Kuning
    public bool enableResiduBin = false;   // Tong Abu-abu
    public bool enableB3Bin = false;       // Tong Merah
}
