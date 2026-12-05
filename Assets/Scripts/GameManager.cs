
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

    public bool BuySledUpgrade()
    {
        return FishSaveSystem.BuyUpgrade(SledUpgradeCost, "sled");
    }

    public bool BuyFishingUpgrade()
    {
        return FishSaveSystem.BuyUpgrade(FishingUpgradeCost, "bait");
    }
}
