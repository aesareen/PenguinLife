
using UnityEngine;
using UnityEngine.SceneManagement;
using PenguinLife.Persistence;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Currency")]
    [SerializeField] private int startingFish = 150;

    public int Fish { get; private set; }

    [Header("Upgrades")]
    public int sledSpeedLevel = 0;
    public int fishingBaitLevel = 0;

    public const int SledUpgradeCost = 50;
    public const int FishingUpgradeCost = 50;

    [Header("Scenes")]
    [SerializeField] private string hubScene = "Hub";
    [SerializeField] private string sledScene = "SledRacing";
    [SerializeField] private string fishingScene = "IceFishing";

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void LoadHub()
    {
        LoadScene(hubScene);
    }

    public void LoadSledRacing()
    {
        LoadScene(sledScene);
    }

    public void LoadIceFishing()
    {
        LoadScene(fishingScene);
    }


    void Awake()
    {
        // Ensure only one GameManager exists
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ApplySavedWallet(FishSaveSystem.Initialize(startingFish, sledSpeedLevel, fishingBaitLevel));
        FishSaveSystem.WalletChanged += ApplySavedWallet;
    }

    private void ApplySavedWallet(FishWallet wallet)
    {
        Fish = wallet.Balance;
        sledSpeedLevel = wallet.SledLevel;
        fishingBaitLevel = wallet.BaitLevel;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        FishSaveSystem.WalletChanged -= ApplySavedWallet;
        Instance = null;
    }

    public bool SpendFish(int amount)
    {
        return FishSaveSystem.SpendFish(amount);
    }

    public void AddFish(int amount)
    {
        if (amount > 0)
            FishSaveSystem.AddFish(amount);
    }

#if UNITY_EDITOR
    private const string GrantMenu = "Tools/Penguin Life/Add 100 Fish";
    private const string ResetMenu = "Tools/Penguin Life/Reset Shop Upgrades";

    [UnityEditor.MenuItem(GrantMenu, true)]
    [UnityEditor.MenuItem(ResetMenu, true)]
    private static bool CanTestWallet() => Application.isPlaying && Instance != null;

    [UnityEditor.MenuItem(GrantMenu)]
    private static void GrantTestFish()
    {
        Instance.AddFish(100);
        Debug.Log($"Added 100 test fish. Balance: {Instance.Fish}");
    }

    [UnityEditor.MenuItem(ResetMenu)]
    private static void ResetTestUpgrades()
    {
        if (!UnityEditor.EditorUtility.DisplayDialog("Reset shop upgrades?",
            "This permanently clears sled and bait levels in this local save. Fish and race history stay unchanged. No refund.",
            "Reset upgrades", "Cancel")) return;

        FishSaveSystem.ResetUpgrades();
        Debug.Log("Sled and bait reset. Start a new round to play without upgrades.");
    }
#endif

    public bool BuySledUpgrade()
    {
        return FishSaveSystem.BuyUpgrade(SledUpgradeCost, "sled");
    }

    public bool BuyFishingUpgrade()
    {
        return FishSaveSystem.BuyUpgrade(FishingUpgradeCost, "bait");
    }
}
