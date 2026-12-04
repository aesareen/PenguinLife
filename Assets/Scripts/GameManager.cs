
using UnityEngine;
using UnityEngine.SceneManagement;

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

        Fish = startingFish;
    }

    public bool SpendFish(int amount)
    {
        if (amount < 0 || Fish < amount)
            return false;

        Fish -= amount;
        return true;
    }

    public void AddFish(int amount)
    {
        if (amount > 0)
            Fish += amount;
    }

    public bool BuySledUpgrade()
    {
        if (!SpendFish(SledUpgradeCost))
            return false;

        sledSpeedLevel++;
        return true;
    }

    public bool BuyFishingUpgrade()
    {
        if (!SpendFish(FishingUpgradeCost))
            return false;

        fishingBaitLevel++;
        return true;
    }
}
